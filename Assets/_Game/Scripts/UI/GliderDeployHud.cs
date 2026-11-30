using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>Shows a persistent deploy cue only while an eligible toy is falling through the hallway sprint gap.</summary>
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

            bool jumpHeld = _input.JumpHeld;
            InputControl control = FindJumpControl(jumpHeld);
            if (control == null) { Hide(); return; }
            string binding = control.displayName;
            bool held = IsHeldJump(control, jumpHeld);
            if (_canvas == null) Build();
            if (binding != _shownBinding || held != _shownHeld)
            {
                _label.text = held ? $"PAPER PLANE — Release {binding}, then press again" : $"PAPER PLANE — Press {binding}";
                _shownBinding = binding;
                _shownHeld = held;
            }
            if (!_canvas.activeSelf) _canvas.SetActive(true);
        }

        private InputControl FindJumpControl(bool jumpHeld)
        {
            // Use this player's cloned action so device pairing and runtime binding overrides are honored.
            var jump = _input.JumpAction;
            if (jump == null) return null;

            InputControl best = null;
            double latest = double.NegativeInfinity;
            bool bestHeld = false;
            var controls = jump.controls;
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
    }
}
