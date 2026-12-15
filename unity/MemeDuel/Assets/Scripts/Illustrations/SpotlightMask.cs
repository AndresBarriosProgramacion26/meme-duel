using System;
using UnityEngine;

namespace MemeDuel
{
    /// <summary>
    /// Hand-traced contours in half-pixels of the 600 px Art prints, origin at the
    /// upper left. Closed interior contours cut out the spaces between limbs.
    /// </summary>
    internal sealed class SpotlightMask
    {
        const int Size = 600;
        const int Samples = 4;

        static readonly int[][] RoyalCat = {
            new[] {
                // Crown, ear, high collar and the right shoulder.
                625,12, 629,12, 631,21, 637,24, 638,31, 646,37,
                645,43, 655,43, 662,47, 669,54, 677,49, 687,49, 696,55,
                700,65, 699,79, 693,92, 684,111, 678,120, 677,126,
                693,110, 708,87, 739,61, 747,64, 753,77, 756,95,
                758,113, 756,137, 803,139, 842,143, 861,150, 885,164,
                896,174, 895,185, 882,201, 838,237, 788,297, 753,332,
                766,350, 770,363, 783,369, 786,380, 798,393, 802,406,
                814,425, 818,450, 818,486, 821,500, 818,508, 822,517,
                818,542, 812,560, 811,574, 817,613, 816,656, 820,704,
                828,751, 838,784,
                // Velvet cushion and its three tassels.
                860,786, 901,794, 951,811, 984,821, 1031,824, 1064,824,
                1083,829, 1088,836, 1082,851, 1090,871, 1087,885, 1077,898,
                1085,931, 1088,974, 1086,1042, 1081,1044, 1075,1039,
                1071,1042, 1055,1038, 1046,1041, 1038,1037, 1024,1039,
                1029,1007, 1030,977, 1038,940, 1048,903, 1047,893,
                1026,935, 982,975, 940,1008, 878,1041, 824,1061, 751,1073,
                756,1106, 757,1166, 746,1160, 737,1164, 726,1158,
                718,1163, 710,1153, 702,1166, 697,1161, 696,1123, 705,1073,
                651,1080, 575,1074, 510,1079, 469,1076, 422,1061, 375,1053,
                323,1034, 267,1003, 204,978, 197,1002, 205,1024, 214,1082,
                215,1118, 211,1140, 204,1138, 204,1149, 189,1142,
                183,1147, 167,1143, 153,1149, 156,1071, 163,1002, 155,986,
                158,972, 173,961, 181,943, 198,936, 225,921, 276,897,
                // Can, mantle, left ear and crown.
                278,813, 285,795, 285,789, 359,789, 362,799, 369,815,
                370,823, 383,818, 398,814, 404,786, 411,691, 412,613,
                409,570, 410,541, 432,496, 429,471, 436,444, 437,433,
                448,427, 456,391, 459,373, 468,364, 470,349, 484,337,
                482,322, 453,284, 406,228, 374,200, 362,187, 364,179,
                390,164, 447,144, 498,127, 495,108, 497,82, 503,77,
                516,79, 536,88, 551,101, 568,119, 579,121, 566,100,
                558,79, 557,65, 564,52, 578,44, 589,41, 602,43, 614,35,
                617,29, 623,24
            }
        };

