using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The stamina wheel (D-0257, the Zelda one): a pixel ring beside the player's shoulder on screen (the body's point at
    /// StaminaSettings > Body Share, put on screen, moved by Offset and kept inside the edges), filling round from the top
    /// as stamina comes back. Shown only while stamina is not full; once full it waits Hide After and fades. Green; red and
    /// flashing when low or worn out. In first person it sits beside the screen's middle instead. Hidden outside play,
    /// under menus and while driving. Made by PlayerStamina for the player played on this PC; the ring is drawn in code
    /// (PixelStatus.RingBack / RingFill, an Image Filled Radial 360 over the back, its fill stepped so it moves a pixel-ish
    /// notch at a time).
    /// </summary>
    public sealed class StaminaWheel : MonoBehaviour
    {
        private const int Steps = 36;   // the fill moves in 10-degree notches: no smooth sliver on a pixel ring

        private PlayerStamina _stamina;
        private PlayerMotor _motor;
        private CharacterController _body;
        private StaminaSettings _s;
        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _area, _ring;
        private Image _back, _fill;
        private float _fullFor, _alpha, _unit = -1f;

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
            _canvas.pixelPerfect = true;   // the ring's pixels land on screen pixels
            _area = (RectTransform)transform;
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
            if (_alpha <= 0f) return;

            float unit = PixelStatus.Unit(_canvas);
            if (unit != _unit)
            {
                _unit = unit;
                float side = PixelStatus.RingSide * Mathf.Max(1, _s.wheelPixels) * unit;
                _ring.sizeDelta = new Vector2(side, side);
            }
            _fill.fillAmount = Mathf.Ceil(share * Steps - 1e-3f) / Steps;

            bool alarm = _stamina.Exhausted || _stamina.Low;
            Color c = alarm ? _s.lowColour : _s.wheelColour;
            if (alarm && Mathf.Repeat(Time.unscaledTime * Mathf.Max(0.5f, _s.flashes), 1f) >= 0.5f) c = Color.Lerp(c, PixelKit.Ink, 0.45f);
            if (_fill.color != c) _fill.color = c;

            _ring.anchoredPosition = Place();
        }

        /// <summary>The wheel's middle on the canvas (from its middle, canvas units).</summary>
        private Vector2 Place()
        {
            Vector2 half = _area.rect.size * 0.5f;
            Vector2 at = _s.firstPersonOffset;
            Camera cam = Camera.main;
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
    }
}
