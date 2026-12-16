using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        enum Reaction { Idle, Summon, Extra, Attack, Damage, Heal, Trap, Win, Lose, Tap }

        // Optional stage-owned, per-model geometry. A second copy on the
        // other side has independent bones, colours and time, but same vertices.
        internal List<Mesh> SharedParts;
        int partIndex;
        float soleHeight;
        readonly List<Mesh> allocated = new List<Mesh>();
        Transform root, spine, face, tail, flourish;
        readonly Transform[] ears = new Transform[2];
        readonly Transform[] upper = new Transform[2];
        readonly Transform[] lower = new Transform[2];
        readonly Transform[] eyes = new Transform[2];
        readonly Transform[] eyelids = new Transform[2];
        readonly Transform[] trails = new Transform[5];
        Transform grin, frown;
        Material paint;
        Reaction reaction;
        float clock, elapsed;
        static readonly int Flash = Shader.PropertyToID("_Fx");

        static C Hex(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static readonly C Ink=Hex(0x161327), Night=Hex(0x281F3D), Slate=Hex(0x493859),
            Mint=Hex(0x54FFC0), Sea=Hex(0x11C694), Cream=Hex(0xFFF0D8), White=Hex(0xFFFCF2),
            Pink=Hex(0xFF6486), Berry=Hex(0xBA1D61), Sun=Hex(0xFFDC19), Orange=Hex(0xFF9424),
            Tea=Hex(0xD14720), Sky=Hex(0x4FE9FC), Violet=Hex(0x715BF3);

        Renderer[] surfaces;
        internal void CastShadow(UnityEngine.Rendering.CommandBuffer buffer,Material depth)
        {
            if(surfaces==null||!isActiveAndEnabled)return;
            // Very small details such as eyelids change visibility during
            // a blink, but have no appreciable shadow at table scale.
            foreach(var part in surfaces)
                if(part.enabled&&part.gameObject.activeInHierarchy&&part.bounds.size.sqrMagnitude>.065f)
                    buffer.DrawRenderer(part,depth,0,0);
        }
        // Renderer bounds follow the moving joints, even the raised paws.
        internal float SurfaceHit(Ray ray)
        {
            if(!isActiveAndEnabled||surfaces==null)return float.PositiveInfinity;
            var best=float.PositiveInfinity;
            foreach(var part in surfaces)
                if(part.enabled&&part.gameObject.activeInHierarchy&&part.bounds.IntersectRay(ray,out float t)&&t<best)best=t;
            return best;
        }

        partial void BuildRig(int model)
        {
            Shader shader = Resources.Load<Shader>("Familiars/FamiliarInk");
            if (shader == null)
            {
                Debug.LogError("Meme Duel • thiếu Resources/Familiars/FamiliarInk.shader", this);
                modelIndex = -1;
                return;
            }
            partIndex=0;soleHeight=0;
            string title = Names[model];
            paint = new Material(shader) { name = "Meme Duel • " + title };
            clock = model * .63f;
            elapsed = 2f;
            reaction = Reaction.Idle;
            root = Joint(transform, title, V.zero);
            switch (model)
            {
                case 0: BuildCat(); break;
                case 1: BuildBit(); break;
                case 2: BuildYuzu(); break;
                case 3: BuildDuck(); break;
                case 4: BuildTurbo(); break;
                case 5: BuildLion(); break;
                case 6: BuildOctopus(); break;
                case 7: BuildLuna(); break;
            }
            surfaces=root.GetComponentsInChildren<Renderer>(true);
            Pose();
        }

        partial void ReleaseRig()
        {
            surfaces=null;
            defending = defendedLoss = false;
            if (root != null)
            {
                root.gameObject.SetActive(false);
                DisposePart(root.gameObject);
            }
            foreach (Mesh mesh in allocated) DisposePart(mesh);
            allocated.Clear();
            if (paint != null) DisposePart(paint);
            paint = null;
            root = spine = face = tail = flourish = grin = frown = null;
            Array.Clear(trails,0,trails.Length);
            Array.Clear(ears,0,ears.Length);
            Array.Clear(upper,0,upper.Length);
            Array.Clear(lower,0,lower.Length);
            Array.Clear(eyes,0,eyes.Length);
            Array.Clear(eyelids,0,eyelids.Length);
            shades = drink = null;
        }

        static void DisposePart(UnityEngine.Object part)
        {
            if (Application.isPlaying) Destroy(part); else DestroyImmediate(part);
        }

        Transform Joint(Transform parent, string title, V offset, Action<FG> draw = null, bool sole=false)
        {
            var node = new GameObject(title) { layer = gameObject.layer };
            var bone = node.transform;
            bone.SetParent(parent, false);
            bone.localPosition = offset;
            if (draw != null)
            {
                if(SharedParts!=null&&partIndex<SharedParts.Count){
                    var cached=SharedParts[partIndex];
                    if(cached.name!=title)throw new InvalidOperationException("Familiar joint order "+title);
                    FG.Attach(bone,paint,cached);
                }else{
                    var mesh = new FG();
                    draw(mesh);
                    mesh.Bake(bone,paint,SharedParts??allocated);
                }
                // The mesh's resting underside is available even after uploading
                // immutable geometry. No vertex reads are needed during play.
                if(sole)soleHeight=bone.GetComponent<MeshFilter>().sharedMesh.bounds.min.y;
                partIndex++;
            }
            return bone;
        }

        partial void BeginCue(string cue)
        {
            // The strike owns the pose, including its own contact frame. A result
            // may take over, but a generic damage cue must not kick it a second time.
            if (defending && cue!="lose" && cue!="win" && cue!="idle") return;
            if (defendedLoss && cue=="lose") return;
            switch(cue)
            {
                case "summon": reaction=Reaction.Summon; break;
                case "extra": reaction=Reaction.Extra; break;
                case "attack": reaction=Reaction.Attack; break;
                case "damage": reaction=Reaction.Damage; break;
                case "heal": reaction=Reaction.Heal; break;
                case "trap": reaction=Reaction.Trap; break;
                case "win": reaction=Reaction.Win; break;
                case "lose": reaction=Reaction.Lose; break;
                case "tap": reaction=Reaction.Tap; break;
                case "idle": reaction=Reaction.Idle; break;
                default: return;
            }
            defendedLoss=defending && defense.time>=0 && reaction==Reaction.Lose;
            if (defending) ClearDefense();
            elapsed=defendedLoss?.64f:0f;
            Pose();
        }

        void LateUpdate()
        {
            if (root == null || !Application.isPlaying || defending) return;
            float dt=Time.captureDeltaTime>0?Time.captureDeltaTime:Mathf.Min(Time.unscaledDeltaTime,.075f);
            if (!reducedMotion) clock += dt;
            elapsed += dt;
            Pose();
        }

        static float Smooth(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        static float Pulse(float t, float apex, float end)
        {
            if (t <= 0f || t >= end) return 0f;
            return t < apex ? Smooth(t / apex) : Smooth((end-t)/(end-apex));
        }
        static float Bell(float t, float center, float width)
        {
            float x = (t-center)/width;
            return Mathf.Exp(-x*x);
        }
        static void Show(Transform target,bool value)
        {
            if (target != null && target.gameObject.activeSelf != value) target.gameObject.SetActive(value);
        }

        void SupportBody(V center,V radii,float power)
        {
            // The lower hull is a superellipsoid. Its support along the local
            // floor normal keeps the hem or mantle above the stand while the
            // body turns and leans. The parameters also generate the mesh.
            var up=Quaternion.Inverse(spine.localRotation)*V.up;
            var v=V.Scale(up,radii);
            float q=2f/(2f-power);
            float extent=Mathf.Pow(Mathf.Pow(Mathf.Abs(v.x),q)+Mathf.Pow(Mathf.Abs(v.y),q)
                +Mathf.Pow(Mathf.Abs(v.z),q),1f/q);
            var at=spine.localPosition;
            at.y=Mathf.Max(at.y,soleHeight+extent-V.Dot(up,center)+.001f);
            spine.localPosition=at;
        }

        // Pose only reads the clock and named presentation cues. No game state is modified.
        void Pose()
        {
            bool bit=modelIndex==1, yuzu=modelIndex==2, duck=modelIndex==3;
            bool win=reaction==Reaction.Win, lose=reaction==Reaction.Lose;
            bool hurt=reaction==Reaction.Damage||lose;
            bool fan=reaction==Reaction.Summon||reaction==Reaction.Extra;
            bool big=reaction==Reaction.Extra||win;
            bool tap=reaction==Reaction.Tap;
            bool reply=reaction==Reaction.Trap;
            bool happy=win||tap||reaction==Reaction.Heal;
            float motion=reducedMotion?0:1;
            float t=clock, a=elapsed;
            float breath=Mathf.Sin(t*2.35f)*motion;
            float sway=Mathf.Sin(t*1.47f+.4f)*motion;
            float impulse=Pulse(a,.14f,.63f)*motion;
            float lift=(fan||happy?Pulse(a,.32f,.91f):0f)*motion;
            float crouch=(fan||happy?Pulse(a,.10f,.23f):0f)*motion;
            float jab=(reaction==Reaction.Attack?Pulse(a,.19f,.49f):0f)*motion;
            float recoil=(hurt?impulse:0f);
            float celebrate=win?Smooth(a/.25f):0f;
            float loss=lose?Smooth(a/.23f):defending?defense.slump:0f;
            float tired=reducedMotion && (defending||defendedLoss)?0f:loss;
            float wave=(happy||fan?Pulse(a,.22f,1.16f):0f)*motion;
            float bounce=Mathf.Abs(Mathf.Sin(a*6.4f))*celebrate*motion;
            float step= a<.12f ? Smooth(a/.12f) : 1f-Smooth((a-.12f)/.28f);
            float quiver=reply?step*motion:0;
            float breatheY=bit?.064f:.011f;
            float lean=Mathf.Clamp01((lookElevation-22)/45f);
            float pitch=(bit?28f:yuzu?14f:17f)*lean;
            float upward=Mathf.Clamp(22f+(lookElevation-22f)*.76f,12f,58f);
            // Bend the body into the takeoff while planted. Only the upward
            // part of the jump moves shoes, paws and tentacles off the dock.
            float rise=lift*(big?.19f:.102f)+.078f*bounce-.045f*crouch;
            float hover=bit?.056f+breath*breatheY+rise:Mathf.Max(0,rise);
            root.localPosition=new V(.018f*sway,hover,.094f*recoil-.112f*jab);
            float tilt=wave*Mathf.Sin(a*14f) + .25f*breath;
            spine.localRotation=Quaternion.Euler(pitch-12f*jab+12f*recoil-8*tired,
                4*sway+14*jab-11*quiver, -2.6f*breath+5*tilt+5*quiver);
            face.localRotation=Quaternion.Euler(upward-pitch+1.7f*breath+7f*lift-7*recoil-9*tired,
                6*sway - 8f*wave+10f*quiver, 2.5f*sway+5f*tilt-10f*tired);
            if (!bit)
            {
                float pivot = yuzu ? .245f : duck ? .258f : .304f;
                spine.localPosition=new V(0,pivot+breath*breatheY-.027f*tired-.016f*crouch+Mathf.Min(0,rise),0);
            }

            float blinkClock=Mathf.Repeat(t,5.6f);
            float blink=Mathf.Max(Bell(blinkClock,2.37f,.069f), Mathf.Max(Bell(blinkClock,2.61f,.052f),Bell(blinkClock,5.29f,.058f)));
            float close= Mathf.Max(blink*motion, Mathf.Max(recoil, .96f*loss));
            for (int i=0;i<2;i++)
            {
                float sign=i==0?-1:1;
                float wink=(i==1&&(happy||fan||reply)&&a<1f)?Smooth(a/.085f)*Smooth((1f-a)/.13f):0;
                if (i==1&&win) wink=1;
                if (i==1&&a>1f&&motion>0f) wink=Mathf.Max(wink,Bell(Mathf.Repeat(t,8.6f),.51f,.27f));
                float shut=Mathf.Max(close,wink);
                if (defending) shut=DefenseBlink(sign);
                if (eyes[i]!=null)
                {
                    eyes[i].localScale=new V(1,Mathf.Max(.08f,1f-.94f*shut),1);
                    Show(eyes[i],shut<.67f);Show(eyelids[i],shut>=.67f);
                }
                if (modelIndex>=Originals)continue;
                if (ears[i]!=null)
                {
                    float flick=Bell(Mathf.Repeat(t+.29f*i,4.3f),1.4f,.12f)*motion;
                    ears[i].localRotation=Quaternion.Euler(-3f*breath,sign*flick*8,sign*(2.3f*sway+flick*10f-15f*recoil-13f*tired));
                }
                if (bit)
                {
                    float bob=motion*Mathf.Sin(t*2.9f+i*1.7f);
                    upper[i].localPosition=new V(sign*(.522f+.034f*bob+.044f*wave),
                        .671f+.058f*bob+.23f*(i==1?wave:lift)+.156f*celebrate-.104f*tired,
                        -.217f-.126f*lean-(i==0?.24f:0f)*jab);
                    upper[i].localRotation=Quaternion.Euler(16f+lean*21f+3*breath,8*sign,sign*(15+9*bob+24*tilt));
                }
                else if (duck)
                {
                    PoseDuckWing(i,sign,lean,wave,jab,tilt,recoil,celebrate,tired,motion);
                }
                else if (!yuzu)
                {
                    float handsUp=Mathf.Max(i==1?wave:.52f*wave,celebrate);
                    float swing=10f*handsUp*motion*Mathf.Sin(a*21f+i);
                    float right=i==1?1f:0f;
                    Quaternion shoulder=Quaternion.Euler(30f+13f*lean+41f*jab*(1-right)+8f*quiver,
                        -sign*(8f+5f*breath),sign*(31f+3f*sway+12f*right-7f*tired));
                    Quaternion wrist=Quaternion.Euler(16f+20f*right-22f*jab,sign*11f,
                        sign*(-34f+34f*right+16f*recoil));
                    // Move an articulated hand forward and up, clear of the ear pads.
                    V front=new V(0,-.45f-.55f*lean,1f);
                    V shoulderDir=new V(sign*.182f,-.036f,-.10f);
                    V handDir=Quaternion.Euler(0,0,swing*sign)*new V(sign*.116f,.147f,-.107f);
                    Quaternion raise=Quaternion.LookRotation(V.ProjectOnPlane(front,shoulderDir),-shoulderDir);
                    Quaternion salute=Quaternion.LookRotation(V.ProjectOnPlane(front,handDir),-handDir);
                    upper[i].localRotation=Quaternion.Slerp(shoulder,raise,handsUp);
                    lower[i].localRotation=Quaternion.Slerp(wrist,Quaternion.Inverse(raise)*salute,handsUp);
                }
            }
            bool sad=defending?defense.wince:lose||(hurt&&a<=.47f);
            Show(grin,!sad);
            Show(frown,sad);
            if (modelIndex<Originals&&tail!=null) tail.localRotation=Quaternion.Euler(8*sway,-9*breath+12*jab,6*sway+9*lift-16*tired);
            if (modelIndex<Originals&&flourish!=null) flourish.localRotation=Quaternion.Euler(7*breath,0,-11+4*sway+10*tilt);
            if (bit)
            {
                for(int i=0;i<trails.Length;i++)
                {
                    float n=motion*Mathf.Sin(t*3.9f+i*.94f);
                    trails[i].localRotation=Quaternion.Euler(lean*11f+14f*n-29f*jab,0,12*n+9*(i-2));
                }
            }
            switch(modelIndex){
                case 0: PolishCat(); break;
                case 1: PolishBit(); break;
                case 2: PoseYuzu(sway,wave,tilt,recoil,jab,motion,tired); break;
                case 4: PoseTurbo(); break;
                case 5: PoseLion(); break;
                case 6: PoseOctopus(); break;
                case 7: PoseLuna(); break;
            }
            if (defending) PoseDefense(lean);
            if(yuzu)SupportBody(CoatCenter,CoatRadius,CoatPower);
            else if(modelIndex==6)SupportBody(MantleCenter,MantleRadius,MantlePower);
            // Account for squash at contact too. The mount is 5 mm above
            // the platform. Leave a small gap inside the ink outline.
            if(!bit)root.localPosition-=V.up*((soleHeight+.002f)*root.localScale.y);
            float strength=0;
            if (reaction!=Reaction.Idle && !reducedMotion) strength=Pulse(a,.078f,.326f)*(hurt?.38f:.19f);
            C tint=hurt?Pink:happy?Mint:Sky;
            tint.a=strength;
            paint.SetColor(Flash,tint);
        }
    }
}
