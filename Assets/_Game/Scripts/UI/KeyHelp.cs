using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// H or F1 (or the pad's View/Select) shows every key, by situation: on foot, driving, first person, Build Mode, and the dev
    /// keys in the editor and dev builds. The player's actions (move, jump, E...) are read from the project's input
    /// actions, so a rebind shows here; keys that scripts read directly (the F-keys, Build Mode's, the garage's) are
    /// written below and must be kept in step when one changes. Build Mode keeps its own H sheet. A small "H  Keys" hint
    /// shows for a few seconds after each scene loads. Made by code at start, lives across scenes.
    /// </summary>
    public sealed class KeyHelp : MonoBehaviour
    {
        private const string KeyColour = "#8FE3FF", PadColour = "#7F8C99";
        private const float HintSeconds = 6f;

        private GameObject _sheet;
        private TextMeshProUGUI[] _columns;
        private CanvasGroup _hint;
        private float _hintUntil;
        private bool _open;
        private const int Sorting = 60;
        private static KeyHelp _live;
        private Canvas _canvas;
        private bool _over;   // it lies over the toy box (its Keys): only there it is read while the box has the hands

        /// <summary>The sheet is up (PauseMenu leaves Esc to close it).</summary>
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<KeyHelp>() != null) return;
            var go = new GameObject("KeyHelp");
            DontDestroyOnLoad(go);
            go.AddComponent<KeyHelp>();
        }

        private void Awake()
        {
            _live = this;
            BuildCanvas();
            _hintUntil = Time.unscaledTime + HintSeconds;
        }

        private void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
        private void OnSceneLoaded(Scene s, LoadSceneMode m) { _hintUntil = Time.unscaledTime + HintSeconds; }

        private void Update()
        {
            if (PauseMenu.FoldoutOwnsInput && !_over) return;
            bool build = GameMode.Current == GameMode.Mode.Build;   // Build Mode's H is its own sheet
            var k = Keyboard.current; var pad = Gamepad.current;
            var focus = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
            bool typing = focus != null && focus.GetComponent<TMPro.TMP_InputField>() != null && focus.GetComponent<TMPro.TMP_InputField>().isFocused;   // a name box (D-0118)
            if (!DebugConsole.IsOpen && !build && !typing)
            {
                bool toggle = (k != null && (k.hKey.wasPressedThisFrame || k.f1Key.wasPressedThisFrame)) || ViewAsks(pad);
                if (toggle) SetOpen(!_open);
                else if (_open && ((k != null && k.escapeKey.wasPressedThisFrame) || (_over && LetGo(k, pad)))) SetOpen(false);
            }
            if (_open && build) SetOpen(false);
            if (_hint != null) _hint.alpha = _open ? 0f : Mathf.Clamp01((_hintUntil - Time.unscaledTime) / 1.5f);
        }

        /// <summary>The pad's View button. In play a tap on it is the toy box (D-0576): there this sheet takes a longer press.</summary>
        private bool ViewAsks(Gamepad pad)
        {
            if (pad == null) return false;
            if (pad.selectButton.wasPressedThisFrame)
            {
                _viewAt = Time.unscaledTime;
                if (_open || !PauseMenu.BoxTakesView) { _viewAt = -1f; return true; }
            }
            if (!pad.selectButton.isPressed) _viewAt = -1f;
            if (_viewAt < 0f || Time.unscaledTime - _viewAt < PauseMenu.ViewHold) return false;
            _viewAt = -1f;
            return true;
        }
        private float _viewAt = -1f;

        /// <summary>The sheet over the toy box (D-0612): Esc, B, Start, Enter or a click shuts it, and the box is there again.</summary>
        internal static void OpenOver(int sorting)
        {
            if (_live == null || _live._open) return;
            _live._over = true; _live._overFrame = Time.frameCount;
            _live._canvas.sortingOrder = sorting;
            _live.SetOpen(true);
        }
        private int _overFrame;

        // Not the press that opened it: the box reads its hands earlier in the same frame.
        private bool LetGo(Keyboard k, Gamepad pad) => Time.frameCount != _overFrame
            && ((k != null && (k.enterKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame)) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)));

        private void SetOpen(bool open)
        {
            if (!open && _over) { _over = false; _canvas.sortingOrder = Sorting; }
            _open = open; IsOpen = open;
            if (open) Fill();
            _sheet.SetActive(open);
            if (open) _hintUntil = 0f;
        }

        // ---------- the sheet ----------

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("KeyHelpCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = _canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = Sorting;
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;

            var hintRt = BuildUiKit.Rect("Hint", canvasGo.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(24f, 20f), new Vector2(220f, 40f));
            BuildUiKit.Panel(hintRt, new Color(0f, 0f, 0f, 0.45f));
            BuildUiKit.Label(hintRt, "<color=" + KeyColour + ">H</color>  Keys", 22);
            _hint = hintRt.gameObject.AddComponent<CanvasGroup>();
            _hint.blocksRaycasts = false; _hint.interactable = false;

            var panel = BuildUiKit.Rect("Sheet", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1840f, 960f));
            BuildUiKit.Panel(panel, BuildUiKit.PanelColor).raycastTarget = false;
            _sheet = panel.gameObject;
            var title = BuildUiKit.Rect("Title", panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(-48f, 50f));
            BuildUiKit.Label(title, "<b>KEYS</b>   <size=20><color=" + PadColour + ">pad buttons in grey  ·  H or Esc closes</color></size>", 34, TextAlignmentOptions.MidlineLeft);

            const int count = 5;
            const float left = 24f, top = 84f, gap = 22f;
            float width = (1840f - left * 2f - gap * (count - 1)) / count;
            _columns = new TextMeshProUGUI[count];
            for (int i = 0; i < count; i++)
            {
                var col = BuildUiKit.Rect("Column" + i, panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left + i * (width + gap), -top), new Vector2(width, 960f - top - 24f));
                var t = BuildUiKit.Label(col, "", 17, TextAlignmentOptions.TopLeft);
                t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Truncate;
                t.lineSpacing = 6f;
                _columns[i] = t;
            }
            _sheet.SetActive(false);
        }

        private void Fill()
        {
            var map = PlayerMap();
            string Kb(string action) => Keys(map, action, false);
            string Pad(string action) => Keys(map, action, true);
            var sb = new StringBuilder();

            Header(sb, "ON FOOT");
            Line(sb, Kb("Move"), "Move", Pad("Move"));
            Line(sb, Kb("Look"), "Look around", Pad("Look"));
            Line(sb, Kb("Jump"), "Jump (hold for higher)", Pad("Jump"));
            Line(sb, Kb("Jump") + " in the air, by a wall", "Wall kick: off the wall, away and up", Pad("Jump"));   // D-0350
            Line(sb, Kb("Jump") + " in the air", "Glide on the paper plane, while you have one", Pad("Jump"));
            Line(sb, Kb("Holster") + " in the air", ItemSlotSettings.Load().mustEquip ? "Parachute, as a toy, when it is in your slot: open it, let go of it" : "Parachute, as a toy: open it, let go of it (opens by itself before a fall that breaks you)", Pad("Holster"));   // D-0579, D-0623
            if (ItemSlotSettings.Load().mustEquip) Line(sb, "B", "Swap what is in your slot: parachute or grappling hook", "D-pad down (hold)");   // D-0610
            Line(sb, Kb("Sprint"), "Run (on a pad, click once: you run until you stop)", Pad("Sprint"));
            Line(sb, Kb("Interact"), "Use, pick up, get in, shift at a core", Pad("Interact"));
            Line(sb, Kb("Shift"), "Shift size with a charge (cores refill it); no growing in toy-sized places", Pad("Shift"));   // D-0366
            Line(sb, "L", "Flashlight on / off (light wakes cores and scares monsters)");
            Line(sb, Kb("Attack"), "Fire, use what you hold; punch with empty hands", Pad("Attack"));
            Line(sb, Kb("Aim"), "Aim a drawn weapon; kick with empty hands", Pad("Aim"));
            Line(sb, Kb("Crouch"), "Crouch (hold)", Pad("Crouch"));
            Line(sb, Kb("Dodge"), "Dodge roll", Pad("Dodge"));
            Line(sb, Kb("Block"), "Block (hold)", Pad("Block"));
            Line(sb, Kb("Block") + " in the air", "Grappling hook, when it is in your slot: onto a ledge, or a swing from a wall", Pad("Block"));   // D-0572
            Line(sb, Kb("Sprint") + " / " + Kb("Crouch"), "While swinging, hold to climb / descend", Pad("Sprint") + " / " + Pad("Crouch"));
            Line(sb, Kb("Holster"), "Put down what you hold; holster or draw the weapon", Pad("Holster"));
            Line(sb, "V", "First person on / off");
            if (!NetSession.InParty) Line(sb, "I", "The toy box: gear, weapons, map, stars", "View");   // D-0576
            if (HouseMapState.Owned && !NetSession.InParty) Line(sb, "M", "The house map (M again: in full)", "Start, then LB / RB");
            Line(sb, "Tab", "Your stars (tap); what to do now (hold); online: scores (hold)", "Start, then LB");   // D-0118, D-0224, D-0612
            if (!Application.isEditor) Line(sb, "F12", "Save a bug note with a screenshot (to send the developer)");
            sb.Append('\n');
            Header(sb, "GRAB (aim at a prop)");
            Line(sb, Kb("Interact"), "Grab; again to set it down where the footprint shows", Pad("Interact"));
            Line(sb, Kb("Attack"), "Throw it", Pad("Attack"));
            Line(sb, "Mouse wheel", "Nearer / farther");
            Line(sb, "R or Right click + mouse", "Turn it", "LB");
            sb.Append('\n');
            Line(sb, Kb("Previous") + " / " + Kb("Next"), "Previous / next weapon", Pad("Previous") + " / " + Pad("Next"));
            Line(sb, "Mouse wheel", "Next / previous weapon, with one out and no prop held");
            Line(sb, "Z", "Drop the weapon", "D-pad down");
            Line(sb, "T", "Next ammo: darts, paint (Colour Corner)", "D-pad up");
            Line(sb, "R", "Reload the gun in hand (an empty gun reloads by itself)", "Y, with nothing to use");
            Line(sb, "G", "Throw a grenade (free hand; a supply crate refills them)", "Hold R3, press L3");
            Line(sb, "Esc", "Pause: resume, options, keys, I am stuck, title, quit", "Start");
            Line(sb, "H", "This list", "Hold View");
            Set(0, sb);

            Header(sb, "DRIVING");
            Line(sb, Kb("Move"), "Drive and steer", Pad("Move"));
            Line(sb, Kb("Jump"), "Handbrake and drift (Cyber cars), hop (wooden car)", Pad("Jump"));
            Line(sb, Kb("Sprint"), "Nitro: drifts, air time, stars and boost pads fill it", Pad("Sprint"));
            Line(sb, "Hold " + Kb("Jump") + " in a slide", "Charge a drift boost (two pips); let go to fire it", "Hold " + Pad("Jump"));
            Line(sb, "In the air: " + Kb("Move"), "Tip and turn the car; with " + Kb("Jump") + " held, roll it", Pad("Move"));
            Line(sb, "Stopped: W, then hold " + Kb("Jump"), "Wind up; let go of " + Kb("Jump") + " to launch", "Up, then hold " + Pad("Jump"));
            Line(sb, Kb("Interact"), "Get out", Pad("Interact"));
            Line(sb, Kb("Look"), "Look around; the camera swings back behind", Pad("Look"));
            sb.Append('\n');
            Header(sb, "RACE");
            Line(sb, "R (Raceway, in a car)", "Race the rivals: line up on the grid, 3-2-1-GO", "LB");
            Line(sb, "Drive through the finish", "Start a 3-lap race alone; gates count in number order");
            Line(sb, "Hold R (during a rival race)", "Recover at the last race checkpoint; hold for one second", "Hold LB");
            Line(sb, Kb("Interact"), "Getting out ends the race", Pad("Interact"));
            sb.Append('\n');
            Header(sb, "GARAGE (roll in slowly)");
            Line(sb, "Enter", "Drive out", "Start");
            Line(sb, Kb("Interact"), "Get out", Pad("Interact"));
            Line(sb, "Click < >", "Change body, wheels, parts");
            Line(sb, "Right drag, A / D", "Look around the car (W / S tilt)", "Left stick");
            Line(sb, "Mouse wheel", "Zoom (off the menu)");
            Set(1, sb);

            Header(sb, "FIRST PERSON");
            Line(sb, "V or Esc", "Leave first person");
            Line(sb, Kb("Interact"), "Grab a prop, use, take a weapon", Pad("Interact"));
            Line(sb, Kb("Attack"), "Throw, fire, swing", Pad("Attack"));
            Line(sb, "R or Right click + mouse", "Turn what you hold", "LB");
            Line(sb, "Mouse wheel", "Turn what you hold; with empty hands: next / previous weapon");
            Line(sb, Kb("Previous") + " / " + Kb("Next"), "Previous / next weapon", Pad("Previous") + " / " + Pad("Next"));
            Line(sb, Kb("Aim"), "Aim a drawn weapon (the view narrows)", Pad("Aim"));
            Line(sb, Kb("Holster"), "Holster or draw the weapon", Pad("Holster"));
            Line(sb, "Z", "Drop the weapon", "D-pad down");
            Line(sb, "R", "Reload (with empty hands)", "Y, with nothing to use");
            Line(sb, Kb("Crouch"), "Crouch", Pad("Crouch"));
            Line(sb, Kb("Jump") + ", " + Kb("Sprint"), "Jump, run", Pad("Jump") + ", " + Pad("Sprint"));
            Set(2, sb);

            Header(sb, "BUILD MODE (Workshop)");
            Line(sb, "F3 or Esc", "Leave Build Mode");
            Line(sb, "H", "Build Mode's own key sheet");
            Line(sb, "WASD / Arrows", "Pan the camera");
            Line(sb, "Q / E", "Turn the camera");
            Line(sb, "Mouse wheel", "Zoom");
            Line(sb, "Middle or right drag", "Orbit the camera");
            Line(sb, "Click", "Place, select (drag to move, drag empty floor to box-select)");
            Line(sb, "R  (Shift+R)", "Turn (back)");
            Line(sb, "[  /  ]", "Lower / raise");
            Line(sb, "-  /  +", "Smaller / bigger");
            Line(sb, "X / Z held", "Drag along one axis");
            Line(sb, "Ctrl+D", "Copy");
            Line(sb, "Delete", "Delete");
            Line(sb, "Ctrl+Z / Ctrl+Y", "Undo / redo");
            Line(sb, "F", "Frame the selection");
            Line(sb, "G / O / Tab", "Snap, allow overlap, hide the panels");
            Line(sb, "1-8, C", "Shape size and steps, shape colour");
            Set(3, sb);

            // The end card's choices sit here: the ON FOOT column is full (one more line cut off its last, H).
            Header(sb, "END CARD");
            Line(sb, "R", "Play again", "A");
            Line(sb, "P", "The playroom (the Workshop)", "Y");
            sb.Append('\n');
            if (Application.isEditor || Debug.isDebugBuild)
            {
                Header(sb, "DEV (editor and dev builds)");
                Line(sb, "`", "Console (type help)");
                Line(sb, "F3", "Debug readout on / off");
                Line(sb, "F4", "A note to Claude, with a picture");
                Line(sb, "F2", "Pocket Core: call a shift core to you");
                Line(sb, "F5", "Respawn at the checkpoint");
                Line(sb, "F6", "Fly: WASD, Space up, C down, Shift fast");
                Line(sb, "F7", "God mode");
                Line(sb, "F8", "Shift size anywhere");
                Line(sb, "F9", "Reset the Workshop (targets, soldier, cars)");
                Line(sb, "F12", "Mark a playtest note here");
                Line(sb, "PgDn / PgUp", "Next / previous checkpoint");
            }
            Set(4, sb);
        }

        private void Set(int column, StringBuilder sb) { _columns[column].text = sb.ToString(); sb.Clear(); }

        private static void Header(StringBuilder sb, string text) => sb.Append("<b><size=21>").Append(text).Append("</size></b>\n");

        private static void Line(StringBuilder sb, string keys, string what, string pad = null)
        {
            if (string.IsNullOrEmpty(keys)) keys = "-";
            sb.Append("<color=").Append(KeyColour).Append('>').Append(keys).Append("</color>  ").Append(what);
            if (!string.IsNullOrEmpty(pad) && pad.Trim('/', ',', ' ').Length > 0) sb.Append("  <color=").Append(PadColour).Append('>').Append(pad).Append("</color>");
            sb.Append('\n');
        }

        // ---------- reading the bindings ----------

        private static InputActionMap PlayerMap()
        {
            var asset = InputSystem.actions;   // the project-wide actions (InputSystem_Actions), the ones PlayerInput copies
            return asset != null ? asset.FindActionMap("Player") : null;
        }

        /// <summary>The keyboard and mouse (or pad) keys bound to an action, as the Input System names them.</summary>
        private static string Keys(InputActionMap map, string actionName, bool pad)
        {
            var action = map != null ? map.FindAction(actionName) : null;
            if (action == null) return "";
            var found = new List<string>();
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                if (b.isPartOfComposite) continue;
                string path = b.isComposite ? (i + 1 < bindings.Count ? bindings[i + 1].effectivePath : "") : b.effectivePath;
                if (string.IsNullOrEmpty(path)) continue;
                bool isPad = path.StartsWith("<Gamepad>");
                bool isKeys = path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>") || path.StartsWith("<Pointer>");
                if (pad ? !isPad : !isKeys) continue;
                string shown = path.EndsWith("/delta") ? "Mouse" : Tidy(action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions));
                if (!string.IsNullOrEmpty(shown) && !found.Contains(shown)) found.Add(shown);
            }
            return string.Join(" or ", found);
        }

        private static string Tidy(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (s.Contains("Up Arrow") || s.Contains("Up/Left/Down/Right")) return "Arrows";
            return s.Replace("LMB", "Left click").Replace("RMB", "Right click").Replace("Left Button", "Left click").Replace("Right Button", "Right click");
        }
    }
}
