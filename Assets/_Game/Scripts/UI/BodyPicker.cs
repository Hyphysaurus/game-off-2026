using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// "Who are you?" (D-0325, his "at VERY first start, lets allow players to choose between male or female"): shown
    /// once, at the first New Game of this PC (no choice kept yet), before the opening. The bodies are PlayerBodySettings'
    /// (their names as written there); left / right (A / D, arrows, stick, d-pad) moves, Enter / Space / pad A or a click
    /// picks. The pick goes to PlayerOptions.Body (Options can change it later) and is kept as made, so it is not asked
    /// again. Its own overlay over the title, in the pixel look; runs on unscaled time (the title holds time at 0).
    /// </summary>
    public sealed class BodyPicker : MonoBehaviour
    {
        private const string ChosenKey = "opt.bodyChosen";
        private const string Title = "Who are you?";

        private static BodyPicker _open;
        private Action<int> _picked;
        private TextMeshProUGUI[] _cards;
        private Image[] _plates;
        private int _at, _count;
        private float _openedAt;

        /// <summary>True when the choice has not been made on this PC and there is more than one body to choose.</summary>
        public static bool NeedsChoice => !PlayerPrefs.HasKey(ChosenKey) && PlayerBody.Count > 1;

        /// <summary>True while the picker is up.</summary>
        public static bool IsOpen => _open != null;

        /// <summary>Shows the picker; <paramref name="picked"/> gets the body's index once one is chosen.</summary>
        public static void Show(Action<int> picked)
        {
            if (_open != null) return;
            var go = new GameObject("Body Picker (D-0325)");
            _open = go.AddComponent<BodyPicker>();
            _open._picked = picked;
            _open.Build();
        }

        private void Build()
        {
            _count = Mathf.Max(1, PlayerBody.Count);
            _at = Mathf.Clamp(PlayerOptions.Body, 0, _count - 1);
            _openedAt = Time.unscaledTime;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Image shade = Panel("Shade", transform, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.1f, 0.82f));
            var sr = shade.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;

            Words("Title", transform, new Vector2(0f, 200f), new Vector2(1200f, 120f), 84f, Title, new Color(1f, 0.86f, 0.45f));
            _cards = new TextMeshProUGUI[_count];
            _plates = new Image[_count];
            float gap = 460f, x0 = -gap * (_count - 1) * 0.5f;
            for (int i = 0; i < _count; i++)
            {
                int index = i;
                Image plate = Panel("Card " + i, transform, new Vector2(x0 + gap * i, -40f), new Vector2(380f, 220f), new Color(0.24f, 0.1f, 0.42f, 1f));
                var button = plate.gameObject.AddComponent<Button>();
                button.onClick.AddListener(() => Pick(index));
                _plates[i] = plate;
                _cards[i] = Words("Name", plate.transform, Vector2.zero, new Vector2(360f, 200f), 64f, PlayerBody.NameOf(i), Color.white);
            }
            Words("Hint", transform, new Vector2(0f, -260f), new Vector2(1400f, 60f), 32f, "← → choose     Enter / A pick", new Color(0.8f, 0.8f, 0.9f));
            Show();
        }

        private void Update()
        {
            if (Time.unscaledTime - _openedAt < 0.25f) return;   // the press that opened it does not pick
            Keyboard k = Keyboard.current;
            Gamepad p = Gamepad.current;
            bool left = (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (p != null && (p.dpad.left.wasPressedThisFrame || p.leftStick.left.wasPressedThisFrame));
            bool right = (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (p != null && (p.dpad.right.wasPressedThisFrame || p.leftStick.right.wasPressedThisFrame));
            bool pick = (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) || (p != null && p.buttonSouth.wasPressedThisFrame);
            if (left) { _at = (_at - 1 + _count) % _count; UiAudio.Play(UiAudio.Kind.Move); Show(); }
            if (right) { _at = (_at + 1) % _count; UiAudio.Play(UiAudio.Kind.Move); Show(); }
            if (pick) Pick(_at);
            // the chosen card breathes
            float s = 1.06f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < _count; i++) _plates[i].transform.localScale = Vector3.one * (i == _at ? s : 0.94f);
        }

        private void Show()
        {
            for (int i = 0; i < _count; i++)
            {
                bool on = i == _at;
                _plates[i].color = on ? new Color(0.98f, 0.36f, 0.66f, 1f) : new Color(0.24f, 0.1f, 0.42f, 1f);
                _cards[i].color = on ? Color.white : new Color(0.75f, 0.7f, 0.85f);
            }
        }

        private void Pick(int index)
        {
            if (_open != this) return;
            PlayerPrefs.SetInt(ChosenKey, 1);
            PlayerPrefs.Save();
            UiAudio.Play(UiAudio.Kind.Confirm);
            _open = null;
            Action<int> picked = _picked;
            Destroy(gameObject);
            picked?.Invoke(index);
        }

        private static Image Panel(string name, Transform parent, Vector2 at, Vector2 size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = colour;
            return img;
        }

        private static TextMeshProUGUI Words(string name, Transform parent, Vector2 at, Vector2 size, float fontSize, string text, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = PixelKit.Regular;
            if (font != null) t.font = font;
            t.text = text; t.fontSize = fontSize; t.color = colour;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }
    }
}
