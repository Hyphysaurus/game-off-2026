using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0571, his "we should have a strong visual toast for whenever we have an abrupt shift and the player is suddenly airborne". A
    /// size change that leaves this PC's player in the air with a real drop below: AIRBORNE! slams in over the toy in big pink letters
    /// between two running hazard stripes, white streaks run in from the screen's edges, the world goes slow for a moment, and under
    /// the letters stands the key that saves the toy (the parachute, or the paper plane once it is found) with the time that is left
    /// before the floor, running out. Saved: it says so and goes. A kid does not break in a fall: the letters only, no slow motion.
    /// Words, the slow motion and the least drop: Resources/ShiftMoments. One for the whole game, built in code.
    /// OFF SWITCH: Airborne On there.
    /// </summary>
    public sealed class AirborneHud : MonoBehaviour
    {
        private const int Sorting = 61;                       // over the HUD's panels, and over the toasts (60): a room's big card lay on the way to save yourself
        private const float Slam = 0.13f, Leave = 0.16f, SavedFor = 0.8f, Bar = 360f;
        private static AirborneHud _instance;
        private static Sprite _stripes;
        private static Texture2D[] _streaks;

        private enum State { Off, Watching, On, Saved, Leaving }
        private State _state;
        private float _at, _until, _full, _slowAt = -1f, _slowTo = 1f;
        private bool _slow, _toy;
        private Shifter _who; private PlayerMotor _motor; private Glider _glider; private Grapple _hook; private GliderDeployHud _keys; private CharacterController _body; private Respawn _respawn;
        private GameObject _root; private CanvasGroup _group; private RectTransform _card, _keyPanel, _barRt; private TextMeshProUGUI _title; private RawImage _edge; private Image _top, _low, _barFill;
        private PixelKit.KeyRow _row; private string _shownKeys = "";
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>It is on the screen now.</summary>
        public static bool Showing => _instance != null && (_instance._state == State.On || _instance._state == State.Saved);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            if (_instance != null || Application.isBatchMode) return;
            var go = new GameObject("Airborne (D-0571)");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AirborneHud>();
        }

        private void OnEnable() => GameEvents.ShiftStarted += OnShift;
        private void OnDisable() { GameEvents.ShiftStarted -= OnShift; EndSlow(); }

        private void OnShift(Shifter who, ShiftSize size)
        {
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            var charge = who != null ? who.GetComponent<ShiftCharge>() : null;
            if (!s.airborneOn || charge == null || !charge.HasHud) return;   // only the player played on this PC
            if (who != _who) { _who = who; _motor = who.GetComponent<PlayerMotor>(); _glider = who.GetComponent<Glider>(); _hook = who.GetComponent<Grapple>(); _keys = who.GetComponent<GliderDeployHud>(); _body = who.GetComponent<CharacterController>(); _respawn = who.GetComponent<Respawn>(); }
            _toy = size == ShiftSize.Toy;
            _state = State.Watching;
            _until = Time.time + 1.2f;   // the size change itself, and the moment after it
        }

        private bool Held => _motor == null || !_motor.isActiveAndEnabled || _motor.Pull.HasValue || _motor.HoldAt.HasValue || (_respawn != null && _respawn.Busy) || GameMode.Current != GameMode.Mode.Play;
        private static bool Covered => PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen || StickerChart.IsOpen || StarGot.TakesScreen || Opening.Playing;

        private void Update()
        {
            if (_state == State.Off) return;
            if (_who == null) { EndSlow(); Hide(); return; }
            if (Covered) { if (_root != null && _root.activeSelf) _group.alpha = 0f; return; }   // a menu over it: held, and the slow motion goes on after
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            float now = Time.unscaledTime;
            switch (_state)
            {
                case State.Watching:
                    if (Time.time > _until || Held) { _state = State.Off; return; }
                    // In the air for good: a shift round the body's middle, or the floor gone from under it. Not the first hop of a shift on the ground.
                    if (_motor.Grounded || (_who.Shifting && (!_toy || (!_who.AroundMiddle && _who.Progress < 0.6f)))) return;
                    float gap = Gap(out float seconds);
                    if (gap < (_toy ? s.airborneToyDrop : s.airborneKidDrop)) return;
                    Begin(s, seconds, now);
                    break;
                case State.On:
                    bool saved = _glider != null && _glider.Gliding || _motor.Pull.HasValue;
                    if (saved) { _state = State.Saved; _at = now; _title.text = s.airborneSaved; _title.color = PixelKit.Cyan; EndSlow(); UiAudio.Play(UiAudio.Kind.Confirm); }
                    else if (_motor.Grounded || Held || (!_toy && now - _at > 1.4f)) { _state = State.Leaving; _at = now; EndSlow(); }
                    break;
                case State.Saved: if (now - _at > (_glider != null && _glider.Gliding ? SavedFor * 2f : SavedFor)) { _state = State.Leaving; _at = now; } break;
                case State.Leaving: if (now - _at > Leave) { Hide(); return; } break;
            }
            if (_state == State.Watching) return;
            Slow(s, now);
            Draw(s, now);
        }

        /// <summary>How far the feet are, or will be once it is the new size, over what is under them, in that size's own units, and
        /// about how long the way down takes.</summary>
        private float Gap(out float seconds)
        {
            float scale = Mathf.Max(1e-4f, _who.Scale), unit = Mathf.Max(1e-4f, _who.ScaleOf(_toy ? ShiftSize.Toy : ShiftSize.Kid)), middle = _body != null ? _body.center.y : 0.9f;
            int n = Physics.RaycastNonAlloc(_who.transform.position + Vector3.up * (middle * scale), Vector3.down, Hits, 2000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float near = 2000f;
            for (int i = 0; i < n; i++) if (Hits[i].distance < near && !Hits[i].transform.IsChildOf(_who.transform)) near = Hits[i].distance;
            float own = Mathf.Max(0f, (near - middle * (_who.AroundMiddle ? unit : scale)) / unit);   // a shift in the air keeps the middle where it is, one on the ground the feet
            float g = Mathf.Max(1f, _motor.FallGravity / scale), v = Mathf.Max(0f, -_motor.Velocity.y / scale);
            seconds = (Mathf.Sqrt(v * v + 2f * g * own) - v) / g;
            return own;
        }

        private void Begin(ShiftMomentsSettings s, float seconds, float now)
        {
            if (_root == null) Build();
            _state = State.On; _at = now; _full = Mathf.Max(0.3f, seconds);
            _root.SetActive(true);
            _group.alpha = 1f;
            _title.text = s.airborneTitle; _title.color = PixelKit.Pink;
            _shownKeys = null;
            if (_toy && s.airborneSlow < 1f && s.airborneSlowSeconds > 0f && Mathf.Approximately(Time.timeScale, 1f) && !NetSession.InParty) { _slow = true; _slowAt = now; }
            UiAudio.Play(UiAudio.Kind.Denied);
            UiAudio.Play(s.airborneSound);
            Debug.Log("Airborne after a shift: " + (_toy ? "toy" : "kid") + ", " + seconds.ToString("0.0") + " s to the floor");
        }

        /// <summary>Slow for a moment, then back to speed over a quarter of a second. Only from normal speed, and never online.</summary>
        private void Slow(ShiftMomentsSettings s, float now)
        {
            if (!_slow) return;
            float t = now - _slowAt;
            if (t > s.airborneSlowSeconds + 0.25f) { EndSlow(); return; }
            _slowTo = t < s.airborneSlowSeconds ? s.airborneSlow : Mathf.Lerp(s.airborneSlow, 1f, (t - s.airborneSlowSeconds) / 0.25f);
            Time.timeScale = _slowTo;
        }

        private void EndSlow() { if (!_slow) return; _slow = false; if (Time.timeScale > 0f) Time.timeScale = 1f; }

        private void Hide() { _state = State.Off; if (_root != null) _root.SetActive(false); }

        // ---------- the look ----------

        private void Draw(ShiftMomentsSettings s, float now)
        {
            float t = now - _at;
            float swell = _state == State.On ? (t < Slam ? Mathf.Lerp(2.1f, 1f, t / Slam) : 1f + 0.035f * Mathf.Sin(now * 22f)) : _state == State.Saved ? 1f + 0.25f * Mathf.Max(0f, 1f - t / 0.18f) : Mathf.Lerp(1f, 1.25f, t / Leave);
            _card.localScale = new Vector3(swell, swell, 1f);
            _group.alpha = _state == State.Leaving ? 1f - Mathf.Clamp01(t / Leave) : 1f;
            float shake = _state == State.On ? Mathf.Lerp(16f, 4f, Mathf.Clamp01(t / 0.4f)) : 0f;
            _card.anchoredPosition = new Vector2(Mathf.Round(Mathf.Sin(now * 71f) * shake), Mathf.Round(Mathf.Cos(now * 57f) * shake * 0.6f));
            Color stripe = _state == State.Saved ? PixelKit.Cyan : PixelKit.Gold;
            _top.color = _low.color = stripe;
            float run = Mathf.Repeat(now * 60f, 32f);
            _top.rectTransform.anchoredPosition = new Vector2(run - 16f, 54f); _low.rectTransform.anchoredPosition = new Vector2(16f - run, -54f);
            _edge.texture = Streaks()[(int)(now * 14f) % 3];
            _edge.color = new Color(1f, 1f, 1f, _state == State.On ? 0.55f : _state == State.Saved ? 0.2f * (1f - Mathf.Clamp01(t / SavedFor)) : 0f);

            // the key that saves the toy, and the time that is left
            bool keys = _state == State.On && _toy && _glider != null;
            string words = "";
            if (keys)
            {
                bool held = false;
                string key = _keys != null && _glider.ChuteReady ? _keys.ChuteKey() : "";   // each its own button (D-0579)
                if (key.Length > 0) words = key + "  " + UiPolishSettings.Load().chuteWords;
                bool packs = _glider.Pack != null; key = _keys != null && (packs ? _glider.Pack.CanBurst : _glider.Owned) ? _keys.JumpKey(out held) : "";
                if (key.Length > 0) words += (words.Length > 0 ? "     " : "") + key + "  " + (held ? s.airborneAgain : packs ? _glider.Pack.Settings.airborneWords : UiPolishSettings.Load().planeWords);
                if (_hook != null && _hook.Worn) words += (words.Length > 0 ? "     " : "") + Grapple.KeyName + "  " + _hook.Settings.hudWords;   // D-0572
                if (_glider.HasParachute && !_glider.ChuteReady) words += (words.Length > 0 ? "     " : "") + ItemSlot.KeyName + "  " + ItemSlotSettings.Load().airborneSwap;   // D-0610
            }
            else if (_state == State.Saved && _glider != null && _glider.Gliding) words = (DrivingHud.UsingPad() ? "Stick" : "WASD") + "  " + s.airborneSteer;
            if (words != _shownKeys)
            {
                _shownKeys = words;
                _keyPanel.gameObject.SetActive(words.Length > 0);
                _barRt.parent.gameObject.SetActive(keys);
                if (words.Length > 0)
                {
                    _row.Prompt(words);
                    _keyPanel.sizeDelta = new Vector2(Mathf.Max(Bar + 32f, Mathf.Round(_row.Width + 48f)), PixelKit.Glyph + 46f);
                    _row.Root.anchoredPosition = new Vector2(-Mathf.Round(_row.Width * 0.5f), 8f);
                }
            }
            if (!keys || words.Length == 0) return;
            Gap(out float left);
            float share = Mathf.Clamp01(left / _full);
            _barRt.sizeDelta = new Vector2(Mathf.Round(Bar * share), 8f);
            _barFill.color = share < 0.35f && Mathf.Repeat(now * 9f, 1f) < 0.5f ? PixelKit.Cream : PixelKit.Pink;
        }

        private void Build()
        {
            _root = new GameObject("Canvas", typeof(RectTransform));
            _root.transform.SetParent(transform, false);
            _group = PixelKit.MakeCanvas(_root, Sorting);
            var mid = new Vector2(0.5f, 0.5f);
            _edge = BuildUiKit.Rect("Streaks", _root.transform, Vector2.zero, Vector2.one, mid, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            _edge.raycastTarget = false;
            var at = new Vector2(0.5f, 0.72f);   // over the toy, not on it
            RectTransform place = BuildUiKit.Rect("Place", _root.transform, at, at, mid, Vector2.zero, Vector2.zero);
            _card = BuildUiKit.Rect("Card", place, mid, mid, mid, Vector2.zero, new Vector2(100f, 100f));
            RectTransform window = BuildUiKit.Rect("Stripes", _card, mid, mid, mid, Vector2.zero, new Vector2(640f, 126f));
            window.gameObject.AddComponent<RectMask2D>();
            BuildUiKit.Rect("Dark", window, Vector2.zero, Vector2.one, mid, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.07f, 0.78f);
            _top = Stripe("Top", window); _low = Stripe("Low", window);
            _title = PixelKit.Text(BuildUiKit.Rect("Title", _card, mid, mid, mid, Vector2.zero, new Vector2(900f, 90f)), PixelKit.Huge * 2, PixelKit.Pink, true, TextAlignmentOptions.Center, true);
            _keyPanel = BuildUiKit.Rect("Keys", _card, mid, mid, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(200f, PixelKit.Glyph + 46f));
            PixelKit.Panel(_keyPanel, PixelKit.Frame.Footer);
            _row = new PixelKit.KeyRow(_keyPanel, "Row", PixelKit.Big, PixelKit.Cream);
            var low = new Vector2(0.5f, 0f);
            RectTransform back = BuildUiKit.Rect("Time", _keyPanel, low, low, low, new Vector2(0f, 14f), new Vector2(Bar, 8f));
            var dark = back.gameObject.AddComponent<Image>(); dark.color = PixelKit.OffCell; dark.raycastTarget = false;
            _barRt = BuildUiKit.Rect("Left", back, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(Bar, 8f));
            _barFill = _barRt.gameObject.AddComponent<Image>(); _barFill.color = PixelKit.Pink; _barFill.raycastTarget = false;
            _root.SetActive(false);
        }

        private Image Stripe(string name, RectTransform window)
        {
            var img = BuildUiKit.Rect(name, window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(736f, 16f)).gameObject.AddComponent<Image>();
            img.sprite = Stripes(); img.type = Image.Type.Tiled; img.pixelsPerUnitMultiplier = 1f; img.raycastTarget = false;
            return img;
        }

        /// <summary>Slanted hazard stripes, one repeat (white: tinted).</summary>
        private static Sprite Stripes()
        {
            if (_stripes != null) return _stripes;
            const int w = 32, h = 16;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = ((x + y / 2 * 2) / 2 * 2) % 32 < 16 ? new Color32(255, 255, 255, 255) : (Color32)PixelKit.Ink;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Airborne stripes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px); tex.Apply(false, true);
            _stripes = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _stripes.hideFlags = HideFlags.DontSave;
            return _stripes;
        }

        /// <summary>White streaks running in from the edges, three drawings that take turns.</summary>
        internal static Texture2D[] Streaks()
        {
            if (_streaks != null && _streaks[0] != null) return _streaks;
            _streaks = new Texture2D[3];
            const int w = 320, h = 180;
            for (int k = 0; k < 3; k++)
            {
                var rnd = new System.Random(41 + k);
                var px = new Color32[w * h];
                for (int i = 0; i < 92; i++)
                {
                    double a = rnd.NextDouble() * System.Math.PI * 2, from = 0.62 + rnd.NextDouble() * 0.3, thick = 0.4 + rnd.NextDouble() * 1.5;
                    for (double r = from; r < 1.5; r += 0.004)
                    {
                        double cx = w * 0.5 + System.Math.Cos(a) * r * w * 0.5, cy = h * 0.5 + System.Math.Sin(a) * r * h * 0.5, half = thick * (r - from) * 2.2;
                        for (int dy = (int)-half; dy <= half; dy++) for (int dx = (int)-half; dx <= half; dx++)
                        {
                            int x = (int)cx + dx, y = (int)cy + dy;
                            if (x < 0 || y < 0 || x >= w || y >= h) continue;
                            byte alpha = (byte)Mathf.Clamp((float)((r - from) * 420.0), 0f, 235f);
                            if (px[y * w + x].a < alpha) px[y * w + x] = new Color32(255, 255, 255, alpha);
                        }
                    }
                }
                _streaks[k] = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Airborne streaks", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                _streaks[k].SetPixels32(px); _streaks[k].Apply(false, true);
            }
            return _streaks;
        }
    }
}
