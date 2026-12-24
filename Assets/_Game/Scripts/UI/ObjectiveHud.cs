using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The objectives on screen (D-0220): a sticker card in the toasts' style (cream card, thick dark outline, a drop
    /// shadow) in the top left corner. In the house: line 1 the big goal (small capitals), line 2 the current step beside a
    /// tick box, and the gold-star counter (a star and "3 / 10"). A finished step ticks its box for a moment, then the next
    /// one slides in; a star earned makes the counter pop. Any other scene (the Raceway, the Colour Corner, the Workshop)
    /// shows the counter alone. Hidden on the title, in the menus, the key sheet and the console, during New Game's
    /// opening, in Build Mode, in a team match (its score sits in this corner), online, and in the house once every step is
    /// done (after the Goal). While the Flat Zone letters' strip (FlatHud) shows in the same corner, the card slides down
    /// under it. The stall nudge (ObjectiveHelpers, D-0221) makes the whole card pulse (<see cref="Pulse"/>).
    /// HIDDEN UNTIL THERE IS NEWS (D-0224, his "hidden until it's toasted or prompted within each specific zone"): in play
    /// the card stays off the screen and slides in for Show Seconds when there is something to say: the player comes into
    /// a zone (with its arrival card where it has one), New Game's goal (the opening ends), a step done (its tick, then the
    /// next step slides in, then Show Seconds), a gold star (the counter pops), the stall nudge, and Gap, Pit or Dab saying
    /// the step (<see cref="Show"/>). While it shows, its star line is the CURRENT ZONE's ("1 / 2  Hallway"; all the stars
    /// outside every zone) and a small last line says where the Sticker Chart is ("Tab: Sticker Chart", or the pad's way,
    /// by the device used last). Hidden while the chart is open.
    /// THE START (D-0570, the jam page: "players don't know where to go next at the start"): through the first steps it stays up.
    /// It only reads Objectives. One for the whole game, made at the first scene; built in code like the other
    /// HUDs; nothing is made or changed per frame unless something moves.
    /// Words and timings: Resources/ObjectiveSet. OFF SWITCHES: untick On there (no card at all); tick Card Always On (the
    /// D-0220 card, always shown).
    /// THE PIXEL LOOK (D-0243, PixelKit > Pixel On), his mockup's card in the top left corner: a pink-framed pixel panel;
    /// its heading the zone's name in pink capitals with the sticker icon and the zone's star count in gold at the right
    /// (outside every zone: the goal, and all the stars); a lilac line with the big goal under it (PixelKit > Goal Line);
    /// the step beside a lilac tick box, its words up to a colon in bold cream capitals and the rest under them in lilac
    /// ("Open the little door: the switch on the shelf"); under a rule, the chart line as a key glyph and its words
    /// ("[Tab] STICKER CHART"). The same news, ticks, slides, pops and pulses as before.
    /// </summary>
    public sealed class ObjectiveHud : MonoBehaviour
    {
        private const string FontPath = "HUD/Fredoka SDF";
        // At 1920 by 1080, by the screen's height (D-0133): the corner (FlatHud's), the card's pad, its narrowest and widest,
        // the rows' letters, the tick box and the star, and the room the letters' strip takes above it.
        private const float Left = 28f, Top = 26f, Pad = 16f, MinWide = 200f, MaxWide = 560f, RowGap = 6f;
        private const float GoalLetters = 17f, StepLetters = 25f, CountLetters = 26f, Box = 28f, BoxGap = 10f, Icon = 30f, IconGap = 10f;
        private const float HintLetters = 17f, HintFade = 0.75f;   // the chart's line (D-0224): small, a little faded
        private const float Outline = 4f, Shadow = 6f, Round = 20f, SlideFrom = 46f, PopFrom = 1.8f, FlatStrip = 84f + 14f + 6f;
        private static readonly Color Ink = new Color32(0x1f, 0x1b, 0x2e, 0xff);
        private static readonly Color Card = new Color32(0xff, 0xf7, 0xe0, 0xff);        // the "got it" toast's cream
        private static readonly Color Label = new Color32(0x92, 0x40, 0x0e, 0xff);       // the "got it" toast's label brown
        private static readonly Color Gold = new Color32(0xff, 0xd1, 0x66, 0xff);        // the "got it" badge's gold
        private static readonly Color BoxFill = new Color32(0xff, 0xfd, 0xf6, 0xff);

        private enum Phase { Still, Tick, Slide }

        private static ObjectiveHud _instance;
        private static Sprite _star;
        private CanvasGroup _group;
        private RectTransform _card, _goalRt, _stepRow, _stepRt, _starRow, _starIcon, _hintRt;
        private TextMeshProUGUI _goal, _step, _count, _hint;
        private Image _tick;
        private ObjectiveStep _shown, _pending;
        private Phase _phase;
        private float _phaseAt, _popAt = float.NegativeInfinity, _flatUntil = float.NegativeInfinity, _y = -1f;
        private float _pulseAt = float.NegativeInfinity;   // the stall nudge's pulse (D-0221)
        private bool _stepsHere;
        private int _shownCount = -1, _shownTotal = -1, _shownZone = -2;
        // D-0224: until when the card shows (news), whether the opening was playing last frame, the chart line shown.
        private float _showUntil = float.NegativeInfinity;
        private bool _wasOpening;
        private string _shownHint = "";
        private float _hintAt;   // the next time the chart line looks at the device used last, while the card shows
        // The pixel look (D-0243): the corner, the step's words' x, the heading's zone name, the step's lilac second line,
        // the chart line's key row and the rule over it, the words of the heading and the step shown.
        private const float PixPadX = 22f, PixPadTop = 18f, PixPadBottom = 16f, PixGap = 10f, PixMinWide = 320f, PixMaxWide = 560f;
        private const float PixBox = 16f, PixBoxGap = 12f, PixIcon = 32f, PixIconGap = 8f, PixRuleGap = 8f, PixLineGap = 4f;
        private bool _pixel;
        private float _left = Left, _top = Top, _stepX = Box + BoxGap;
        private TextMeshProUGUI _zone, _stepRest;
        private PixelKit.KeyRow _hintRow;
        private string _zoneWords = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() => Get();

        /// <summary>The card, made on the first call (kept across scene loads, like the toasts). Batch runs make none.</summary>
        public static ObjectiveHud Get()
        {
            if (_instance != null) return _instance;
            if (Application.isBatchMode || !Application.isPlaying) return null;
            var go = new GameObject("ObjectiveHud");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ObjectiveHud>();
            return _instance;
        }

        /// <summary>A white five-pointed star, drawn once in code (no texture asset): the counter's and the end card's.
        /// Tint it with the Image's colour.</summary>
        public static Sprite StarSprite
        {
            get
            {
                if (_star != null) return _star;
                const int size = 64;
                var points = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 30f : 12.5f;
                    points[i] = new Vector2(32f + Mathf.Cos(a) * r, 31f + Mathf.Sin(a) * r);
                }
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float d = EdgeDistance(p, points);
                        float alpha = Mathf.Clamp01(Inside(p, points) ? 0.5f + d : 0.5f - d);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f + 0.5f));
                    }
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "ObjectiveHud Star", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _star = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                _star.name = tex.name; _star.hideFlags = HideFlags.DontSave;
                return _star;
            }
        }

        private static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        private static float EdgeDistance(Vector2 p, Vector2[] poly)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], ab = poly[i] - poly[j];
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        private void Awake() => Build();

        private void OnEnable()
        {
            Objectives.Changed += OnChanged;
            Objectives.StarAwarded += OnStar;
            Objectives.ZoneEntered += OnZone;
            SceneManager.activeSceneChanged += OnActiveScene;
            _stepsHere = Objectives.StepsIn(SceneManager.GetActiveScene().name);
            Snap();
            Hint();
        }

        private void OnDisable()
        {
            Objectives.Changed -= OnChanged;
            Objectives.StarAwarded -= OnStar;
            Objectives.ZoneEntered -= OnZone;
            SceneManager.activeSceneChanged -= OnActiveScene;
        }

        private void OnActiveScene(Scene from, Scene to)
        {
            _stepsHere = Objectives.StepsIn(to.name);
            _flatUntil = float.NegativeInfinity;
            Snap();
        }

        /// <summary>A star: the card slides in and its counter pops (once the card is in, if it was hidden).</summary>
        private void OnStar(string id, string title)
        {
            float now = Time.unscaledTime;
            _popAt = _group.alpha >= 1f ? now : now + (1f - _group.alpha) * Objectives.Set.fadeSeconds;
            Counter();
            Request(0f);
        }

        /// <summary>This PC's player came into a zone (D-0224): the card slides in, its star line that zone's.</summary>
        private void OnZone(int zone)
        {
            Counter();
            Request(0f);
        }

        /// <summary>The stall nudge (D-0221): the card slides in and swells a few beats (ObjectiveSet > Pulse Seconds,
        /// Swell, Beats) so the eye goes to the step. Nothing if the card is not made.</summary>
        public static void Pulse()
        {
            if (_instance == null) return;
            _instance._pulseAt = Time.unscaledTime;
            _instance.Request(Objectives.Set.pulseSeconds);
        }

        /// <summary>News (D-0224): the card slides in for ObjectiveSet's Show Seconds (Gap, Pit and Dab call it when they
        /// say the step). Nothing if the card is not made.</summary>
        public static void Show()
        {
            if (_instance != null) _instance.Request(0f);
        }

        /// <summary>The card shows until Show Seconds (and <paramref name="extra"/> seconds more) from now, or longer if it was
        /// already asked to; the chart line is read again for the device used last.</summary>
        private void Request(float extra)
        {
            ObjectiveSet set = Objectives.Set;
            _showUntil = Mathf.Max(_showUntil, Time.unscaledTime + set.showSeconds + Mathf.Max(0f, extra));
            Hint();
        }

        /// <summary>The chart line: the keyboard's or the pad's way to the Sticker Chart, or nothing with the chart off.</summary>
        private void Hint()
        {
            ObjectiveSet set = Objectives.Set;
            string text = !set.chartOn ? "" : DrivingHud.UsingPad() ? (set.padPeek ? set.hintPad : set.hintPadPause) : set.hintKeys;
            text = text ?? "";
            if (text == _shownHint) return;
            _shownHint = text;
            Layout();
        }

        /// <summary>The card may be on the screen now: no menu, key sheet or console, in play (not online, not a batch run,
        /// the set On), not the opening, not Build Mode, not a team match.</summary>
        private static bool CanShow() =>
            !(PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen) && Objectives.Live
            && !Opening.Playing && !ToastHud.Busy && !StarGot.TakesScreen && !GunSnatch.CameraBusy
            && GameMode.Current != GameMode.Mode.Build && !TeamMatch.Running;

        /// <summary>A step finished or the save was read again. A step finished while the card shows: tick, then slide.
        /// Anything else (a load, New Game, another slot): the card shows the new state at once.</summary>
        private void OnChanged()
        {
            ObjectiveStep now = Objectives.Current;
            if (_phase == Phase.Tick) { _pending = now; Counter(); return; }   // the tick runs on; the slide brings the newest
            if (now == _shown) { Counter(); Layout(); return; }
            bool finished = _shown != null && Objectives.StepDone(_shown.id) && CanShow();
            if (!finished) { Snap(); return; }
            Request(Objectives.Set.tickSeconds + Objectives.Set.slideSeconds);   // the tick and the slide, then Show Seconds
            _phase = Phase.Tick; _phaseAt = Time.unscaledTime; _pending = now;
            _tick.enabled = true;
            StepAlpha(0.55f);
            Counter();
        }

        /// <summary>The step's words' see-through (both lines in the pixel look).</summary>
        private void StepAlpha(float alpha)
        {
            _step.alpha = alpha;
            if (_stepRest != null) _stepRest.alpha = alpha;
        }

        /// <summary>Shows the state as it is, with no tick or slide.</summary>
        private void Snap()
        {
            _phase = Phase.Still; _pending = null;
            _shown = Objectives.Current;
            if (_tick != null) _tick.enabled = false;
            Counter();
            Layout();
        }

        /// <summary>The star line: the current zone's stars and its name (D-0224), or all the stars outside every zone (or in
        /// a zone with none).</summary>
        private void Counter()
        {
            int zone = Objectives.CurrentZone, count = 0, total = 0;
            if (zone >= 0) { count = Objectives.ZoneStarCount(zone, out total); if (total == 0) zone = -1; }
            if (zone < 0) { count = Objectives.StarCount; total = Objectives.StarTotal; }
            if (count == _shownCount && total == _shownTotal && zone == _shownZone) return;
            _shownCount = count; _shownTotal = total; _shownZone = zone;
            ObjectiveSet set = Objectives.Set;
            if (_pixel)
            {
                // The pixel heading: the zone's name over its count (his mockup splits the star line in two).
                ChartZone here = zone >= 0 ? Objectives.ZoneAt(zone) : null;
                _zoneWords = here != null ? (string.IsNullOrWhiteSpace(here.title) ? here.room : here.title) : "";
                _count.text = Objectives.Format(set.counterFormat, count, total);
                Layout();
                return;
            }
            if (zone < 0) _count.text = Objectives.Format(set.counterFormat, count, total);
            else
            {
                ChartZone z = Objectives.ZoneAt(zone);
                _count.text = ChartWords.Format(set.zoneCounterFormat, count, total, string.IsNullOrWhiteSpace(z.title) ? z.room : z.title);
            }
            Layout();
        }

        private void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            ObjectiveSet set = Objectives.Set;
            if (_phase == Phase.Tick && now - _phaseAt >= set.tickSeconds)
            {
                _tick.enabled = false;
                _shown = _pending; _pending = null;
                Layout();
                if (_shown != null) { _phase = Phase.Slide; _phaseAt = now; StepAlpha(0f); }
                else _phase = Phase.Still;
            }

            // New Game's goal (D-0224): the opening has just ended.
            bool opening = Opening.Playing;
            if (_wasOpening && !opening) Request(0f);
            _wasOpening = opening;

            bool content = _stepsHere ? _shown != null || _phase == Phase.Tick : Objectives.StarTotal > 0;
            if (ToastHud.Busy || StarGot.TakesScreen || GunSnatch.CameraBusy) _showUntil += dt;
            bool news = set.cardAlwaysOn || now < _showUntil || _phase != Phase.Still || (_stepsHere && set.cardStaysAtFirst && Objectives.AtStart);   // D-0570: it stays through the first steps
            bool want = content && news && CanShow() && !StickerChart.IsOpen;
            _group.alpha = Mathf.MoveTowards(_group.alpha, want ? 1f : 0f, dt / Mathf.Max(0.01f, set.fadeSeconds));
            if (_group.alpha <= 0f) { _y = -1f; return; }   // placed afresh when it shows again
            if (now >= _hintAt) { _hintAt = now + 0.5f; Hint(); }   // the keyboard or the pad, twice a second while it shows

            // The letters' strip shares the corner: while it can show (in a zone with letters, and its seconds after),
            // the card sits under it.
            FlatZone zone = FlatZone.Current;
            if (zone != null)
            {
                FlatLetter.Mask(zone, out int present, out _);
                if (present != 0) _flatUntil = now + Mathf.Max(0f, zone.Settings.stripSeconds);
            }
            float top = now < _flatUntil ? _top + FlatStrip : _top;
            float y = _y < 0f ? top : Mathf.Lerp(_y, top, 1f - Mathf.Exp(-12f * dt));
            if (Mathf.Abs(y - top) < 0.05f) y = top;
            if (_pixel) y = Mathf.Round(y);   // whole pixels: the frame stays sharp while it slides
            if (y != _y) { _y = y; _card.anchoredPosition = new Vector2(_left, -y); }

            if (_phase == Phase.Slide)
            {
                float t = Mathf.Clamp01((now - _phaseAt) / Mathf.Max(0.01f, set.slideSeconds));
                float ease = 1f - (1f - t) * (1f - t);
                float slide = (1f - ease) * SlideFrom;
                _stepRt.anchoredPosition = new Vector2(_stepX + (_pixel ? Mathf.Round(slide) : slide), 0f);
                StepAlpha(t);
                if (t >= 1f) _phase = Phase.Still;
            }

            // The nudge's pulse: beats of a swell, eased in and out (the card's corner stays put; it is its pivot).
            float u = (now - _pulseAt) / Mathf.Max(0.05f, set.pulseSeconds);
            if (u >= 0f && u < 1f)
            {
                float swell = 1f + set.pulseSwell * Mathf.Abs(Mathf.Sin(u * Mathf.PI * Mathf.Max(1, set.pulseBeats)));
                _card.localScale = new Vector3(swell, swell, 1f);
            }
            else if (_card.localScale.x != 1f) _card.localScale = Vector3.one;

            float p = Mathf.Clamp01((now - _popAt) / Mathf.Max(0.01f, set.popSeconds));
            if (p >= 1f && _starIcon.localScale.x == 1f) return;   // still: nothing is touched (no canvas rebuild)
            float scale = p < 1f ? Mathf.LerpUnclamped(PopFrom, 1f, EaseOutBack(p)) : 1f;
            _starIcon.localScale = new Vector3(scale, scale, 1f);
        }

        private static float EaseOutBack(float t) { const float k = 1.70158f; t -= 1f; return 1f + (k + 1f) * t * t * t + k * t * t; }

        /// <summary>Sizes the card round what it shows: the goal and the step in the house, the counter everywhere. Run on
        /// a change only.</summary>
        private void Layout()
        {
            if (_card == null) return;
            if (_pixel) { LayoutPixel(); return; }
            bool steps = _stepsHere && _shown != null;
            _goalRt.gameObject.SetActive(steps);
            _stepRow.gameObject.SetActive(steps);
            float maxText = MaxWide - Pad * 2f;
            float inner = 0f, y = Pad;
            if (steps)
            {
                _goal.text = Objectives.Goal;
                _step.text = _shown.text;
                Vector2 goalSize = _goal.GetPreferredValues(_goal.text, maxText, 0f);
                Vector2 stepSize = _step.GetPreferredValues(_step.text, maxText - Box - BoxGap, 0f);
                float stepW = Mathf.Min(stepSize.x + 2f, maxText - Box - BoxGap);
                inner = Mathf.Max(Mathf.Min(goalSize.x + 2f, maxText), Box + BoxGap + stepW);
                _goalRt.anchoredPosition = new Vector2(Pad, -y); _goalRt.sizeDelta = new Vector2(maxText, goalSize.y);
                y += goalSize.y + RowGap;
                float rowH = Mathf.Max(Box, stepSize.y);
                _stepRow.anchoredPosition = new Vector2(Pad, -y); _stepRow.sizeDelta = new Vector2(maxText, rowH);
                _stepRt.sizeDelta = new Vector2(stepW, rowH);
                if (_phase != Phase.Slide) { _stepRt.anchoredPosition = new Vector2(Box + BoxGap, 0f); _step.alpha = 1f; }
                y += rowH + RowGap;
            }
            Vector2 countSize = _count.GetPreferredValues(_count.text, maxText, 0f);
            inner = Mathf.Max(inner, Icon + IconGap + countSize.x + 2f);
            _starRow.anchoredPosition = new Vector2(Pad, -y); _starRow.sizeDelta = new Vector2(maxText, Icon);
            y += Icon;
            // The chart line (D-0224) under the stars.
            bool hint = !string.IsNullOrWhiteSpace(_shownHint);
            _hintRt.gameObject.SetActive(hint);
            if (hint)
            {
                _hint.text = _shownHint;
                Vector2 hintSize = _hint.GetPreferredValues(_hint.text, maxText, 0f);
                inner = Mathf.Max(inner, Mathf.Min(hintSize.x + 2f, maxText));
                y += RowGap;
                _hintRt.anchoredPosition = new Vector2(Pad, -y); _hintRt.sizeDelta = new Vector2(maxText, hintSize.y);
                y += hintSize.y;
            }
            y += Pad;
            _card.sizeDelta = new Vector2(Mathf.Clamp(inner + Pad * 2f, MinWide, MaxWide), y);
        }

        // ---------- building ----------

        private void Build()
        {
            var font = Resources.Load<TMP_FontAsset>(FontPath);
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 35;   // under the letters' strip (36) and the toasts (60)
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = BuildUiKit.HudMatch;   // by screen height (D-0133)
            _group = canvasGo.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.interactable = false; _group.alpha = 0f;
            if (PixelKit.On) { BuildPixel(canvasGo.transform); return; }

            Vector2 topLeft = new Vector2(0f, 1f), middle = new Vector2(0.5f, 0.5f);
            _card = BuildUiKit.Rect("Objectives", canvasGo.transform, topLeft, topLeft, topLeft, new Vector2(Left, -Top), new Vector2(MinWide, 100f));
            HudShapes.RoundedImage(BuildUiKit.Rect("Shadow", _card, Vector2.zero, Vector2.one, middle, new Vector2(0f, -Shadow), Vector2.zero), Ink, Round);
            HudShapes.RoundedImage(BuildUiKit.Rect("Outline", _card, Vector2.zero, Vector2.one, middle, Vector2.zero, Vector2.zero), Ink, Round);
            HudShapes.RoundedImage(BuildUiKit.Rect("Fill", _card, Vector2.zero, Vector2.one, middle, Vector2.zero, new Vector2(-Outline * 2f, -Outline * 2f)), Card, Round - Outline);

            // Line 1: the big goal, small capitals.
            _goalRt = BuildUiKit.Rect("Goal", _card, topLeft, topLeft, topLeft, new Vector2(Pad, -Pad), new Vector2(MaxWide - Pad * 2f, 24f));
            _goal = Text(_goalRt, font, GoalLetters, Label, FontStyles.Bold | FontStyles.UpperCase, false);
            _goal.characterSpacing = 4f;

            // Line 2: the tick box and the step.
            _stepRow = BuildUiKit.Rect("Step", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(MaxWide - Pad * 2f, Box));
            var box = BuildUiKit.Rect("Box", _stepRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(Box, Box));
            HudShapes.RoundedImage(box, Ink, 8f);
            HudShapes.RoundedImage(BuildUiKit.Rect("Fill", box, Vector2.zero, Vector2.one, middle, Vector2.zero, new Vector2(-6f, -6f)), BoxFill, 5f);
            _tick = BuildUiKit.Rect("Tick", box, middle, middle, middle, new Vector2(1f, 1f), new Vector2(Box + 6f, Box + 6f)).gameObject.AddComponent<Image>();
            _tick.sprite = HudShapes.Check; _tick.color = Ink; _tick.raycastTarget = false; _tick.enabled = false;
            _stepRt = BuildUiKit.Rect("Words", _stepRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Box + BoxGap, 0f), new Vector2(200f, Box));
            _step = Text(_stepRt, font, StepLetters, Ink, FontStyles.Normal, true);
            _step.alignment = TextAlignmentOptions.MidlineLeft;

            // The star counter.
            _starRow = BuildUiKit.Rect("Stars", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(MaxWide - Pad * 2f, Icon));
            _starIcon = BuildUiKit.Rect("Star", _starRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), middle, new Vector2(Icon * 0.5f, 0f), new Vector2(Icon, Icon));
            var back = BuildUiKit.Rect("Back", _starIcon, Vector2.zero, Vector2.one, middle, new Vector2(0f, -2f), new Vector2(8f, 8f)).gameObject.AddComponent<Image>();
            back.sprite = StarSprite; back.color = Ink; back.raycastTarget = false;
            var face = BuildUiKit.Rect("Face", _starIcon, Vector2.zero, Vector2.one, middle, new Vector2(0f, 1f), Vector2.zero).gameObject.AddComponent<Image>();
            face.sprite = StarSprite; face.color = Gold; face.raycastTarget = false;
            var countRt = BuildUiKit.Rect("Count", _starRow, Vector2.zero, Vector2.one, middle, new Vector2((Icon + IconGap) * 0.5f, 0f), new Vector2(-(Icon + IconGap), 0f));
            _count = Text(countRt, font, CountLetters, Ink, FontStyles.Bold, false);
            _count.alignment = TextAlignmentOptions.MidlineLeft;

            // The chart line (D-0224): small, in the label brown, a little faded.
            _hintRt = BuildUiKit.Rect("ChartHint", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(MaxWide - Pad * 2f, 20f));
            _hint = Text(_hintRt, font, HintLetters, new Color(Label.r, Label.g, Label.b, HintFade), FontStyles.Bold, false);
            _hintRt.gameObject.SetActive(false);
        }

        /// <summary>The pixel card (D-0243): the panel, the heading (zone name, sticker icon, count), the goal line, the step
        /// (tick box, its two lines), the rule and the chart line. Placed and sized by <see cref="LayoutPixel"/>.</summary>
        private void BuildPixel(Transform canvas)
        {
            _pixel = true;
            _left = PixelKit.Edge; _top = PixelKit.Edge; _stepX = PixBox + PixBoxGap;
            Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f), left = new Vector2(0f, 0.5f), right = new Vector2(1f, 0.5f), middle = new Vector2(0.5f, 0.5f);
            _card = BuildUiKit.Rect("Objectives", canvas, topLeft, topLeft, topLeft, new Vector2(_left, -_top), new Vector2(PixMinWide, 100f));
            PixelKit.Panel(_card, PixelKit.Frame.Normal);

            // The heading: the zone's name at the left; the sticker icon and the count at the right (the icon pops).
            _starRow = BuildUiKit.Rect("Heading", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(PixMaxWide - PixPadX * 2f, PixIcon));
            var zoneRt = BuildUiKit.Rect("Zone", _starRow, left, left, left, Vector2.zero, new Vector2(300f, PixIcon));
            _zone = PixelKit.Text(zoneRt, PixelKit.Body, PixelKit.Pink, true, TextAlignmentOptions.MidlineLeft, true);
            var countRt = BuildUiKit.Rect("Count", _starRow, right, right, right, Vector2.zero, new Vector2(120f, PixIcon));
            _count = PixelKit.Text(countRt, PixelKit.Body, PixelKit.Gold, true, TextAlignmentOptions.MidlineRight);
            _starIcon = BuildUiKit.Rect("Sticker", _starRow, right, right, middle, Vector2.zero, new Vector2(PixIcon, PixIcon));
            var iconPic = BuildUiKit.Rect("Picture", _starIcon, middle, middle, middle, Vector2.zero, Vector2.zero);
            PixelKit.Icon(iconPic, IconSet.Sticker, 2);

            // The goal line: lilac, under the heading.
            _goalRt = BuildUiKit.Rect("Goal", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(PixMaxWide - PixPadX * 2f, 24f));
            _goal = PixelKit.Text(_goalRt, PixelKit.Body, PixelKit.Lilac, false, TextAlignmentOptions.TopLeft);
            _goal.textWrappingMode = TextWrappingModes.Normal;

            // The step: the lilac tick box (the tick over it, cyan), the words up to a colon bold and in capitals, the rest under.
            _stepRow = BuildUiKit.Rect("Step", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(PixMaxWide - PixPadX * 2f, PixBox));
            var box = BuildUiKit.Rect("Box", _stepRow, topLeft, topLeft, topLeft, new Vector2(0f, 0f), new Vector2(PixBox, PixBox));
            PixelKit.Panel(box, PixelKit.Frame.Box).color = PixelKit.Lilac;
            var tickRt = BuildUiKit.Rect("Tick", box, middle, middle, middle, new Vector2(3f, 2f), new Vector2(24f, 18f));
            _tick = tickRt.gameObject.AddComponent<Image>();
            _tick.sprite = PixelKit.Tick; _tick.color = PixelKit.Cyan; _tick.raycastTarget = false; _tick.enabled = false;
            _stepRt = BuildUiKit.Rect("Words", _stepRow, topLeft, topLeft, topLeft, new Vector2(_stepX, 0f), new Vector2(200f, PixBox));
            _step = PixelKit.Text(BuildUiKit.Rect("Main", _stepRt, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(200f, PixBox)), PixelKit.Body, PixelKit.Cream, true, TextAlignmentOptions.TopLeft, true);
            _step.textWrappingMode = TextWrappingModes.Normal;
            _stepRest = PixelKit.Text(BuildUiKit.Rect("Rest", _stepRt, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(200f, PixBox)), PixelKit.Body, PixelKit.Lilac, false, TextAlignmentOptions.TopLeft);
            _stepRest.textWrappingMode = TextWrappingModes.Normal;

            // The chart line under a deep purple rule: the key's glyph and its words.
            _hintRt = BuildUiKit.Rect("ChartHint", _card, topLeft, topLeft, topLeft, Vector2.zero, new Vector2(PixMaxWide - PixPadX * 2f, PixelKit.Glyph + PixRuleGap + 2f));
            var rule = BuildUiKit.Rect("Rule", _hintRt, topLeft, topRight, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));
            PixelKit.Block(rule, PixelKit.Deep);
            _hintRow = new PixelKit.KeyRow(_hintRt, "Keys", PixelKit.Body, PixelKit.Lilac, PixelKit.Glyph, 8f, 12f, 16f, false);
            RectTransform keys = _hintRow.Root;
            keys.anchorMin = keys.anchorMax = new Vector2(0f, 0f);
            keys.anchoredPosition = new Vector2(0f, PixelKit.Glyph * 0.5f);
            _hintRt.gameObject.SetActive(false);
        }

        /// <summary>Sizes the pixel card round what it shows (on a change only): the heading, the goal line in the house, the
        /// step and its tick box in the house, the chart line.</summary>
        private void LayoutPixel()
        {
            bool steps = _stepsHere && _shown != null;
            float maxText = PixMaxWide - PixPadX * 2f, inner = 0f, y = PixPadTop;

            // The heading: the zone's name (outside every zone in the house: the goal) and the count with its icon.
            string heading = _zoneWords.Length > 0 ? _zoneWords : steps ? Objectives.Goal : "";
            _zone.text = heading;
            float countWide = PixelKit.Wide(_count, _count.text);
            ((RectTransform)_count.transform).sizeDelta = new Vector2(countWide, PixIcon);
            _starIcon.anchoredPosition = new Vector2(-countWide - PixIconGap - PixIcon * 0.5f, 0f);
            float right = countWide + PixIconGap + PixIcon;
            float zoneWide = heading.Length > 0 ? Mathf.Min(PixelKit.Wide(_zone, heading), maxText - right - PixIconGap) : 0f;
            ((RectTransform)_zone.transform).sizeDelta = new Vector2(Mathf.Max(0f, zoneWide), PixIcon);
            inner = zoneWide + (zoneWide > 0f ? PixIconGap * 2f : 0f) + right;
            _starRow.anchoredPosition = new Vector2(PixPadX, -y); _starRow.sizeDelta = new Vector2(maxText, PixIcon);
            y += PixIcon;

            // The goal line, in the house and in a zone (outside every zone the heading carries it already).
            bool goal = steps && PixelKit.GoalLine && _zoneWords.Length > 0 && !string.IsNullOrWhiteSpace(Objectives.Goal);
            _goalRt.gameObject.SetActive(goal);
            if (goal)
            {
                _goal.text = Objectives.Goal;
                Vector2 size = _goal.GetPreferredValues(_goal.text, maxText, 0f);
                inner = Mathf.Max(inner, Mathf.Min(Mathf.Ceil(size.x), maxText));
                y += PixLineGap;
                _goalRt.anchoredPosition = new Vector2(PixPadX, -y); _goalRt.sizeDelta = new Vector2(maxText, Mathf.Ceil(size.y));
                y += Mathf.Ceil(size.y);
            }

            // The step: the words up to its first colon, then the rest (its first letter a capital) under them.
            _stepRow.gameObject.SetActive(steps);
            if (steps)
            {
                y += PixGap;
                string text = _shown.text ?? "";
                int cut = text.IndexOf(": ", System.StringComparison.Ordinal);
                string main = cut > 0 ? text.Substring(0, cut) : text;
                string rest = cut > 0 ? text.Substring(cut + 2).Trim() : "";
                if (rest.Length > 0) rest = char.ToUpperInvariant(rest[0]) + rest.Substring(1);
                float wordsMax = maxText - _stepX;
                _step.text = main;
                Vector2 mainSize = _step.GetPreferredValues(main, wordsMax, 0f);
                Vector2 restSize = Vector2.zero;
                _stepRest.text = rest;
                _stepRest.gameObject.SetActive(rest.Length > 0);
                if (rest.Length > 0) restSize = _stepRest.GetPreferredValues(rest, wordsMax, 0f);
                float wordsWide = Mathf.Ceil(Mathf.Min(Mathf.Max(mainSize.x, restSize.x) + 2f, wordsMax));
                float mainHigh = Mathf.Ceil(mainSize.y), restHigh = rest.Length > 0 ? Mathf.Ceil(restSize.y) : 0f;
                var mainRt = (RectTransform)_step.transform;
                mainRt.anchoredPosition = Vector2.zero; mainRt.sizeDelta = new Vector2(wordsWide, mainHigh);
                var restRt = (RectTransform)_stepRest.transform;
                restRt.anchoredPosition = new Vector2(0f, -(mainHigh + PixLineGap)); restRt.sizeDelta = new Vector2(wordsWide, restHigh);
                float high = Mathf.Max(PixBox, mainHigh + (rest.Length > 0 ? PixLineGap + restHigh : 0f));
                _stepRow.anchoredPosition = new Vector2(PixPadX, -y); _stepRow.sizeDelta = new Vector2(maxText, high);
                _stepRt.sizeDelta = new Vector2(wordsWide, high);
                if (_phase != Phase.Slide) { _stepRt.anchoredPosition = new Vector2(_stepX, 0f); StepAlpha(1f); }
                inner = Mathf.Max(inner, _stepX + wordsWide);
                y += high;
            }

            // The chart line (D-0224) under its rule.
            bool hint = !string.IsNullOrWhiteSpace(_shownHint);
            _hintRt.gameObject.SetActive(hint);
            if (hint)
            {
                _hintRow.Colon(_shownHint);
                y += PixGap;
                float high = 2f + PixRuleGap + PixelKit.Glyph;
                _hintRt.anchoredPosition = new Vector2(PixPadX, -y); _hintRt.sizeDelta = new Vector2(maxText, high);
                inner = Mathf.Max(inner, Mathf.Min(_hintRow.Width, maxText));
                y += high;
            }
            y += PixPadBottom;
            float cardWide = Mathf.Round(Mathf.Clamp(inner + PixPadX * 2f, PixMinWide, PixMaxWide));
            _card.sizeDelta = new Vector2(cardWide, Mathf.Round(y));
            // The rows span the card as it is, not its widest: the count (anchored at the heading's right) and the chart
            // line's rule ran past a narrower card's frame (26 Nov).
            float rows = cardWide - PixPadX * 2f;
            _starRow.sizeDelta = new Vector2(rows, _starRow.sizeDelta.y);
            _goalRt.sizeDelta = new Vector2(rows, _goalRt.sizeDelta.y);
            _stepRow.sizeDelta = new Vector2(rows, _stepRow.sizeDelta.y);
            _hintRt.sizeDelta = new Vector2(rows, _hintRt.sizeDelta.y);
        }

        private static TextMeshProUGUI Text(RectTransform rt, TMP_FontAsset font, float size, Color colour, FontStyles style, bool wrap)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size; t.fontStyle = style; t.color = colour; t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }
    }
}
