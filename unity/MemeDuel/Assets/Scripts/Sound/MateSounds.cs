using System;

namespace MemeDuel
{
    public sealed partial class DuelAudio
    {
        // The three short scenery voices are shared. At 0.75x even the
        // longest response finishes before its voice cycles back to the pool.
        static readonly double[] MateLengths = { .352, .286, .350, .321, .341, .358, .345, .361 };
        static readonly double[] StandLengths = { .300, .363, .362, .341 };

        internal sealed partial class Score
        {
            // A little voiced sound with a smooth pitch arc. Changing the
            // upper harmonics as the mouth opens keeps the call off a fixed
            // synthesizer note. The rougher calls have a low throat flutter.
            void Chirrup(double at, double length, double startHz, double crestHz, double endHz,
                float gain, float brightness, float flutter = 0f)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)n;
                    double u = t < .37 ? t / .37 : (t - .37) / .63;
                    double shape = u * u * (3 - 2 * u);
                    double pitch = t < .37 ? startHz + (crestHz - startHz) * shape :
                        crestHz + (endHz - crestHz) * shape;
                    float trill = Sin(28.0 * i / Rate) * flutter;
                    phase += pitch * (1 + .026 * trill + .009 * Sin(8.5 * i / Rate)) / Rate;
                    float open = Sin(.5 * t);
                    float upper = .68f * Sin(2 * phase) + open * (.44f * Sin(3 * phase) + .18f * Sin(4 * phase));
                    float voice = (.91f - brightness * .31f) * Sin(phase) + brightness * upper;
                    float env = open * (1.15f - .35f * (float)t) * (1 - .27f * flutter + .27f * trill);
                    Mix(start + i, gain * env * voice, 0);
                }
            }

            // Two soft, cross-channel early reflections, baked into the clip.
            // Mix backwards so reflected samples never feed back into the room.
            void SmallRoom()
            {
                const int near = 2 * (Rate * 13 / 1000), far = 2 * (Rate * 27 / 1000);
                for (int i = pcm.Length - 2; i >= near; i -= 2)
                {
                    pcm[i] += .092f * pcm[i - near + 1];
                    pcm[i + 1] += .087f * pcm[i - near];
                    if (i < far) continue;
                    pcm[i] += .047f * pcm[i - far];
                    pcm[i + 1] += .054f * pcm[i - far + 1];
                }
            }

            void MateTap(int model)
            {
                switch (model)
                {
                    case 0: // Mướp. A questioning mew and a headphone light.
                        Brush(0, .051, .072f, .51f, -.13f);
                        Chirrup(.002, .083, 219, 286, 314, .041f, .30f, .62f);
                        Chirrup(.036, .272, 312, 633, 356, .072f, .74f, .11f);
                        Pixel(.251, 83, .065, .021f, .18f);
                        break;
                    case 1: // Bit. Switch closes and two little bits answer.
                        Brush(0, .030, .096f, .72f);
                        Glide(.001, .048, 434, 293, .086f);
                        Pixel(.018, 79, .068, .047f, -.17f);
                        Glide(.074, .050, 806, 552, .049f, .07f);
                        Glide(.118, .065, 361, 466, .050f, 0, true);
                        Pixel(.150, 73, .101, .049f, .16f);
                        break;
                    case 2: // Yuzu. Two contented snuffles and a cup tink.
                        Brush(0, .136, .079f, .43f, -.15f);
                        Chirrup(.004, .139, 219, 275, 186, .092f, .46f, .73f);
                        Chirrup(.143, .142, 197, 238, 175, .080f, .37f, .76f);
                        Bell(.203, 80, .113, .040f, .25f);
                        break;
                    case 3: // Quạc. A broad nasal quack, then a short reply.
                        Brush(0, .149, .093f, .47f, -.16f);
                        Glide(.026, .102, 1409, 890, .037f, -.08f);
                        Chirrup(.004, .148, 290, 338, 205, .071f, 1.25f, .55f);
                        Brush(.158, .109, .076f, .61f, .14f);
                        Chirrup(.163, .109, 335, 378, 266, .066f, 1.21f, .51f);
                        break;
                    case 4: // Turbo. Excited little bark and a jangling tag.
                        Brush(0, .064, .127f, .46f);
                        Chirrup(.003, .115, 329, 534, 222, .089f, .77f, .29f);
                        Chirrup(.112, .120, 390, 651, 325, .074f, .68f, .27f);
                        Bell(.186, 83, .123, .048f, .18f);
                        Pixel(.228, 78, .067, .025f, -.20f);
                        break;
                    case 5: // Lân. A cub's trill with tiny dancing cymbals.
                        Glide(0, .104, 305, 207, .068f);
                        Glide(.164, .141, 298, 151, .051f, .11f);
                        Chirrup(.022, .234, 154, 303, 209, .093f, .90f, .97f);
                        Brush(.158, .152, .108f, .73f, .23f);
                        Bell(.169, 81, .152, .035f, -.14f);
                        break;
                    case 6: // Mực. A round vowel broken up by air bubbles.
                        Glide(0, .109, 275, 524, .081f, -.21f);
                        Chirrup(.043, .159, 263, 432, 356, .069f, .30f, .49f);
                        Glide(.138, .133, 440, 689, .065f, .18f);
                        Glide(.201, .114, 831, 1203, .052f, -.11f);
                        break;
                    case 7: // Luna. Ear flicks, then a soft rising space whistle.
                        Brush(0, .076, .112f, .58f, -.31f);
                        Brush(.065, .074, .086f, .53f, .30f);
                        Chirrup(.010, .144, 468, 693, 519, .064f, .18f);
                        Chirrup(.144, .178, 521, 781, 755, .055f, .12f);
                        Note(Voice.Air, .128, 86, .201, .022f, .18f);
                        break;
                }
                SmallRoom();
            }

            void StandTap(int style)
            {
                switch (style)
                {
                    case 0: // Arcade pad. Cap, spring and two ascending lights.
                        Brush(0, .037, .122f, .73f);
                        Glide(0, .083, 337, 194, .101f);
                        Glide(.016, .071, 867, 796, .038f, -.17f);
                        Pixel(.057, 66, .077, .047f, -.12f);
                        Pixel(.141, 73, .125, .043f, .21f);
                        break;
                    case 1: // Festival drum. Membrane, wood shell and the rim rebound.
                        Brush(0, .052, .171f, .61f);
                        Glide(0, .328, 193, 139, .084f);
                        Glide(.001, .227, 307, 223, .064f);
                        Glide(.003, .179, 424, 298, .034f, -.12f);
                        Brush(.155, .051, .084f, .62f, .26f);
                        Glide(.155, .117, 673, 603, .051f, .18f);
                        break;
                    case 2: // Scallop. Shell clicks over a little wash of tide.
                        Glide(0, .064, 738, 642, .078f, -.13f);
                        Glide(.012, .061, 1358, 1151, .036f, .15f);
                        Brush(.003, .130, .102f, .34f, -.29f, true);
                        Brush(.104, .223, .096f, .56f, .23f);
                        Glide(.098, .155, 341, 531, .071f, -.20f);
                        Note(Voice.Air, .062, 73, .260, .043f, -.15f);
                        Bell(.136, 78, .196, .066f, .11f);
                        break;
                    case 3: // Orbital pad. Soft hydraulic hiss, drive and locking pins.
                        Brush(0, .180, .122f, .47f, -.23f);
                        Glide(.001, .141, 460, 208, .065f);
                        Glide(.009, .123, 922, 422, .032f);
                        Glide(.120, .136, 359, 196, .083f);
                        Brush(.122, .040, .110f, .79f, .13f);
                        Note(Voice.Keys, .141, 81, .121, .046f, -.18f);
                        Note(Voice.Keys, .197, 74, .113, .047f, .18f);
                        break;
                }
                SmallRoom();
            }

            // These sit just behind the direct hit on the existing battle
            // companion voice. They never trigger from a cosmetic tap.
            void MateImpact(int model)
            {
                switch (model)
                {
                    case 4: // Turbo. A startled yip and a collar rattle.
                        Chirrup(.123, .186, 512, 796, 386, .166f, .88f, .28f);
                        Brush(.119, .120, .175f, .63f, -.21f);
                        Bell(.225, 87, .138, .105f, .23f);
                        Bell(.302, 83, .113, .079f, -.21f);
                        break;
                    case 5: // Lân. Painted head knocks back, cymbal swishes.
                        Glide(.065, .146, 513, 301, .143f);
                        Glide(.059, .105, 832, 566, .092f);
                        Brush(.151, .216, .232f, .76f, .24f);
                        Chirrup(.165, .162, 317, 457, 244, .116f, .96f, .91f);
                        Bell(.234, 81, .187, .108f, -.14f);
                        break;
                    case 6: // Mực. A short spray and a suction pop.
                        Splash(.068, 1.18f, .15f);
                        Glide(.156, .164, 548, 217, .129f, -.19f);
                        Glide(.237, .126, 587, 859, .095f, .12f);
                        break;
                    case 7: // Luna. Ears fold and the helmet rings briefly.
                        Brush(.041, .123, .190f, .59f, -.41f);
                        Brush(.101, .122, .170f, .65f, .41f);
                        Glide(.142, .203, 1198, 450, .148f);
                        Bell(.203, 84, .222, .093f, .17f);
                        Note(Voice.Air, .225, 74, .199, .068f, -.13f);
                        break;
                }
                SmallRoom();
            }
        }
    }
}