        static readonly int[][] Atlas = {
            new[] {
                // Lower arc of the planet to the wrist on the right.
                13,0, 1188,0, 1178,26, 1159,55, 1134,88, 1108,120,
                1077,153, 1035,189, 981,232, 936,264, 893,286, 833,314, 763,338,
                758,355, 745,378, 736,393, 732,422, 731,448, 726,462, 729,485,
                728,511, 716,531, 711,550, 707,575, 697,596, 685,611,
                676,632, 660,664, 659,694, 665,721, 669,727, 689,733,
                699,750, 714,777, 728,780, 727,799, 737,815, 750,840,
                782,854, 744,850, 737,859, 740,874, 724,857, 703,856,
                707,868, 685,851, 661,857, 642,862, 624,872, 604,858,
                616,876, 643,907, 674,923, 684,934, 680,974, 706,986,
                // Floating rock.
                769,1001, 790,1011, 805,1025, 824,1037, 857,1055, 840,1064,
                815,1074, 789,1096, 790,1114, 801,1153, 813,1174, 794,1184,
                797,1200, 503,1200, 483,1187, 443,1176, 425,1152,
                372,1135, 341,1129, 349,1112, 382,1080, 381,1051, 404,1032,
                439,1028, 417,1020, 406,1009, 403,996, 404,968, 409,938,
                // Leg, torso, left shoulder and wrist.
                422,914, 453,868, 441,849, 429,831, 429,810, 435,795,
                454,775, 483,758, 523,740, 516,718, 503,692, 500,655,
                498,636, 501,614, 498,590, 503,572, 512,552, 500,552,
                488,534, 482,514, 473,496, 473,482, 465,467, 458,443,
                458,417, 461,392, 461,357, 447,356, 421,342, 410,329,
                362,312, 320,295, 266,269, 221,242, 169,203, 134,172,
                98,131, 66,96, 41,59
            },
            new[] {
                // Sky between the raised arms and the head.
                493,348, 538,354, 601,357, 656,354, 694,349, 676,382,
                657,430, 633,425, 595,410, 563,395, 541,390, 520,393,
                510,398, 499,405, 489,374
            },
            new[] { 562,945, 568,928, 594,938, 616,952, 617,958, 579,958 }
        };

        static readonly int[][] Homecoming = {
            new[] {
                // The ears overlap the raised back. Keep the white hallway out of the fur.
                401,155, 417,153, 446,134, 472,119, 497,110, 524,104,
                550,108, 572,116, 605,138, 633,165, 654,204, 675,204,
                701,195, 724,181, 753,152, 768,137, 778,130, 774,150,
                769,177, 763,195, 759,222, 757,243, 760,277, 757,295,
                754,309, 758,335, 757,341, 761,352, 762,378, 758,397,
                762,421, 767,446, 768,486, 773,518, 775,542, 781,571,
                // Right shoulder, far leg and crossed front paw.
                780,603, 776,621, 772,644, 775,675, 772,705, 767,728,
                760,766, 754,803, 744,852, 737,905, 728,955,
                728,999, 731,1011, 735,1026, 737,1059, 731,1064, 717,1067, 694,1071,
                700,1104, 700,1126, 706,1141, 705,1172, 701,1180, 695,1185,
                680,1187, 665,1191, 645,1192, 629,1192, 608,1189, 596,1184, 594,1177, 594,1150,
                599,1137, 609,1130, 608,1094, 599,1059, 587,1032,
                568,983, 547,987, 520,989, 501,985, 495,979, 492,960,
                495,943, 503,927, 501,881, 500,817, 491,765, 482,729,
                // The tip of the black tail just brushes the skirting board.
                458,699, 441,668, 427,640, 405,600, 391,617, 382,628,
                337,668, 318,681, 307,687, 300,685, 297,678, 297,667, 300,651, 313,626, 330,603,
                355,566, 371,539, 381,508, 369,470, 359,438, 353,402,
                354,346, 356,305, 363,275, 368,242, 377,205, 389,179
            }
        };

        static readonly int[][] Chair = {
            new[] {
                // Folded ears, cheek, shoulder and the far toes.
                367,70, 379,67, 396,65, 426,65, 473,60, 516,58, 548,56,
                560,59, 594,58, 650,54, 682,50, 734,52, 776,59,
                799,65, 812,71, 816,76, 814,80, 803,91, 799,99, 797,112, 797,121, 801,144,
                804,157, 818,178, 831,202, 841,232, 845,253,
                845,285, 843,306, 834,335, 828,371, 826,407,
                836,437, 858,477, 875,501, 894,528, 918,563,
                932,598, 944,627, 950,636, 964,642, 977,651, 991,660, 1006,679, 1019,696,
                1036,732, 1049,763, 1057,787, 1060,802, 1067,810, 1084,818, 1113,826,
                1136,838, 1153,859, 1166,882, 1170,913, 1161,938,
                1147,958, 1112,974, 1084,979, 1041,987, 1026,1004,
                // Crossed paws on the carpet with shadows left behind.
                994,1014, 960,1019, 910,1019, 865,1017, 839,1031,
                813,1039, 776,1039, 752,1034, 740,1069, 726,1081,
                711,1091, 675,1098, 644,1096, 617,1090, 601,1081,
                577,1078, 550,1067, 532,1058, 513,1045, 481,1039,
                444,1033, 418,1026, 395,1029, 347,1030, 297,1031,
                263,1026, 217,1012, 179,1002, 152,987, 127,958,
                113,923, 105,889, 104,853, 109,826, 120,793,
                130,777, 137,738, 152,697, 177,656, 215,617,
                246,593, 262,579, 264,553, 275,531, 304,502,
                345,460, 357,437, 366,406, 367,375, 362,347,
                359,317, 360,276, 366,241, 380,208, 396,185,
                413,166, 412,152, 403,131, 389,115, 372,98, 365,85, 364,77
            }
        };

