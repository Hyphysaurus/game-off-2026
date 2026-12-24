using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Shows "E  Shift: grow" style text for whatever the Interactor has in reach. Blank when nothing. Through
    /// Text Animator (D-0098): a new line pops in, "Charge full" bounces, and E refused shakes the line for a moment.
    /// THE PIXEL LOOK (D-0243, PixelKit > Pixel On): the same words as his mockup's key prompt footer at the bottom middle
    /// of the screen: each key as its Kenney glyph (or a cream key cap), its words in bold capitals, gold dashes between,
    /// on a dark pixel panel; the scene's label is left empty. The footer keeps clear of the hotbar (bottom left) and the
    /// status panel (bottom right): it sits between them, or over them when there is no room between. A new line pops,
    /// "Charge full" bounces, a refusal shakes, as before. It hides under the menus, the key sheet and the console.
    /// WHAT IS IN THE HANDS (jam feedback, 23 Dec: "show a Release prompt the whole time the player is holding something, such as
    /// the flashlight"): a second, smaller line under the first, there for as long as anything is held: the key that lets go
    /// first, then what else the thing does. The turntable in the toy box used to show nothing at all once it was held, and the
    /// flashlight's line gave way to whatever stood near. The pad's buttons show after the pad was used last.</summary>
    public sealed class InteractPrompt : MonoBehaviour
    {
        [SerializeField] private Interactor interactor;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string keyName = "E";
        [SerializeField, Tooltip("Optional. Shown when nothing is in reach but something is carried.")] private Carrier carrier;
        [SerializeField, Tooltip("A line under the prompt for as long as something is held: how to let go of it.")] private bool heldLine = true;
        // What is in the hands and its words, first how to let go: on the keyboard, on a pad (its letters are the Xbox pad's). PLACEHOLDER words, his to rewrite.
        // The last three: what the toy hangs on in the air (D-0579), the plane, the parachute, the parachute with the plane to change over to.
        private enum InHands { Nothing, Turned, Pushed, Heavy, Arms, Light, LightAndGun, Tool, Gun, Plane, Chute, ChuteOrPlane }
        private static readonly string[] HeldKeys = { "", "E  Release     A/D  Turn", "E  Release     W/S  Push and pull     Mouse  Turn", "E  Release", "E  Release     Click  Throw     Wheel  Nearer or farther     Hold R  Turn", "X  Release     LMB  Light on or off", "X  Put weapon away     L  Light on or off", "X  Release", "X  Put away     Z  Drop", "Space  Let go     X  Parachute", "X  Let go", "X  Let go     Space  Paper plane" };
        private static readonly string[] HeldPad = { "", "Y  Release     Stick  Turn", "Y  Release     Stick  Push and pull     Right stick  Turn", "Y  Release", "Y  Release     X  Throw     LB  Turn", "B  Release     X  Light on or off", "B  Put weapon away     Hold Up  Light on or off", "B  Release", "B  Put away     Down  Drop", "A  Let go     B  Parachute", "B  Let go", "B  Let go     A  Paper plane" };
        // The same in a fall: the key that puts away is the parachute then. Made once from the lines above.
        private static readonly string[] FallKeys = Falling(HeldKeys, "X  Parachute"), FallPad = Falling(HeldPad, "B  Parachute");
        private const float FallSeconds = 0.6f;   // not for a hop

        private const float ShakeSeconds = 0.6f;
        // The pixel footer (D-0243): its canvas's sorting (over the HUD's panels, under the toasts), its padding inside the
        // frame (sides, top and bottom), the gap kept to the hotbar and the status panel, and its pop, bounce and shake.
        private const int FooterSorting = 38;
        private const float PadX = 20f, PadY = 12f, Clear = 12f, PopSeconds = 0.18f, PopSwell = 0.12f, BounceSwell = 0.16f, ShakeWidth = 6f;
        private Febucci.TextAnimatorForUnity.TextMeshPro.TextAnimator_TMP _fx;
        private string _shown;
        private float _shakeUntil = -1f;
        private bool _shaking;
        private string _refusal;
        private float _refusalUntil;
        // The pixel footer.
        private GameObject _footer;
        private RectTransform _canvasRt, _panel;
        private CanvasGroup _footerGroup;
        private PixelKit.KeyRow _row;
        // The held line: its panel under the prompt's, its row, its words now and when they came.
        private const float HeldGlyph = 24f, HeldPadX = 14f, HeldPadY = 7f, HeldGap = 6f;
        private RectTransform _heldPanel;
        private PixelKit.KeyRow _heldRow;
        private string _held = "";
        private WeaponHolder _holder;
        private Glider _glider;
        private PlayerMotor _motor;
        private float _stoodAt;
        private Interactor _holderOf;
        private float _changedAt = float.NegativeInfinity;
        private bool _bounce;
        private Vector2 _placed = new Vector2(float.NaN, float.NaN);

        private void Awake()
        {
            if (PixelKit.On) BuildFooter();
            else _fx = TextFx.On(label);
        }

        private void OnEnable() { GameEvents.UseRefused += OnUseRefused; }
        private void OnDisable() { GameEvents.UseRefused -= OnUseRefused; if (_footerGroup != null) _footerGroup.alpha = 0f; PixelKit.FooterTop = 0f; }
        private void OnDestroy() { if (_footer != null) Destroy(_footer); }

        private void OnUseRefused(Interactor who, string why)
        {
            if (who != interactor) return;
            _refusal = why;
            _refusalUntil = Time.unscaledTime + 1.6f;
            _shakeUntil = Time.unscaledTime + ShakeSeconds;
            _shown = null;   // shown again, shaking
        }

        /// <summary>Sets the line only when it changes, so its pop plays once.</summary>
        private void Show(string text)
        {
            bool shake = Time.unscaledTime < _shakeUntil && !string.IsNullOrEmpty(text);
            if (text == _shown && shake == _shaking) return;
            _shown = text; _shaking = shake;
            if (_footer != null) { ShowFooter(text); return; }
            string tagged = shake ? TextFx.Shaken(text)
                : text != null && text.EndsWith(ShiftSource.ChargeFullPrompt) ? TextFx.Bounced(text)
                : TextFx.Popped(text);
            TextFx.Set(_fx, label, tagged);
        }

        private float _nextFind;

        private void Update()
        {
            // The scene's player was removed (online: OnlineWorld, D-0125) or never was (the Stadium's copied HUD): follow
            // this PC's own player, found by name (the online owner's copy is "Player"), twice a second until found.
            if (interactor == null && Time.unscaledTime >= _nextFind)
            {
                _nextFind = Time.unscaledTime + 0.5f;
                var own = GameObject.Find("Player");
                if (own != null) { own.TryGetComponent(out interactor); if (carrier == null) own.TryGetComponent(out carrier); }
            }
            if (interactor == null || (label == null && _footer == null)) { if (_footer != null) { Show(""); ShowHeld(""); } return; }
            if (Opening.Playing || GunSnatch.CameraBusy || StarGot.TakesScreen) { Show(""); ShowHeld(""); return; }
            InHands hands = heldLine ? Hands() : InHands.Nothing;
            bool pad = DrivingHud.UsingPad();
            ShowHeld((Falls() ? pad ? FallPad : FallKeys : pad ? HeldPad : HeldKeys)[(int)hands]);
            if (Time.unscaledTime < _refusalUntil && !string.IsNullOrEmpty(_refusal)) { Show(_refusal); return; }
            // The grab first: what it holds, or the prop under the aim. Then whatever is in reach. Then why the aimed-at
            // prop can't be grabbed ("Too big"), then the hand-carry hint.
            var grab = interactor.Grab;
            bool grabOn = grab != null && grab.isActiveAndEnabled;
            if (hands == InHands.Arms || hands == InHands.Turned || hands == InHands.Pushed || hands == InHands.Heavy) { Show(""); return; }   // both hands are on it: E lets go, nothing else is offered
            if (grabOn && !string.IsNullOrEmpty(grab.Hint)) { Show(grab.Hint); return; }
            IInteractable target = interactor.Target;
            string words = target != null ? target.PromptFor(interactor) : "";
            if (!string.IsNullOrEmpty(words)) Show(target is IHintOnly || (target is CarSeat seat && !seat.CanDrive(interactor)) ? words : $"{keyName}  {words}");
            else if (grabOn && !string.IsNullOrEmpty(grab.Why)) Show(grab.Why);
            else Show("");
        }

        /// <summary>In a fall, not a hop, and the parachute would open.</summary>
        private bool Falls()
        {
            if (_motor == null || _glider == null || _motor.Grounded) { _stoodAt = Time.time; return false; }
            return (AirborneHud.Showing || Time.time - _stoodAt > FallSeconds) && _glider.CanPull;   // with the big card at once: both lines say the same
        }

        private static string[] Falling(string[] held, string first)
        {
            var words = (string[])held.Clone();
            for (int i = (int)InHands.Light; i <= (int)InHands.Gun; i++) { int next = held[i].IndexOf("     ", System.StringComparison.Ordinal); words[i] = first + (next > 0 ? held[i].Substring(next) : ""); }
            return words;
        }

        /// <summary>What this player holds now, the thing the let-go key acts on first.</summary>
        private InHands Hands()
        {
            Grabbable heavy = Grabbable.HeldBy(interactor.gameObject);
            if (heavy != null) return heavy.TurnsByStick ? InHands.Turned : heavy.Pushes ? InHands.Pushed : InHands.Heavy;
            if (!interactor.isActiveAndEnabled) return InHands.Nothing;   // parked: driving, a mini game, first person (its own hint)
            if (interactor.Grab != null && interactor.Grab.Holding) return InHands.Arms;
            if (_holderOf != interactor) { _holderOf = interactor; _holder = interactor.GetComponent<WeaponHolder>(); _glider = interactor.GetComponent<Glider>(); _motor = interactor.GetComponent<PlayerMotor>(); }
            if (_glider != null && _glider.Gliding) return !_glider.Chuting ? InHands.Plane : _glider.Owned ? InHands.ChuteOrPlane : InHands.Chute;
            bool gun = _holder != null && _holder.isActiveAndEnabled && _holder.Armed;
            Carryable tool = carrier != null && carrier.isActiveAndEnabled ? carrier.Held : null;
            if (tool != null) { bool light = tool.GetComponent<Flashlight>() != null; return light ? gun ? InHands.LightAndGun : InHands.Light : InHands.Tool; }
            return gun ? InHands.Gun : InHands.Nothing;
        }

        /// <summary>The held line's words (the pixel look only): laid out when they change; empty takes the panel away.</summary>
        private void ShowHeld(string text)
        {
            if (_heldPanel == null || string.Equals(text, _held)) return;
            _held = text;
            bool any = text.Length > 0;
            _heldPanel.gameObject.SetActive(any);
            if (!any) { _heldRow.Clear(); return; }
            _heldRow.Prompt(text);
            _heldPanel.sizeDelta = new Vector2(Mathf.Round(_heldRow.Width + HeldPadX * 2f), HeldGlyph + HeldPadY * 2f);
            _heldRow.Root.anchoredPosition = new Vector2(-Mathf.Round(_heldRow.Width * 0.5f), 0f);
            _placed = new Vector2(float.NaN, float.NaN);
        }

        private void LateUpdate()
        {
            if (_footer != null) Tick();
        }

        // ---------- the pixel footer (D-0243) ----------

        /// <summary>The footer's own canvas (a root object of this scene, removed with this prompt), its panel and row; the
        /// scene's label is emptied (its words are the footer's now).</summary>
        private void BuildFooter()
        {
            if (label != null) { label.text = ""; label.enabled = false; }
            _footer = new GameObject("PixelPrompt", typeof(RectTransform));
            _footerGroup = PixelKit.MakeCanvas(_footer, FooterSorting);
            _footerGroup.alpha = 0f;
            _canvasRt = (RectTransform)_footer.transform;
            _panel = BuildUiKit.Rect("Footer", _canvasRt, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(960f, PixelKit.Edge), new Vector2(100f, PixelKit.Glyph + PadY * 2f));
            PixelKit.Panel(_panel, PixelKit.Frame.Footer);
            _row = new PixelKit.KeyRow(_panel, "Keys", PixelKit.Body, PixelKit.Cream);
            _panel.gameObject.SetActive(false);
            _heldPanel = BuildUiKit.Rect("Held", _canvasRt, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(960f, PixelKit.Edge), new Vector2(100f, HeldGlyph + HeldPadY * 2f));
            PixelKit.Panel(_heldPanel, PixelKit.Frame.Footer);
            _heldRow = new PixelKit.KeyRow(_heldPanel, "Held keys", PixelKit.Body, PixelKit.Cream, HeldGlyph, 8f, 10f, 10f);
            _heldPanel.gameObject.SetActive(false);
        }

        /// <summary>New words for the footer: laid out once, then popped (bounced for "Charge full", shaken when refused).</summary>
        private void ShowFooter(string text)
        {
            bool any = !string.IsNullOrWhiteSpace(text);
            if (!any) { _row.Clear(); _panel.gameObject.SetActive(false); return; }
            _panel.gameObject.SetActive(true);   // first: the row's new words are made awake, so they can be measured
            _row.Prompt(text);
            float wide = Mathf.Round(_row.Width + PadX * 2f);
            _panel.sizeDelta = new Vector2(wide, PixelKit.Glyph + PadY * 2f);
            _row.Root.anchoredPosition = new Vector2(-Mathf.Round(_row.Width * 0.5f), 0f);
            _panel.gameObject.SetActive(true);
            _bounce = text.EndsWith(ShiftSource.ChargeFullPrompt);
            _changedAt = Time.unscaledTime;
            _placed = new Vector2(float.NaN, float.NaN);   // placed afresh for its new width
        }

        /// <summary>Each frame while it is made: hidden under the menus; placed clear of the hotbar and the status panel; its
        /// pop, bounce or shake. Nothing is made here.</summary>
        private void Tick()
        {
            bool covered = PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen
                || Opening.Playing || GunSnatch.CameraBusy || StarGot.TakesScreen;
            bool main = _panel.gameObject.activeSelf, held = _heldPanel != null && _heldPanel.gameObject.activeSelf;
            float alpha = covered || !main && !held ? 0f : 1f;
            if (_footerGroup.alpha != alpha) _footerGroup.alpha = alpha;
            if (alpha <= 0f) { PixelKit.FooterTop = 0f; return; }   // hidden: the speech card need not keep above it

            // Between the hotbar's right edge and the status panel's left edge, as near the middle as it fits; over both
            // when the room between is too narrow for it.
            float screen = _canvasRt.rect.width, wide = Mathf.Max(main ? _panel.sizeDelta.x : 0f, held ? _heldPanel.sizeDelta.x : 0f);
            float left = PixelKit.HotbarRight > 0f ? PixelKit.HotbarRight + Clear : PixelKit.Edge;
            float right = screen - (PixelKit.StatusWide > 0f ? PixelKit.StatusWide + Clear : PixelKit.Edge);
            float x, y;
            if (right - left >= wide)
            {
                x = Mathf.Clamp(screen * 0.5f, left + wide * 0.5f, right - wide * 0.5f);
                y = PixelKit.Edge;
            }
            else
            {
                x = Mathf.Clamp(screen * 0.5f, PixelKit.Edge + wide * 0.5f, Mathf.Max(PixelKit.Edge + wide * 0.5f, screen - PixelKit.Edge - wide * 0.5f));
                y = Mathf.Max(PixelKit.HotbarTop, PixelKit.StatusTop, PixelKit.Edge) + Clear;
            }
            if (held) { var low = new Vector2(Mathf.Round(x), Mathf.Round(y)); if (_heldPanel.anchoredPosition != low) _heldPanel.anchoredPosition = low; y += _heldPanel.sizeDelta.y + HeldGap; }   // the held line keeps its place; the prompt stands on it
            if (!main) { PixelKit.FooterTop = y - HeldGap; return; }
            var at = new Vector2(Mathf.Round(x), Mathf.Round(y));
            PixelKit.FooterTop = at.y + _panel.sizeDelta.y;   // its top edge: the toy's speech card keeps above it (26 Nov)
            float t = Time.unscaledTime - _changedAt;
            float shake = _shaking && t < ShakeSeconds ? Mathf.Sin(t * 60f) * ShakeWidth * (1f - t / ShakeSeconds) : 0f;
            Vector2 now = new Vector2(at.x + Mathf.Round(shake), at.y);
            if (now != _placed) { _placed = now; _panel.anchoredPosition = now; }

            float swell = 1f;
            if (_bounce && t < ShakeSeconds) swell = 1f + BounceSwell * Mathf.Abs(Mathf.Sin(t / ShakeSeconds * Mathf.PI * 3f)) * (1f - t / ShakeSeconds);
            else if (t < PopSeconds) swell = 1f + PopSwell * (1f - t / PopSeconds);
            if (_panel.localScale.x != swell) _panel.localScale = new Vector3(swell, swell, 1f);
        }
    }
}
