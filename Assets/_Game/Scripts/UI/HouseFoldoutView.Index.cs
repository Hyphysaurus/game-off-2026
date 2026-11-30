using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    public sealed partial class HouseFoldoutView
    {
        private const int GridRows = 3, MaxColumns = 4;
        private const float FourColumnWidth = 1220f, ThreeColumnWidth = 980f;
        private const float CardGap = 14f, CardInset = 17f, CardTop = 203f, CardBottom = -290f;
        private const float PaperWidth = 65f, PaperRight = 18f, CardBadgeWidth = 128f, IndexMetaWidth = 280f;
        private static readonly Color32 KnownFace = new Color32(52, 40, 72, 255);
        private static readonly Color32 FogFace = new Color32(40, 30, 57, 255);
        private static readonly Color32 SelectedFace = new Color32(48, 54, 74, 255);
        private static readonly Color32 FogPaper = new Color32(200, 184, 220, 255);
        private static readonly Color32 FogBand = new Color32(162, 141, 189, 255);

        private sealed class IndexCard
        {
            internal int Area = NoSheet;
            internal RectTransform Root, Paper, Badge, Bookmark;
            internal Image Rim, Face;
            internal TextMeshProUGUI Number, Title, Subtitle;
        }

        private RectTransform overview;
        private TextMeshProUGUI indexEyebrow, indexTitle, indexPage, indexLocation;
        private IndexCard[] cards;
        private int pageSize = GridRows * MaxColumns;
        private float cardWidth, cardHeight;

        private void MakeOverview()
        {
            overview = BuildUiKit.Fill("Atlas index", board);
            indexEyebrow = Label(overview, "Index caption", "T A B L E   O F   C O N T E N T S", 20f, PixelKit.Pink, TextAlignmentOptions.Left, 16f);
            indexTitle = Label(overview, "Index title", "Atlas index", 40f, PixelKit.Cream, TextAlignmentOptions.Left);
            indexPage = Label(overview, "Index page count", "", 20f, QuietText, TextAlignmentOptions.Right);
            indexLocation = Label(overview, "Current sheet callout", "", 22f, PixelKit.Cyan, TextAlignmentOptions.Right, 17f);
            const float ruleTop = 104f;
            var rule = BuildUiKit.Fill("Index heading rule", overview, BoardInset, BoardHeight - ruleTop - 2f, BoardInset, ruleTop);
            HudShapes.RoundedImage(rule, BoardEdge, 1f);
            cards = new IndexCard[Mathf.Min(visited.Length, pageSize)];
            for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard();
            overview.gameObject.SetActive(false);
        }

        private IndexCard MakeCard()
        {
            var card = new IndexCard();
            card.Root = Rect("Atlas card", overview, Vector2.zero);
            card.Rim = HudShapes.RoundedImage(card.Root, BoardEdge, 13f);
            card.Face = HudShapes.RoundedImage(BuildUiKit.Fill("Card face", card.Root, 2f, 2f, 2f, 2f), KnownFace, 11f);
            AddClick(card.Rim, () => { if (card.Area != NoSheet) selectArea?.Invoke(card.Area); });

            card.Bookmark = Rect("Selected tab", card.Root, new Vector2(5f, 32f));
            HudShapes.RoundedImage(card.Bookmark, PixelKit.Cyan, 2f);
            card.Number = Label(card.Root, "Sheet number", "", 19f, QuietText, TextAlignmentOptions.Left);
            card.Title = Label(card.Root, "Card area", "", 30f, PixelKit.Cream, TextAlignmentOptions.Left, 20f);
            card.Title.textWrappingMode = TextWrappingModes.Normal;
            card.Subtitle = Label(card.Root, "Card annotation", "", 20f, QuietText, TextAlignmentOptions.Left, 17f);

            card.Badge = Rect("You are here badge", card.Root, new Vector2(CardBadgeWidth, 26f));
            HudShapes.RoundedImage(card.Badge, PixelKit.Cyan, 8f);
            StretchLabel(Label(card.Badge, "Current location", "YOU ARE HERE", 16f, BoardInk, TextAlignmentOptions.Center));
            card.Paper = MakeFogPaper(card.Root);
            card.Root.gameObject.SetActive(false);
            return card;
        }

        // The same typographic paper stamp appears on every fogged card. It never uses the area's art or metadata.
        private RectTransform MakeFogPaper(Transform parent)
        {
            var stamp = Rect("Fogged paper stamp", parent, new Vector2(PaperWidth, 74f));
            stamp.localRotation = Quaternion.Euler(0f, 0f, -5f);
            var shadow = Rect("Paper shadow", stamp, stamp.sizeDelta);
            shadow.anchoredPosition = new Vector2(-4f, -5f);
            HudShapes.RoundedImage(shadow, Shadow, 7f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Blank paper", stamp), FogPaper, 7f);
            var mark = Label(stamp, "Uncharted stamp", "?", 43f, BoardInk, TextAlignmentOptions.Center);
            PlaceLeft(mark, -28f, 9f, 56f, 48f);
            const float fogStroke = 5f;
            var topBand = Rect("Fog bank", stamp, new Vector2(40f, fogStroke));
            topBand.anchoredPosition = new Vector2(-5f, -15f);
            HudShapes.RoundedImage(topBand, FogBand, 2.5f);
            var lowBand = Rect("Fog bank", stamp, new Vector2(43f, fogStroke));
            lowBand.anchoredPosition = new Vector2(4f, -24f);
            HudShapes.RoundedImage(lowBand, FogBand, 2.5f);
            return stamp;
        }

        private void LayoutOverview()
        {
            float edge = boardWidth * 0.5f;
            float start = -edge + BoardInset;
            float metaStart = edge - BoardInset - IndexMetaWidth;
            PlaceLeft(indexEyebrow, start, 287f, metaStart - start, 29f);
            PlaceLeft(indexTitle, start, 249f, metaStart - start, 48f);
            PlaceLeft(indexPage, metaStart, 287f, IndexMetaWidth, 29f);
            PlaceLeft(indexLocation, metaStart, 249f, IndexMetaWidth, 34f);

            int columns = boardWidth >= FourColumnWidth ? MaxColumns : boardWidth >= ThreeColumnWidth ? 3 : 2;
            pageSize = columns * GridRows;
            cardWidth = (boardWidth - 2f * BoardInset - (columns - 1) * CardGap) / columns;
            cardHeight = (CardTop - CardBottom - (GridRows - 1) * CardGap) / GridRows;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                card.Root.sizeDelta = new Vector2(cardWidth, cardHeight);
                card.Root.anchoredPosition = new Vector2(start + cardWidth * 0.5f + (i % columns) * (cardWidth + CardGap),
                    CardTop - cardHeight * 0.5f - (i / columns) * (cardHeight + CardGap));
                float left = -cardWidth * 0.5f + CardInset;
                float right = cardWidth * 0.5f - CardInset;
                float upper = cardHeight * 0.5f - 24f;
                PlaceLeft(card.Number, left, upper, 126f, 27f);
                card.Badge.anchoredPosition = new Vector2(right - CardBadgeWidth * 0.5f, upper);
                card.Bookmark.anchoredPosition = new Vector2(-cardWidth * 0.5f + 3f, 0f);
                card.Paper.anchoredPosition = new Vector2(cardWidth * 0.5f - PaperRight - PaperWidth * 0.5f, -4f);
            }
        }

        private void RefreshOverview()
        {
            int page = selected == NoSheet ? 0 : selected / pageSize;
            int pages = Mathf.Max(1, (visited.Length + pageSize - 1) / pageSize);
            indexPage.SetText("PAGE {0} / {1}", page + 1, pages);
            indexLocation.text = current == NoSheet ? "" : $"YOU ARE HERE  /  SHEET {sheetNumbers[current]}";
            indexTitle.text = selected == NoSheet ? "No sheets available" : "Atlas index";

            int pageStart = page * pageSize;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                int area = pageStart + i;
                if (i >= pageSize || area >= visited.Length)
                {
                    card.Area = NoSheet;
                    card.Root.gameObject.SetActive(false);
                    continue;
                }

                card.Area = area;
                bool chosen = area == selected;
                bool known = IsRevealed(area);
                card.Rim.color = chosen ? PixelKit.Cyan : (Color)BoardEdge;
                card.Face.color = chosen ? SelectedFace : known ? KnownFace : FogFace;
                card.Bookmark.gameObject.SetActive(chosen);
                card.Number.color = chosen ? PixelKit.Cyan : (Color)QuietText;
                card.Number.text = $"SHEET {sheetNumbers[area]}";
                card.Badge.gameObject.SetActive(area == current);
                card.Paper.gameObject.SetActive(!known);
                if (known)
                {
                    var listedArea = HouseAtlasCatalog.Areas[area];
                    card.Title.text = listedArea.Name;
                    card.Subtitle.text = listedArea.Group;
                }
                else
                {
                    card.Title.text = UnknownTitle;
                    card.Subtitle.text = "Unsurveyed";
                }
                float left = -cardWidth * 0.5f + CardInset;
                float columnWidth = cardWidth - 2f * CardInset - (known ? 0f : PaperWidth + FooterGap);
                PlaceLeft(card.Title, left, 0f, columnWidth, 68f);
                PlaceLeft(card.Subtitle, left, -cardHeight * 0.5f + 24f, columnWidth, 27f);
                card.Root.gameObject.SetActive(true);
            }
        }
    }
}
