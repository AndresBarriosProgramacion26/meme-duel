using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class CollectionRoom
    {
        // Each view owns its page position. Looking at a sample or an enlarged
        // print never changes which paragraph is visible beside the deck.
        sealed class RulesView
        {
            readonly Rect area, body;
            readonly int headingSize;
            readonly DuelClient.RulesPages pages;

            public RulesView(float x, float y, float width, float height, int headingSize)
            {
                area = R(x, y, width, height);
                body = R(x, y + 44, width, height - 44);
                this.headingSize = headingSize;
                pages = new DuelClient.RulesPages(body.width, body.height);
            }

            public void FirstPage() => pages.at = 0;

            public void Draw(int id, Entry card, int scale)
            {
                if (Event.current.type == EventType.Layout) return;
                pages.Load(id, card, scale);
                var title = R(area.x, area.y, area.width, 38);
                if (pages.parts.Count > 1)
                {
                    pages.at = Scroll(area, pages.at, pages.parts.Count);
                    pages.at = Page(R(area.xMax - 128, area.y + 1, 128, 35), pages.at, pages.parts.Count);
                    title.width -= 136;
                }
                bool recipe = pages.at >= pages.recipeStart;
                Text(title, recipe ? "Triệu hồi và quy tắc" : card.title,
                    headingSize, recipe ? Sun : Mint, Face.Bold, TextAnchor.MiddleLeft, true, 12);
                // RulesPages already split the localized string with exactly
                // this font, size and rectangle. Do not translate or shrink it.
                Text(body, pages.parts[pages.at], pages.size, Ivory,
                    Face.Plain, TextAnchor.UpperLeft, true, 0, true);
            }
        }

        readonly RulesView libraryRules = new RulesView(54, 523, 390, 265, 19);
        readonly RulesView editorRules = new RulesView(54, 447, 294, 224, 17);
        readonly RulesView enlargedRules = new RulesView(742, 370, 619, 344, 22);
        readonly RulesView sampleRules = new RulesView(526, 546, 942, 179, 21);

        void PreviewDetails(Rect image, Rect panel, Entry card)
        {
            var x = image.xMax + 15;
            float width = panel.xMax - 14 - x;
            float unit = image.height / 256;
            Rect Row(float top, float height) => R(x, image.y + top * unit, width, height * unit);

            Text(Row(0, 80), card.Name, isEditor ? 19 : 23, Ivory, Face.Bold, TextAnchor.MiddleLeft, true, 12);
            Text(Row(81, 34), TypeLabel(card), 16, Tone(card), Face.Bold, TextAnchor.MiddleLeft, true, 11);
            Text(Row(116, 54), CardStats(card), 16, Pale, Face.Bold, TextAnchor.MiddleLeft, true, 11);
            string reason = affinity >= 0 && selected != affinity ? card.Connection(db.cards[affinity]) : null;
            Text(Row(171, 42), (reason ?? card.theme) + " / " + card.role, 15, Ivory, Face.Bold,
                TextAnchor.MiddleLeft, true, 11);
            Text(Row(214, 21), "Tối đa " + card.original.limit + " bản", 14, Pale, Face.Plain, TextAnchor.MiddleLeft, false, 11);
            Text(Row(235, 21), ArtLabel(selected), 14, Sky, Face.Bold, TextAnchor.MiddleLeft, false, 11);

            Border(isEditor ? R(42, 435, 318, 248) : R(42, 511, 414, 289), Night, Rail, 10);
            (isEditor ? editorRules : libraryRules).Draw(selected, card, CurrentReaderScale);
        }
    }
}