        static readonly int[][] BigCat = {
            new[] {
                // Both ear tips and the left end of the tail run off the original photo.
                407,8, 410,6, 420,10, 455,32, 470,36, 497,31, 552,25,
                588,21, 611,17, 638,14, 662,9, 691,4, 704,5, 710,11, 715,28, 711,67,
                718,86, 739,110, 752,140, 759,165, 765,190,
                783,211, 799,234, 812,263, 821,294, 827,329,
                831,346, 849,367, 879,396, 921,447, 942,485,
                // Dangling paw and hind foot to the right.
                959,523, 977,561, 989,597, 1001,631, 1005,653,
                1004,665, 995,673, 981,677, 972,676, 969,698, 972,726,
                972,787, 969,816, 1008,826, 1051,831, 1076,844,
                1093,860, 1098,875, 1093,880, 1078,886, 1062,888,
                1038,888, 1019,884, 1001,887, 982,896, 970,912,
                949,964, 945,983, 950,1005, 975,1054, 1000,1086,
                1005,1106, 1003,1130, 987,1147, 980,1153, 967,1155,
                952,1153, 934,1148, 917,1141, 901,1129, 880,1116,
                863,1102, 843,1098, 789,1098, 748,1095, 713,1101,
                670,1102, 648,1108, 617,1113, 594,1114, 554,1119,
                513,1114, 476,1105, 449,1090, 431,1072,
                // Turn of the tail against the back and the left cheek.
                409,1046, 394,1007, 382,975, 372,961, 354,962, 317,976,
                284,999, 272,1023, 270,1048, 281,1072, 299,1092,
                317,1107, 327,1123, 325,1135, 316,1142, 301,1145,
                281,1142, 263,1135, 245,1121, 226,1102, 209,1077, 196,1051,
                190,1023, 188,994, 190,969, 197,948, 207,924,
                221,905, 242,886, 259,873, 278,861, 309,846, 320,831,
                312,806, 303,775, 296,736, 288,685, 282,645,
                275,620, 261,590, 256,563, 254,531, 260,502, 275,465,
                293,426, 308,387, 335,354, 362,327, 391,303,
                406,284, 413,258, 419,225, 422,186, 426,156,
                433,134, 446,107, 442,86, 431,64, 418,42, 410,23
            }
        };

        static readonly int[][] Sigh = {
            new[] {
                // Upper muzzle, neck against the wall, dangling arm and front leg.
                754,205, 766,170, 779,144, 797,122, 811,107, 832,89,
                859,73, 884,64, 915,63, 942,74, 960,85, 964,96,
                990,105, 1008,121, 1024,143, 1033,162, 1040,190,
                1040,215, 1034,237, 1016,269, 998,307, 989,336,
                987,354, 1000,383, 1013,410, 1025,451, 1033,500,
                1037,532, 1041,564, 1052,600, 1056,633, 1053,674,
                1044,722, 1020,769, 992,834, 962,884, 944,898, 909,915,
                // Fix the foot under the caption and return to the curled tail.
                888,938, 907,965, 928,1000, 931,1028, 929,1062,
                917,1093, 905,1113, 889,1121, 863,1111, 845,1097,
                826,1076, 804,1048, 789,1016, 757,973, 724,932,
                704,899, 690,882, 642,840, 593,821, 529,810, 444,809,
                379,800, 325,789, 288,771, 262,760, 233,757, 220,789,
                198,817, 163,834, 126,835, 97,823, 76,802, 55,773,
                40,741, 37,709, 49,676, 66,649, 90,627, 121,610,
                163,596, 182,581, 214,574, 247,571, 280,574, 321,584,
                349,601, 378,629, 397,616, 410,604, 406,586, 405,565,
                415,543, 437,521, 463,499, 487,474, 530,436, 573,411,
                597,397, 625,338, 666,281, 708,236
            }
        };

