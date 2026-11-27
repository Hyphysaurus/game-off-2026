using System.Collections.Generic;
using Playtest;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace ShiftJam
{
    /// <summary>An isolated, local-only trick shot. The spare is a visual prop, never a vehicle or physics body.</summary>
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ClawGameView))]
    public sealed class StuntLaunch : MonoBehaviour
    {
        [SerializeField, Tooltip("All stunt props and the interaction trigger. Hidden when the master switch or session gate is closed.")]
        private GameObject pieces;
        [SerializeField, Tooltip("Base of the turntable. Its +Z at rest points toward the centre of the target.")]
        private Transform turntable;
        [SerializeField, Tooltip("Pivot at the cannon axle. Its child muzzle follows the pitch.")]
        private Transform pitchPivot;
        [SerializeField, Tooltip("The visible cannon barrel; mirrors the pitch pivot.")]
        private Transform barrelArt;
        [SerializeField, Tooltip("Launch origin at the lip of the barrel.")]
        private Transform muzzle;
        [SerializeField, Tooltip("Spare toy car's sole pivot. Its visual wheels rest on this origin.")]
        private Transform spare;
        [SerializeField, Tooltip("Centre of the score circle at the top of the independent target pillow.")]
        private Transform target;
        [SerializeField, Tooltip("Where the kid stands to use the panel (at floor height). Also the floor plane for a miss.")]
        private Transform station;
        [SerializeField, Tooltip("The authored camera angle that frames both the launcher and cushion.")]
        private Transform viewPoint;
        [SerializeField, Tooltip("The cushion's visual landing footprint. A car can land on the edge without scoring.")]
        private Vector2 cushionHalfSize;
        [SerializeField, Tooltip("Station sign also used for aim and result feedback.")]
        private TMP_Text sign;
        [SerializeField, Tooltip("Project input actions. The stunt uses a private copy of Move, Interact, Jump and Cancel during aim.")]
        private InputActionAsset actions;

        private const int PreviewSegments = 24;
        private const float InitialYaw = -10f;
        private const float AimLeash = 18f;
        private const float ViewFov = 49f;
        private const float ViewBlend = 0.32f;
        private const float MinBallisticTerm = 0.1f;
        private const float ClearLip = 0.3f;
        private const float ArcWidth = 0.15f;
        private const float DashFrequency = 1.7f;
        private const float RingLift = 0.07f;
        internal const string IdleText = "STAIRWAY STUNT\nAim the spare car";
        private const string AimText = "AIM THE SPARE\nLeft / Right: steer\nUp / Down: distance\nE / Y or Jump: launch\nEsc / B: cancel";
        private const string FlyingText = "STAIRWAY STUNT\nCar away!";
        private const string WinText = "CUSHION HIT!\nInteract to replay";
        private const string MissText = "MISSED THE CUSHION\nInteract to retry";
        private static readonly Color LineColor = new Color(1f, 0.82f, 0.37f, 0.95f);
        private static readonly Color ReadyRing = new Color(0.27f, 0.88f, 1f, 0.95f);
        private static readonly Color HitRing = new Color(0.41f, 1f, 0.31f, 1f);

        private readonly List<Vector3> _path = new List<Vector3>(PreviewSegments + 1);
        private StuntLaunchSettings _settings;
        private InputActionAsset _keys;
        private InputAction _move, _interact, _jump, _cancel;
        private ArcPreview _preview;
        private ClawGameView _view;
        private Interactor _requested, _operator, _shooter;
        private PlayerInput _playerInput;
        private ShoulderCamera _rig;
        private Damageable _health;
        private Quaternion _homeYaw;
        private float _yaw, _rangeOffset, _flightTime, _resetAt;
        private bool _valid, _flying, _landed, _reloading;
        private Shot _shot;

        private struct Shot
        {
            public Vector3 Origin, Heading;
            public float HorizontalSpeed, VerticalSpeed, Gravity, Duration;
            public bool Hit, OnCushion;

            public Vector3 PositionAt(float time) => Origin + Heading * (HorizontalSpeed * time)
                + Vector3.up * (VerticalSpeed * time - 0.5f * Gravity * time * time);
        }

        private bool Available => _valid && _settings.on && !NetSession.InParty && PlayerSlot.All.Count <= 1;
        private static bool ClearToAim => GameMode.Current == GameMode.Mode.Play && Time.timeScale > 0f
            && !PauseMenu.IsOpen && !TitleMenu.IsOpen && !Opening.Playing && !KeyHelp.IsOpen && !DebugConsole.IsOpen;

        private void Awake()
        {
            _settings = StuntLaunchSettings.Load();
            _view = GetComponent<ClawGameView>();
            if (pieces != null && turntable != null && pitchPivot != null && barrelArt != null && muzzle != null
                && spare != null && target != null && station != null && viewPoint != null && _view != null && actions != null)
            {
                _keys = Instantiate(actions);
                _move = _keys.FindAction("Player/Move");
                _interact = _keys.FindAction("Player/Interact");
                _jump = _keys.FindAction("Player/Jump");
                _cancel = _keys.FindAction("UI/Cancel");
                _valid = _move != null && _interact != null && _jump != null && _cancel != null;
                _homeYaw = turntable.localRotation;
                _yaw = Mathf.Clamp(InitialYaw, -_settings.yawLimit, _settings.yawLimit);
            }
            if (_valid) { PoseLauncher(); ParkAtMuzzle(); }
            else Debug.LogWarning("Stairway Stunt is not wired. Re-run Shift Jam > House > Land Stairway Stunt.", this);
            if (pieces != null) pieces.SetActive(Available);
        }

        /// <summary>Returns the prompt for the nearby life-sized kid, or no prompt when unavailable.</summary>
        public string PromptFor(Interactor who)
        {
            if (!isActiveAndEnabled || !Available || !ClearToAim || _operator != null || _flying || _reloading
                || !IsKidNear(who)) return "";
            return _landed ? "Replay stairway stunt" : "Aim spare car";
        }

        /// <summary>Queues interaction so player input can be switched after its callback completes.</summary>
        public void RequestAim(Interactor who)
        {
            if (!string.IsNullOrEmpty(PromptFor(who))) _requested = who;
        }

        private bool IsKidNear(Interactor who)
        {
            if (who == null) return false;
            Shifter shifter = who.Shifter;
            return shifter != null && shifter.Size == ShiftSize.Kid && !shifter.Shifting
                && (who.transform.position - station.position).sqrMagnitude <= AimLeash * AimLeash;
        }

        private void Update()
        {
            if (!Available)
            {
                if (pieces != null && pieces.activeSelf) { ResetStunt(); pieces.SetActive(false); }
                return;
            }
            if (!pieces.activeSelf) pieces.SetActive(true);

            if (_requested != null)
            {
                Interactor request = _requested;
                _requested = null;
                if (!string.IsNullOrEmpty(PromptFor(request)) && BeginAim(request)) return;
            }

            if (_playerInput != null || _rig != null)
            {
                if (!ClearToAim || !IsKidNear(_operator) || _playerInput == null || _playerInput.enabled
                    || _rig == null || !_rig.isActiveAndEnabled || !_rig.MenuHeld || (_health != null && _health.Dead))
                    EndAim(true);
                else if (_flying && _cancel.WasPressedThisFrame())
                    EndAim();
                else if (!_flying)
                    UpdateAim();
            }
            if (_flying) AdvanceShot();
            if (_reloading && Time.time >= _resetAt)
            {
                _reloading = false;
                ParkAtMuzzle();
            }
        }

        private bool BeginAim(Interactor who)
        {
            PlayerInput input = who.GetComponent<PlayerInput>();
            PlayerMotor motor = who.GetComponent<PlayerMotor>();
            ShoulderCamera rig = PlayerSlot.RigFor(who);
            Camera camera = PlayerSlot.ViewFor(who);
            Damageable health = who.GetComponent<Damageable>();
            if (input == null || !input.isActiveAndEnabled || motor == null || !motor.isActiveAndEnabled || !motor.Grounded
                || camera == null || rig == null || !rig.isActiveAndEnabled || rig.MenuHeld || (health != null && health.Dead)) return false;

            _operator = who;
            _playerInput = input;
            _rig = rig;
            _health = health;
            input.enabled = false;
            rig.SetMenuHold(true);
            if (rig.OwnsCursor) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            InputDevice[] paired = input.Paired;
            _keys.devices = paired == null ? (ReadOnlyArray<InputDevice>?)null : new ReadOnlyArray<InputDevice>(paired);
            _move.Enable(); _interact.Enable(); _jump.Enable(); _cancel.Enable();
            _view.Begin(camera, viewPoint.position, viewPoint.rotation, ViewFov, ViewBlend);
            SetSign(AimText);
            if (_preview == null) _preview = ArcPreview.For(transform);
            DrawPreview(GetShot());
            UiAudio.Play(UiAudio.Kind.Select);
            return true;
        }

        private void UpdateAim()
        {
            if (_cancel.WasPressedThisFrame()) { UiAudio.Play(UiAudio.Kind.Back); EndAim(); return; }
            Vector2 aim = _move.ReadValue<Vector2>();
            _yaw = Mathf.Clamp(_yaw + aim.x * _settings.yawSpeed * Time.deltaTime, -_settings.yawLimit, _settings.yawLimit);
            _rangeOffset = Mathf.Clamp(_rangeOffset + aim.y * _settings.rangeSpeed * Time.deltaTime,
                -_settings.rangeLimit, _settings.rangeLimit);
            PoseLauncher();
            if (!_landed) ParkAtMuzzle();
            Shot shot = GetShot();
            if (_interact.WasPressedThisFrame() || _jump.WasPressedThisFrame())
            {
                _shooter = _operator;
                _shot = shot;
                _flightTime = 0f;
                _landed = false;
                _flying = true;
                if (_preview != null) _preview.Hide();
                SetSign(FlyingText);
                spare.SetPositionAndRotation(shot.Origin, muzzle.rotation);
                UiAudio.Play(UiAudio.Kind.Confirm);
            }
            else DrawPreview(shot);
        }

        private void EndAim(bool immediate = false)
        {
            if (_view != null)
            {
                if (immediate) _view.Stop();
                else _view.End(ViewBlend);
            }
            if (_keys != null) _keys.Disable();
            if (_rig != null) _rig.SetMenuHold(false);
            // The console owns the same input switch and restores it when it closes.
            if (_playerInput != null && !DebugConsole.IsOpen) _playerInput.enabled = true;
            _playerInput = null; _rig = null; _health = null; _operator = null;
            SetSign(_landed ? WinText : IdleText);
            if (_landed) DrawTarget();
            else if (_preview != null) _preview.Hide();
        }

        private void PoseLauncher()
        {
            turntable.localRotation = _homeYaw * Quaternion.Euler(0f, _yaw, 0f);
            pitchPivot.localRotation = barrelArt.localRotation = Quaternion.Euler(-_settings.pitch, 0f, 0f);
        }

        private void ParkAtMuzzle() => spare.SetPositionAndRotation(muzzle.position, muzzle.rotation);

        private Shot GetShot()
        {
            Vector3 heading = Vector3.ProjectOnPlane(muzzle.forward, Vector3.up).normalized;
            Vector3 origin = muzzle.position + muzzle.forward * ClearLip;
            Vector3 toTarget = target.position - origin;
            float distance = Vector3.ProjectOnPlane(toTarget, Vector3.up).magnitude + _rangeOffset;
            float tangent = Mathf.Tan(_settings.pitch * Mathf.Deg2Rad);
            float gravity = Mathf.Max(1f, _settings.gravity);
            // Solve for velocity at fixed pitch to pass the selected range on the cushion's height plane.
            float targetTime = Mathf.Sqrt(2f * Mathf.Max(MinBallisticTerm, distance * tangent - toTarget.y) / gravity);
            float horizontalSpeed = distance / targetTime;
            float verticalSpeed = horizontalSpeed * tangent;
            var shot = new Shot { Origin = origin, Heading = heading, HorizontalSpeed = horizontalSpeed,
                VerticalSpeed = verticalSpeed, Gravity = gravity, Duration = targetTime };
            Vector3 offset = shot.PositionAt(targetTime) - target.position;
            offset.y = 0f;
            shot.Hit = offset.sqrMagnitude <= _settings.targetRadius * _settings.targetRadius;
            shot.OnCushion = shot.Hit || (Mathf.Abs(offset.x) <= cushionHalfSize.x && Mathf.Abs(offset.z) <= cushionHalfSize.y);
            if (!shot.OnCushion)
            {
                float drop = origin.y - station.position.y;
                shot.Duration = (verticalSpeed + Mathf.Sqrt(verticalSpeed * verticalSpeed + 2f * gravity * drop)) / gravity;
            }
            return shot;
        }

        private void DrawPreview(Shot shot)
        {
            if (_preview == null) return;
            _path.Clear();
            for (int i = 0; i <= PreviewSegments; i++) _path.Add(shot.PositionAt(shot.Duration * i / PreviewSegments));
            _preview.Show(_path, ArcWidth, LineColor, DashFrequency, target.position + Vector3.up * RingLift,
                Vector3.up, _settings.targetRadius, shot.Hit ? HitRing : ReadyRing);
        }

        private void DrawTarget()
        {
            if (_preview == null) return;
            _path.Clear();
            _preview.Show(_path, ArcWidth, LineColor, DashFrequency, target.position + Vector3.up * RingLift,
                Vector3.up, _settings.targetRadius, HitRing);
        }

        private void AdvanceShot()
        {
            _flightTime = Mathf.Min(_shot.Duration, _flightTime + Time.deltaTime);
            float fraction = _flightTime / _shot.Duration;
            Quaternion flat = Quaternion.LookRotation(_shot.Heading);
            Vector3 velocity = _shot.Heading * _shot.HorizontalSpeed + Vector3.up * (_shot.VerticalSpeed - _shot.Gravity * _flightTime);
            Quaternion tumble = Quaternion.Slerp(flat, Quaternion.LookRotation(velocity), 1f - fraction * fraction);
            Vector3 position = _shot.PositionAt(_flightTime);
            spare.SetPositionAndRotation(position, tumble);
            if (_flightTime < _shot.Duration) return;

            _flying = false;
            _landed = _shot.Hit;
            _reloading = !_landed;
            _resetAt = Time.time + _settings.missResetDelay;
            spare.SetPositionAndRotation(new Vector3(position.x, _shot.OnCushion ? target.position.y : station.position.y, position.z), flat);
            if (_operator != null) EndAim();
            SetSign(_landed ? WinText : MissText);
            if (_landed) DrawTarget();
            if (_shooter != null)
                Toasts.ShowFor(_shooter, _landed ? "Cushion hit! Interact to replay." : "Missed! The spare is coming back.",
                    _landed ? ToastKind.Got : ToastKind.Refused);
            UiAudio.Play(_landed ? UiAudio.Kind.Win : UiAudio.Kind.Denied);
            _shooter = null;
        }

        private void SetSign(string text) { if (sign != null) sign.text = text; }

        private void ResetStunt()
        {
            _requested = null; _shooter = null;
            _flying = false; _landed = false; _reloading = false;
            EndAim(true);
            if (_valid) ParkAtMuzzle();
        }

        private void OnDisable() => ResetStunt();

        private void OnDestroy()
        {
            if (_keys != null) Destroy(_keys);
            if (_preview != null) Destroy(_preview.gameObject);
        }
    }
}
