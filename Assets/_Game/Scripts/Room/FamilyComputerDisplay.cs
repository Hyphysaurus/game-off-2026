using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>The CRT face and the readable close-up use the same display and match state.</summary>
    internal sealed class FamilyComputerDisplay
    {
        internal const float Width = 640f;
        internal const float Height = 480f;
        private const float CourtHeight = 308f;
        private const float CourtWidth = CourtHeight * FamilyComputerMatch.Width;
        private const float CourtLeft = (Width - CourtWidth) * 0.5f;
        private const float CourtTop = 105f;
        private const int OverlayOrder = 42;
        private const float OverlayReferenceWidth = 960f;
        private const float OverlayReferenceHeight = 720f;
        private const float OverlayFramePadding = 8f;
        private const float OverlayClearance = 48f;
        private const int TrackDashCount = 12;
        private const float TrackDashWidth = 5f;
        private const float TrackDashHeight = 13f;
        private const float CourtEdgeWidth = 2f;
        private const float PixelCarCellWidth = 2f;
        private const float PixelCarCellHeight = 3f;
        private const float NoteWidth = 246f;
        private const float NoteHeight = 154f;
        private const float NoteTop = 180f;
        private const float BallSquashSeconds = 0.14f;
        private const float PaddleSquash = 0.36f;
        private const float WallSquash = 0.28f;
        private static readonly Quaternion PaddleSquashRotation = Quaternion.Euler(0f, 0f, 90f);
        private const string Controls = "W/S or ↑/↓ / stick or D-pad   Move\nEsc / B or Start   Exit";
        private static readonly Color Ink = new Color32(188, 245, 226, 255);
        private static readonly Color Mint = new Color32(93, 245, 181, 255);
        private static readonly Color Amber = new Color32(255, 184, 105, 255);
        private static readonly Color Muted = new Color32(119, 178, 174, 255);
        private static readonly Color Line = new Color32(33, 91, 88, 255);
        private static readonly Color CourtEdge = new Color32(78, 143, 138, 255);
        private static readonly Color TrackOrange = new Color32(222, 113, 50, 255);
        private static readonly Color CarRubber = new Color32(86, 108, 120, 255);
        private static readonly Color CarGlass = new Color32(24, 65, 84, 255);
        private static readonly Color CarLamp = new Color32(255, 245, 191, 255);
        private static readonly Color NotePaper = new Color32(255, 214, 130, 255);
        private static readonly Color NoteInk = new Color32(57, 42, 30, 255);
        private static readonly Color NoteTape = new Color32(252, 235, 184, 255);
        // Side profile points right. The rival uses the same pixels, mirrored toward the court.
        private static readonly string[] PixelCar =
        {
            "...#####....",
            "..#ooo###...",
            ".##oooo###..",
            "###########!",
            "##xx####xx##",
            "..xx....xx.."
        };
        private static readonly Color Face = new Color32(13, 30, 34, 255);
        private static readonly Color Court = new Color32(7, 19, 24, 255);
        private static readonly Color Notice = new Color32(18, 41, 46, 250);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private readonly GameObject root;
        private readonly Text playerScore, rivalScore, status, heading, details, controls, familyBestScore;
        private readonly RectTransform player, rival, ball, card, familyNote;
        private int lastPlayer = -1, lastRival = -1, lastTarget = -1, lastFamilyTarget = -1;
        private string targetText;
        private RectTransform viewport;
        private RectTransform overlayPanel;

        private FamilyComputerDisplay(GameObject root, RectTransform panel)
        {
            this.root = root;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Fill(panel, "Phosphor", 0, 0, Width, Height, Face);
            Fill(panel, "Header rule", 36, 56, 568, 2, Line);
            Label(panel, font, "System", 36, 18, 126, 30, 15, Mint, "FAMILY PC / 01", TextAnchor.MiddleLeft);
            Label(panel, font, "Title", 160, 10, 320, 43, 36, Ink, "PADDLE RALLY");
            Label(panel, font, "Local mode", 480, 18, 124, 30, 15, Muted, "VS COMPUTER", TextAnchor.MiddleRight);
            playerScore = Label(panel, font, "Player score", 63, 66, 156, 32, 24, Mint, "YOU  00", TextAnchor.MiddleLeft);
            rivalScore = Label(panel, font, "Rival score", 419, 66, 158, 32, 24, Amber, "CPU  00", TextAnchor.MiddleRight);
            status = Label(panel, font, "Match target", 219, 68, 200, 30, 17, Muted, "STANDBY");

            Fill(panel, "Court boundary", CourtLeft - CourtEdgeWidth, CourtTop - CourtEdgeWidth,
                CourtWidth + CourtEdgeWidth * 2f, CourtHeight + CourtEdgeWidth * 2f, CourtEdge);
            Fill(panel, "Court", CourtLeft, CourtTop, CourtWidth, CourtHeight, Court);
            for (int i = 0; i < TrackDashCount; i++)
                Fill(panel, "Orange track stripe", (Width - TrackDashWidth) * 0.5f,
                    CourtTop + (i + 0.5f) * CourtHeight / TrackDashCount - TrackDashHeight * 0.5f,
                    TrackDashWidth, TrackDashHeight, TrackOrange);
            player = CreatePaddle(panel, "Player", Mint, true);
            rival = CreatePaddle(panel, "CPU", Amber, false);
            float ballSize = FamilyComputerMatch.BallRadius * 2f * CourtHeight;
            ball = Fill(panel, "Ball", 0, 0, ballSize, ballSize, Ink);
            ball.pivot = Center;
            card = Fill(panel, "Message", 138, 190, 364, 132, Notice);
            Fill(card, "Accent", 0, 0, 364, 2, Mint);
            heading = Label(card, font, "Message heading", 8, 14, 348, 49, 34, Ink, "");
            details = Label(card, font, "Message detail", 8, 61, 348, 53, 19, Ink, "");

            float noteLeft = (Width - NoteWidth) * 0.5f;
            familyNote = Rect(panel, "Family rival sticky note", noteLeft, NoteTop, NoteWidth, NoteHeight);
            Fill(familyNote, "Paper shadow", 4, 5, NoteWidth, NoteHeight, Court);
            Fill(familyNote, "Paper", 0, 0, NoteWidth, NoteHeight, NotePaper);
            Fill(familyNote, "Tape", 90, -7, 66, 16, NoteTape);
            Label(familyNote, font, "Note header", 0, 21, NoteWidth, 27, 19, NoteInk, "FAMILY BEST");
            familyBestScore = Label(familyNote, font, "Target score", 0, 48, NoteWidth, 48, 39, NoteInk, "");
            Label(familyNote, font, "Rival challenge", 0, 102, NoteWidth, 36, 18, NoteInk, "Can you match it?");
            familyNote.gameObject.SetActive(false);
            controls = Label(panel, font, "Controls", 32, 419, 576, 52, 18, Ink, "");
        }

        internal static FamilyComputerDisplay World(Transform anchor)
        {
            Canvas canvas = CreateCanvas(anchor, "Paddle Rally CRT");
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform panel = (RectTransform)canvas.transform;
            panel.sizeDelta = new Vector2(Width, Height);
            return new FamilyComputerDisplay(canvas.gameObject, panel);
        }

        internal static FamilyComputerDisplay Overlay(Transform parent)
        {
            Canvas canvas = CreateCanvas(parent, "Paddle Rally Close-up");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OverlayOrder;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(OverlayReferenceWidth, OverlayReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform viewport = Rect(canvas.transform, "Player viewport", 0, 0, 0, 0);
            var curtain = viewport.gameObject.AddComponent<Image>();
            curtain.color = new Color32(4, 12, 18, 208);
            curtain.raycastTarget = false;
            var panel = Rect(viewport, "CRT", 0, 0, Width, Height);
            panel.anchorMin = panel.anchorMax = panel.pivot = Center;
            panel.anchoredPosition = Vector2.zero;
            Fill(panel, "Frame", -OverlayFramePadding, -OverlayFramePadding, Width + OverlayFramePadding * 2f,
                Height + OverlayFramePadding * 2f, Line);
            return new FamilyComputerDisplay(canvas.gameObject, panel) { viewport = viewport, overlayPanel = panel };
        }

        internal void SetViewport(UnityEngine.Rect area)
        {
            viewport.anchorMin = area.min;
            viewport.anchorMax = area.max;
            viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            float fitX = area.width * OverlayReferenceWidth / (Width + OverlayClearance);
            float fitY = area.height * OverlayReferenceHeight / (Height + OverlayClearance);
            overlayPanel.localScale = Vector3.one * Mathf.Min(1f, fitX, fitY);
        }

        internal void Standby(bool canPlay, FamilyComputerMatch match)
        {
            playerScore.gameObject.SetActive(false);
            rivalScore.gameObject.SetActive(false);
            Paddles(0.5f, 0.5f, match.PaddleHeight);
            ResetBallSquash();
            ball.gameObject.SetActive(false);
            status.text = "STANDBY";
            card.gameObject.SetActive(false);
            if (lastFamilyTarget != match.Target)
            {
                lastFamilyTarget = match.Target;
                // Authored family benchmark, not a record of the current player's results.
                familyBestScore.text = $"{lastFamilyTarget}–0";
            }
            familyNote.gameObject.SetActive(true);
            controls.text = canPlay ? "USE THE DESK TO PLAY   /   LOCAL MATCHES ONLY" : "FAMILY COMPUTER   /   LOCAL ARCADE";
        }

        internal void Attract(FamilyComputerMatch match)
        {
            Game(match);
            ball.gameObject.SetActive(false);
            status.text = targetText;
            Message("READY TO PLAY?", "Enter / A   Start match", true);
        }

        internal void Game(FamilyComputerMatch match)
        {
            if (familyNote.gameObject.activeSelf) familyNote.gameObject.SetActive(false);
            if (!playerScore.gameObject.activeSelf) playerScore.gameObject.SetActive(true);
            if (!rivalScore.gameObject.activeSelf) rivalScore.gameObject.SetActive(true);
            Scores(match.PlayerScore, match.RivalScore);
            Paddles(match.Player, match.Rival, match.PaddleHeight);
            ball.anchoredPosition = Point(match.Ball.x, match.Ball.y);
            if (match.ServeTime > 0f || match.Finished) ResetBallSquash();
            ball.gameObject.SetActive(!match.Finished);
            if (lastTarget != match.Target)
            {
                lastTarget = match.Target;
                targetText = "FIRST TO " + lastTarget;
            }
            string target = match.ServeTime > 0f && !match.Finished ? "GET READY" : targetText;
            if (status.text != target) status.text = target;
            if (controls.text != Controls) controls.text = Controls;
            if (match.Finished)
                Message(match.PlayerScore >= match.Target ? "YOU WIN!" : "CPU WINS", "Enter / A   Retry", true);
            else if (card.gameObject.activeSelf) card.gameObject.SetActive(false);
        }

        internal void Bounce(FamilyComputerMatch.Contact contact)
        {
            bool paddle = contact == FamilyComputerMatch.Contact.Paddle;
            // Rotate the square to point the shared squash's local Y along the contact normal.
            ball.localRotation = paddle ? PaddleSquashRotation : Quaternion.identity;
            Squash.Hit(ball, paddle ? PaddleSquash : WallSquash, BallSquashSeconds);
        }

        internal void Show(bool visible)
        {
            if (!visible) ResetBallSquash();
            root.SetActive(visible);
        }

        private void ResetBallSquash()
        {
            if (ball.TryGetComponent(out Squash squash)) squash.enabled = false;
            ball.localRotation = Quaternion.identity;
        }

        internal void Destroy() { if (root != null) Object.Destroy(root); }

        private void Scores(int you, int cpu)
        {
            if (you != lastPlayer) { lastPlayer = you; playerScore.text = $"YOU  {you:00}"; }
            if (cpu != lastRival) { lastRival = cpu; rivalScore.text = $"CPU  {cpu:00}"; }
        }

        private static RectTransform CreatePaddle(RectTransform panel, string name, Color color, bool left)
        {
            // The solid bar is the collision face. The car rides behind it, away from incoming balls.
            RectTransform bar = Fill(panel, name + " paddle", 0, 0, FamilyComputerMatch.PaddleWidth * CourtHeight, 0, color);
            int columns = PixelCar[0].Length;
            float carWidth = columns * PixelCarCellWidth;
            float carHeight = PixelCar.Length * PixelCarCellHeight;
            RectTransform car = Rect(bar, name + " pixel car", 0, 0, carWidth, carHeight);
            car.anchorMin = car.anchorMax = new Vector2(left ? 0f : 1f, 0.5f);
            car.anchoredPosition = new Vector2(left ? -carWidth : 0f, carHeight * 0.5f);
            for (int y = 0; y < PixelCar.Length; y++)
            {
                string row = PixelCar[y];
                for (int x = 0; x < columns;)
                {
                    char pixel = row[x];
                    int end = x + 1;
                    while (end < columns && row[end] == pixel) end++;
                    if (pixel != '.')
                    {
                        Color ink = pixel == 'x' ? CarRubber : pixel == 'o' ? CarGlass : pixel == '!' ? CarLamp : color;
                        Fill(car, "Pixel run", (left ? x : columns - end) * PixelCarCellWidth, y * PixelCarCellHeight,
                            (end - x) * PixelCarCellWidth, PixelCarCellHeight, ink);
                    }
                    x = end;
                }
            }
            return bar;
        }

        private void Paddles(float left, float right, float height)
        {
            Paddle(player, FamilyComputerMatch.LeftX, left, height);
            Paddle(rival, FamilyComputerMatch.RightX, right, height);
        }

        private static void Paddle(RectTransform rect, float x, float y, float height)
        {
            Vector2 size = new Vector2(FamilyComputerMatch.PaddleWidth * CourtHeight, height * CourtHeight);
            rect.sizeDelta = size;
            rect.anchoredPosition = Point(x, y) + new Vector2(-size.x * 0.5f, size.y * 0.5f);
        }

        private static Vector2 Point(float x, float y) => new Vector2(CourtLeft + x * CourtHeight, -CourtTop - (1f - y) * CourtHeight);

        private void Message(string title, string info, bool show)
        {
            heading.text = title;
            details.text = info;
            card.gameObject.SetActive(show);
        }

        private static Canvas CreateCanvas(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go.GetComponent<Canvas>();
        }

        private static RectTransform Rect(Transform parent, string name, float x, float top, float width, float height)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = TopLeft;
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static RectTransform Fill(Transform parent, string name, float x, float top, float width, float height, Color color)
        {
            var rect = Rect(parent, name, x, top, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static Text Label(Transform parent, Font font, string name, float x, float top, float width, float height,
            int size, Color color, string text, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Rect(parent, name, x, top, width, height).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.text = text;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }
    }
}
