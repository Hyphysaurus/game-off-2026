using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>Opaque, full-screen book for the house atlas. Input and visibility belong to its host.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed partial class HouseFoldoutView : MonoBehaviour
    {
        private const string FontPath = "HUD/Fredoka SDF", HallwayId = "hallway", LivingRoomId = "living-room";
        private const string UnknownTitle = "Unknown sheet";
        private const string RoutePrefix = "Leads to: ", RouteSeparator = "  /  ";
        private const int NoSheet = -1, MaxNotes = 7;
        private const float DesignHeight = 900f, DesignMinWidth = 960f, DesignMaxWidth = 1600f;
        private const float Gutter = 44f, BoardHeight = 650f, BoardY = -4f, BoardRadius = 22f;
        private const float MinArtworkWidth = 1192f; // Keep the original cutaway's coordinate space at narrow aspects.
        private const float BoardInset = 38f, ProgressWidth = 268f, LegendWidth = 292f;
        private const float FooterGap = 12f, FooterHeight = 62f, FooterY = -384f;
        private const float RouteY = -294f, RouteHeight = 36f;
        private const float NoteHeight = 34f, NoteMinWidth = 102f, NoteMaxWidth = 252f, NotePadding = 18f;
        // D-0393, the travel bar: under the sheet's drawing, over the routes footer.
        private const float TravelY = -250f, TravelHeight = 40f, TravelMaxWidth = 720f, TravelArrow = 46f;
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color32 Backdrop = new Color32(20, 13, 31, 255);
        private static readonly Color32 BoardInk = new Color32(30, 21, 44, 255);
        private static readonly Color32 BoardEdge = new Color32(82, 61, 111, 255);
        private static readonly Color32 NoteInk = new Color32(40, 28, 57, 255);
        private static readonly Color32 Shadow = new Color32(10, 7, 17, 255);
        private static readonly Color32 QuietText = new Color32(205, 190, 230, 255);
        private static readonly Color32 QuietFace = new Color32(46, 32, 65, 255);
        private static readonly string[] KeyboardKeys = { "UP", "DOWN", "SPACE", "M / ESC" };
        private static readonly string[] PadKeys = { "D-PAD UP", "D-PAD DOWN", "A / CROSS", "B / CIRCLE" };

        private readonly RectTransform[] notes = new RectTransform[MaxNotes];
        private readonly TextMeshProUGUI[] noteText = new TextMeshProUGUI[MaxNotes];
        private readonly Button[] controls = new Button[KeyboardKeys.Length];
        private readonly TextMeshProUGUI[] keyLabels = new TextMeshProUGUI[KeyboardKeys.Length];
        private readonly StringBuilder routeText = new StringBuilder();
        private RectTransform viewport, composition, board, boardShadow, detail, artwork, progress, legend, routeStrip;
        private TextMeshProUGUI header, kicker, progressCount, sheetCaption, sheetTitle, sheetStatus, toggleLabel, routeLabel;
        private Image progressFill;
        private TMP_FontAsset font;
        private HouseFoldoutGraphic drawing;
        private Action<int> selectArea;
        private UnityAction previous, next, toggleIndex, close;
        private UnityAction travelPrevious, travelNext, travelGo;
        private RectTransform travelBar;
        private TextMeshProUGUI travelLabel, travelHint;
        private Button travelButton;
        private string travelWords;
        private bool travelShown, travelOpen, travelPad;
        private bool[] visited;
        private string[] sheetNumbers;
        private int hallway, livingRoom;
        private int selected = NoSheet, current = NoSheet;
        private string currentAreaId;
        private bool ready, hasPresentation, discoveryDirty = true, indexOpen, usingPad;
        private Vector2 viewportSize = new Vector2(-1f, -1f);
        private float boardWidth, artworkWidth;
        private Vector3 playerWorld = Vector3.positiveInfinity, bodyForward, cameraForward;

        /// <summary>Builds the foldout once under a full-screen Canvas or stretched UI host.</summary>
        public void Initialize()
        {
            if (composition != null) return;
            viewport = (RectTransform)transform;
            font = Resources.Load<TMP_FontAsset>(FontPath);
            int count = HouseAtlasCatalog.Areas.Length;
            visited = new bool[count];
            sheetNumbers = new string[count];
            for (int i = 0; i < count; i++) sheetNumbers[i] = (i + 1).ToString("00");
            hallway = HouseAtlasCatalog.IndexOf(HallwayId);
            livingRoom = HouseAtlasCatalog.IndexOf(LivingRoomId);

            var backdrop = BuildUiKit.Fill("Opaque backdrop", viewport).gameObject.AddComponent<Image>();
            backdrop.color = Backdrop;
            backdrop.raycastTarget = true; // Don't pass clicks through to gameplay HUDs.

            composition = Rect("Foldout composition", viewport, Vector2.zero);
            boardShadow = Rect("Board shadow", composition, Vector2.zero);
            HudShapes.RoundedImage(boardShadow, Shadow, BoardRadius);
            board = Rect("Foldout board", composition, Vector2.zero);
            HudShapes.RoundedImage(board, BoardEdge, BoardRadius);
            HudShapes.RoundedImage(BuildUiKit.Fill("Board surface", board, 2f, 2f, 2f, 2f), BoardInk, BoardRadius - 2f);
            kicker = Label(composition, "Book imprint", "S H I F T B O X   /   H O U S E   M A P", 21f, PixelKit.Pink, TextAlignmentOptions.Left);
            header = Label(composition, "Screen title", "House Foldout", 60f, PixelKit.Cream, TextAlignmentOptions.Left);
            MakeProgress();
            MakeDetail();
            MakeOverview();
            MakeTravel();
            MakeControl(0, "Previous sheet", () => previous?.Invoke());
            MakeControl(1, "Next sheet", () => next?.Invoke());
            toggleLabel = MakeControl(2, "Open index", () => toggleIndex?.Invoke());
            MakeControl(3, "Close map", () => close?.Invoke());
            controls[0].interactable = controls[1].interactable = count > 1;
            RefreshKeys();
            ready = true;
            Relayout();
        }

        /// <summary>Invalidates the active save's visit snapshot; call on every open before the first presentation.</summary>
        internal void RefreshDiscovery() => discoveryDirty = true;

        /// <summary>Shows the chosen sheet or its index page. Unchanged input leaves the book and illustration alone.</summary>
        internal void Present(int selected, bool indexOpen, string currentAreaId, Vector3 playerWorld,
            Vector3 bodyForward, Vector3 cameraForward, bool usingPad)
        {
            Initialize();
            selected = visited.Length == 0 ? NoSheet : Mathf.Clamp(selected, 0, visited.Length - 1);
            bool first = !hasPresentation;
            bool locationChanged = first || this.currentAreaId != currentAreaId;
            bool refreshProgress = locationChanged || discoveryDirty;
            bool refreshPage = refreshProgress || this.selected != selected || this.indexOpen != indexOpen;
            bool playerChanged = !this.playerWorld.Equals(playerWorld) || !this.bodyForward.Equals(bodyForward) ||
                !this.cameraForward.Equals(cameraForward);
            this.selected = selected;
            this.indexOpen = indexOpen;
            this.currentAreaId = currentAreaId;
            this.playerWorld = playerWorld;
            this.bodyForward = bodyForward;
            this.cameraForward = cameraForward;
            hasPresentation = true;

            if (locationChanged)
                current = string.IsNullOrEmpty(currentAreaId) ? NoSheet : HouseAtlasCatalog.IndexOf(currentAreaId);
            if (discoveryDirty)
            {
                for (int i = 0; i < visited.Length; i++) visited[i] = HouseAtlasDiscovery.HasVisited(HouseAtlasCatalog.Areas[i].Id);
                discoveryDirty = false;
            }
            if (this.usingPad != usingPad)
            {
                this.usingPad = usingPad;
                RefreshKeys();
            }
            if (refreshProgress) RefreshProgress();
            if (refreshPage) RefreshPage();
            else if (playerChanged && artworkWidth > 0f && !indexOpen && selected != NoSheet && IsRevealed(selected)) UpdatePlayer();
        }

        /// <summary>Routes full-card and footer clicks to the controller, which also owns keyboard and gamepad input.</summary>
        internal void BindPointerActions(Action<int> selectArea, UnityAction previous, UnityAction next,
            UnityAction toggleIndex, UnityAction close)
        {
            this.selectArea = selectArea;
            this.previous = previous;
            this.next = next;
            this.toggleIndex = toggleIndex;
            this.close = close;
        }

        /// <summary>Routes the travel bar's clicks (D-0393): the flag before, the flag after, travel to the chosen one.</summary>
        internal void BindTravelActions(UnityAction previousFlag, UnityAction nextFlag, UnityAction travel)
        {
            travelPrevious = previousFlag;
            travelNext = nextFlag;
            travelGo = travel;
        }

        /// <summary>The travel bar under a sheet (D-0393): the chosen raised flag, or, with <paramref name="open"/> false,
        /// why there is no travel from where the player stands. Unchanged input leaves it alone.</summary>
        internal void PresentTravel(bool shown, string words, bool open, bool usingPad)
        {
            Initialize();
            if (travelShown == shown && travelOpen == open && travelPad == usingPad && travelWords == words) return;
            travelShown = shown;
            travelWords = words;
            travelOpen = open;
            travelPad = usingPad;
            travelBar.gameObject.SetActive(shown);
            if (!shown) return;
            travelLabel.text = words ?? "";
            travelLabel.color = open ? PixelKit.Cream : (Color)QuietText;
            travelHint.text = !open ? "" : usingPad ? "X / SQUARE" : "ENTER";
            travelButton.interactable = open;
        }

        private void MakeTravel()
        {
            travelBar = Rect("Travel bar", board, Vector2.zero);
            HudShapes.RoundedImage(travelBar, PixelKit.Gold, 10f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Bar face", travelBar, 2f, 2f, 2f, 2f), NoteInk, 8f);
            MakeTravelArrow("Previous flag", "<", 0f, () => travelPrevious?.Invoke());
            MakeTravelArrow("Next flag", ">", 1f, () => travelNext?.Invoke());
            var go = BuildUiKit.Fill("Travel button", travelBar, TravelArrow + 8f, 4f, TravelArrow + 8f, 4f);
            travelButton = AddClick(HudShapes.RoundedImage(go, QuietFace, 7f), () => travelGo?.Invoke());
            travelLabel = Label(go, "Destination", "", 23f, PixelKit.Cream, TextAlignmentOptions.Left, 16f);
            StretchLabel(travelLabel);
            travelLabel.margin = new Vector4(14f, 0f, 150f, 0f);
            travelHint = Label(go, "Travel binding", "", 18f, PixelKit.Gold, TextAlignmentOptions.Right, 15f);
            StretchLabel(travelHint);
            travelHint.margin = new Vector4(0f, 0f, 14f, 0f);
            travelBar.gameObject.SetActive(false);
        }

        private void MakeTravelArrow(string name, string glyph, float side, UnityAction callback)
        {
            var anchor = new Vector2(side, 0.5f);
            var arrow = BuildUiKit.Rect(name, travelBar, anchor, anchor, anchor, new Vector2(side < 0.5f ? 4f : -4f, 0f),
                new Vector2(TravelArrow, TravelHeight - 8f));
            AddClick(HudShapes.RoundedImage(arrow, QuietFace, 7f), callback);
            StretchLabel(Label(arrow, "Arrow", glyph, 26f, PixelKit.Gold, TextAlignmentOptions.Center));
        }

        private bool IsRevealed(int area) => area == current || visited[area];

        private void OnRectTransformDimensionsChange()
        {
            if (ready) Relayout();
        }

        private void Relayout()
        {
            Vector2 size = viewport.rect.size;
            if (size == viewportSize || size.x <= 0f || size.y <= 0f) return;
            viewportSize = size;
            float scale = Mathf.Min(size.y / DesignHeight, size.x / DesignMinWidth);
            float width = Mathf.Min(DesignMaxWidth, size.x / scale);
            composition.sizeDelta = new Vector2(width, DesignHeight);
            composition.localScale = Vector3.one * scale;
            boardWidth = width - 2f * Gutter;
            board.sizeDelta = boardShadow.sizeDelta = new Vector2(boardWidth, BoardHeight);
            board.anchoredPosition = new Vector2(0f, BoardY);
            boardShadow.anchoredPosition = new Vector2(0f, BoardY - 8f);

            float edge = boardWidth * 0.5f;
            float titleWidth = boardWidth - ProgressWidth - BoardInset;
            PlaceLeft(kicker, -edge, 415f, titleWidth, 30f);
            PlaceLeft(header, -edge, 364f, titleWidth, 72f);
            progress.anchoredPosition = new Vector2(edge - ProgressWidth * 0.5f, 377f);

            artworkWidth = Mathf.Max(boardWidth, MinArtworkWidth);
            artwork.sizeDelta = new Vector2(artworkWidth, BoardHeight);
            artwork.localScale = Vector3.one * (boardWidth / artworkWidth);
            float sheetTitleWidth = boardWidth - 2f * BoardInset - LegendWidth - FooterGap;
            PlaceLeft(sheetCaption, -edge + BoardInset, 287f, sheetTitleWidth, 29f);
            PlaceLeft(sheetTitle, -edge + BoardInset, 249f, sheetTitleWidth, 48f);
            PlaceLeft(sheetStatus, edge - BoardInset - LegendWidth, 290f, LegendWidth, 28f);
            legend.anchoredPosition = new Vector2(edge - BoardInset - LegendWidth * 0.5f, 249f);
            routeStrip.sizeDelta = new Vector2(boardWidth - 2f * BoardInset, RouteHeight);
            routeStrip.anchoredPosition = new Vector2(0f, RouteY);
            travelBar.sizeDelta = new Vector2(Mathf.Min(boardWidth - 2f * BoardInset, TravelMaxWidth), TravelHeight);
            travelBar.anchoredPosition = new Vector2(0f, TravelY);
            LayoutOverview();

            float controlWidth = (boardWidth - (controls.Length - 1) * FooterGap) / controls.Length;
            for (int i = 0; i < controls.Length; i++)
            {
                var rect = (RectTransform)controls[i].transform;
                rect.sizeDelta = new Vector2(controlWidth, FooterHeight);
                rect.anchoredPosition = new Vector2(-edge + (i + 0.5f) * controlWidth + i * FooterGap, FooterY);
            }
            if (hasPresentation) RefreshPage();
        }

        private void MakeProgress()
        {
            progress = Rect("Atlas progress", composition, new Vector2(ProgressWidth, 84f));
            HudShapes.RoundedImage(progress, BoardEdge, 12f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Progress face", progress, 2f, 2f, 2f, 2f), QuietFace, 10f);
            PlaceLeft(Label(progress, "Progress label", "A T L A S   P R O G R E S S", 17f, QuietText, TextAlignmentOptions.Left),
                -116f, 23f, 232f, 24f);
            progressCount = Label(progress, "Charted sheets", "", 26f, PixelKit.Cream, TextAlignmentOptions.Left);
            PlaceLeft(progressCount, -116f, -4f, 232f, 31f);
            var track = Rect("Progress rule", progress, new Vector2(232f, 5f));
            track.anchoredPosition = new Vector2(0f, -28f);
            HudShapes.RoundedImage(track, BoardInk, 2f);
            progressFill = BuildUiKit.Fill("Charted fraction", track).gameObject.AddComponent<Image>();
            progressFill.raycastTarget = false;
            progressFill.color = PixelKit.Cyan;
        }

        private void RefreshProgress()
        {
            int charted = 0;
            for (int i = 0; i < visited.Length; i++) if (IsRevealed(i)) charted++;
            progressCount.SetText("{0} / {1} charted", charted, visited.Length);
            progressFill.rectTransform.anchorMax = new Vector2(visited.Length == 0 ? 0f : (float)charted / visited.Length, 1f);
        }

        private void MakeDetail()
        {
            detail = BuildUiKit.Fill("Single sheet", board);
            artwork = Rect("Artwork and callouts", detail, Vector2.zero);
            drawing = BuildUiKit.Fill("Cutaway illustration", artwork).gameObject.AddComponent<HouseFoldoutGraphic>();
            drawing.raycastTarget = false;
            for (int i = 0; i < notes.Length; i++)
            {
                notes[i] = Rect("Landmark callout", artwork, Vector2.zero);
                HudShapes.RoundedImage(notes[i], BoardEdge, 8f);
                HudShapes.RoundedImage(BuildUiKit.Fill("Callout ink", notes[i], 1f, 1f, 1f, 1f), NoteInk, 7f);
                noteText[i] = Label(BuildUiKit.Fill("Callout inset", notes[i], NotePadding * 0.5f, 0f, NotePadding * 0.5f, 0f),
                    "Landmark", "", 22f, PixelKit.Cream, TextAlignmentOptions.Center, 18f);
                StretchLabel(noteText[i]);
                notes[i].gameObject.SetActive(false);
            }

            // Keep the folio and legend above the full board, at the same height on every sheet.
            const float headerHeight = 102f;
            var strip = BuildUiKit.Fill("Sheet heading ink", detail, 16f, BoardHeight - headerHeight, 16f, 3f);
            HudShapes.RoundedImage(strip, BoardInk, 10f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Heading rule", strip, BoardInset - 16f, 0f, BoardInset - 16f, headerHeight - 5f), BoardEdge, 1f);
            sheetCaption = Label(detail, "Sheet folio and group", "", 20f, PixelKit.Cyan, TextAlignmentOptions.Left, 16f);
            sheetTitle = Label(detail, "Selected area", "", 40f, PixelKit.Cream, TextAlignmentOptions.Left, 24f);
            sheetStatus = Label(detail, "Sheet status", "", 19f, QuietText, TextAlignmentOptions.Right, 16f);
            legend = Rect("Player marker legend", detail, new Vector2(LegendWidth, 38f));
            MakeLegendKey("YOU", false, -78f, PixelKit.Cyan);
            MakeLegendKey("CAMERA", true, 72f, PixelKit.Gold);

            // In board space so the footer remains legible when the illustration scales down on narrow screens.
            routeStrip = Rect("Known routes footer", detail, Vector2.zero);
            HudShapes.RoundedImage(routeStrip, NoteInk, 8f);
            routeLabel = Label(routeStrip, "Known outbound destinations", "", 20f, QuietText, TextAlignmentOptions.Center, 16f);
            routeLabel.margin = new Vector4(FooterGap, 0f, FooterGap, 0f);
            StretchLabel(routeLabel);
            routeStrip.gameObject.SetActive(false);
            detail.gameObject.SetActive(false);
        }

        private void MakeLegendKey(string title, bool openArrow, float x, Color tint)
        {
            var key = Rect(title + " key", legend, new Vector2(136f, 36f));
            key.anchoredPosition = new Vector2(x, 0f);
            HudShapes.RoundedImage(key, QuietFace, 8f);
            if (openArrow)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var stroke = Rect("Camera chevron stroke", key, new Vector2(12f, 3f));
                    stroke.anchoredPosition = new Vector2(-42f, side * 4f);
                    stroke.localRotation = Quaternion.Euler(0f, 0f, -side * 45f);
                    HudShapes.RoundedImage(stroke, tint, 1f);
                }
            }
            else
            {
                var mark = Rect("Body diamond", key, new Vector2(11f, 11f));
                mark.anchoredPosition = new Vector2(-42f, 0f);
                mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
                HudShapes.RoundedImage(mark, tint, 1f);
            }
            PlaceLeft(Label(key, "Marker label", title, 20f, tint, TextAlignmentOptions.Left), -25f, 0f, 98f, 30f);
        }

        private void RefreshPage()
        {
            if (boardWidth <= 0f) return; // A newly enabled canvas can get its first usable bounds after Present.
            toggleLabel.text = indexOpen ? "Open sheet" : "Open index";
            detail.gameObject.SetActive(!indexOpen);
            overview.gameObject.SetActive(indexOpen); // The illustration and all callouts are inactive throughout the index.
            if (indexOpen) RefreshOverview();
            else RefreshSheet();
        }

        private void RefreshSheet()
        {
            bool hasSheet = selected != NoSheet;
            bool known = hasSheet && IsRevealed(selected);
            // A current-but-unsaved visit can reveal its own sheet, but not the connecting chart.
            bool linkedPair = (selected == hallway || selected == livingRoom) && hallway >= 0 && livingRoom >= 0 &&
                visited[hallway] && visited[livingRoom];
            sheetCaption.color = known ? PixelKit.Cyan : (Color)QuietText;
            if (known)
            {
                var area = HouseAtlasCatalog.Areas[selected];
                sheetCaption.text = $"SHEET {sheetNumbers[selected]}   /   {area.Group}";
                sheetTitle.text = area.Name;
                sheetStatus.text = selected == current ? "YOU ARE HERE" : linkedPair ? "LINKED CUTAWAY" : "MAP KEY";
                RefreshRoutes(area.Neighbours);
            }
            else
            {
                sheetCaption.text = hasSheet ? $"SHEET {sheetNumbers[selected]}   /   UNSURVEYED" : "ATLAS";
                sheetTitle.text = hasSheet ? UnknownTitle : "No sheets available";
                sheetStatus.text = hasSheet ? "Visit a place to draw it here." : "";
                RefreshRoutes(null);
            }
            sheetStatus.color = known && selected == current ? PixelKit.Cyan : (Color)QuietText;
            legend.gameObject.SetActive(known);
            drawing.enabled = hasSheet;
            if (hasSheet) drawing.SetSheet(selected, known, linkedPair, artworkWidth);
            for (int i = 0; i < notes.Length; i++)
            {
                if (known && drawing.GetSheetNote(i, out Vector2 position, out string text) && !string.IsNullOrEmpty(text))
                {
                    notes[i].anchoredPosition = position;
                    var label = noteText[i];
                    label.text = text;
                    float width = Mathf.Clamp(label.GetPreferredValues(text, Mathf.Infinity, NoteHeight).x + NotePadding, NoteMinWidth, NoteMaxWidth);
                    notes[i].sizeDelta = new Vector2(width, NoteHeight);
                    notes[i].gameObject.SetActive(true);
                }
                else
                {
                    notes[i].gameObject.SetActive(false);
                    noteText[i].text = "";
                }
            }
            if (known) UpdatePlayer();
        }

        private void RefreshRoutes(string[] neighbourIds)
        {
            routeText.Clear();
            if (neighbourIds != null)
            {
                foreach (string id in neighbourIds)
                {
                    int destination = HouseAtlasCatalog.IndexOf(id);
                    if (destination == NoSheet || !IsRevealed(destination)) continue;
                    string name = HouseAtlasCatalog.Areas[destination].Name;
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    routeText.Append(routeText.Length == 0 ? RoutePrefix : RouteSeparator).Append(name);
                }
            }
            routeLabel.text = routeText.Length > 0 ? routeText.ToString() : string.Empty;
            routeStrip.gameObject.SetActive(routeText.Length > 0);
        }

        private void UpdatePlayer() => drawing.SetAtlasPlayer(currentAreaId, playerWorld, bodyForward, cameraForward);

        private void RefreshKeys()
        {
            string[] keys = usingPad ? PadKeys : KeyboardKeys;
            for (int i = 0; i < keys.Length; i++) keyLabels[i].text = keys[i];
        }

        private TextMeshProUGUI MakeControl(int index, string action, UnityAction callback)
        {
            var root = Rect(action + " button", composition, Vector2.zero);
            var rim = HudShapes.RoundedImage(root, index == 2 ? (Color)PixelKit.Cyan : BoardEdge, 11f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Button face", root, 2f, 2f, 2f, 2f), QuietFace, 9f);
            controls[index] = AddClick(rim, callback);
            var actionLabel = Label(BuildUiKit.Fill("Action bounds", root, 6f, 24f, 6f, 3f),
                "Action", action, 24f, PixelKit.Cream, TextAlignmentOptions.Center, 18f);
            var bindingLabel = Label(BuildUiKit.Fill("Binding bounds", root, 6f, 3f, 6f, 33f),
                "Binding", "", 17f, index == 2 ? (Color)PixelKit.Cyan : QuietText, TextAlignmentOptions.Center, 15f);
            StretchLabel(actionLabel);
            StretchLabel(bindingLabel);
            keyLabels[index] = bindingLabel;
            return actionLabel;
        }

        private static Button AddClick(Image hit, UnityAction callback)
        {
            hit.raycastTarget = true;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(1.32f, 1.32f, 1.32f);
            colors.pressedColor = new Color(0.77f, 0.77f, 0.77f);
            button.colors = colors;
            button.onClick.AddListener(callback);
            return button;
        }

        private static void PlaceLeft(TextMeshProUGUI label, float left, float y, float width, float height)
        {
            label.rectTransform.sizeDelta = new Vector2(width, height);
            label.rectTransform.anchoredPosition = new Vector2(left + width * 0.5f, y);
        }

        private static void StretchLabel(TextMeshProUGUI label)
        {
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size) =>
            BuildUiKit.Rect(name, parent, Center, Center, Center, Vector2.zero, size);

        private TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color tint,
            TextAlignmentOptions alignment, float minSize = 0f)
        {
            var label = Rect(name, parent, Vector2.zero).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.color = tint;
            label.fontSize = size;
            if (minSize > 0f)
            {
                label.fontSizeMin = minSize;
                label.fontSizeMax = size;
                label.enableAutoSizing = true;
            }
            label.alignment = alignment;
            label.raycastTarget = false;
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
