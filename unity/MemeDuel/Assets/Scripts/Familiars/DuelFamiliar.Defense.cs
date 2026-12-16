using UnityEngine;
using V = UnityEngine.Vector3;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        bool defending, defendedLoss;
        DefenseSample defense;

        // All tracks use the stage's clock, in seconds relative to contact.
        // Nothing integrates velocity or depends on the preceding frame.
        readonly struct DefenseSample
        {
            public readonly float time, power, push, alert, brace, impact, air, land, sway, slump;
            public readonly bool lethal;

            public DefenseSample(float seconds, float intensity, float pushX, bool fatal)
            {
                // Keep breathing in the lead-in and tail of longer strike cuts.
                time = Mathf.Clamp(seconds, -1.15f, 1.25f);
                power = Mathf.Clamp(intensity, .6f, 1.2f);
                push = Mathf.Clamp(pushX, -1f, 1f);
                lethal = fatal;
                alert = Pulse(time + .44f, .105f, .284f);
                brace = Smooth((time + .408f) / .229f) * (1f - Smooth((time - .042f) / .196f));
                impact = Pulse(time + .016f, .061f, .173f);
                air = Pulse(time - .047f, .112f, .245f);
                land = Pulse(time - .234f, .073f, .195f);
                sway = Pulse(time, .125f, .352f) - .41f * Pulse(time - .266f, .118f, .302f)
                    + .14f * Pulse(time - .491f, .112f, .307f);
                slump = fatal ? Smooth((time - .245f) / .36f) : 0f;
            }

            public bool wince => time >= -.184f && (lethal || time < .462f);
        }

        /// <summary>Sample a direct hit. Negative seconds anticipate contact. Zero is contact.</summary>
        public void Defend(float secondsFromHit, float intensity, float pushX, bool lethal)
        {
            if (root == null) return;
            if (float.IsNaN(secondsFromHit) || float.IsNaN(intensity) || float.IsNaN(pushX))
            {
                EndDefense();
                return;
            }

            if (defending && defense.time == secondsFromHit && defense.power == intensity &&
                defense.push == pushX && defense.lethal == lethal) return;
            defense = new DefenseSample(secondsFromHit, intensity, pushX, lethal);
            defending = true;
            defendedLoss = false;
            reaction = Reaction.Idle;
            elapsed = 2f;
            // Re-sample breathing and accessory motion on a quiet part of the idle
            // cycle, so a rewind produces exactly the same pose as forward playback.
            clock = 3.27f + .085f * modelIndex + defense.time;
            Pose();
        }

        /// <summary>Release a sampled pose on cancellation, scene changes or completion.</summary>
        public void EndDefense()
        {
            if (!defending) return;
            ClearDefense();
            if (root != null) Pose();
        }

        void ClearDefense()
        {
            defending = false;
            // The private rig node is a child. Never scale the arena's dock or its anchor.
            if (root != null) root.localScale = V.one;
        }

        float DefenseBlink(float side)
        {
            var d = defense;
            float t = d.time;
            if (reducedMotion)
            {
                float gentle = Smooth((t + .095f) / .115f);
                return d.lethal ? .96f * gentle : .84f * gentle * (1f - Smooth((t - .092f) / .198f));
            }

            // Peek with the eye furthest from the blow first, then blink on landing.
            float lag = .042f * (1f - side * d.push);
            float squint = Smooth((t + .119f) / .099f);
            squint *= d.lethal ? 1f - .04f * d.slump : 1f - Smooth((t - .128f - lag) / .132f);
            float blink = Pulse(t - .301f - .46f * lag, .051f, .132f);
            return Mathf.Max(squint, blink) - .10f * d.alert;
        }

        // The regular pose rebuilds every animated joint on each sample.
        // All additions below are local to the rig, with the feet at the origin.
        void PoseDefense(float lean)
        {
            if (reducedMotion || defense.time <= -.44f || defense.time >= .81f)
            {
                root.localScale = V.one;
                return;
            }

            var d = defense;
            float mobility = modelIndex == 2 ? .56f : modelIndex == 1 ? 1.13f : 1f;
            float force = d.power * mobility;
            float press = (.021f * d.brace + .046f * d.impact - .032f * d.air
                + .034f * d.land - .012f * d.alert) * d.power;
            root.localScale = new V(1f + .47f * press, 1f - press, 1f + .43f * press);
            float hop = modelIndex == 2 ? .018f : modelIndex == 1 ? .149f : modelIndex == 3 ? .134f : .089f;
            root.localPosition += new V(
                (.123f * d.sway - .018f * d.brace) * force * d.push,
                (hop * d.air + .015f * d.alert) * d.power,
                (.074f * d.sway + .031f * d.impact) * force);

            float leanBack = 10f * d.sway + 3f * d.impact - 5f * d.land;
            spine.localRotation *= Quaternion.Euler(force * leanBack - 3.7f * d.brace,
                d.push * (4f * d.brace - 6f * d.sway), -10f * d.push * d.sway * force);
            float lag = Pulse(d.time - .061f, .099f, .285f) - .47f * Pulse(d.time - .311f, .124f, .335f);
            face.localRotation *= Quaternion.Euler(
                4f * d.alert - 3f * d.brace - force * (6f * d.impact + 3f * d.land),
                d.push * (7f * d.brace - 9f * lag * force), -d.push * lag * 7f * force);

            switch (modelIndex)
            {
                case 0: GuardCat(lean); break;
                case 1: GuardBit(); break;
                case 2: GuardYuzu(); break;
                case 3: GuardDuck(lean); break;
            }
        }

        // Raise a bent forelimb by aiming both bones in shoulder space. The paw's
        // pads face the camera while the elbow stays outside the collar.
        void Shield(int i, V elbow, V paw, float lean, float amount)
        {
            if (amount <= 0f) return;
            V back = new V(0f, -.47f - .42f * lean, 1f);
            Quaternion shoulder = Quaternion.LookRotation(V.ProjectOnPlane(back, elbow), -elbow);
            Quaternion hand = Quaternion.LookRotation(V.ProjectOnPlane(modelIndex == 3 ? V.down : back, paw), -paw);
            upper[i].localRotation = Quaternion.Slerp(upper[i].localRotation, shoulder, amount);
            lower[i].localRotation = Quaternion.Slerp(lower[i].localRotation, Quaternion.Inverse(shoulder) * hand, amount);
        }

        void GuardCat(float lean)
        {
            var d = defense;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float lead = .5f - .5f * side * d.push;
                float delay = .072f * (1f - lead);
                float guard = Smooth((d.time + .402f - delay) / .212f)
                    * (1f - Smooth((d.time - .035f - delay) / .226f));
                Shield(i, new V(.18f * side, .083f + .052f * lead, -.166f),
                    new V(.135f * side, .182f + .041f * lead, -.089f), lean, guard);
                float twitch = Pulse(d.time - .208f - .068f * lead, .089f, .252f);
                ears[i].localRotation *= Quaternion.Euler(14f * d.impact - 9f * twitch,
                    side * 6f * d.brace, side * (6f * d.alert - 13f * d.brace - 14f * d.impact + 9f * twitch));
            }
            float flick = Pulse(d.time - .068f, .147f, .428f) - .44f * Pulse(d.time - .376f, .11f, .314f);
            tail.localRotation *= Quaternion.Euler(-12f * d.brace + 14f * flick, -19f * d.push * flick,
                13f * d.alert + 18f * d.brace - 11f * d.land);
        }

        void GuardBit()
        {
            var d = defense;
            // The gloves are free-floating children of the rig. Follow the visor
            // through the roll, then release the pair on slightly different beats.
            Quaternion visor = spine.localRotation * face.localRotation;
            V center = spine.localPosition + spine.localRotation * face.localPosition;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float delay = .029f * (1f + side * d.push);
                float guard = Smooth((d.time + .394f - delay) / .229f)
                    * (1f - Smooth((d.time - .046f - delay) / .274f));
                float spring = Pulse(d.time - .081f - delay, .175f, .556f);
                V target = center + visor * new V(side * (.261f + .057f * d.impact), -.136f, -.593f);
                // Reach around the lower rim of the visor instead of through it.
                float reach = 4f * guard * (1f - guard);
                V arc = visor * new V(side * .145f, -.152f, -.256f);
                upper[i].localPosition = V.Lerp(upper[i].localPosition, target, guard)
                    + arc * reach + new V(side * .187f, .098f, -.038f) * (spring * (.73f + .26f * d.power));
                upper[i].localRotation = Quaternion.Slerp(upper[i].localRotation,
                    visor * Quaternion.Euler(0, -side * 9, side * 23), guard);
            }
            for (int i = 0; i < trails.Length; i++)
            {
                float t = d.time - (.027f * (2f + (i - 2) * d.push));
                float wave = Pulse(t, .113f, .292f) - .55f * Pulse(t - .207f, .107f, .319f);
                trails[i].localRotation *= Quaternion.Euler(-17f * wave, 0f, -20f * wave * d.push);
            }
            flourish.localRotation *= Quaternion.Euler(-13f * d.impact + 8f * d.land, 0,
                14f * d.sway * d.push - 6f * d.brace);
        }

        void GuardYuzu()
        {
            var d = defense;
            // Protect the drink. The glasses tip up and the orange bounces twice
            // along stage-local up, irrespective of the character's head pitch.
            float lift = Pulse(d.time + .069f, .193f, .617f);
            shades.localRotation *= Quaternion.Euler(31f * lift, 0f, 5f * d.push * d.sway);
            drink.localRotation *= Quaternion.Euler(10f * d.brace - 5f * d.impact + 6f * d.land,
                4f * d.push * d.sway, 5f * d.push * d.sway);
            float arc = FruitArc(d.time - .019f, .301f) + .32f * FruitArc(d.time - .320f, .17f);
            V jump = new V(-.052f * d.push, .156f, -.014f) * (arc * d.power);
            flourish.localPosition += Quaternion.Inverse(spine.localRotation * face.localRotation) * jump;
            flourish.localRotation *= Quaternion.Euler(-9f * arc, 12f * d.push * arc, 16f * d.push * d.sway);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                ears[i].localRotation *= Quaternion.Euler(12f * d.brace, 0, side * (16f * d.sway - 9f * d.land));
            }
        }

        static float FruitArc(float time, float duration)
        {
            float t = Mathf.Clamp01(time / duration);
            return 4f * t * (1f - t);
        }

        void GuardDuck(float lean)
        {
            var d = defense;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float delay = .025f * (1f + side * d.push);
                Shield(i, new V(side * .076f, .031f, -.195f), new V(-side * .122f, .167f, -.2f),
                    lean, d.brace);
                float t = d.time - delay;
                float flap = Pulse(t - .031f, .153f, .299f) + .69f * Pulse(t - .299f, .121f, .323f);
                upper[i].localRotation = Quaternion.Slerp(upper[i].localRotation,
                    Quaternion.Euler(32f, side * 16f, side * 107f), flap);
                lower[i].localRotation = Quaternion.Slerp(lower[i].localRotation,
                    Quaternion.Euler(-12f, side * 7f, side * 16f), flap);
                trails[i].localRotation *= Quaternion.Euler(8f * flap, -19f * d.push * d.sway,
                    18f * flap - 24f * d.impact);
            }
            flourish.localRotation *= Quaternion.Euler(15f * d.impact - 18f * d.land,
                8f * d.brace, 19f * d.push * d.sway);
            tail.localRotation *= Quaternion.Euler(-17f * d.brace + 22f * d.air, 15f * d.sway * d.push, 0);
        }
    }
}
