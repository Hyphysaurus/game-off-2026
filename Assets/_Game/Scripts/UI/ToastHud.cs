using System;
using System.Collections.Generic;
using System.Text;
using Febucci.TextAnimatorForUnity.TextMeshPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// Draws <see cref="Toasts"/> (D-0162): the "Toy Box" sticker cards from the HUD mockup (cream card, thick dark
    /// outline, a drop shadow, a coloured badge with the kind's icon, a small label over the line). They drop in from the
    /// top with a slight tilt, stay longer for longer lines, a refusal shakes, a repeat bumps its x-count, and the oldest
    /// leaves early when a fourth arrives. One for the whole game (kept across scene loads), hidden under menus.
    /// It also draws the BIG CARD (<see cref="Toasts.CardFor"/>, D-0203): one short line in big letters on a sticker
    /// card of the moment's own colour, a little over the middle of the screen (clear of a player standing in the
    /// middle), tilted. It pops in, its letters bounce (TextFx), it holds for a breath and swells away. One at a time:
    /// a new one takes the place of the last.
    /// And the SPEECH STICKER (<see cref="Toasts.Say"/>, D-0213): the toy itself talking. The same sticker card in a paler
    /// cream with no badge, a tail on its bottom edge pointing down at the toy, its words typed out letter by letter on
    /// real time (Text Animator shows each letter, each one growing in), one word wobbling, then held while it is read.
    /// It goes to the top of the stack, is never pushed out early by other toasts, and waits (does not run on) while the
    /// pause menu is open.
    /// THE PIXEL LOOK (D-0243, PixelKit > Pixel On), his mockup's: each toast is a pixel panel, its frame by kind (a tip
    /// cyan with a cyan "?" badge, a "got it" gold with the gold star, a refusal pink with the lock, a warning pink with a
    /// pink "!" badge, a core purple with the shift icon), its label (or title) in capitals in the frame's colour over the
    /// line (lilac under a title, cream under a label); bold words are cyan key caps. The speech sticker is cream with a cyan
    /// frame and a stepped tail under its middle, its words in dark purple (big when the line fits on one line, else body
    /// size), the wobble word purple and bold; an older line of the toy's goes quiet (dim frame, no tail). The big card is
    /// the moment's colour in an ink pixel frame. Nothing tilts (pixels stay square); the drops, shakes and bumps are kept.
    /// </summary>
    public sealed class ToastHud : MonoBehaviour
    {
        private const string FontPath = "HUD/Fredoka SDF";
        private const int MaxShown = 3;
        private const float Top = 26f, Gap = 14f, MaxTextWidth = 640f, Badge = 52f, Pad = 16f, Outline = 4f, Shadow = 6f;
        private const float InSeconds = 0.35f, OutSeconds = 0.35f;
        // The big card, at 1920 by 1080: its letters, the card round them, where it stands (over the middle), its tilt,
        // and its life (pop in, hold, swell away).
        private const float CardLetters = 96f, CardSpacing = 4f, CardPadX = 56f, CardPadY = 20f, CardOutline = 7f, CardShadow = 10f, CardRound = 34f;
        private const float CardRise = 190f, CardTilt = -2.5f, CardWidest = 1500f;
        private const float CardIn = 0.3f, CardHold = 1.2f, CardOut = 0.35f, CardFrom = 0.45f, CardSwell = 0.18f;
        // The speech sticker, at 1920 by 1080: its letters, the padding round them, its tail (a square turned 45 degrees,
        // half of it below the card) and where along the bottom edge the tail sits (share of the card's width from the left).
        private const float SayLetters = 28f, SayPadX = 24f, SayTail = 26f, SayTailAt = 0.3f, SayTilt = -1f;
        private static readonly Color Ink = new Color32(0x1f, 0x1b, 0x2e, 0xff);
        // The pixel look (D-0243), his mockup's numbers: padding inside the frame (frame 4 + 16 sides, 4 + 12 top and
        // bottom), the icon's gap to the words, the gap under the label, the widest words, the x-count's room, the badge's
        // side; the speech card's padding (4 + 22 sides) and the tail's height; an older line's see-through; the big card's
        // words and padding.
        private const float PixPadX = 20f, PixPadY = 16f, PixIconGap = 16f, PixLabelGap = 6f, PixMaxText = 560f, PixCount = 40f, PixBadge = 36f;
        private const float PixSayPadX = 26f, PixTail = 14f, PixQuietAlpha = 0.72f, PixCardPadX = 48f, PixCardPadY = 20f;
        // D-0406: block letters, canvas pixels to a letter pixel: 4 on the big card (the frames' line), 2 on the star toast.
        // The star toast's rows: the gap between them, the room pips' size and gap (canvas pixels to an icon pixel, pixels).
        private const int CardBlockPixels = 4, StarBlockPixels = 2, PipScale = 2;
        private const float StarRowGap = 8f, PipGap = 4f;
        // D-0407: the new star colouring in its slot: wait after the card lands, the fill's length, the bump after it.
        private const float PipFillDelay = 0.15f, PipFillSeconds = 0.45f, PipBumpSeconds = 0.22f, PipBump = 0.3f;
        private static readonly Color SayInk = new Color32(0x24, 0x11, 0x3D, 0xff);   // his mockup's words on cream
        private bool _pixel;
        private PixelKit _kit;   // its speech card settings (26 Nov: larger, bolder, lower)
        /// <summary>The toy's speech card sits low (PixelKit > Speech At Bottom; the pixel look only).</summary>
        private bool SpeechLow => _pixel && _kit != null && _kit.speechAtBottom;
        /// <summary>The spoken line's size on one line (PixelKit > Speech Size; the first pixel HUD's 24 without the kit).</summary>
        private int SpeechSize => _kit != null && _kit.speechSize > 0 ? _kit.speechSize : PixelKit.Big;
        /// <summary>How far apart the line's two drawings are, whole pixels (PixelKit > Speech Heavier; 0 = drawn once).</summary>
        private float SpeechHeavier => _kit != null ? Mathf.Max(0f, Mathf.Round(_kit.speechHeavier)) : 0f;

        private struct Look { public Color fill, badge, label; public string name; public UiAudio.Kind sound; public float seconds; }

        private static Look LookOf(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Got: return new Look { fill = Hex(0xfff7e0), badge = Hex(0xffd166), label = Hex(0x92400e), name = "GOT IT", sound = UiAudio.Kind.Confirm, seconds = 4f };
                case ToastKind.Refused: return new Look { fill = Hex(0xffe1dc), badge = Hex(0xf87171), label = Hex(0xb42318), name = "CAN'T", sound = UiAudio.Kind.Denied, seconds = 2.6f };
                case ToastKind.Warning: return new Look { fill = Hex(0xfef3c7), badge = Hex(0xfbbf24), label = Hex(0x92400e), name = "WATCH OUT", sound = UiAudio.Kind.Toast, seconds = 4f };
                case ToastKind.Core: return new Look { fill = Hex(0xede9fe), badge = Hex(0xc4b5fd), label = Hex(0x6d28d9), name = "CORE", sound = UiAudio.Kind.Win, seconds = 4f };
                case ToastKind.Say: return new Look { fill = Hex(0xfffdf6), badge = Hex(0xfffdf6), label = Hex(0x6d28d9), name = "", sound = UiAudio.Kind.Toast, seconds = 4.5f };   // its sound and hold come from its SayStyle
                default: return new Look { fill = Hex(0xe0f2fe), badge = Hex(0x8ecae6), label = Hex(0x0369a1), name = "TIP", sound = UiAudio.Kind.Toast, seconds = 5f };
            }
        }

        private sealed class Card
        {
            public RectTransform rt;
            public CanvasGroup group;
            public TextMeshProUGUI count;
            public string text, title;
            public string topic;   // D-0300: a running count's name ("" for none): a newer line of it replaces this one
            public ToastKind kind;
            public int times = 1;
            public float born, until, bumped = -1f, height, y, tilt;
            public string speaker;   // someone in the world who says it (D-0609); null: the toy itself
            // A speech sticker's (Say) only: room its tail takes below the card, its letters' animator, when each letter
            // shows (seconds after typeFrom), how many show so far, and whether the typing is over.
            public float below, typeFrom;
            public TextAnimator_TMP anim;
            public float[] letterAt;
            public int shown;
            public bool typed;
            // The pixel look's speech card (D-0243): its frame and tail, and whether it has gone quiet (an older line).
            public Image frame;
            public RectTransform tail;
            public bool quiet;
            public TextAnimator_TMP anim2;   // the heavier look's second drawing of the line (26 Nov), typed in step with anim
            public RectTransform pip;        // D-0406: the star toast's newest room pip (D-0407: its grey slot colours in)
            public Image pipFill;            // D-0407: the gold star over that slot, filled from the bottom row by row
        }

        /// <summary>A line the toy will say once its wait is over (SayStyle.delay).</summary>
        private sealed class Waiting
        {
            public string text, title;
            public SayStyle style;
            public float at;
        }

        /// <summary>The big card on screen now (one at a time).</summary>
        private sealed class BigCard
        {
            public RectTransform rt;
            public CanvasGroup group;
            public float born, until;
        }

        private static ToastHud _instance;
        private readonly List<Card> _cards = new List<Card>();
        private readonly List<Waiting> _waiting = new List<Waiting>();

        // D-0266: cards wait here for their turn (ToastPacingSettings): one at a time, a gap apart, the toy's lines first.
        private sealed class Queued
        {
            public bool essential;
            public bool say;
            public string text, title;
            public string topic;   // D-0300: see Card.topic
            public ToastKind kind;
            public SayStyle style;
            public float asked;
            public StarNews star;   // D-0406: a gold star's toast (null for any other)
        }
        private readonly List<Queued> _queue = new List<Queued>();
        private float _nextAt;
        private BigCard _big;
        private RectTransform _root;
        private CanvasGroup _group;
        private TMP_FontAsset _font;
        private int _made;
        /// <summary>Reading or waiting to read a message; querying this never creates a HUD.</summary>
        public static bool Busy => _instance != null && (_instance._cards.Count > 0 || _instance._queue.Count > 0 || _instance._waiting.Count > 0 || _instance._big != null || Time.unscaledTime < _instance._nextAt);
        /// <summary>True once the HUD has been made (asking never makes it).</summary>
        public static bool Exists => _instance != null;
        public static bool Reading => _instance != null && (_instance._cards.Count > 0 || _instance._big != null);
        public static void ClearForOpening()
        {
            if (_instance == null) return;
            foreach (var card in _instance._cards) if (card.rt != null) Destroy(card.rt.gameObject);
            _instance._cards.Clear(); _instance._queue.Clear(); _instance._waiting.Clear();
            if (_instance._big != null && _instance._big.rt != null) Destroy(_instance._big.rt.gameObject);
            _instance._big = null; _instance._nextAt = 0f;
        }

        public static ToastHud Get()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("ToastHud");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ToastHud>();
            _instance.Build();
            return _instance;
        }

        public void Add(string text, ToastKind kind, string title, bool essential = false, string topic = null, StarNews star = null)
        {
            text ??= ""; title ??= ""; topic ??= "";
            float now = Time.unscaledTime;
            var look = LookOf(kind);
            ToastPacingSettings pace = ToastPacingSettings.Load();
            if (topic.Length > 0)
            {
                // D-0300: a running count ("Monsters knocked out: 2 of 4"). A line of it still waiting takes the new words
                // in its place in the queue (the count never shows an older number after a newer one); a line of it up
                // now leaves early, as it is out of date.
                foreach (var q in _queue)
                    if (!q.say && q.topic == topic)
                    {
                        q.text = text; q.title = title; q.kind = kind; q.asked = now; q.essential |= essential;
                        return;
                    }
                foreach (var c in _cards)
                    if (c.topic == topic && c.text != text) c.until = Mathf.Min(c.until, now + OutSeconds);
            }
            if (pace.paced)
            {
                // Already up: it counts up as before. Already waiting: no second copy.
                foreach (var c in _cards)
                    if (c.kind == kind && c.text == text && c.title == title && now < c.until - OutSeconds) { Bump(c, look, text, now); return; }
                foreach (var q in _queue)
                    if (!q.say && q.kind == kind && q.text == text && q.title == title) return;
                _queue.Add(new Queued { say = false, text = text, title = title, topic = topic, kind = kind, asked = now, essential = essential || kind == ToastKind.Got, star = star });
                return;
            }
            Show(text, kind, title, topic, star);
        }

        /// <summary>D-0300: a running count is over (the bedroom gate opened): its line still waiting is dropped, and its
        /// line up now leaves early.</summary>
        public void Withdraw(string topic)
        {
            if (string.IsNullOrEmpty(topic)) return;
            for (int i = _queue.Count - 1; i >= 0; i--)
                if (_queue[i].topic == topic) _queue.RemoveAt(i);
            float now = Time.unscaledTime;
            foreach (var c in _cards)
                if (c.topic == topic) c.until = Mathf.Min(c.until, now + OutSeconds);
        }

        private void Bump(Card c, Look look, string text, float now)
        {
            c.times++;
            c.count.text = "x" + c.times;
            c.until = now + Life(look, text);
            c.bumped = now;
            UiAudio.Play(look.sound);
        }

        /// <summary>A toast card now (the queue's turn came, or pacing is off).</summary>
        private void Show(string text, ToastKind kind, string title, string topic = "", StarNews star = null)
        {
            float now = Time.unscaledTime;
            var look = LookOf(kind);
            foreach (var c in _cards)
                if (c.kind == kind && c.text == text && c.title == title && now < c.until - OutSeconds)
                {
                    c.times++;
                    c.count.text = "x" + c.times;
                    c.until = now + Life(look, text);
                    c.bumped = now;
                    UiAudio.Play(look.sound);
                    return;
                }
            if (_cards.Count >= MaxShown) LeaveEarly(now);
            var card = !_pixel ? Make(text, kind, title, look)
                     : star != null && StarToastReady ? MakeStarPixel(star, text, title)
                     : MakePixel(text, kind, title, look);
            card.born = now; card.until = now + Life(look, text);
            card.topic = topic ?? "";
            card.tilt = _pixel ? 0f : (_made++ % 2 == 0 ? -1.4f : 1f);
            card.y = -1f;   // placed on its first frame (Update), then the drop-in comes from the offset
            _cards.Add(card);
            ToastLog.Add(false, kind, title, text);   // D-0266: the review log
            UiAudio.Play(look.sound);
        }

        private static float Life(Look look, string text) => look.seconds + Mathf.Clamp(text.Length * 0.03f, 0f, 3f);

        /// <summary>A fourth card is coming: the oldest card that is not the toy talking leaves early (a line being read
        /// is never pushed out).</summary>
        private void LeaveEarly(float now)
        {
            foreach (var c in _cards)
                if (c.kind != ToastKind.Say) { c.until = Mathf.Min(c.until, now + OutSeconds); return; }
        }

        /// <summary>The toy says <paramref name="text"/> (<see cref="Toasts.Say"/>): now, or after its style's delay.</summary>
        public void AddSay(string text, SayStyle style, string title)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (style.delay > 0f) { _waiting.Add(new Waiting { text = text, title = title ?? "", style = style, at = Time.unscaledTime + style.delay }); return; }
            QueueSay(text, style, title ?? "");
        }

        /// <summary>Someone in the world speaks (<see cref="Toasts.SpeakFor"/>): no queue, and their last line goes.</summary>
        public void Speak(string text, SayStyle style, string speaker)
        {
            for (int i = _cards.Count - 1; i >= 0; i--)
                if (_cards[i].kind == ToastKind.Say && _cards[i].speaker != null) { Destroy(_cards[i].rt.gameObject); _cards.RemoveAt(i); }
            MakeSay(text, style, speaker);
            _cards[0].speaker = speaker;
        }

        /// <summary>The toy's line goes to the front of the queue, behind its other lines (pacing on), or shows now.</summary>
        private void QueueSay(string text, SayStyle style, string title)
        {
            if (!ToastPacingSettings.Load().paced) { MakeSay(text, style, title); return; }
            int at = 0;
            while (at < _queue.Count && _queue[at].say) at++;
            _queue.Insert(at, new Queued { say = true, text = text, title = title, style = style, asked = Time.unscaledTime });
        }

        /// <summary>The next waiting card, when its turn has come (D-0266).</summary>
        private void ServeQueue(float now, bool paused)
        {
            if (_queue.Count == 0) return;
            ToastPacingSettings pace = ToastPacingSettings.Load();
            for (int i = _queue.Count - 1; i >= 0; i--)
                if (!_queue[i].say && !_queue[i].essential && now - _queue[i].asked > pace.dropAfter) _queue.RemoveAt(i);
            if (_queue.Count == 0 || paused || now < _nextAt) return;
            if (pace.holdForShiny && StarGot.TakesScreen) return;   // D-0407: not while the star only rides along (its toast is due now)
            int showing = 0;
            foreach (var c in _cards) if (now < c.until - OutSeconds) showing++;
            if (showing >= Mathf.Max(1, pace.mostOnScreen)) return;
            if (_cards.Count > 0 && pace.mostOnScreen == 1) return; // Let the previous card finish fading as well.
            Queued next = _queue[0];
            _queue.RemoveAt(0);
            if (next.say) MakeSay(next.text, next.style, next.title);
            else Show(next.text, next.kind, next.title, next.topic, next.star);
            _nextAt = now + (next.say && _queue.Count > 0 && _queue[0].say ? pace.sayGap : pace.gap);
        }

        private void MakeSay(string text, SayStyle style, string title)
        {
            float now = Time.unscaledTime;
            // The same line still up (a second New Game straight after the first): that one goes, this one types afresh.
            for (int i = _cards.Count - 1; i >= 0; i--)
                if (_cards[i].kind == ToastKind.Say && _cards[i].text == text) { Destroy(_cards[i].rt.gameObject); _cards.RemoveAt(i); }
            if (_cards.Count >= MaxShown) LeaveEarly(now);
            var card = _pixel ? MakeSpeechPixel(text, title, style) : MakeSpeech(text, title, LookOf(ToastKind.Say), style);
            card.born = now;
            card.typeFrom = now + InSeconds * 0.5f;   // the letters start as the card lands
            float typing = card.letterAt.Length > 0 ? card.letterAt[card.letterAt.Length - 1] : 0f;
            card.until = card.typeFrom + typing + Mathf.Max(0f, style.holdSeconds) + OutSeconds;
            card.tilt = _pixel ? 0f : SayTilt;
            card.y = -1f;
            _cards.Insert(0, card);   // the toy's words sit at the top: other toasts stack under them
            ToastLog.Add(true, ToastKind.Say, title, text);   // D-0266: the review log
            UiAudio.Play(style.sound);
        }

        private void Update()
        {
            bool hidden = PauseMenu.IsOpen || TitleMenu.IsOpen || Opening.Playing || StarGot.TakesScreen || KeyHelp.IsOpen || StickerChart.IsOpen;   // D-0407
            _group.alpha = hidden ? 0f : 1f;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool paused = hidden;
            if (paused)
            {
                _nextAt += dt;
                foreach (var queued in _queue) queued.asked += dt;
                if (_big != null) { _big.born += dt; _big.until += dt; }
            }
            for (int i = 0; i < _waiting.Count; i++)
            {
                var w = _waiting[i];
                if (paused) { w.at += dt; continue; }
                if (now < w.at) continue;
                _waiting.RemoveAt(i); i--;
                QueueSay(w.text, w.style, w.title);
            }
            ServeQueue(now, paused);
            float y = Top;
            float yLow = SpeechLow ? LowBase() : 0f;   // 26 Nov: the toy's lines stack up from here, the newest lowest
            bool newestSay = true;   // the pixel look: only the toy's newest line keeps its cyan frame and tail
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (paused) { c.born += dt; c.until += dt; c.typeFrom += dt; }
                if (now >= c.until)
                {
                    Destroy(c.rt.gameObject); _cards.RemoveAt(i); i--;
                    var pace = ToastPacingSettings.Load();
                    _nextAt = Mathf.Max(_nextAt, now + (c.kind == ToastKind.Say ? pace.sayGap : pace.gap));
                    continue;
                }
                if (c.kind == ToastKind.Say) Type(c, now);
                if (c.kind == ToastKind.Say && c.frame != null)
                {
                    bool quiet = !newestSay;
                    newestSay = false;
                    if (quiet != c.quiet)
                    {
                        c.quiet = quiet;
                        PixelKit.Restyle(c.frame, quiet ? PixelKit.Frame.SpeechQuiet : PixelKit.Frame.Speech);
                        if (c.tail != null) c.tail.gameObject.SetActive(!quiet);
                    }
                }
                bool low = SpeechLow && c.kind == ToastKind.Say;
                float target = low ? yLow : y;
                c.y = c.y < 0f ? target : Mathf.Lerp(c.y, target, 1f - Mathf.Exp(-14f * dt));   // slides along when one before it leaves
                float tIn = Mathf.Clamp01((now - c.born) / InSeconds);
                float drop = (1f - EaseOutBack(tIn)) * (c.height + c.below + (low ? target : Top));
                float shake = c.kind == ToastKind.Refused && now - c.born < 0.4f ? Mathf.Sin((now - c.born) * 60f) * 10f * (1f - (now - c.born) / 0.4f) : 0f;
                float tOut = Mathf.Clamp01((c.until - now) / OutSeconds);
                c.group.alpha = Mathf.Min(tIn * 2f, 1f) * tOut * (c.quiet ? PixQuietAlpha : 1f);
                float bump = c.bumped >= 0f ? 1f + 0.12f * Mathf.Clamp01(1f - (now - c.bumped) / 0.25f) : 1f;
                Vector2 at = low
                    ? new Vector2(shake, (c.y - drop) + (1f - tOut) * 20f)     // low: rises in from under the screen's bottom
                    : new Vector2(shake, -(c.y - drop) + (1f - tOut) * 20f);
                if (_pixel) at = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));   // whole pixels: the frames stay sharp
                c.rt.anchoredPosition = at;
                c.rt.localScale = Vector3.one * bump;
                if (c.pip != null && c.pipFill != null)
                {
                    // D-0407 (his "show the greyed out star slot RECEIVE or COLOR IN the newly acquired star"): once the card
                    // has landed, the grey slot fills with gold from the bottom, one icon row at a time (whole pixels), then
                    // the star gives a little bump.
                    float tf = (now - c.born - InSeconds - PipFillDelay) / PipFillSeconds;
                    float rows = Mathf.Max(1f, c.pipFill.sprite != null ? c.pipFill.sprite.rect.height : 16f);
                    c.pipFill.fillAmount = Mathf.Floor(Mathf.Clamp01(tf) * rows) / rows;
                    float tb = (tf - 1f) * PipFillSeconds / PipBumpSeconds;
                    float pipBump = tb <= 0f || tb >= 1f ? 1f : 1f + PipBump * Mathf.Sin(tb * Mathf.PI);
                    c.pip.localScale = Vector3.one * pipBump;
                    if (tb >= 1f) { c.pipFill.fillAmount = 1f; c.pip.localScale = Vector3.one; c.pip = null; c.pipFill = null; }
                }
                c.rt.localRotation = Quaternion.Euler(0f, 0f, c.tilt);
                if (low) yLow += c.height + c.below + Gap;
                else y += c.height + c.below + Gap + (_pixel ? 0f : Shadow);
            }
            if (_big != null) ShowBig(now);
        }

        /// <summary>26 Nov (his "bring it down into the foreground"): where the lowest speech card sits, canvas pixels above the
        /// screen's bottom: PixelKit > Speech Bottom, always above the key prompt footer, and above the hotbar or the status
        /// panel when the widest line reaches over them (a narrow screen).</summary>
        private float LowBase()
        {
            float b = _kit != null ? _kit.speechBottom : 96f;
            if (PixelKit.FooterTop > 0f) b = Mathf.Max(b, PixelKit.FooterTop + Gap);
            float wide = 0f;
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].kind == ToastKind.Say) wide = Mathf.Max(wide, _cards[i].rt.sizeDelta.x);
            float screen = _root.rect.width, left = (screen - wide) * 0.5f, right = (screen + wide) * 0.5f;
            if (PixelKit.HotbarRight > 0f && left < PixelKit.HotbarRight) b = Mathf.Max(b, PixelKit.HotbarTop + Gap);
            if (PixelKit.StatusWide > 0f && right > screen - PixelKit.StatusWide) b = Mathf.Max(b, PixelKit.StatusTop + Gap);
            return Mathf.Round(b);
        }

        /// <summary>A big card: <paramref name="text"/> (one short line) on a sticker card of <paramref name="fill"/>.
        /// One still showing is taken away at once.</summary>
        public void AddCard(string text, Color fill)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_big != null) { Destroy(_big.rt.gameObject); _big = null; }
            if (_pixel) { AddCardPixel(text, fill); return; }

            // Measure the plain words first (the bounce tags are not letters): the card fits them.
            var probe = Label(_root, "Probe", text, CardLetters, Ink, true);
            probe.characterSpacing = CardSpacing;
            probe.textWrappingMode = TextWrappingModes.NoWrap;
            Vector2 size = CardSize(probe, text, out bool wraps);
            Destroy(probe.gameObject);
            float w = Mathf.Min(size.x, CardWidest) + CardPadX * 2f, h = size.y + CardPadY * 2f;

            var rt = Rect("BigCard", _root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, CardRise), new Vector2(w, h));
            var group = rt.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f;
            HudShapes.RoundedImage(Rect("Shadow", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -CardShadow), Vector2.zero), Ink, CardRound);
            HudShapes.RoundedImage(Rect("Outline", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), Ink, CardRound);
            HudShapes.RoundedImage(Rect("Fill", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-CardOutline * 2f, -CardOutline * 2f)), fill, CardRound - CardOutline);
            var words = Label(rt, "Words", text, CardLetters, Ink, true);
            words.characterSpacing = CardSpacing;
            words.textWrappingMode = wraps ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            if (wraps) words.margin = new Vector4(CardPadX * 0.9f, 0f, CardPadX * 0.9f, 0f);
            words.alignment = TextAlignmentOptions.Center;
            Stretch(words.rectTransform);
            TextFx.Set(TextFx.On(words), words, TextFx.Bounced(text));

            float now = Time.unscaledTime;
            _big = new BigCard { rt = rt, group = group, born = now, until = now + CardIn + CardHold + CardOut };
            rt.localScale = Vector3.one * CardFrom;
            rt.localRotation = Quaternion.Euler(0f, 0f, CardTilt);
        }

        /// <summary>The room the words need, no wider than Card Widest: a longer line wraps and the card grows taller (D-0554, his note
        /// on PAINT IT BACK: the line ran out of the card on both sides).</summary>
        private static Vector2 CardSize(TMP_Text probe, string text, out bool wraps)
        {
            Vector2 size = probe.GetPreferredValues(text, 100000f, 0f); wraps = size.x > CardWidest; if (!wraps) return size;
            probe.textWrappingMode = TextWrappingModes.Normal; size = probe.GetPreferredValues(text, CardWidest, 0f); size.x = CardWidest; return size;
        }

        /// <summary>The pixel big card (D-0243): the moment's colour in an ink pixel frame, the words in big bold pixel letters
        /// (96: twelve screen pixels to a font pixel), not tilted.</summary>
        private void AddCardPixel(string text, Color fill)
        {
            // D-0406: in block letters when baked (BlockLetters > Big Card On): one letter pixel to 4 screen pixels.
            bool blocks = BlockLetters.ForBigCard;
            var probeRt = Rect("Probe", _root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var probe = blocks ? BlockLetters.Text(probeRt, CardBlockPixels, TextAlignmentOptions.Center) : PixelKit.Text(probeRt, (int)CardLetters, Ink, true, TextAlignmentOptions.Center);
            Vector2 size = CardSize(probe, text, out bool wraps);
            Destroy(probeRt.gameObject);
            float w = Mathf.Ceil(Mathf.Min(size.x, CardWidest)) + PixCardPadX * 2f, h = Mathf.Ceil(size.y) + PixCardPadY * 2f;

            var rt = Rect("BigCard", _root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, CardRise), new Vector2(w, h));
            var group = rt.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f;
            PixelKit.Panel(Rect("Frame", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), PixelKit.Ink, fill);
            var wordsRt = Rect("Words", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var words = blocks ? BlockLetters.Text(wordsRt, CardBlockPixels, TextAlignmentOptions.Center) : PixelKit.Text(wordsRt, (int)CardLetters, Ink, true, TextAlignmentOptions.Center);
            if (wraps) { words.textWrappingMode = TextWrappingModes.Normal; words.margin = new Vector4(PixCardPadX * 0.9f, 0f, PixCardPadX * 0.9f, 0f); }
            TextFx.Set(TextFx.On(words), words, TextFx.Bounced(text));

            float now = Time.unscaledTime;
            _big = new BigCard { rt = rt, group = group, born = now, until = now + CardIn + CardHold + CardOut };
            rt.localScale = Vector3.one * CardFrom;
        }

        /// <summary>The big card's life: it pops in from small (overshooting a little), holds, then swells and fades.</summary>
        private void ShowBig(float now)
        {
            if (now >= _big.until) { Destroy(_big.rt.gameObject); _big = null; return; }
            float tIn = Mathf.Clamp01((now - _big.born) / CardIn);
            float tOut = Mathf.Clamp01((_big.until - now) / CardOut);   // 1 until it starts to leave, 0 gone
            _big.group.alpha = Mathf.Min(tIn * 3f, 1f) * tOut;
            float scale = Mathf.LerpUnclamped(CardFrom, 1f, EaseOutBack(tIn)) * (1f + CardSwell * (1f - tOut));
            _big.rt.localScale = Vector3.one * scale;
        }

        /// <summary>A speech sticker's typing: shows each letter whose time has come (Text Animator grows it in). At the
        /// end anything still hidden is shown at once, so the line always ends whole.</summary>
        private static void Type(Card c, float now)
        {
            if (c.typed || c.anim == null) return;
            float t = now - c.typeFrom;
            if (t < 0f) return;
            int due = c.shown;
            while (due < c.letterAt.Length && c.letterAt[due] <= t) due++;
            int count = c.anim.CharactersCount;
            int want = Mathf.Min(due, count);
            while (c.shown < want)
            {
                c.anim.SetVisibilityChar(c.shown, true);
                if (c.anim2 != null && c.shown < c.anim2.CharactersCount) c.anim2.SetVisibilityChar(c.shown, true);   // its twin, in step
                c.shown++;
            }
            if (due < c.letterAt.Length) return;
            if (count == 0 || c.shown < count)
            {
                c.anim.SetVisibilityEntireText(true);
                if (c.anim2 != null) c.anim2.SetVisibilityEntireText(true);
            }
            c.typed = true;
        }

        private static float EaseOutBack(float t) { const float k = 1.70158f; t -= 1f; return 1f + (k + 1f) * t * t * t + k * t * t; }

        // ---------- building ----------

        private void Build()
        {
            _font = Resources.Load<TMP_FontAsset>(FontPath);
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60;
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = BuildUiKit.HudMatch;
            _group = canvasGo.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.interactable = false;
            _root = (RectTransform)canvasGo.transform;
            _pixel = PixelKit.On;
            _kit = _pixel ? PixelKit.Get() : null;
        }

        // ---------- the pixel look (D-0243) ----------

        /// <summary>A toast's pixel card: the frame of its kind, its icon or badge at the left, the label (or title) in
        /// capitals in the frame's colour over the line, the x-count's room at the right. Sized to its words.</summary>
        private Card MakePixel(string text, ToastKind kind, string title, Look look)
        {
            var card = new Card { text = text, title = title, kind = kind };
            string label = string.IsNullOrEmpty(title) ? look.name : title;
            bool titled = !string.IsNullOrEmpty(title);
            string body = PixelKeyCaps(text);
            PixelKit.Frame frame; Color edge; string icon = null; string badge = null;
            switch (kind)
            {
                case ToastKind.Got: frame = PixelKit.Frame.Reward; edge = PixelKit.Gold; icon = IconSet.Star; break;
                case ToastKind.Refused: frame = PixelKit.Frame.Normal; edge = PixelKit.Pink; icon = IconSet.Lock; break;
                case ToastKind.Warning: frame = PixelKit.Frame.Normal; edge = PixelKit.Pink; badge = "!"; break;
                case ToastKind.Core: frame = PixelKit.Frame.Core; edge = PixelKit.Purple; icon = IconSet.Shift; break;
                default: frame = PixelKit.Frame.Selected; edge = PixelKit.Cyan; badge = "?"; break;
            }
            Color words = titled ? PixelKit.Lilac : PixelKit.Cream;

            var rt = Rect("Toast", _root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(100f, 100f));
            card.rt = rt;
            card.group = rt.gameObject.AddComponent<CanvasGroup>(); card.group.alpha = 0f;
            PixelKit.Panel(Rect("Frame", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), frame);

            // The left: the kind's icon (the star 3 screen pixels to its pixel, the others 2) or a badge with a letter.
            Vector2 left = new Vector2(0f, 0.5f);
            Vector2 iconSize = Vector2.zero;
            if (icon != null)
            {
                var iconRt = Rect("Icon", rt, left, left, left, new Vector2(PixPadX, 0f), Vector2.zero);
                Image img = PixelKit.Icon(iconRt, icon, kind == ToastKind.Got ? 3 : 2);
                if (img.enabled) iconSize = iconRt.sizeDelta;
                else badge = kind == ToastKind.Refused ? "x" : "*";   // no icon landed (Land Menu Icons not run): a badge stands in
            }
            if (badge != null)
            {
                var badgeRt = Rect("Badge", rt, left, left, left, new Vector2(PixPadX, 0f), new Vector2(PixBadge, PixBadge));
                PixelKit.Panel(badgeRt, PixelKit.Frame.Solid).color = edge;
                var glyph = PixelKit.Text(Rect("Glyph", badgeRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), PixelKit.Big, PixelKit.Fill, true, TextAlignmentOptions.Center);
                glyph.text = badge;
                iconSize = new Vector2(PixBadge, PixBadge);
            }

            // Measure the words the way they will be drawn: the card fits them, up to PixMaxText.
            var textBox = Rect("Words", rt, left, left, left, new Vector2(PixPadX + iconSize.x + PixIconGap, 0f), new Vector2(PixMaxText, 10f));
            var head = PixelKit.Text(Rect("Label", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), PixelKit.Body, edge, true, TextAlignmentOptions.TopLeft, true);
            head.textWrappingMode = TextWrappingModes.Normal;
            head.text = label;
            Vector2 labelSize = string.IsNullOrEmpty(label) ? Vector2.zero : head.GetPreferredValues(label, PixMaxText, 0f);
            TextMeshProUGUI line = null;
            Vector2 bodySize = Vector2.zero;
            if (!string.IsNullOrEmpty(text))
            {
                line = PixelKit.Text(Rect("Line", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), PixelKit.Body, words, false, TextAlignmentOptions.TopLeft);
                line.textWrappingMode = TextWrappingModes.Normal;
                line.text = body;
                bodySize = line.GetPreferredValues(body, PixMaxText, 0f);
            }
            float textW = Mathf.Ceil(Mathf.Min(Mathf.Max(labelSize.x, bodySize.x) + 2f, PixMaxText));
            float labelH = Mathf.Ceil(labelSize.y), bodyH = Mathf.Ceil(bodySize.y);
            float textH = labelH + (line != null ? (labelH > 0f ? PixLabelGap : 0f) + bodyH : 0f);
            Pin(head.rectTransform, 0f, labelH);
            if (line != null) Pin(line.rectTransform, labelH > 0f ? labelH + PixLabelGap : 0f, bodyH);
            textBox.sizeDelta = new Vector2(textW, textH);

            float w = PixPadX + iconSize.x + PixIconGap + textW + PixPadX + PixCount;
            float h = Mathf.Max(iconSize.y, textH) + PixPadY * 2f;
            rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            card.height = rt.sizeDelta.y;

            card.count = PixelKit.Text(Rect("Count", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-PixPadX, 0f), new Vector2(48f, 32f)), PixelKit.Body, edge, true, TextAlignmentOptions.MidlineRight);
            return card;
        }

        /// <summary>D-0406: the star toast can be drawn: StarGot > Star Toast On and the block letters baked.</summary>
        private static bool StarToastReady => StarGotSettings.Load().starToastOn && BlockLetters.Font != null;

        /// <summary>D-0406 (his "check for the SHINY toast on the stars... lets update it or upgrade it"): a gold star's own
        /// toast, in the gold reward frame at the top like the others: the star icon at the left; beside it the big word
        /// (StarGot > Star Toast Word, SHINY!) in block letters, bouncing in; the star's name; then a row of its room's stars
        /// (held gold, the rest locked; the one just earned pops in as the card lands) and the count, "3 / 24". A star that
        /// names no room shows the count alone. <paramref name="text"/> and <paramref name="title"/> are the plain toast's
        /// words (kept for the log and the x-count check).</summary>
        private Card MakeStarPixel(StarNews star, string text, string title)
        {
            var card = new Card { text = text, title = title, kind = ToastKind.Got };
            StarGotSettings s = StarGotSettings.Load();
            var rt = Rect("StarToast", _root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(100f, 100f));
            card.rt = rt;
            card.group = rt.gameObject.AddComponent<CanvasGroup>(); card.group.alpha = 0f;
            PixelKit.Panel(Rect("Frame", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), PixelKit.Frame.Reward);

            Vector2 left = new Vector2(0f, 0.5f);
            var iconRt = Rect("Icon", rt, left, left, left, new Vector2(PixPadX, 0f), Vector2.zero);
            Image icon = PixelKit.Icon(iconRt, IconSet.Star, 3);
            Vector2 iconSize = icon.enabled ? iconRt.sizeDelta : Vector2.zero;
            float textX = PixPadX + iconSize.x + (icon.enabled ? PixIconGap : 0f);
            var textBox = Rect("Words", rt, left, left, left, new Vector2(textX, 0f), new Vector2(PixMaxText, 10f));

            // The big word, in block letters.
            string wordText = string.IsNullOrWhiteSpace(s.starToastWord) ? "SHINY!" : s.starToastWord.Trim();
            // D-0408 (his "make sure the text is always centered"): every row is centred in the words' column.
            var word = BlockLetters.Text(Rect("Word", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), StarBlockPixels, TextAlignmentOptions.Top);
            Vector2 wordSize = word.GetPreferredValues(wordText, PixMaxText, 0f);
            TextFx.Set(TextFx.On(word), word, TextFx.Bounced(wordText));

            // The star's name.
            TextMeshProUGUI name = null;
            Vector2 nameSize = Vector2.zero;
            if (!string.IsNullOrWhiteSpace(star.title))
            {
                name = PixelKit.Text(Rect("Name", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), PixelKit.Big, PixelKit.Cream, true, TextAlignmentOptions.Top);
                name.textWrappingMode = TextWrappingModes.Normal;
                name.text = star.title;
                nameSize = name.GetPreferredValues(star.title, PixMaxText, 0f);
            }

            // The room's stars, then the count.
            var row = Rect("Stars", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            float x = 0f, rowH = 0f;
            int pipScale = star.roomTotal * (16f * PipScale + PipGap) + 110f > PixMaxText ? 1 : PipScale;   // a room with many stars: smaller, so the row stays on the card
            // a room with more stars than fit even so: those round the new one, the count says the rest
            int fit = Mathf.Max(1, Mathf.FloorToInt((PixMaxText - 110f) / (16f * pipScale + PipGap))), first = Mathf.Clamp(star.roomHeld - 1 - fit / 2, 0, Mathf.Max(0, star.roomTotal - fit));
            for (int k = first; k < Mathf.Min(star.roomTotal, first + fit); k++)
            {
                var pipRt = Rect("Pip", row, left, left, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                bool fresh = k == star.roomHeld - 1;   // the star just earned: its slot starts grey and colours in (D-0407)
                Image pip = PixelKit.Icon(pipRt, k < star.roomHeld && !fresh ? IconSet.Star : IconSet.StarLocked, pipScale);
                if (!pip.enabled) { Destroy(pipRt.gameObject); continue; }
                Vector2 size = pipRt.sizeDelta;
                pipRt.anchoredPosition = new Vector2(x + size.x * 0.5f, 0f);   // centred pivot: the bump grows from its middle
                if (fresh)
                {
                    var fillRt = Rect("Fill", pipRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    Image fill = PixelKit.Icon(fillRt, IconSet.Star, pipScale);
                    if (fill.enabled)
                    {
                        Stretch(fillRt);
                        fill.type = Image.Type.Filled;
                        fill.fillMethod = Image.FillMethod.Vertical;
                        fill.fillOrigin = (int)Image.OriginVertical.Bottom;
                        fill.fillAmount = 0f;
                        card.pip = pipRt; card.pipFill = fill;
                    }
                    else Destroy(fillRt.gameObject);
                }
                x += size.x + PipGap;
                rowH = Mathf.Max(rowH, size.y);
            }
            if (x > 0f) x += PipGap * 2f;
            var count = PixelKit.Text(Rect("Count", row, left, left, left, new Vector2(x, 0f), new Vector2(160f, 24f)), PixelKit.Body, PixelKit.Lilac, true, TextAlignmentOptions.MidlineLeft);
            count.text = star.total > 0 ? star.held + " / " + star.total : star.held.ToString();
            Vector2 countSize = count.GetPreferredValues(count.text, 160f, 0f);
            count.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(countSize.x) + 2f, Mathf.Ceil(countSize.y));
            rowH = Mathf.Max(rowH, Mathf.Ceil(countSize.y));
            float rowW = x + Mathf.Ceil(countSize.x) + 2f;

            float wordH = Mathf.Ceil(wordSize.y), nameH = Mathf.Ceil(nameSize.y);
            float textW = Mathf.Ceil(Mathf.Min(Mathf.Max(Mathf.Max(wordSize.x, nameSize.x), rowW) + 2f, PixMaxText));
            float yAt = 0f;
            Pin(word.rectTransform, yAt, wordH); yAt += wordH + StarRowGap;
            if (name != null) { Pin(name.rectTransform, yAt, nameH); yAt += nameH + StarRowGap; }
            Pin(row, yAt, rowH); yAt += rowH;
            // The pips and count are laid out from the row's left: shift them so the row sits in the middle (whole pixels).
            float rowShift = Mathf.Round(Mathf.Max(0f, textW - rowW) * 0.5f);
            foreach (RectTransform child in row) child.anchoredPosition += new Vector2(rowShift, 0f);
            textBox.sizeDelta = new Vector2(textW, yAt);

            float w = textX + textW + PixPadX;
            float h = Mathf.Max(iconSize.y, yAt) + PixPadY * 2f;
            rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            card.height = rt.sizeDelta.y;
            // Bump (the x-count of a repeat) needs a count line; a star never repeats, so it stays empty and out of sight.
            card.count = PixelKit.Text(Rect("Repeat", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-PixPadX, 0f), new Vector2(48f, 32f)), PixelKit.Body, PixelKit.Gold, true, TextAlignmentOptions.MidlineRight);
            return card;
        }

        /// <summary>The pixel speech card: cream with a cyan frame, a stepped tail under its middle, an optional small name,
        /// and the words laid out whole from the start (hidden, then shown letter by letter). The words are big (24, bold)
        /// when the line fits on one line, else body size (16) and wrapped. 26 Nov (his "slightly larger... bolder... down
        /// in the foreground"): PixelKit's Speech Size (32: the card grows with it), Speech Heavier (the line drawn twice)
        /// and Speech At Bottom (low on the screen, its tail on its top edge pointing up at the toy).</summary>
        private Card MakeSpeechPixel(string text, string title, SayStyle style)
        {
            var card = new Card { text = text, title = title, kind = ToastKind.Say };
            bool named = !string.IsNullOrEmpty(title);
            card.letterAt = LetterTimes(Plain(text), style);

            bool low = SpeechLow;
            Vector2 edge = low ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f);   // low: placed from the screen's bottom
            float k = SpeechSize / (float)PixelKit.Big;                          // the card grows with its letters
            float padX = Mathf.Round(PixSayPadX * k), padY = Mathf.Round(PixPadY * k), maxText = Mathf.Round(PixMaxText * k);
            int wrapSize = Mathf.Max(PixelKit.Body, SpeechSize - 8);             // a wrapped line: one sharp size smaller
            float heavy = SpeechHeavier;
            var rt = Rect("Speech", _root, edge, edge, edge, Vector2.zero, new Vector2(100f, 100f));
            card.rt = rt;
            card.group = rt.gameObject.AddComponent<CanvasGroup>(); card.group.alpha = 0f;
            card.frame = PixelKit.Panel(Rect("Frame", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), PixelKit.Frame.Speech);
            // The tail: under the card pointing down (at the top), or on its top edge pointing up at the toy (low: flipped
            // about its own top edge, so it stands on the card).
            Vector2 tailEdge = low ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            card.tail = Rect("Tail", rt, tailEdge, tailEdge, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(24f, PixTail));
            if (low) card.tail.localScale = new Vector3(1f, -1f, 1f);
            var tail = card.tail.gameObject.AddComponent<Image>();
            tail.sprite = PixelKit.Tail; tail.color = PixelKit.Cyan; tail.raycastTarget = false;
            card.below = PixTail;

            var textBox = Rect("Words", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(padX, 0f), new Vector2(maxText, 10f));
            float top = 0f, nameH = 0f, nameW = 0f;
            if (named)
            {
                var head = PixelKit.Text(Rect("Label", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), PixelKit.Body, PixelKit.Purple, true, TextAlignmentOptions.TopLeft, true);
                head.text = title;
                Vector2 nameSize = head.GetPreferredValues(title, maxText, 0f);
                nameH = Mathf.Ceil(nameSize.y); nameW = nameSize.x;
                Pin(head.rectTransform, 0f, nameH);
                top = nameH + PixLabelGap;
            }
            var line = PixelKit.Text(Rect("Line", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), SpeechSize, SayInk, true, TextAlignmentOptions.TopLeft);
            // Big and bold when it fits on one line (his mockup's "Am I in a box?"), else body size and wrapped.
            Vector2 bodySize = line.GetPreferredValues(text);
            if (bodySize.x > maxText)
            {
                line.font = PixelKit.Regular;
                line.fontSize = wrapSize;
                line.textWrappingMode = TextWrappingModes.Normal;
                bodySize = line.GetPreferredValues(text, maxText, 0f);
            }
            float textW = Mathf.Ceil(Mathf.Min(Mathf.Max(bodySize.x, nameW) + 2f, maxText));
            float bodyH = Mathf.Ceil(bodySize.y);
            Pin(line.rectTransform, top, bodyH);
            // Bolder in the same font (26 Nov): the line drawn a second time, Speech Heavier pixels to the right; Type shows
            // their letters together and Text Animator moves both the same way, so they read as one heavier line.
            TextMeshProUGUI twin = null;
            if (heavy > 0f)
            {
                twin = PixelKit.Text(Rect("LineHeavier", textBox, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Mathf.RoundToInt(line.fontSize), SayInk, true, TextAlignmentOptions.TopLeft);
                twin.font = line.font;
                twin.textWrappingMode = line.textWrappingMode;
                Pin(twin.rectTransform, top, bodyH);
                twin.rectTransform.anchoredPosition += new Vector2(heavy, 0f);
            }
            textBox.sizeDelta = new Vector2(textW, top + bodyH);
            rt.sizeDelta = new Vector2(Mathf.Round(padX * 2f + textW + heavy), Mathf.Round(top + bodyH + padY * 2f));
            card.height = rt.sizeDelta.y;

            card.anim = TextFx.On(line);
            if (card.anim != null) card.anim.SetText(Spoken(text, style, true), true);   // laid out whole, every letter hidden
            else line.text = text;
            if (twin != null)
            {
                card.anim2 = TextFx.On(twin);
                if (card.anim2 != null) card.anim2.SetText(Spoken(text, style, true), true);
                else twin.text = text;
            }
            return card;
        }

        /// <summary>Bold words (the keys in "&lt;b&gt;F&lt;/b&gt; shift") as cyan key caps on the dark card.</summary>
        private static string PixelKeyCaps(string text) =>
            string.IsNullOrEmpty(text) ? "" : text.Replace("<b>", "<mark=#73F1FF33 padding=\"4,4,1,1\"><color=#73F1FF><b>").Replace("</b>", "</b></color></mark>");

        private Card Make(string text, ToastKind kind, string title, Look look)
        {
            var card = new Card { text = text, title = title, kind = kind };
            string label = string.IsNullOrEmpty(title) ? look.name : title;
            bool bigTitle = !string.IsNullOrEmpty(title);
            string body = KeyCaps(text);

            // Measure first: the card fits its words, up to MaxTextWidth.
            var probe = Label(_root, "Probe", body, 26f, Ink, false);
            Vector2 bodySize = string.IsNullOrEmpty(text) ? Vector2.zero : probe.GetPreferredValues(body, MaxTextWidth, 0f);
            probe.text = label; probe.fontSize = bigTitle ? 26f : 18f; probe.fontStyle = FontStyles.Bold;
            Vector2 labelSize = probe.GetPreferredValues(label, MaxTextWidth, 0f);
            Destroy(probe.gameObject);
            float textW = Mathf.Min(Mathf.Max(bodySize.x, labelSize.x) + 2f, MaxTextWidth);
            float textH = labelSize.y + (bodySize.y > 0f ? 2f + bodySize.y : 0f);
            float w = Pad + Badge + 14f + textW + Pad + 40f;   // 40: room for the x-count
            float h = Mathf.Max(Badge + Pad * 2f, textH + Pad * 2f);
            card.height = h;

            var rt = Rect("Toast", _root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(w, h));
            card.rt = rt;
            card.group = rt.gameObject.AddComponent<CanvasGroup>(); card.group.alpha = 0f;

            HudShapes.RoundedImage(Rect("Shadow", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -Shadow), Vector2.zero), Ink, 22f);
            HudShapes.RoundedImage(Rect("Outline", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), Ink, 22f);
            HudShapes.RoundedImage(Rect("Fill", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-Outline * 2f, -Outline * 2f)), look.fill, 22f - Outline);

            var badge = Rect("Badge", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Pad, 0f), new Vector2(Badge, Badge));
            HudShapes.RoundedImage(badge, Ink, 14f);
            var badgeFill = Rect("Fill", badge, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6f, -6f));
            HudShapes.RoundedImage(badgeFill, look.badge, 11f);
            Sprite icon = kind == ToastKind.Got ? HudShapes.Check : kind == ToastKind.Refused ? HudShapes.Cross : kind == ToastKind.Core ? HudShapes.Ring : null;
            if (icon != null)
            {
                var iconRt = Rect("Icon", badgeFill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
                var img = iconRt.gameObject.AddComponent<Image>(); img.sprite = icon; img.color = Ink; img.raycastTarget = false;
            }
            else
            {
                var glyph = Label(badgeFill, "Glyph", kind == ToastKind.Warning ? "!" : "?", 32f, Ink, true);
                glyph.alignment = TextAlignmentOptions.Center;
                Stretch(glyph.rectTransform);
            }

            float textX = Pad + Badge + 14f;
            var textBox = Rect("Words", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(textX, 0f), new Vector2(textW, textH));
            var head = Label(textBox, "Label", label, bigTitle ? 26f : 18f, bigTitle ? Ink : look.label, true);
            head.characterSpacing = bigTitle ? 0f : 6f;
            Pin(head.rectTransform, 0f, labelSize.y);
            if (bodySize.y > 0f)
            {
                var line = Label(textBox, "Line", body, 26f, Ink, false);
                line.fontWeight = FontWeight.SemiBold;
                Pin(line.rectTransform, labelSize.y + 2f, bodySize.y);
            }

            card.count = Label(rt, "Count", "", 24f, Ink, true);
            var countRt = card.count.rectTransform;
            countRt.anchorMin = countRt.anchorMax = new Vector2(1f, 0.5f); countRt.pivot = new Vector2(1f, 0.5f);
            countRt.anchoredPosition = new Vector2(-Pad, 0f); countRt.sizeDelta = new Vector2(48f, 32f);
            card.count.alignment = TextAlignmentOptions.Right;
            return card;
        }

        /// <summary>The speech sticker: the cream card with its outline and drop shadow, a tail on the bottom edge, an
        /// optional small name, and the words, laid out whole from the start (hidden, then shown letter by letter) so
        /// nothing moves as they type.</summary>
        private Card MakeSpeech(string text, string title, Look look, SayStyle style)
        {
            var card = new Card { text = text, title = title, kind = ToastKind.Say };
            bool named = !string.IsNullOrEmpty(title);
            card.letterAt = LetterTimes(Plain(text), style);

            // Measure first, the way the line will be drawn: the card fits its words, up to MaxTextWidth.
            var probe = Label(_root, "Probe", text, SayLetters, Ink, false);
            probe.fontWeight = FontWeight.SemiBold;
            Vector2 bodySize = probe.GetPreferredValues(text, MaxTextWidth, 0f);
            Vector2 nameSize = Vector2.zero;
            if (named)
            {
                probe.fontSize = 18f; probe.fontWeight = FontWeight.Regular; probe.fontStyle = FontStyles.Bold;
                nameSize = probe.GetPreferredValues(title, MaxTextWidth, 0f);
            }
            Destroy(probe.gameObject);
            float textW = Mathf.Min(Mathf.Max(bodySize.x, nameSize.x) + 2f, MaxTextWidth);
            float textH = (named ? nameSize.y + 2f : 0f) + bodySize.y;
            float w = SayPadX + textW + SayPadX;
            float h = Mathf.Max(Badge + Pad * 2f, textH + Pad * 2f);
            card.height = h;
            float tailHalf = SayTail * 0.7071f;   // half the turned square's diagonal: how far the tail reaches below the card
            card.below = tailHalf;

            var rt = Rect("Speech", _root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(w, h));
            card.rt = rt;
            card.group = rt.gameObject.AddComponent<CanvasGroup>(); card.group.alpha = 0f;

            // Back to front: the card's shadow and the tail's, the outlines, the tail's fill (over the card's outline, so
            // the tail opens into the card), then the card's fill over the tail's top half.
            float tailX = w * SayTailAt;
            HudShapes.RoundedImage(Rect("Shadow", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -Shadow), Vector2.zero), Ink, 22f);
            Diamond(rt, "TailShadow", tailX, -Shadow, SayTail, Ink);
            HudShapes.RoundedImage(Rect("Outline", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), Ink, 22f);
            Diamond(rt, "TailOutline", tailX, 0f, SayTail, Ink);
            Diamond(rt, "TailFill", tailX, 0f, SayTail - Outline * 2f, look.fill);
            HudShapes.RoundedImage(Rect("Fill", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-Outline * 2f, -Outline * 2f)), look.fill, 22f - Outline);

            var textBox = Rect("Words", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(SayPadX, 0f), new Vector2(textW, textH));
            float top = 0f;
            if (named)
            {
                var head = Label(textBox, "Label", title, 18f, look.label, true);
                head.characterSpacing = 6f;
                Pin(head.rectTransform, 0f, nameSize.y);
                top = nameSize.y + 2f;
            }
            var line = Label(textBox, "Line", "", SayLetters, Ink, false);
            line.fontWeight = FontWeight.SemiBold;
            Pin(line.rectTransform, top, bodySize.y);
            card.anim = TextFx.On(line);
            if (card.anim != null) card.anim.SetText(Spoken(text, style, false), true);   // laid out whole, every letter hidden
            else line.text = text;
            return card;
        }

        /// <summary>The line as Text Animator reads it: every letter grows in as it shows, and the style's wobble word
        /// (its first match, any case) wears the wobble effect's tag; in the pixel look (<paramref name="pixel"/>) it is
        /// also purple and bold, as in his mockup.</summary>
        private static string Spoken(string text, SayStyle style, bool pixel)
        {
            string word = style.wobbleWord != null ? style.wobbleWord.Trim() : "";
            string tag = style.wobbleTag != null ? style.wobbleTag.Trim().Trim('<', '>', '/').Trim() : "";
            int at = word.Length > 0 && tag.Length > 0 ? text.IndexOf(word, StringComparison.OrdinalIgnoreCase) : -1;
            if (at < 0) return TextFx.Popped(text);
            string wobbled = text.Substring(at, word.Length);
            if (pixel) wobbled = "<color=#B24DFF><b>" + wobbled + "</b></color>";
            return TextFx.Popped(text.Substring(0, at) + "<" + tag + ">" + wobbled + "</" + tag + ">" + text.Substring(at + word.Length));
        }

        /// <summary>When each letter of <paramref name="plain"/> shows, in seconds from the start: one every
        /// 1 / lettersPerSecond, and a beat (pauseSeconds) after a sentence's end (". ", "... ", "? ", "! ").</summary>
        private static float[] LetterTimes(string plain, SayStyle style)
        {
            var at = new float[plain.Length];
            float step = 1f / Mathf.Max(1f, style.lettersPerSecond), pause = Mathf.Max(0f, style.pauseSeconds), t = 0f;
            for (int i = 0; i < plain.Length; i++)
            {
                at[i] = t;
                t += step;
                char ch = plain[i];
                if ((ch == '.' || ch == '?' || ch == '!') && i + 1 < plain.Length && plain[i + 1] == ' ') t += pause;
            }
            return at;
        }

        /// <summary>The words without any &lt;tag&gt; (TextMeshPro's own, like &lt;b&gt;): the letters that are typed.</summary>
        private static string Plain(string text)
        {
            if (text.IndexOf('<') < 0) return text;
            var sb = new StringBuilder(text.Length);
            bool inTag = false;
            foreach (char ch in text)
            {
                if (ch == '<') { inTag = true; continue; }
                if (inTag) { if (ch == '>') inTag = false; continue; }
                sb.Append(ch);
            }
            return sb.ToString();
        }

        /// <summary>A square of <paramref name="size"/> turned 45 degrees, its middle on the card's bottom edge at
        /// <paramref name="x"/> (lifted by <paramref name="y"/>): the half below the card is the tail.</summary>
        private static void Diamond(RectTransform card, string name, float x, float y, float size, Color color)
        {
            var rt = Rect(name, card, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size, size));
            rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        /// <summary>Bold words (the keys in "<b>F</b> shift") get a key-cap tint behind them.</summary>
        private static string KeyCaps(string text) =>
            string.IsNullOrEmpty(text) ? "" : text.Replace("<b>", "<mark=#1F1B2E24 padding=\"8,8,3,3\"><b>").Replace("</b>", "</b></mark>");

        private TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, bool bold)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.text = text; t.fontSize = size; t.color = color; t.raycastTarget = false;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        private static void Pin(RectTransform rt, float fromTop, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -fromTop); rt.sizeDelta = new Vector2(0f, height);
        }

        private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = position; rt.sizeDelta = size;
            return rt;
        }

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
