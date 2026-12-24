using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>Shows a persistent deploy cue only while an eligible toy is falling through the hallway sprint gap.
    /// THE PIXEL LOOK (D-0299, PixelKit > Pixel On): the cue is the key prompt footer's twin, a little over it: the jump
    /// key's glyph (a cream key cap when there is none, the pad's A) and short words in bold capitals on the footer's dark
    /// pixel panel ("SPACE  PAPER PLANE"; "let go, press again" while the jump is still held). It pops in and breathes
    /// gently while it shows. Words and height on Resources/UiPolish. Without the pixel look: the old plain bar.</summary>
    internal sealed class GliderDeployHud : MonoBehaviour
    {
        private const int SortingOrder = 37;
        private const float BottomOffset = 150f, Width = 560f, Height = 48f, FontSize = 24f;

        private Glider _glider;
        private PlayerInput _input;
        private GameObject _canvas;
        private TextMeshProUGUI _label;
        private string _shownBinding;
        private bool _shownHeld;
        // The pixel look (D-0299): its panel, its key row, and when it last came up.
        private RectTransform _panel;
        private PixelKit.KeyRow _row;
        private float _poppedAt;
        private const float PopSeconds = 0.18f, PopSwell = 0.14f, BreathsPerSecond = 1.4f;

        private void Awake()
        {
            _glider = GetComponent<Glider>();
            _input = GetComponent<PlayerMotor>().Controls;
        }

        private void OnDisable() => Hide();

        private void LateUpdate()
        {
            if (_input == null || !_input.isActiveAndEnabled || _glider == null || !_glider.CanShowDeployPrompt
                || KeyHelp.IsOpen || DebugConsole.IsOpen || StickerChart.IsOpen || GameFlow.ShowingCard)
            {
                Hide();
                return;
            }

            bool chute = _glider.OpensParachute, jumpHeld = !chute && _input.JumpHeld;   // no plane yet: the parachute's own button (D-0579)
            InputControl control = Find(chute ? _input.DropAction : _input.JumpAction, jumpHeld);
            if (control == null) { Hide(); return; }
            string binding = NameOf(control);
            bool held = IsHeldJump(control, jumpHeld);
            if (_canvas == null) Build();
            bool appearing = !_canvas.activeSelf;
            if (appearing) _canvas.SetActive(true);   // first: the row's new words are made awake, so they can be measured
            if (binding != _shownBinding || held != _shownHeld)
            {
                _shownBinding = binding;
                _shownHeld = held;
                if (_row != null) Write(binding, held);
                else _label.text = held ? $"PAPER PLANE — Release {binding}, then press again" : $"PAPER PLANE — Press {binding}";
            }
            if (appearing) _poppedAt = Time.unscaledTime;
            if (_panel != null) Pulse();
        }

        /// <summary>The pixel cue's words: the key, two spaces, the words (the footer's own form), laid out and centred.</summary>
        private void Write(string binding, bool held)
        {
            UiPolishSettings s = UiPolishSettings.Load();
            string words = held ? s.planeHeldWords : _glider.OpensParachute ? s.chuteWords : s.planeWords;
            _row.Prompt(string.IsNullOrEmpty(binding) ? words : binding + "  " + words);
            _panel.sizeDelta = new Vector2(Mathf.Round(_row.Width + 40f), PixelKit.Glyph + 24f);
            _row.Root.anchoredPosition = new Vector2(-Mathf.Round(_row.Width * 0.5f), 0f);
            _poppedAt = Time.unscaledTime;   // new words pop again
        }

        /// <summary>The pop as it comes up (or its words change), then a slow breath.</summary>
        private void Pulse()
        {
            UiPolishSettings s = UiPolishSettings.Load();
            float t = Time.unscaledTime - _poppedAt;
            float swell = t < PopSeconds ? 1f + PopSwell * (1f - t / PopSeconds)
                : 1f + s.planeBreath * 0.5f * (1f - Mathf.Cos((t - PopSeconds) * BreathsPerSecond * Mathf.PI * 2f));
            _panel.localScale = new Vector3(swell, swell, 1f);
            var at = new Vector2(0f, s.planeBottom);
            if (_panel.anchoredPosition != at) _panel.anchoredPosition = at;
        }

        /// <summary>The jump key of the device used last, and whether it is still held from the jump before (AirborneHud, D-0571).</summary>
        internal string JumpKey(out bool held)
        {
            held = false;
            if (_input == null || !_input.isActiveAndEnabled) return "";
            bool down = _input.JumpHeld;
            InputControl control = Find(_input.JumpAction, down);
            if (control == null) return "";
            held = IsHeldJump(control, down);
            return NameOf(control);
        }

        /// <summary>The parachute's button on the device used last (D-0579).</summary>
        internal string ChuteKey()
        {
            InputControl control = _input != null && _input.isActiveAndEnabled ? Find(_input.DropAction, false) : null;
            return control != null ? NameOf(control) : "";
        }

        /// <summary>The key as it is printed on it. A pad Unity knows no names for says "Button South": the game's other prompts call that one A.</summary>
        private static string NameOf(InputControl control) =>
            control.device is Gamepad pad && control == pad.buttonSouth && control.displayName == "Button South" ? "A" :
            control.device is Gamepad pad2 && control == pad2.buttonEast && control.displayName == "Button East" ? "B" : control.displayName;

        private InputControl Find(InputAction action, bool jumpHeld)
        {
            // Use this player's cloned action so device pairing and runtime binding overrides are honored.
            if (action == null) return null;

            InputControl best = null;
            double latest = double.NegativeInfinity;
            bool bestHeld = false;
            var controls = action.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                InputControl control = controls[i];
                if (!DrivesPlayer(control.device)) continue;
                bool held = IsHeldJump(control, jumpHeld);
                if (bestHeld && !held) continue;
                double used = control.device.lastUpdateTime;
                if (control.device is Keyboard && Mouse.current != null && DrivesPlayer(Mouse.current))
                    used = System.Math.Max(used, Mouse.current.lastUpdateTime);
                if (best != null && held == bestHeld && used <= latest) continue;
                best = control;
                latest = used;
                bestHeld = held;
            }
            return best;
        }

        private static bool IsHeldJump(InputControl control, bool jumpHeld) => jumpHeld && control is ButtonControl button && button.isPressed;
        private bool DrivesPlayer(InputDevice device) => _input.Paired == null || System.Array.IndexOf(_input.Paired, device) >= 0;

        private void Hide()
        {
            if (_canvas != null && _canvas.activeSelf) _canvas.SetActive(false);
        }

        private void Build()
        {
            if (PixelKit.On) { BuildPixel(); return; }
            _canvas = new GameObject("Glider Deploy Prompt", typeof(RectTransform));
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _canvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = BuildUiKit.HudMatch;
            var anchor = new Vector2(0.5f, 0f);
            var panel = BuildUiKit.Rect("Deploy", _canvas.transform, anchor, anchor, anchor, new Vector2(0f, BottomOffset), new Vector2(Width, Height));
            BuildUiKit.Panel(panel, BuildUiKit.PanelColor).raycastTarget = false;
            _label = BuildUiKit.Label(panel, "", FontSize);
            _label.richText = false;
        }

        /// <summary>The pixel cue (D-0299): its own canvas under the player (as the old bar's), the footer's panel and a
        /// key row in it, bottom middle.</summary>
        private void BuildPixel()
        {
            _canvas = new GameObject("Glider Deploy Prompt", typeof(RectTransform));
            _canvas.transform.SetParent(transform, false);
            PixelKit.MakeCanvas(_canvas, SortingOrder);
            var bottom = new Vector2(0.5f, 0f);
            _panel = BuildUiKit.Rect("Deploy", _canvas.transform, bottom, bottom, bottom, new Vector2(0f, UiPolishSettings.Load().planeBottom), new Vector2(100f, PixelKit.Glyph + 24f));
            PixelKit.Panel(_panel, PixelKit.Frame.Footer);
            _row = new PixelKit.KeyRow(_panel, "Keys", PixelKit.Body, PixelKit.Cream);
            _canvas.SetActive(false);
        }
    }
}
