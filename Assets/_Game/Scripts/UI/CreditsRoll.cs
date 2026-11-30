using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The credits (30 Nov): the words of Resources/Credits.txt (TextMesh Pro rich text: edit them there) rolling up a dark
    /// screen over everything else. Two ways in: the ending (GameFlow raises it a few seconds after the end card comes
    /// up; it closes itself once the words have rolled by) and the Options page (MenuOptions' Credits slab: it rolls
    /// round until closed). Esc, Backspace, pad B or Start, or a click closes it; holding Space, pad A or Down rolls it
    /// faster, Up rolls it back. Runs on unscaled time (the menus hold time still). While it is up, and for the frame it
    /// closes on, <see cref="Blocking"/> is true: the menus and the end card take no presses then, so the press that
    /// closes it does nothing else.
    /// </summary>
    public sealed class CreditsRoll : MonoBehaviour
    {
        public const string TextPath = "Credits";       // Resources/Credits.txt
        private const float Wide = 1300f, Speed = 70f, FastSpeed = 420f, LetterSize = 34f, Margin = 120f;

        private static CreditsRoll _open;
        private static int _closedFrame = -1;

        private RectTransform _words, _view;
        private float _height, _viewHeight;
        private bool _once;
        private int _openedFrame;
        private System.Action _closed;

        /// <summary>True while the credits are up, and on the frame they closed.</summary>
        public static bool Blocking => _open != null || Time.frameCount == _closedFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _open = null; _closedFrame = -1; }

        /// <summary>Raises the credits. <paramref name="once"/>: they close themselves when the words have rolled by (the
        /// ending); else they roll round until closed (Options). <paramref name="closed"/> is called when they go. Asked
        /// while up: nothing new. False when Resources/Credits.txt is missing.</summary>
        public static bool Show(bool once, System.Action closed = null)
        {
            if (_open != null) return true;
            var text = Resources.Load<TextAsset>(TextPath);
            if (text == null) { Debug.LogWarning("CreditsRoll: no Resources/" + TextPath + ".txt"); return false; }
            var root = new GameObject("Credits Roll", typeof(RectTransform));
            var roll = root.AddComponent<CreditsRoll>();
            roll.Build(text.text, once, closed);
            _open = roll;
            return true;
        }

        private void Build(string words, bool once, System.Action closed)
        {
            _once = once; _closed = closed; _openedFrame = Time.frameCount;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;                      // over the HUD, the cards and the menus
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;                  // 1080 high whatever the shape: the roll's speed is the same on every screen
            gameObject.AddComponent<GraphicRaycaster>();     // takes the clicks, so nothing under it is pressed

            var back = Child("Backdrop", transform);
            Stretch(back);
            var shade = back.gameObject.AddComponent<Image>();
            shade.color = new Color(0.086f, 0.059f, 0.125f, 0.94f);   // the page's dark plum (#160f20)

            var view = Child("View", transform);
            Stretch(view);
            view.offsetMin = new Vector2(0f, 70f); view.offsetMax = new Vector2(0f, -40f);
            view.gameObject.AddComponent<RectMask2D>();

            _words = Child("Words", view);
            _words.anchorMin = _words.anchorMax = new Vector2(0.5f, 0f);
            _words.pivot = new Vector2(0.5f, 1f);
            var tmp = _words.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = words.Replace("\r", "");
            tmp.fontSize = LetterSize;
            tmp.color = new Color(1f, 0.957f, 0.875f);       // cream (#fff4df)
            tmp.alignment = TextAlignmentOptions.Top;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            _height = tmp.GetPreferredValues(tmp.text, Wide, 0f).y;
            _words.sizeDelta = new Vector2(Wide, _height);
            Canvas.ForceUpdateCanvases();
            _view = view;
            _viewHeight = view.rect.height;   // may be 0 until the canvas is sized: measured again in Update
            _words.anchoredPosition = new Vector2(0f, -Margin);   // the first line comes up from under the view's foot

            var hint = Child("Hint", transform);
            hint.anchorMin = hint.anchorMax = hint.pivot = new Vector2(0.5f, 0f);
            hint.anchoredPosition = new Vector2(0f, 22f); hint.sizeDelta = new Vector2(1600f, 40f);
            var hintText = hint.gameObject.AddComponent<TextMeshProUGUI>();
            hintText.text = "Esc / B: back   ·   hold Space or Down: faster   ·   Up: back up";
            hintText.fontSize = 24f; hintText.alignment = TextAlignmentOptions.Center;
            hintText.color = new Color(0.557f, 0.949f, 0.937f, 0.85f);   // cyan (#8ef2ef)
            hintText.raycastTarget = false;
        }

        private void Update()
        {
            Keyboard k = Keyboard.current; Gamepad pad = Gamepad.current; Mouse mouse = Mouse.current;
            bool close = (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame))
                      || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                      || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame));
            if (close && Time.frameCount > _openedFrame) { Close(); return; }   // not the press that raised it

            bool fast = (k != null && (k.spaceKey.isPressed || k.downArrowKey.isPressed || k.sKey.isPressed)) || (pad != null && (pad.buttonSouth.isPressed || pad.leftStick.ReadValue().y < -0.5f || pad.dpad.down.isPressed));
            bool backUp = (k != null && (k.upArrowKey.isPressed || k.wKey.isPressed)) || (pad != null && (pad.leftStick.ReadValue().y > 0.5f || pad.dpad.up.isPressed));
            if (_view != null && _view.rect.height > 1f) _viewHeight = _view.rect.height;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float y = _words.anchoredPosition.y + (backUp ? -FastSpeed : fast ? FastSpeed : Speed) * dt;
            float gone = Mathf.Max(_viewHeight, 600f) + _height + Margin;     // the last line has left the view's top
            if (y > gone)
            {
                if (_once) { Close(); return; }
                y = -Margin;                                  // round again
            }
            _words.anchoredPosition = new Vector2(0f, Mathf.Max(-Margin, y));
        }

        private void Close()
        {
            if (_open == this) _open = null;
            _closedFrame = Time.frameCount;
            UiAudio.Play(UiAudio.Kind.Back);
            System.Action closed = _closed;
            _closed = null;
            Destroy(gameObject);
            closed?.Invoke();
        }

        private void OnDestroy()
        {
            if (_open == this) { _open = null; _closedFrame = Time.frameCount; }   // a scene change took it
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false);
            return t;
        }

        private static void Stretch(RectTransform t)
        {
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero;
        }
    }
}
