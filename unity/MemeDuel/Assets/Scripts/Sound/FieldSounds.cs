using System;

namespace MemeDuel
{
    public sealed partial class DuelAudio
    {
        // Seconds in Cue("prop", index) order. All short sounds fit within
        // three tap intervals. Only the pond and prize machine run longer.
        static readonly double[] PropLengths =
        {
            .225, .260, .246, .118, .318, .308, .320, 1.006, .245, .320,
            .307, .276, .282, .320, .318, .320, .310, .320, .310, .320,
            1.185, .478, .480, .485
        };

        internal sealed partial class Score
        {
            // A softened pulse wave with a fixed harmonic count. Even the
            // highest arcade note keeps its fifth harmonic below Nyquist.
            void Pixel(double at, int key, double length, float gain, float pan)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                double step = Hz(key) / Rate;
                for (int i = 0; i < n; i++)
                {
                    double p = i * step;
                    float wave = Sin(p) + .28f * Sin(3 * p) + .09f * Sin(5 * p);
                    Mix(start + i, wave * Gate(i, n, 36, n / 2) * gain, pan);
                }
            }

            // Three ringing modes. Inharmonic intervals distinguish a hanging
            // bell from the clear, tuned chimes that announce a card response.
            void Bell(double at, int key, double length, float gain, float pan)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                double step = Hz(key) / Rate;
                float decay = (float)Math.Exp(-3.35 / n), env = 1f;
                for (int i = 0; i < n; i++)
                {
                    double p = i * step;
                    float wave = Sin(p) + env * (.31f * Sin(2.71 * p) + .14f * Sin(4.09 * p));
                    Mix(start + i, wave * env * Gate(i, n, 42, n / 5) * gain, pan);
                    env *= decay;
                }
            }

            // Scatter tiny air pockets through each spray. Shorter, higher
            // bubbles die sooner, leaving the deeper plop to carry the tail.
            void Splash(double at, float gain, float pan)
            {
                Brush(at, .174, .093f * gain, .27f, pan);
                Brush(at + .013, .142, .062f * gain, .78f, -pan);
                Glide(at + .005, .138, 267, 470, .084f * gain, pan);
                Glide(at + .030, .106, 719, 927, .036f * gain, -pan);
                for (int i = 0; i < 23; i++)
                {
                    double t = Math.Abs(Noise());
                    double pitch = 450 + 1340 * Math.Abs(Noise());
                    double length = .018 + 19 / pitch;
                    float amp = (.018f + .030f * Math.Abs(Noise())) * gain * (1 - .72f * (float)t);
                    Glide(at + .005 + .121 * t * t, length, pitch, 1.28 * pitch, amp, pan + .45f * Noise());
                }
            }

