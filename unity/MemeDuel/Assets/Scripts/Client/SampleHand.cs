using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class CollectionRoom
    {
        const string DrawFive = "Rút thử 5 lá";
        static readonly string[] SampleSlots = { "sample/0", "sample/1", "sample/2", "sample/3", "sample/4" };
        int[] sample = Array.Empty<int>();
        int sampleAt;
        uint sampleSeed = unchecked((uint)DateTime.UtcNow.Ticks);

        void DealSample()
        {
            if (issue != null) return;
            try
            {
                // Replay accepts historical decks. Apply today's deck rules first.
                Engine.Validate(draft);
                // The first player already drew for turn at step zero. Seat zero
                // goes second to show only the opening five, using the real deal.
                // Review leaves the active MATCH and its random stream intact.
                var tape = new Tape
                {
                    version = db.version, first = 1, seed = unchecked(++sampleSeed),
                    decks = new[] { draft, db.decks[0] }, moves = Array.Empty<Move>()
                };
                var hand = Engine.Review(tape, 0).state.sides[0].hand;
                if (hand.Length != SampleSlots.Length)
                    throw new InvalidOperationException("Không thể rút thử từ bộ này.");
                sample = hand;
                sampleAt = 0;
                sampleRules.FirstPage();
                modal = Window.Sample;
                notice = null;
                blur = true;
            }
            catch (Exception ex)
            {
                if (modal == Window.Sample) Escape();
                Note(ex.Message, true);
            }
        }

        void DrawSampleButton()
        {
            var r = R(978, 13, 146, 60);
            bool ready = issue == null, hot = ready && Hot(r);
            Border(r, hot ? Rail : Card, hot ? Ivory : ready ? Mint : Thin, 9, hot ? 2 : 1);
            Mid(R(r.x + 5, r.y + 4, r.width - 10, 24), DrawFive, 15, ready ? Mint : Mute, Face.Bold, 11);
            Text(R(r.x + 6, r.y + 28, r.width - 12, 25), Caption(draft.name, 15, 132, false),
                15, Ivory, Face.Bold, TextAnchor.MiddleCenter, false, 11, true);
            if (ready && Hit(r, DrawFive)) DealSample();
        }

        void SamplePanel()
        {
            var panel = R(60, 39, 1480, 822);
            Border(panel, Slab, Rail, 20, 2);
            Text(R(104, 55, 534, 52), DrawFive, 32, Mint, Face.Smash, TextAnchor.MiddleLeft, false, 20);
            Text(R(650, 55, 797, 52), draft.name, 24, Ivory, Face.Bold, TextAnchor.MiddleRight, false, 14, true);
            Text(R(104, 105, 1350, 34), "Bấm lá để đọc chi tiết", 18, Pale);
            for (int i = 0; i < sample.Length; i++)
            {
                int id = sample[i];
                var r = R(108 + 280 * i, 150, 264, 362);
                if (Hit(r, SampleSlots[i])) sampleAt = i;
                bool active = sampleAt == i;
                Border(r, active ? Rail : Night, active ? Mint : Hot(r) ? Ivory : Rail, 12, active ? 3 : 1);
                Print(R(r.center.x - 94, r.y + 12, 188, 188 * Ratio), id);
                Mid(R(r.x + 9, r.y + 319, r.width - 18, 34), Caption(db.cards[id].Name, 16, 244),
                    16, active ? Mint : Ivory, Face.Bold, 12);
            }

            var c = db.cards[sample[sampleAt]];
            Border(R(108, 531, 1384, 211), Night, Rail, 12);
            Text(R(132, 550, 350, 82), c.Name, 25, Ivory, Face.Bold, TextAnchor.MiddleLeft, true, 15);
            Text(R(132, 634, 350, 34), TypeLabel(c), 19, Tone(c), Face.Bold, TextAnchor.MiddleLeft, false, 13);
            Text(R(132, 669, 350, 56), CardStats(c), 17, Pale, Face.Bold, TextAnchor.UpperLeft, true, 13);
            Box(R(501, 550, 2, 173), Rail);
            sampleRules.Draw(sample[sampleAt], c, CurrentReaderScale);
            Text(R(108, 760, 872, 77), "Đây là 5 lá trước lần rút đầu lượt. Rút lại không ảnh hưởng đến bộ hay ván đấu.",
                17, Pale, Face.Plain, TextAnchor.MiddleLeft, true, 14);
            if (Button(R(1010, 772, 218, 54), "Quay lại", null, true, 18)) Escape();
            if (Button(R(1248, 772, 244, 54), "Rút lại", Mint, true, 20)) DealSample();
            CloseButton(panel);
        }
    }
}
