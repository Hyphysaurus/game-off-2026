using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The first-person eyes: mouse look (yaw turns the body, pitch tilts the view), the camera at the body's eye height
    /// (easing through crouches), a subtle walking bob, view punch from recoil and hits, and an HL2 field of view (90 across
    /// a 4:3 screen; wide screens keep that vertical angle). Holding the rotate key while carrying a prop turns the prop
    /// instead of the view. A hit taken kicks the view and flashes the screen red. Drives the scene's main camera directly
    /// while first person is on.
    /// </summary>
    [DefaultExecutionOrder(50)]   // after the body moved, before the weapon view model is posed
    public sealed class FirstPersonLook : MonoBehaviour
    {
        private const float PunchStiffness = 120f, PunchDamping = 16f, HurtFade = 0.35f;

        private FirstPersonSettings _s;
        private PlayerInput _input;
        private FirstPersonBody _body;
        private Camera _camera;
        private PhysicsGrabber _hands;
        private Vector2 _punch, _punchVelocity;
        private float _bobPhase, _bobWeight;
        private float _hurtAlpha, _hurtAt = -10f;
        private float _fov = -1f;   // the field of view now, in the settings' own degrees (eases between plain and aimed)

        /// <summary>True while a drawn weapon is aimed: the view narrows. FirstPersonMode sets it every frame.</summary>
        public bool Aiming { get; set; }
        /// <summary>The aimed weapon's own field of view, settings' degrees; 0 = the settings' aim field of view. The hook
        /// for a gun whose sight comes to the eye.</summary>
        public float SightFieldOfView { get; set; }

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Setup(FirstPersonSettings settings, PlayerInput input, FirstPersonBody body, Camera camera, PhysicsGrabber hands)
        {
            _s = settings; _input = input; _body = body; _camera = camera; _hands = hands;
        }

        public void Place(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, -_s.maxPitch, _s.maxPitch);
            _punch = _punchVelocity = Vector2.zero;
            _fov = -1f;
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
        }

        /// <summary>Kicks the view by these degrees (x = pitch, negative is up; y = yaw); it springs back.</summary>
        public void Punch(Vector2 degrees) => _punchVelocity += degrees * 18f;

        /// <summary>A hit taken, as a share of full health: the view kicks up and the screen flashes red, harder for bigger hits.</summary>
        public void Hurt(float share)
        {
            float k = Mathf.Clamp(0.5f + share * 5f, 0.5f, 2f);
            Punch(new Vector2(-3f * k, Random.Range(-2f, 2f) * k));
            _hurtAlpha = Mathf.Clamp(0.2f + share * 1.5f, 0.2f, 0.5f);
            _hurtAt = Time.unscaledTime;
        }

        private void OnGUI()
        {
            if (PauseMenu.FoldoutOwnsInput || Event.current.type != EventType.Repaint) return;
            float a = _hurtAlpha * (1f - (Time.unscaledTime - _hurtAt) / HurtFade);
            if (a <= 0f) return;
            var old = GUI.color;
            GUI.color = new Color(0.8f, 0.05f, 0.02f, a);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnEnable() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

        /// <summary>The share of the look that is kept while the view is narrowed for aim (D-0174; FirstPersonSettings >
        /// Aim Look Match): the narrowed view's half-height over the plain view's (the tangents of half their angles; the
        /// settings' own kind of degrees gives the same ratio as the camera's), so a target crosses the screen at the
        /// same speed for the same hand movement through a sight as without one. It eases in and out with the view
        /// itself. 1 with no aim.</summary>
        private float AimLookScale()
        {
            if (_fov <= 0f || _s.aimLookMatch <= 0f || Mathf.Approximately(_fov, _s.fieldOfView)) return 1f;
            float kept = Mathf.Tan(Mathf.Clamp(_fov, 1f, 179f) * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Mathf.Clamp(_s.fieldOfView, 1f, 179f) * 0.5f * Mathf.Deg2Rad);
            return Mathf.Lerp(1f, kept, _s.aimLookMatch);
        }

        private void LateUpdate()
        {
            if (PauseMenu.FoldoutOwnsInput || _s == null || _camera == null) return;
            float dt = Time.unscaledDeltaTime;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (!locked && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame && Time.timeScale > 0f)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

            Vector2 look = _input != null ? _input.ConsumeLook(_s.mouseSensitivity * PlayerOptions.LookScale, _s.padSensitivity * PlayerOptions.LookScale, dt) : Vector2.zero;
            if (locked && Time.timeScale > 0f)
            {
                if (_hands != null && _hands.RotatingHeld) _hands.RotateBy(look);
                else
                {
                    look *= AimLookScale();   // through a sight the view is narrower: the look turns less by as much (D-0174)
                    Yaw = Mathf.Repeat(Yaw + look.x, 360f);
                    Pitch = Mathf.Clamp(Pitch + (_s.invertY != PlayerOptions.InvertY ? look.y : -look.y), -_s.maxPitch, _s.maxPitch);
                }
            }
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);

            // View punch: a damped spring back to zero.
            float gdt = Time.deltaTime;
            _punchVelocity += (-PunchStiffness * _punch - PunchDamping * _punchVelocity) * gdt;
            _punch += _punchVelocity * gdt;

            float scale = _body.Scale;
            float bob = 0f;
            if (_s.viewBob)
            {
                Vector3 v = _body.Velocity; v.y = 0f;
                float speed = v.magnitude;
                float target = _body.Grounded ? Mathf.Clamp01(speed / Mathf.Max(1e-4f, _body.WalkSpeed * scale)) : 0f;
                _bobWeight = Mathf.MoveTowards(_bobWeight, target, gdt * 4f);
                _bobPhase += speed / Mathf.Max(1e-4f, scale) * _s.bobPerUnit * Mathf.PI * 2f * gdt;
                bob = Mathf.Sin(_bobPhase) * _s.bobAmount * scale * _bobWeight;
            }

            _camera.transform.SetPositionAndRotation(
                _body.transform.position + Vector3.up * (_body.EyeHeight + bob),
                Quaternion.Euler(Pitch + _punch.x, Yaw + _punch.y, 0f));
            // HL2's 90 is horizontal on 4:3; keep that vertical angle on any screen.
            float wanted = Aiming ? (SightFieldOfView > 0f ? SightFieldOfView : _s.aimFieldOfView) : _s.fieldOfView;
            _fov = _fov < 0f ? wanted : Mathf.Lerp(_fov, wanted, 1f - Mathf.Exp(-_s.aimBlend * dt));
            _camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(_fov * 0.5f * Mathf.Deg2Rad) * 0.75f) * Mathf.Rad2Deg;
            _camera.nearClipPlane = Mathf.Max(0.0005f, _s.nearClip * scale);
        }
    }
}