        internal readonly string Keyword;
        readonly string code;
        readonly int[][] contour;

        SpotlightMask(string code, int[][] contour, string keyword = null)
        {
            this.code = code;
            this.contour = contour;
            Keyword = keyword;
        }

        // Each registered print is paired with its own motion in SpotlightArt.shader.
        static readonly SpotlightMask[] Prints = {
            new SpotlightMask("MM-E1", RoyalCat),
            new SpotlightMask("TG-11", Atlas, "PROFILE_ATLAS"),
            new SpotlightMask("MM-E5", Homecoming, "PROFILE_HOMECOMING"),
            new SpotlightMask("CE1-MM-E1", Chair, "PROFILE_CHAIR"),
            new SpotlightMask("MM-E4", BigCat, "PROFILE_BIGCAT"),
            new SpotlightMask("AE-E1", null, "PROFILE_TRAFFIC"),
            new SpotlightMask("AH-E2", null, "PROFILE_REPLY"),
            new SpotlightMask("DD9", Sigh, "PROFILE_SIGH"),
            new SpotlightMask("TL-E1", null, "PROFILE_SMILE"),
            new SpotlightMask("N20", null, "PROFILE_STAMP"),
            new SpotlightMask("CE1-CKG-E1", null, "PROFILE_CHICKEN"),
            new SpotlightMask("N5", null, "PROFILE_TROPHY")
        };

        internal static SpotlightMask Find(string code)
        {
            foreach (var print in Prints)
                if (print.code == code) return print;
            return null;
        }

        // Each edge contributes only on rows that it crosses. The two fractional
        // endpoints of a span become changes of coverage in a running row sum.
        static byte[] Coverage(int[][] loops)
        {
            const int stride = 16;
            int lines = Size * Samples;
            var offsets = new float[lines*stride];
            var counts = new byte[lines];
            foreach (var contour in loops)
            {
                int prev = contour.Length-2;
                for (int i = 0; i < contour.Length; i += 2)
                {
                    int a = prev, b = i;
                    if (contour[a+1] > contour[b+1]) { a = i; b = prev; }
                    prev = i;
                    int y0 = contour[a+1]*(Samples/2), y1 = contour[b+1]*(Samples/2);
                    if (y0 == y1) continue;
                    float step = .5f*(contour[b]-contour[a])/(y1-y0);
                    float x0 = .5f*contour[a];
                    for (int y = y0; y < y1; y++)
                    {
                        int start = y*stride;
                        int n = counts[y]++;
                        if (n >= stride) throw new InvalidOperationException("Too many edges on this row.");
                        float x = x0 + (y-y0+.5f)*step;
                        int slot = start+n;
                        while (slot > start && x < offsets[slot-1])
                        {
                            offsets[slot] = offsets[slot-1];
                            slot--;
                        }
                        offsets[slot] = x;
                    }
                }
            }

            var alpha = new byte[Size*Size];
            var change = new float[Size+2];
            for (int line = 0; line < lines; line += Samples)
            {
                Array.Clear(change, 0, change.Length);
                for (int s = line; s < line+Samples; s++)
                {
                    int start = s*stride;
                    for (int j = 1; j < counts[s]; j += 2)
                    {
                        float left = offsets[start+j-1], right = offsets[start+j];
                        int l = (int)left, r = (int)right;
                        change[l]   += 1f - (left-l);
                        change[l+1] += left-l;
                        change[r]   -= 1f - (right-r);
                        change[r+1] -= right-r;
                    }
                }
                int origin = (Size-1-line/Samples)*Size;
                float acc = 0;
                for (int i = 0; i < Size; i++)
                {
                    acc += change[i];
                    alpha[origin+i] = (byte)(acc*(255f/Samples)+.5f);
                }
            }
            return alpha;
        }

        // Only a temporary single-channel coverage map is rasterised. The caller's
        // print stays on the GPU and need not be readable or modified.
        internal Texture2D Create()
        {
            if (contour == null) return null; // Full scenes and subjects keyed from the print need no texture.
            var alpha = Coverage(contour);
            var tex = new Texture2D(Size, Size, TextureFormat.Alpha8, true, true) {
                name = code + " · contour",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixelData(alpha, 0);
            tex.Apply(true, true);
            return tex;
        }
    }
}