            // A pinched reed opens as the rubber rebounds. The pitch and the
            // balance of its harmonics change with the air pressure.
            void Squeak(double at, double length, double pitch, float gain, bool release)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)n;
                    float air = Sin(.5 * t);
                    double bend = release ? .26 * t : -.31 * t;
                    phase += pitch * (1 + bend + .09 * air + .017 * Sin(3 * t)) / Rate;
                    float reed = .48f * Sin(phase) + .72f * Sin(2 * phase) + .32f * air * Sin(3 * phase);
                    Mix(start + i, reed * gain * air, release ? .10f : -.08f);
                }
            }

            // Orbit the tone across the stereo field, with a shallow Doppler
            // shift on the ring and a much faster wobble on the saucer.
            void Orbit(double at, double length, double pitch, float gain, bool saucer)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)n;
                    float near = Sin(.5 * t);
                    float sweep = Sin(t + .25);
                    double speed = saucer ? 1 + .41 * near + .135 * Sin(3.5 * t) : 1 + .17 * sweep;
                    phase += pitch * speed / Rate;
                    float wave = Sin(phase) + .30f * near * Sin(2.01 * phase);
                    Mix(start + i, wave * gain * near, -.52f * sweep);
                }
            }

            void PrizeMachine()
            {
                // Switch, descending motor and the little clicks of the rack.
                Brush(0, .056, .149f, .77f);
                Glide(0, .048, 882, 624, .079f);
                Pixel(.013, 76, .066, .048f, -.12f);
                Glide(.080, .324, 483, 254, .049f, -.16f, true);
                for (int i = 0; i < 6; i++)
                {
                    double at = .080 + i * .054;
                    Brush(at, .048, .069f, .62f, -.08f);
                    Glide(at, .061, 847 - i * 50, 790 - i * 50, .034f);
                }

                // Contact at 410 ms, the winch winds up and the toy peeks out.
                Brush(.410, .061, .150f, .63f, .13f);
                Glide(.410, .123, 397, 196, .115f);
                Glide(.428, .051, 992, 937, .052f, .17f);
                Glide(.510, .254, 273, 558, .047f, .15f, true);
                Brush(.510, .241, .064f, .45f, -.15f, true);
                Pixel(.780, 74, .088, .059f, -.18f);
                Pixel(.853, 81, .148, .046f, .16f);

                // Toy drops into the chute, with a little spring in the landing.
                Brush(1.020, .087, .121f, .41f);
                Glide(1.020, .124, 297, 161, .114f);
                Glide(1.022, .088, 611, 339, .052f);
                Pixel(1.058, 86, .119, .048f, .09f);
            }

            void FieldSound(int variant)
            {
                switch (variant)
                {
                    case 0: // Arcade cabinet. The microswitch closes before the boot jingle.
                        Brush(0, .029, .128f, .72f);
                        Glide(0, .046, 794, 251, .075f);
                        Pixel(.018, 71, .056, .055f, -.19f);
                        Pixel(.072, 78, .053, .044f, .16f);
                        Pixel(.122, 83, .100, .047f, .09f);
                        break;
                    case 1: // Pixel heart. Two soft knocks with a small, audible upper octave.
                        Glide(0, .126, 194, 102, .115f);
                        Glide(.008, .098, 389, 218, .056f);
                        Glide(.113, .136, 234, 119, .098f);
                        Pixel(.124, 64, .107, .036f, .08f);
                        break;
                    case 2: // Emote pod. A rubbery hop, then a short squeaking rebound.
                        Glide(0, .095, 317, 826, .088f, -.15f);
                        Glide(.003, .085, 638, 1645, .027f, -.15f);
                        Glide(.091, .139, 990, 486, .073f, .13f);
                        Brush(.097, .075, .055f, .63f, .12f);
                        break;
                    case 3: // Cursor key. Cap bottoming out, stem returning and spring tick.
                        Brush(0, .017, .182f, .86f, -.14f);
                        Glide(.001, .014, 2284, 2021, .045f, -.08f);
                        Brush(.006, .036, .168f, .51f);
                        Glide(.007, .055, 287, 233, .099f);
                        Glide(.008, .032, 824, 673, .044f);
                        Brush(.063, .021, .168f, .69f, .16f);
                        Glide(.063, .028, 1196, 1108, .044f, .12f);
                        Glide(.067, .047, 488, 451, .054f);
                        break;
                    case 4: // Silk lantern. A little paper movement either side of one bell.
                        Brush(0, .136, .120f, .45f, -.28f);
                        Bell(.017, 73, .291, .072f, .06f);
                        Brush(.112, .148, .080f, .55f, .35f);
                        Brush(.161, .126, .057f, .73f, .28f);
                        break;
                    case 5: // Lotus light. A soft, slowly opening bloom.
                        Note(Voice.Air, 0, 74, .303, .061f, -.20f);
                        Note(Voice.Air, .042, 81, .255, .046f, .23f);
                        Note(Voice.Chime, .093, 90, .204, .037f, .05f);
                        break;
                    case 6: // Pavilion. Three freely moving wind chimes.
                        Bell(0, 86, .261, .050f, -.42f);
                        Bell(.067, 83, .248, .049f, .38f);
                        Bell(.162, 88, .154, .033f, .07f);
                        break;
                    case PoolProp: // Lotus pool. Flick at takeoff and splash where the returning fish lands.
                        Brush(0, .099, .104f, .34f, -.26f, true);
                        Glide(0, .100, 155, 311, .043f, -.23f, true);
                        Splash(.100, .82f, -.20f);
                        Glide(.216, .075, 806, 1320, .038f, .11f);
                        Splash(.780, 1f, .21f);
                        Glide(.840, .095, 172, 306, .065f, .14f);
                        Glide(.914, .083, 527, 895, .043f, .25f);
                        break;
                    case 8: // Arcade block. A scan of lights runs across the skyline.
                        for (int i = 0; i < 6; i++)
                            Pixel(.034 * i, 64 + 3 * i, .066, .034f, (i - 2.5f) * .25f);
                        break;
                    case 9: // Canal eaves. A warmer wave passing from lantern to lantern.
                        Note(Voice.Keys, 0, 71, .158, .060f, -.55f);
                        Note(Voice.Keys, .053, 69, .156, .057f, -.14f);
                        Note(Voice.Keys, .105, 66, .163, .054f, .22f);
                        Note(Voice.Keys, .164, 62, .150, .053f, .56f);
                        Brush(.080, .235, .063f, .31f, .15f);
                        break;
                    case 10: // Sea pearl. Two shell halves part, a pearl pops up and catches the light.
                        Brush(0, .105, .082f, .59f, -.17f);
                        Brush(.030, .089, .077f, .32f, .17f, true);
                        Glide(.002, .054, 918, 789, .044f, -.19f);
                        Glide(.021, .087, 511, 649, .055f, .19f, true);
                        Glide(.120, .135, 462, 809, .083f, .06f);
                        Note(Voice.Chime, .220, 93, .082, .054f);
                        break;
                    case 11: // Crab. Slightly different shell sizes, two sharp closures.
                        for (int i = 0; i < 2; i++)
                        {
                            double snap = .040 + i * .150;
                            float pan = i == 0 ? -.28f : .28f;
                            Brush(snap - .040, .040, .094f, .74f, pan, true);
                            Brush(snap, .024, .198f, .92f, pan);
                            Brush(snap + .012, .041, .122f, .69f, pan);
                            Glide(snap, .032, 2209 - i * 207, 2137 - i * 221, .053f, pan);
                            Glide(snap + .002, .063, 636 - i * 68, 620 - i * 65, .067f, pan);
                            Glide(snap + .014, .038, 1102 - i * 95, 1047 - i * 76, .051f, pan);
                        }
                        break;
                    case 12: // Rubber duck. Compression and higher-pitched intake.
                        Brush(0, .122, .077f, .57f, -.09f);
                        Squeak(.030, .121, 463, .056f, false);
                        Squeak(.160, .088, 470, .048f, true);
                        Glide(.196, .080, 279, 418, .037f);
                        break;
                    case 13: // Treasure chest. Catch, wooden lid and a glittering gem.
                        Brush(0, .037, .126f, .84f);
                        Bell(0, 85, .078, .047f, -.17f);
                        Glide(.018, .068, 215, 370, .050f, .06f, true);
                        Brush(.090, .063, .120f, .41f, .13f);
                        Glide(.090, .099, 326, 186, .104f);
                        Bell(.210, 88, .108, .058f, -.22f);
                        Bell(.241, 95, .078, .045f, .24f);
                        break;
                    case 14: // Radar dish. A little servo sweep, a return and a faint echo.
                        Brush(0, .168, .075f, .46f, -.16f, true);
                        Glide(0, .169, 207, 354, .057f, -.15f, true);
                        Glide(.003, .164, 624, 1063, .020f, .15f, true);
                        Glide(.180, .125, 1260, 1244, .064f, -.08f);
                        Glide(.245, .068, 1260, 1244, .028f, .35f);
                        break;
                    case 15: // Ringed planet. Fast pass with a little flash on the far edge.
                        Brush(0, .141, .083f, .41f, -.25f, true);
                        Orbit(0, .241, 235, .052f, false);
                        Brush(.123, .159, .079f, .51f, .25f);
                        Note(Voice.Air, .066, 74, .235, .031f, -.26f);
                        Bell(.208, 81, .097, .042f, .23f);
                        Bell(.240, 90, .076, .044f, .53f);
                        break;
                    case 16: // Saucer. A wobbly lift, then a little swerve back.
                        Orbit(0, .214, 506, .049f, true);
                        Glide(.102, .086, 184, 344, .037f, .08f);
                        Glide(.210, .093, 686, 389, .064f, -.18f);
                        break;
                    case 17: // Mini rocket. Cough of ignition, an airy rising whistle and trailing plume.
                        Brush(0, .058, .104f, .54f, -.10f);
                        Glide(0, .089, 191, 123, .066f);
                        Brush(.038, .083, .110f, .41f, .10f, true);
                        Brush(.110, .205, .163f, .42f, -.12f);
                        Brush(.163, .154, .084f, .52f, .24f);
                        Glide(.110, .190, 341, 1301, .049f, .16f, true);
                        Glide(.275, .044, 1096, 1432, .029f, .28f);
                        Glide(.110, .188, 124, 211, .059f);
                        break;
                    case 18: // Reef. Three little pairs of rising bubbles.
                        Brush(0, .294, .053f, .25f);
                        for (int i = 0; i < 3; i++)
                        {
                            double t = .020 + .090 * i, hz = 332 + 121 * i;
                            float pan = (i - 1) * .45f;
                            Glide(t, .102, hz, hz * 1.38, .079f, pan);
                            Glide(t + .028, .076, hz * 1.95, hz * 2.46, .039f, pan + .065f);
                        }
                        break;
                    case 19: // Relay stations. Three short transmissions and a lock.
                        for (int i = 0; i < 3; i++)
                        {
                            double t = .090 * i;
                            float pan = (i - 1) * .48f;
                            Glide(t, .067, 1211 + i * 67, 1012 + i * 101, .041f, pan);
                            Pixel(t + .004, 63 + i * 4, .047, .041f, pan);
                        }
                        Note(Voice.Keys, .240, 78, .077, .061f);
                        break;
                    case PrizeProp:
                        PrizeMachine();
                        break;
                    case 21: // Lantern cluster. The clapper knocks the wood between two hanging bells.
                        Brush(0, .172, .088f, .52f, -.39f);
                        Bell(0, 80, .401, .073f, -.31f);
                        Glide(.120, .118, 578, 495, .096f, .06f);
                        Glide(.121, .058, 1492, 1378, .046f);
                        Brush(.121, .062, .091f, .46f);
                        Bell(.240, 87, .226, .067f, .32f);
                        Bell(.268, 83, .202, .044f, .15f);
                        Brush(.242, .225, .085f, .47f, .28f);
                        break;
                    case 22: // Water mill. Wooden paddles hitting the stream under a soft cascade.
                        Brush(0, .475, .109f, .58f, -.27f);
                        Brush(.028, .427, .108f, .32f, .24f, true);
                        for (int i = 0; i < 3; i++)
                        {
                            double t = .120 * i;
                            float pan = (i - 1) * .31f;
                            Glide(t, .124, 357 - i * 27, 296 - i * 15, .067f, pan);
                            Glide(t + .008, .076, 777 - i * 54, 730 - i * 30, .035f, pan);
                            Splash(t + .017, .52f, pan);
                        }
                        break;
                    case 23: // Star gate. Two tones converge before the ring opens at 270 ms.
                        Note(Voice.Air, 0, 55, .268, .067f);
                        Glide(0, .270, 295, 587, .040f, -.43f, true);
                        Glide(0, .270, 871, 587, .040f, .43f, true);
                        Brush(.072, .193, .100f, .41f, 0, true);
                        Brush(.270, .211, .119f, .53f);
                        Glide(.270, .207, 238, 143, .085f);
                        Note(Voice.Chime, .270, 86, .202, .046f);
                        Note(Voice.Air, .270, 74, .206, .057f, -.42f);
                        Note(Voice.Air, .270, 81, .210, .043f, .42f);
                        break;
                }
            }
        }
    }
}
