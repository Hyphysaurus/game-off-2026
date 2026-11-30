using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The stamina wheel (D-0257, the Zelda one): beside the player's shoulder on screen (the body's point at
    /// StaminaSettings > Body Share, put on screen, moved by Offset and kept inside the edges). Shown only while stamina is
    /// not full; once full it waits Hide After and fades. Green; red and flashing when low or worn out. In first person it
    /// sits beside the screen's middle instead. Hidden outside play, under menus and while driving. Made by PlayerStamina
    /// for the player played on this PC.
    /// Since D-0268 it is a toy's wind-up key (StaminaSettings > Key On; off = the old ring): a brass key drawn in code
    /// (two round lobes on a short stem, Ink outline), its lobes filling from the bottom with stamina a pixel row at a
    /// time. It winds while stamina comes back (a redrawn picture per step, Key Steps a turn, a click a step), unwinds
    /// slowly the other way while stamina is used, and when stamina runs out it rattles and flashes red. The old ring:
    /// PixelStatus.RingBack / RingFill, an Image Filled Radial 360 over the back, stepped in 10-degree notches.
    /// </summary>
    public sealed class StaminaWheel : MonoBehaviour
    {
        private const int Steps = 36;   // the ring's fill moves in 10-degree notches: no smooth sliver on a pixel ring
        private const float RattleRate = 24f;   // shakes a second while rattling

        private PlayerStamina _stamina;
        private PlayerMotor _motor;
        private CharacterController _body;
        private StaminaSettings _s;
        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _area, _ring, _key;
        private Image _back, _fill, _keyImage, _keyFill;
        private AudioSource _click;
        private float _fullFor, _alpha, _unit = -1f;
        private float _lastShare = -1f, _turn, _rattleLeft;
        private int _step, _shownStep = -1, _shownSteps = -1;
        private bool _wasTired;

        public static StaminaWheel Create(PlayerStamina stamina)
        {
            var go = new GameObject("StaminaWheel", typeof(RectTransform));
            if (stamina.GetComponent<NetPlayer>() != null) DontDestroyOnLoad(go);   // an online player outlives scene loads: so does its HUD (D-0126)
            var wheel = go.AddComponent<StaminaWheel>();
            wheel._stamina = stamina;
            wheel._motor = stamina.GetComponent<PlayerMotor>();
            wheel._body = stamina.GetComponent<CharacterController>();
            wheel._s = stamina.Settings != null ? stamina.Settings : StaminaSettings.Load();
            wheel.Build();
            return wheel;
        }

        private void Build()
        {
            _group = PixelKit.MakeCanvas(gameObject, 19);
            _canvas = GetComponent<Canvas>();
            _canvas.pixelPerfect = true;   // the pixels land on screen pixels
            _area = (RectTransform)transform;

            // The old ring (Key On unticked).
            _ring = BuildUiKit.Rect("Ring", _area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _back = _ring.gameObject.AddComponent<Image>();
            _back.sprite = PixelStatus.RingBack; _back.raycastTarget = false;
            var fill = BuildUiKit.Rect("Fill", _ring, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _fill = fill.gameObject.AddComponent<Image>();
            _fill.sprite = PixelStatus.RingFill; _fill.raycastTarget = false;
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Radial360;
            _fill.fillOrigin = (int)Image.Origin360.Top;
            _fill.fillClockwise = true;

            // The wind-up key (D-0268): the brass picture, and over it the lobes' window in white, tinted and filled from the bottom.
            _key = BuildUiKit.Rect("Key", _area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _keyImage = _key.gameObject.AddComponent<Image>();
            _keyImage.raycastTarget = false;
            var keyFill = BuildUiKit.Rect("Fill", _key, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _keyFill = keyFill.gameObject.AddComponent<Image>();
            _keyFill.raycastTarget = false;
            _keyFill.type = Image.Type.Filled;
            _keyFill.fillMethod = Image.FillMethod.Vertical;
            _keyFill.fillOrigin = (int)Image.OriginVertical.Bottom;

            _click = gameObject.AddComponent<AudioSource>();
            _click.playOnAwake = false;
            _click.spatialBlend = 0f;   // a HUD sound: the same in both ears wherever the camera is
            if (_s.clickClip != null) _s.clickClip.LoadAudioData();   // the clip does not preload: load it now so the first click is not lost

            _group.alpha = _alpha = 0f;
        }

        private void LateUpdate()
        {
            if (_stamina == null) { Destroy(gameObject); return; }   // the player is gone with its scene
            float dt = Time.unscaledDeltaTime;
            bool play = (GameMode.Current == GameMode.Mode.Play || GameMode.Current == GameMode.Mode.FirstPerson)
                        && !PauseMenu.IsOpen && !TitleMenu.IsOpen && _stamina.isActiveAndEnabled
                        && (_motor == null || _motor.enabled);
            float share = _stamina.Share;
            bool full = share >= 0.999f && !_stamina.Exhausted;
            _fullFor = full ? _fullFor + dt : 0f;
            bool want = play && _s.staminaOn && (!full || _fullFor < _s.hideAfter);
            float fade = Mathf.Max(0.01f, _s.fadeSeconds);
            _alpha = Mathf.MoveTowards(_alpha, want ? 1f : 0f, dt / (want ? fade / 3f : fade));
            if (_group.alpha != _alpha) _group.alpha = _alpha;

            bool keyOn = _s.keyOn;
            Turn(share, play && _alpha > 0f && keyOn, dt);
            if (_alpha <= 0f) return;

            if (_ring.gameObject.activeSelf == keyOn) _ring.gameObject.SetActive(!keyOn);
            if (_key.gameObject.activeSelf != keyOn) _key.gameObject.SetActive(keyOn);

            float unit = PixelStatus.Unit(_canvas);
            if (unit != _unit)
            {
                _unit = unit;
                float px = Mathf.Max(1, _s.wheelPixels) * unit;
                _ring.sizeDelta = Vector2.one * (PixelStatus.RingSide * px);
                _key.sizeDelta = Vector2.one * (KeyArt.Side * px);
            }

            bool alarm = _stamina.Exhausted || _stamina.Low;
            bool flash = alarm && Mathf.Repeat(Time.unscaledTime * Mathf.Max(0.5f, _s.flashes), 1f) >= 0.5f;
            Color c = alarm ? _s.lowColour : _s.wheelColour;
            if (flash) c = Color.Lerp(c, PixelKit.Ink, 0.45f);
            Vector2 at = Place();

            if (!keyOn)
            {
                _fill.fillAmount = Mathf.Ceil(share * Steps - 1e-3f) / Steps;
                if (_fill.color != c) _fill.color = c;
                _ring.anchoredPosition = at;
                return;
            }

            int steps = Mathf.Clamp(_s.keySteps, 4, 16);
            if (_shownStep != _step || _shownSteps != steps)
            {
                _shownStep = _step; _shownSteps = steps;
                int frame = ((_step % steps) + steps) % steps;
                _keyImage.sprite = KeyArt.Key(steps, frame);
                _keyFill.sprite = KeyArt.Window(steps, frame);
            }
            // The lobes fill a whole pixel row at a time (at least one row while any stamina is left).
            int rows = share <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(share * KeyArt.WindowRows - 1e-3f), 1, KeyArt.WindowRows);
            _keyFill.fillAmount = rows == 0 ? 0f : (float)(KeyArt.WindowBottom + rows) / KeyArt.Side;
            if (_keyFill.color != c) _keyFill.color = c;
            Color tint = _stamina.Exhausted && flash ? _s.tiredKeyTint : Color.white;
            if (_keyImage.color != tint) _keyImage.color = tint;

            if (_rattleLeft > 0f)
            {
                // The shake: whole key pixels left and right, a little up and down.
                float px = Mathf.Max(1, _s.wheelPixels) * _unit * Mathf.Max(1, _s.rattlePixels);
                int beat = Mathf.FloorToInt(Time.unscaledTime * RattleRate);
                at += new Vector2((beat & 1) == 0 ? px : -px, (beat & 2) == 0 ? 0f : px);
            }
            _key.anchoredPosition = at;
        }

        /// <summary>Winds the key while stamina comes back (a click a step), unwinds it while stamina is used, starts the
        /// rattle when stamina runs out.</summary>
        private void Turn(float share, bool live, float dt)
        {
            bool tired = _stamina.Exhausted;
            if (tired && !_wasTired && _s.rattleOn) _rattleLeft = _s.rattleSeconds;
            _wasTired = tired;
            if (!_s.rattleOn) _rattleLeft = 0f;
            _rattleLeft = Mathf.Max(0f, _rattleLeft - dt);

            float last = _lastShare;
            _lastShare = share;
            if (!live || last < 0f) { _turn = 0f; return; }
            float change = share - last;
            int steps = Mathf.Clamp(_s.keySteps, 4, 16);
            if (change > 1e-5f) _turn += dt * _s.windTurns * steps;
            else if (change < -1e-5f) _turn -= dt * _s.unwindTurns * steps;
            else { _turn = 0f; return; }   // still: the key rests on its picture

            while (_turn >= 1f) { _turn -= 1f; _step++; Click(); }
            while (_turn <= -1f) { _turn += 1f; _step--; }
            _step = ((_step % steps) + steps) % steps;
        }

        private void Click()
        {
            if (!_s.clickOn || _s.clickClip == null || _s.clickVolume <= 0f) return;
            _click.pitch = Random.Range(0.94f, 1.08f);   // no two clicks quite the same
            _click.PlayOneShot(_s.clickClip, _s.clickVolume);
        }

        /// <summary>The wheel's middle on the canvas (from its middle, canvas units).</summary>
        private Vector2 Place()
        {
            Vector2 half = _area.rect.size * 0.5f;
            Vector2 at = _s.firstPersonOffset;
            Camera cam = PlayerSlot.ViewFor(_stamina);   // this player's own view; in a party, its own part of the screen (D-0276)
            if (GameMode.Current != GameMode.Mode.FirstPerson && cam != null)
            {
                float up = _body != null ? _body.center.y + _body.height * (_s.bodyShare - 0.5f) : 1.5f * _s.bodyShare;
                Vector3 screen = cam.WorldToScreenPoint(_stamina.transform.TransformPoint(new Vector3(0f, up, 0f)));
                if (screen.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, null, out Vector2 local))
                    at = local + _s.offset;
            }
            float edge = _s.edgeMargin;
            at.x = Mathf.Clamp(at.x, -half.x + edge, half.x - edge);
            at.y = Mathf.Clamp(at.y, -half.y + edge, half.y - edge);
            return at;
        }

        /// <summary>
        /// The wind-up key's pictures, drawn in code once per step count and kept (D-0268). The key is seen from the side,
        /// turning about its stem: a turn narrows the lobes (never thinner than Thinnest of their width) and slides the shine
        /// across the brass, one redrawn picture per step, so it turns in pixel steps with no blur. 22 pixels square, like
        /// the ring. Rows here count from the top.
        /// </summary>
        private static class KeyArt
        {
            public const int Side = 22;
            private const float Mid = Side * 0.5f;
            private const float LobeY = 7.5f, LobeHalfHigh = 4.5f, LobeApart = 5f, LobeHalfWide = 4.5f, Brass = 1.4f;
            private const float Thinnest = 0.45f;
            private const int CollarTop = 12, CollarBottom = 15, StemBottom = 20;

            /// <summary>The window's lowest row counted from the BOTTOM of the picture, and how many rows it has (the same
            /// for every step: turning only narrows the lobes).</summary>
            public static readonly int WindowBottom, WindowRows;

            private static readonly Color32 Clear = new Color32(255, 255, 255, 0), White = new Color32(255, 255, 255, 255);
            private static readonly Color32 Light = new Color32(0xFF, 0xF3, 0xB8, 0xFF), Shade = new Color32(0xB0, 0x78, 0x2C, 0xFF);
            private static readonly Dictionary<int, Sprite[]> _keys = new Dictionary<int, Sprite[]>(), _windows = new Dictionary<int, Sprite[]>();

            static KeyArt()
            {
                int top = Side, bottom = -1;
                for (int y = 0; y < Side; y++)
                    for (int x = 0; x < Side; x++)
                        if (InWindow(x, y, 1f)) { top = Mathf.Min(top, y); bottom = Mathf.Max(bottom, y); }
                WindowRows = Mathf.Max(1, bottom - top + 1);
                WindowBottom = Side - 1 - bottom;
            }

            public static Sprite Key(int steps, int frame) => Frames(steps, true)[frame];
            public static Sprite Window(int steps, int frame) => Frames(steps, false)[frame];

            private static Sprite[] Frames(int steps, bool key)
            {
                var cache = key ? _keys : _windows;
                if (cache.TryGetValue(steps, out Sprite[] made) && made[0] != null) return made;
                made = new Sprite[steps];
                for (int i = 0; i < steps; i++) made[i] = Draw(steps, i, key);
                cache[steps] = made;
                return made;
            }

            /// <summary>How wide the lobes are at this step (1 = face on).</summary>
            private static float Squash(int steps, int frame) => Mathf.Max(Thinnest, Mathf.Abs(Mathf.Cos(frame * Mathf.PI * 2f / steps)));

            private static bool InLobe(int x, int y, float squash, float inset)
            {
                float rx = LobeHalfWide * squash - inset, ry = LobeHalfHigh - inset;
                if (rx <= 0.3f || ry <= 0.3f) return false;
                for (int side = -1; side <= 1; side += 2)
                {
                    float dx = (x + 0.5f - (Mid + side * LobeApart * squash)) / rx, dy = (y + 0.5f - LobeY) / ry;
                    if (dx * dx + dy * dy <= 1f) return true;
                }
                return false;
            }

            private static bool InHub(int x, int y) => x >= 9 && x < 13 && y >= 5 && y < CollarTop;

            private static bool InWindow(int x, int y, float squash) => InLobe(x, y, squash, Brass) && !InHub(x, y);

            private static bool InKey(int x, int y, float squash)
            {
                if (x < 0 || y < 0 || x >= Side || y >= Side) return false;
                if (InLobe(x, y, squash, 0f) || InHub(x, y)) return true;
                if (y >= CollarTop && y < CollarBottom) return x >= 7 && x < 15;   // the collar the key turns in
                if (y >= CollarBottom && y < StemBottom - 1) return x >= 9 && x < 13;
                return y == StemBottom - 1 && x >= 10 && x < 12;   // the stem's end, a little narrower
            }

            private static Sprite Draw(int steps, int frame, bool key)
            {
                float squash = Squash(steps, frame);
                // The shine slides across as it turns (from the middle, -1 the left edge, 1 the right).
                float shine = -Mathf.Sin(frame * Mathf.PI * 2f / steps) * 0.55f;
                float bowHalf = LobeApart * squash + LobeHalfWide * squash;
                var px = new Color32[Side * Side];
                for (int y = 0; y < Side; y++)
                    for (int x = 0; x < Side; x++)
                    {
                        Color32 c = Clear;
                        bool inKey = InKey(x, y, squash), window = InWindow(x, y, squash);
                        if (!key) c = window ? White : Clear;
                        else if (window) c = PixelKit.SlotFill;
                        else if (inKey)
                        {
                            // A 2-pixel shine; the brass darkens toward the far edges.
                            float half = y < CollarTop ? Mathf.Max(1f, bowHalf) : 4f;
                            float d = (x + 0.5f - Mid) - shine * half;
                            c = Mathf.Abs(d) < 1f ? Light : (d > 0.6f * half || d < -0.9f * half) ? Shade : (Color32)PixelKit.Gold;
                        }
                        else if (InKey(x - 1, y, squash) || InKey(x + 1, y, squash) || InKey(x, y - 1, squash) || InKey(x, y + 1, squash))
                            c = PixelKit.Ink;   // the outline
                        px[(Side - 1 - y) * Side + x] = c;
                    }
                var tex = new Texture2D(Side, Side, TextureFormat.RGBA32, false)
                {
                    name = "StaminaKey " + frame, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
                };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                var sprite = Sprite.Create(tex, new Rect(0f, 0f, Side, Side), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                sprite.name = (key ? "StaminaKey " : "StaminaKeyWindow ") + frame;
                sprite.hideFlags = HideFlags.DontSave;
                return sprite;
            }
        }
    }
}
