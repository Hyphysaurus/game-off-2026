using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The pixel status panel's Zelda parts (D-0257, his "follow the zelda formula"): hearts that empty a quarter at a time
    /// (the shield's in its own colour after them), one shift orb per charge, and the stamina wheel's ring. Every picture is
    /// drawn here in code, as PixelKit draws its frames (Point filtered, one texture pixel = a whole number of screen pixels:
    /// <see cref="Unit"/> sizes them so at any canvas scale). A heart is three layers: its outline and empty inside (dark),
    /// the filled quarters (white, tinted health red or shield lilac; a darker rim on their lower right), and a shine pixel.
    /// The quarters fill top left, bottom left, bottom right, top right; a heart holding less than a whole heart (the
    /// shield's last at 50 / 20) is drawn as that much of a heart, its cut outlined.
    /// </summary>
    public static class PixelStatus
    {
        /// <summary>A heart's size in its own pixels; the drawn orb's; the stamina ring's.</summary>
        public const int HeartW = 14, HeartH = 12, OrbSide = 14, RingSide = 22;

        private static readonly string[] HeartRows =
        {
            "..####..####..",
            ".############.",
            "##############",
            "##############",
            "##############",
            "##############",
            ".############.",
            "..##########..",
            "...########...",
            "....######....",
            ".....####.....",
            "......##......",
        };

        /// <summary>The empty inside of a heart (lighter than the panel's fill, so an empty heart still shows, as the bars'
        /// unlit cells do).</summary>
        public static readonly Color EmptyHeart = PixelKit.OffCell;

        private static readonly Dictionary<int, Sprite> _sprites = new Dictionary<int, Sprite>();
        private static Sprite _shine, _orb, _ringBack, _ringFill;

        /// <summary>Canvas units per screen-whole pixel at this canvas's scale: a picture <c>n</c> pixels wide drawn
        /// <c>n * k * Unit</c> canvas units wide covers exactly <c>n * k * round(scale)</c> screen pixels.</summary>
        public static float Unit(Canvas canvas)
        {
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 0f;
            return 1f / PixelKit.SnapMultiplier(scale);
        }

        // ---------- the pictures ----------

        /// <summary>Which quarter of a heart a pixel is in, in filling order: 0 top left, 1 bottom left, 2 bottom right, 3 top right.</summary>
        private static int Quarter(int x, int y) => x < HeartW / 2 ? (y < HeartH / 2 ? 0 : 1) : (y < HeartH / 2 ? 3 : 2);

        /// <summary>The pixel is part of a heart holding <paramref name="capacity"/> quarters.</summary>
        private static bool InHeart(int x, int y, int capacity) =>
            x >= 0 && y >= 0 && x < HeartW && y < HeartH && HeartRows[y][x] == '#' && Quarter(x, y) < capacity;

        private static bool Rim(int x, int y, int capacity) =>
            !InHeart(x - 1, y, capacity) || !InHeart(x + 1, y, capacity) || !InHeart(x, y - 1, capacity) || !InHeart(x, y + 1, capacity);

        /// <summary>A heart's outline and empty inside, for a heart holding <paramref name="capacity"/> quarters (1-4).</summary>
        public static Sprite HeartBack(int capacity)
        {
            int key = 100 + capacity;
            if (_sprites.TryGetValue(key, out Sprite had) && had != null) return had;
            var px = new Color32[HeartW * HeartH];
            for (int y = 0; y < HeartH; y++)
                for (int x = 0; x < HeartW; x++)
                    px[(HeartH - 1 - y) * HeartW + x] = !InHeart(x, y, capacity) ? Clear : Rim(x, y, capacity) ? (Color32)PixelKit.Ink : (Color32)EmptyHeart;
            return _sprites[key] = Make("PixelStatus HeartBack" + capacity, HeartW, HeartH, px);
        }

        /// <summary>The filled quarters of a heart (white: tint it), <paramref name="filled"/> of <paramref name="capacity"/>.</summary>
        public static Sprite HeartFill(int filled, int capacity)
        {
            int key = 200 + capacity * 8 + filled;
            if (_sprites.TryGetValue(key, out Sprite had) && had != null) return had;
            var px = new Color32[HeartW * HeartH];
            var shade = new Color32(184, 184, 184, 255);
            for (int y = 0; y < HeartH; y++)
                for (int x = 0; x < HeartW; x++)
                {
                    Color32 c = Clear;
                    if (InHeart(x, y, capacity) && !Rim(x, y, capacity) && Quarter(x, y) < filled)
                        c = Rim(x + 1, y, capacity) || Rim(x, y + 1, capacity) ? shade : White;   // the lower right rim of the inside, darker
                    px[(HeartH - 1 - y) * HeartW + x] = c;
                }
            return _sprites[key] = Make("PixelStatus HeartFill" + capacity + "-" + filled, HeartW, HeartH, px);
        }

        /// <summary>The heart's shine: three pale pixels in its top left lobe (shown while that quarter is filled).</summary>
        public static Sprite HeartShine
        {
            get
            {
                if (_shine != null) return _shine;
                var px = new Color32[HeartW * HeartH];
                for (int i = 0; i < px.Length; i++) px[i] = Clear;
                Color32 c = PixelKit.Cream;
                foreach (Vector2Int p in new[] { new Vector2Int(3, 2), new Vector2Int(4, 2), new Vector2Int(3, 3) }) px[(HeartH - 1 - p.y) * HeartW + p.x] = c;
                return _shine = Make("PixelStatus HeartShine", HeartW, HeartH, px);
            }
        }

        /// <summary>A round orb with a dark outline, a darker lower right and a shine (white: tint it): the shift charge
        /// when the IconSet has no shift icon.</summary>
        public static Sprite Orb
        {
            get
            {
                if (_orb != null) return _orb;
                const int n = OrbSide;
                float r = n * 0.5f;
                bool In(int x, int y) => x >= 0 && y >= 0 && x < n && y < n && (x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r) <= r * r;
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        Color32 c = Clear;
                        if (In(x, y))
                        {
                            bool rim = !In(x - 1, y) || !In(x + 1, y) || !In(x, y - 1) || !In(x, y + 1);
                            bool lowRight = x + y >= n + 3;
                            bool shine = (x == 4 && (y == 3 || y == 4)) || (x == 5 && y == 3);
                            c = rim ? (Color32)PixelKit.Ink : shine ? (Color32)PixelKit.Cream : lowRight ? new Color32(176, 176, 176, 255) : White;
                        }
                        px[(n - 1 - y) * n + x] = c;
                    }
                return _orb = Make("PixelStatus Orb", n, n, px);
            }
        }

        /// <summary>The stamina wheel's back: a dark outlined ring with its empty track.</summary>
        public static Sprite RingBack => _ringBack != null ? _ringBack : _ringBack = Ring("RingBack", true);

        /// <summary>The stamina wheel's fill: the track's pixels in white (tint it; an Image Filled Radial 360 over the back).</summary>
        public static Sprite RingFill => _ringFill != null ? _ringFill : _ringFill = Ring("RingFill", false);

        /// <summary>The ring: 22 across, an outline pixel round a 3-pixel track (radii 6 to 11 from the middle).</summary>
        private static Sprite Ring(string name, bool back)
        {
            const int n = RingSide;
            float mid = n * 0.5f;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - mid) * (x + 0.5f - mid) + (y + 0.5f - mid) * (y + 0.5f - mid));
                    Color32 c = Clear;
                    bool track = d >= 7f && d < 10f, rim = (d >= 6f && d < 7f) || (d >= 10f && d < 11f);
                    if (back) { if (rim) c = PixelKit.Ink; else if (track) c = PixelKit.SlotFill; }
                    else if (track) c = White;
                    px[(n - 1 - y) * n + x] = c;
                }
            return Make("PixelStatus " + name, n, n, px);
        }

        private static readonly Color32 Clear = new Color32(255, 255, 255, 0), White = new Color32(255, 255, 255, 255);

        private static Sprite Make(string name, int w, int h, Color32[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Image Layer(string name, RectTransform parent, Sprite sprite)
        {
            var rt = BuildUiKit.Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        // ---------- the hearts ----------

        /// <summary>
        /// Health and shield as hearts: health's first (red), then the shield's (lilac), <see cref="StatusHudSettings.hpPerHeart"/>
        /// in each, a new line after Hearts Per Row. Its root's pivot is its top left: place the root. A heart that loses a
        /// quarter flashes white, still showing what it had, then drops; one that gains pops a little brighter; while the
        /// shield fills back up, the heart filling glows; at low health the last red heart beats.
        /// </summary>
        public sealed class Hearts
        {
            private sealed class Heart
            {
                public RectTransform Rt;
                public Image Back, Fill, Shine;
                public bool Shield;
                public float Holds;              // health this heart holds when full (less for a part heart)
                public int Capacity = -1;        // quarters it holds
                public int Filled = -1;          // quarters full now
                public int Peak;                 // quarters it had before a loss (shown while it flashes)
                public int ShownQuarters = -1;
                public float Flash, Scale = 1f;
            }

            public readonly RectTransform Root;
            private readonly List<Heart> _hearts = new List<Heart>();
            private int _count, _red;
            private float _per = 20f;

            /// <summary>The hearts' block, canvas units (after <see cref="Lay"/>).</summary>
            public Vector2 Size { get; private set; }

            public Hearts(RectTransform parent)
            {
                Root = BuildUiKit.Rect("Hearts", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            }

            /// <summary>Makes and places the hearts for <paramref name="maxHealth"/> and <paramref name="shieldMax"/> at
            /// <paramref name="unit"/> (<see cref="PixelStatus.Unit"/>). Call again when either or the canvas scale changes.</summary>
            public void Lay(float maxHealth, float shieldMax, float unit, StatusHudSettings s)
            {
                _per = Mathf.Max(1f, s.hpPerHeart);
                _red = Mathf.Max(1, Mathf.CeilToInt(maxHealth / _per - 1e-4f));
                int shield = shieldMax > 0f ? Mathf.CeilToInt(shieldMax / _per - 1e-4f) : 0;
                _count = _red + shield;
                while (_hearts.Count < _count) _hearts.Add(Make(_hearts.Count));
                for (int i = 0; i < _hearts.Count; i++) _hearts[i].Rt.gameObject.SetActive(i < _count);

                float k = Mathf.Max(1, s.heartPixels) * unit;
                float w = HeartW * k, h = HeartH * k, gap = s.heartGap * k;
                int perRow = Mathf.Max(1, s.heartsPerRow);
                for (int i = 0; i < _count; i++)
                {
                    Heart ht = _hearts[i];
                    ht.Shield = i >= _red;
                    ht.Holds = ht.Shield ? Mathf.Min(_per, shieldMax - (i - _red) * _per) : Mathf.Min(_per, maxHealth - i * _per);
                    int capacity = Mathf.Clamp(Mathf.CeilToInt(ht.Holds / _per * 4f - 1e-3f), 1, 4);
                    if (capacity != ht.Capacity)
                    {
                        ht.Capacity = capacity;
                        ht.Back.sprite = HeartBack(capacity);
                        ht.Filled = -1; ht.ShownQuarters = -1; ht.Peak = 0; ht.Flash = 0f;
                    }
                    int col = i % perRow, row = i / perRow;
                    ht.Rt.sizeDelta = new Vector2(w, h);
                    ht.Rt.anchoredPosition = new Vector2(col * (w + gap) + w * 0.5f, -(row * (h + gap) + h * 0.5f));
                }
                int cols = Mathf.Min(_count, perRow), rows = (_count + perRow - 1) / perRow;
                Size = new Vector2(cols * w + Mathf.Max(0, cols - 1) * gap, rows * h + Mathf.Max(0, rows - 1) * gap);
                Root.sizeDelta = Size;
            }

            private Heart Make(int index)
            {
                var rt = BuildUiKit.Rect("Heart" + (index + 1), Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                var ht = new Heart { Rt = rt };
                ht.Back = Layer("Back", rt, HeartBack(4));
                ht.Fill = Layer("Fill", rt, null);
                ht.Shine = Layer("Shine", rt, HeartShine);
                ht.Fill.enabled = ht.Shine.enabled = false;
                return ht;
            }

            /// <summary>Shows <paramref name="health"/> and <paramref name="shield"/> (points). <paramref name="refilling"/>:
            /// the shield is coming back; <paramref name="low"/>: health is low (the last heart beats).</summary>
            public void Show(float health, float shield, bool refilling, bool low, float dt, StatusHudSettings s)
            {
                float t = Time.unscaledTime;
                int lastRed = -1, filling = -1;
                for (int i = 0; i < _count; i++)
                {
                    Heart ht = _hearts[i];
                    float have = ht.Shield ? shield - (i - _red) * _per : health - i * _per;
                    have = Mathf.Clamp(have, 0f, ht.Holds);
                    int q = have <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(have / _per * 4f - 1e-3f), 1, ht.Capacity);
                    if (ht.Filled >= 0 && q < ht.Filled) { ht.Peak = Mathf.Max(ht.Flash > 0f ? ht.Peak : 0, ht.Filled); ht.Flash = 1f; }
                    else if (ht.Filled >= 0 && q > ht.Filled) ht.Flash = Mathf.Max(ht.Flash, 0.6f);
                    ht.Filled = q;
                    ht.Flash = Mathf.Max(0f, ht.Flash - dt / Mathf.Max(0.05f, s.hitFlash));
                    if (ht.Flash <= 0f) ht.Peak = 0;
                    if (!ht.Shield && q > 0) lastRed = i;
                    if (ht.Shield && refilling && filling < 0 && q < ht.Capacity) filling = i;

                    int shown = Mathf.Max(q, ht.Peak);
                    if (shown != ht.ShownQuarters)
                    {
                        ht.ShownQuarters = shown;
                        ht.Fill.sprite = shown > 0 ? HeartFill(shown, ht.Capacity) : null;
                        ht.Fill.enabled = shown > 0;
                        ht.Shine.enabled = shown > 0;
                    }
                }
                for (int i = 0; i < _count; i++)
                {
                    Heart ht = _hearts[i];
                    float glow = ht.Flash * 0.85f;
                    if (i == filling) glow = Mathf.Max(glow, 0.2f + 0.2f * Mathf.Sin(t * 10f));
                    Color c = Color.Lerp(ht.Shield ? s.shieldColour : s.heartColour, Color.white, glow);
                    if (ht.Fill.color != c) ht.Fill.color = c;
                    float scale = 1f;
                    if (i == lastRed && low && s.beatWhenLow && Mathf.Repeat(t, Mathf.Max(0.2f, s.beatPeriod)) < s.beatHold) scale = s.beatScale;
                    if (ht.Scale != scale)
                    {
                        ht.Scale = scale;
                        ht.Rt.localScale = new Vector3(scale, scale, 1f);
                        if (scale > 1f) ht.Rt.SetAsLastSibling();   // drawn over its neighbours while big
                    }
                }
            }
        }

        // ---------- the shift orbs ----------

        /// <summary>
        /// The shift charge as orbs (one per charge, the IconSet's shift icon or the drawn orb), the SHIFT label after them,
        /// and a key chip (a footer frame with the Shift key's glyphs) left of the panel while the toy realizes it can shift.
        /// Bright when ready, dim when spent, a pop when one fills back up; flashing the warning colour while a shrink would
        /// break the toy (ShiftMoments.Danger); pulsing while the realization lasts. Its root's pivot is its top left.
        /// </summary>
        public sealed class Orbs
        {
            public readonly RectTransform Root;
            private readonly RectTransform _chip;
            private readonly List<RectTransform> _orbs = new List<RectTransform>();
            private readonly List<Image> _images = new List<Image>();
            private readonly List<RawImage> _live = new List<RawImage>();   // D-0369: the mini orb pictures
            private readonly List<float> _scales = new List<float>();
            private readonly TextMeshProUGUI _label;
            private readonly string _labelText;
            private readonly PixelKit.KeyRow _keys, _now;   // _now: what the Shift key does now, in the label's place (D-0570)
            private string _nowWords = "";
            private float _nowWide;
            private bool _drawn;
            private int _count, _shown = -1, _popFrom, _popTo;
            private float _popLeft, _rowY;
            private const float ChipPad = 12f, ChipGap = 8f;

            /// <summary>The row's width and height, canvas units (after <see cref="Lay"/>).</summary>
            public float Width { get; private set; }
            public float Height { get; private set; }
            /// <summary>How far the key chip reaches left of the panel while it shows (0 hidden), canvas units.</summary>
            public float ChipWide { get; private set; }

            public Orbs(RectTransform panel, string label)
            {
                Root = BuildUiKit.Rect("Orbs", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                var words = BuildUiKit.Rect("Label", Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, PixelKit.RowHigh));
                _labelText = label ?? "";
                _label = PixelKit.Text(words, PixelKit.Body, PixelKit.Cyan, true);
                _label.text = _labelText;
                _now = new PixelKit.KeyRow(Root, "Now", PixelKit.Body, PixelKit.Cyan, 24f, 6f);
                _now.Root.anchorMin = _now.Root.anchorMax = new Vector2(0f, 0.5f);
                _chip = BuildUiKit.Rect("ShiftKeys", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
                PixelKit.Panel(_chip, PixelKit.Frame.Footer);
                _keys = new PixelKit.KeyRow(_chip, "Keys", PixelKit.Body, PixelKit.Cream);
                _keys.Root.anchorMin = _keys.Root.anchorMax = new Vector2(0f, 0.5f);
                _keys.Root.anchoredPosition = new Vector2(ChipPad, 0f);
                _chip.gameObject.SetActive(false);
            }

            /// <summary>Makes and places <paramref name="count"/> orbs at <paramref name="unit"/>, the row's top left at
            /// (<paramref name="x"/>, <paramref name="y"/>) in the panel (y down from its top, negative).</summary>
            public void Lay(int count, float unit, float x, float y, StatusHudSettings s)
            {
                count = Mathf.Max(1, count);
                IconSet set = IconSet.Get();
                Sprite icon = set != null ? set.Hud(IconSet.Shift) : null;
                _drawn = icon == null;
                Sprite sprite = icon != null ? icon : Orb;
                float k = Mathf.Max(1, s.orbPixels) * unit;
                Vector2 size = sprite.rect.size * k;
                while (_orbs.Count < count)
                {
                    var rt = BuildUiKit.Rect("Orb" + (_orbs.Count + 1), Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    var img = rt.gameObject.AddComponent<Image>();
                    img.raycastTarget = false;
                    var liveRt = BuildUiKit.Rect("Live", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    var live = liveRt.gameObject.AddComponent<RawImage>();
                    live.raycastTarget = false;
                    _orbs.Add(rt); _images.Add(img); _scales.Add(1f); _live.Add(live);
                }
                for (int i = 0; i < _orbs.Count; i++) _orbs[i].gameObject.SetActive(i < count);
                _count = count;
                float gap = s.orbGap;
                for (int i = 0; i < count; i++)
                {
                    _images[i].sprite = sprite;
                    _orbs[i].sizeDelta = size;
                    _live[i].rectTransform.sizeDelta = size * Mathf.Max(0.5f, s.liveOrbScale);
                    _orbs[i].anchoredPosition = new Vector2(i * (size.x + gap) + size.x * 0.5f, 0f);
                }
                _nowWide = Mathf.Max(_nowWide, _now.Width);   // GROW and SHRINK take the same room: the panel keeps its size
                float labelW = Mathf.Max(PixelKit.Wide(_label, _labelText), _nowWide);
                var words = _label.rectTransform;
                _now.Root.anchoredPosition = new Vector2(count * (size.x + gap), 0f);
                words.anchoredPosition = new Vector2(count * (size.x + gap), 0f);
                words.sizeDelta = new Vector2(labelW, PixelKit.RowHigh);
                Width = count * size.x + (count - 1) * gap + (labelW > 0f ? gap + labelW : 0f);
                Height = Mathf.Max(PixelKit.RowHigh, size.y);
                Root.anchoredPosition = new Vector2(x, y);
                Root.sizeDelta = new Vector2(Width, Height);
                _rowY = y - Height * 0.5f;
                if (_shown > count) _shown = count;
            }

            /// <summary>D-0570 (the jam page: "growing is unclear"): what the Shift key does now ("F  GROW", "RB  SHRINK") in the label's
            /// place; empty: the label. True when the row has to be laid out again.</summary>
            public bool Now(string words)
            {
                words ??= "";
                if (words == _nowWords) return false;
                _nowWords = words;
                bool any = words.Length > 0;
                _label.enabled = !any;
                _now.Root.gameObject.SetActive(any);   // awake first, so its words can be measured
                if (any) _now.Prompt(words); else _now.Clear();
                return _now.Width > _nowWide;
            }

            /// <summary>Shows <paramref name="charges"/> ready. <paramref name="danger"/>: flash <paramref name="warn"/>
            /// <paramref name="flashes"/> times a second. <paramref name="realize"/>: the realization's pulse is on (the
            /// key chip shows <paramref name="keys"/>, a key prompt such as "F/RB").</summary>
            public void Show(int charges, bool danger, Color warn, float flashes, bool realize, string keys, float dt, StatusHudSettings s)
            {
                charges = Mathf.Clamp(charges, 0, _count);
                if (_shown >= 0 && charges > _shown) { _popLeft = s.popSeconds; _popFrom = _shown; _popTo = charges; }
                _shown = charges;
                _popLeft = Mathf.Max(0f, _popLeft - dt);
                float t = Time.unscaledTime;
                bool lit = danger && Mathf.Repeat(t * Mathf.Max(0.5f, flashes), 1f) < 0.5f;
                bool pulse = realize && Mathf.Repeat(t, Mathf.Max(0.2f, s.pulsePeriod)) < s.pulsePeriod * 0.3f;
                Color ready = _drawn ? PixelKit.Cyan : Color.white;
                Texture litOrb = s.liveOrbs ? MiniOrbView.Lit : null, spentOrb = s.liveOrbs ? MiniOrbView.Spent : null;
                bool live = litOrb != null && spentOrb != null;
                for (int i = 0; i < _count; i++)
                {
                    bool on = i < charges;
                    Color c = !on ? s.spentTint : danger ? (lit ? warn : s.spentTint) : ready;
                    if (_images[i].color != c) _images[i].color = c;
                    // D-0369: the live orb in place of the flat icon (the warning flash tints it)
                    if (_images[i].enabled == live) _images[i].enabled = !live;
                    if (_live[i].enabled != live) _live[i].enabled = live;
                    if (live)
                    {
                        Texture want = on ? litOrb : spentOrb;
                        if (_live[i].texture != want) _live[i].texture = want;
                        Color tint = danger && lit ? warn : Color.white;
                        if (_live[i].color != tint) _live[i].color = tint;
                    }
                    float scale = 1f;
                    if (_popLeft > s.popSeconds * 0.4f && i >= _popFrom && i < _popTo) scale = s.popScale;
                    else if (pulse && on) scale = s.popScale;
                    if (_scales[i] != scale) { _scales[i] = scale; _orbs[i].localScale = new Vector3(scale, scale, 1f); }
                }
                Color label = danger ? (lit ? warn : PixelKit.QuietText) : charges <= 0 ? PixelKit.QuietText : pulse ? PixelKit.Cream : PixelKit.Cyan;
                if (_label.color != label) _label.color = label;

                bool chip = realize && !string.IsNullOrWhiteSpace(keys);
                if (chip)
                {
                    _keys.Prompt(keys.Trim() + "  ");   // a key with no words: only its glyphs
                    _chip.sizeDelta = new Vector2(_keys.Width + ChipPad * 2f, _keys.Height + 16f);
                    _chip.anchoredPosition = new Vector2(-ChipGap, _rowY);
                }
                if (_chip.gameObject.activeSelf != chip) _chip.gameObject.SetActive(chip);
                ChipWide = chip ? _chip.sizeDelta.x + ChipGap : 0f;
            }
        }
    }
}
