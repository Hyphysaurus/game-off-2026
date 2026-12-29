using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>
    /// Third-person follow camera: orbits a pivot above the player's feet, clamps pitch,
    /// and pulls in when a wall is between the pivot and the camera. Runs in LateUpdate, after
    /// the player has moved this frame, which is why it never jitters.
    /// All distances scale with the Shifter, so the framing feels the same at toy size.
    /// Three views on foot, eased into one another (CameraSettings): wide with empty hands, over the shoulder with a
    /// weapon drawn, closer and narrower while aim is held. The way to the camera is swept with a ball as big as the
    /// near plane's reach, up from the body's middle, then sideways to the shoulder, then back: so the camera stops
    /// short of a wall and never starts inside one. When that brings it into the player's own body, InsideBody says so
    /// and BodyFade hides the body.
    /// On foot there is a little give in how it follows (D-0177): it trails the body's height and its place on the floor
    /// by a moment (never far), so steps, landings, starts and stops do not jolt the whole picture; none with aim held,
    /// on a rope, on the glider or on a line. A wall takes it in at once and it eases back out. The turn behind the
    /// player eases in and settles.
    /// While a vehicle is driven it frames the car instead (D-0036, VehicleCameraSettings): its middle, by its own size,
    /// trailing it a little, swinging in behind the way it travels, slower in the air; with speed the view widens and the
    /// camera moves in and flattens, more so past top speed (a boost); in the garage (menu up) right-drag, A/D and the
    /// wheel orbit and zoom round the parked car. Getting out blends back.
    /// <see cref="Shake"/> rattles the finished view for a moment and <see cref="PunchFov"/> kicks the field of view
    /// (DrivingFeel calls them for boosts, landings and crashes).
    /// Inside a Flat Zone (D-0198) it rides a rail instead: side-on to the zone's lane, the look dropped (SetRail,
    /// ClearRail, RailView; the sums are FlatRail's). Every rig that is awake is in <see cref="All"/>.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ShoulderCamera : MonoBehaviour
    {
        [SerializeField] private CameraSettings settings;
        [SerializeField, Tooltip("The player's root (feet).")] private Transform target;
        [SerializeField] private PlayerInput input;
        [SerializeField, Tooltip("Optional. Found on the target if empty.")] private Shifter shifter;
        [SerializeField, Tooltip("What the camera probe collides with. Leave the player's own layer in; its colliders are skipped by hand.")]
        private LayerMask collisionMask = ~0;

        private Camera _camera;
        private WeaponHolder _holder;        // on the target: a drawn weapon picks the view
        private Carrier _carrier;            // on the target: the flashlight in hand picks the view too (D-0141)
        private PlayerStance _stance;        // on the target: a crouch lowers the pivot
        private Grapple _grapple; private bool _grappleAsked;   // on the target: the grappling hook widens the view (D-0572)
        private LineRider _line;   // the same for a zipline (D-0581)
        private GrindJuice _grind;   // and for a rail (D-0645)
        private Glider _glider;              // on the target: gliding pulls the camera back (D-0095)
        private PlayerMotor _motor;          // on the target: the way it moves, for following behind (D-0124)
        private CharacterController _capsule;
        private float _side, _rise, _reach, _armedView, _aimView, _glideView, _heightShare = 1f; private bool _viewReady;   // the view now, eased
        private float _yaw, _pitch;
        // The give in the follow (D-0177): where the camera takes the body to be (it trails the body a little), how much
        // of that shows now, and how much of the wanted distance a wall leaves it (eased on the way back out).
        private Vector3 _trail, _trailVelocity; private float _trailRiseVelocity; private bool _trailReady;
        private float _giveShare = 1f, _blockShare = 1f;
        private float _followWeight, _followYaw;   // the follow-behind turn: how far it has built up, and the heading it turns to
        private bool _cursorLocked;
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        // vehicle mode (D-0036): while a vehicle is driven the camera frames the car, not the driver
        [SerializeField, Tooltip("Vehicle camera tuning. Resources/VehicleCamera is loaded if empty (built-in defaults if there is none).")]
        private VehicleCameraSettings vehicle;
        private Transform _chase; private float _chaseYawOffset, _lastLookTime = -10f;
        private IChaseTarget _chaseInfo;
        private IChaseHold _chaseHold;      // the same vehicle, if it can hold on to the road (null: it cannot)
        private float _holdShare;           // 0 = the ordinary upright view, 1 = riding in the road's frame
        private Quaternion _holdRot = Quaternion.identity; private bool _holdReady;   // the road's frame, eased
        private Vector3 _chaseCentreLocal;                     // the car's middle, in its own space
        private float _chaseLength = 1f, _chaseHeight = 1f;   // its size in world units, measured when the chase starts
        private Vector3 _aim, _aimVelocity, _lastChasePos;
        private bool _aimReady;
        private float _yawVelocity, _speedShare, _overShare, _showroomZoom = 1f;   // over: how far past top speed, 0..1
        // feedback on top of the finished view: a decaying shake and a field-of-view kick
        private const float PunchAttack = 0.2f;   // share of a punch's time spent swinging out (the rest eases back)
        private const float ShakeRoom = 0.8f;     // share of the camera's known clearance a shake may move it through
        private const float ShakeRoll = 0.5f;     // the roll part of a shake, against its tilt up-down and sideways
        private float _shakeAmount, _shakeTime, _shakeLeft;
        private float _punchDegrees, _punchTime, _punchLeft;
        private Vector3 _pushWay; private float _pushSizes, _pushDegrees, _pushTime, _pushLeft;   // a jolt along a melee hit (D-0258)
        private float _leave; private Vector3 _leavePos; private Quaternion _leaveRot;   // blending back to the shoulder
        private float _leaveBlend = -1f, _leaveFov = -1f;   // that blend's seconds and the field of view it starts from (-1: the car's blend, no change of view)
        // the rail (D-0198, a Flat Zone): side-on, along a lane, the look ignored
        private FlatRail _rail;
        private float _railHeightGoal;   // where the height is headed (it waits in the air, D-0198)
        private float _railIn; private Vector3 _railFromPos; private Quaternion _railFromRot; private float _railFromFov;   // the swing in, 0..1
        private float _railAlong, _railAlongVelocity, _railLead, _railLeadVelocity, _railHeight, _railHeightVelocity; private bool _railReady;
        private const float RailRunAtLeast = 0.5f;   // own units a second along the lane: slower than this the player is standing, and the lead stays where it is

        private static readonly List<ShoulderCamera> Rigs = new List<ShoulderCamera>();
        /// <summary>Every camera rig that is awake (single player: one; a party: one for each player), switched on or
        /// not. A Flat Zone finds the local players through it, with no search of the scene.</summary>
        public static IReadOnlyList<ShoulderCamera> All => Rigs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Rigs.Clear();

        /// <summary>Seat 1's rig: the first rig awake (the scene's own; a party's copies wake after it). Null when none is
        /// awake. For things that belong to no player; a player's own parts ask PlayerSlot.RigFor (D-0276).</summary>
        public static ShoulderCamera Primary
        {
            get
            {
                for (int i = 0; i < Rigs.Count; i++) if (Rigs[i] != null) return Rigs[i];
                return null;
            }
        }

        /// <summary>The awake rig that follows <paramref name="part"/>'s body (its Target is the part or holds it); null
        /// when no rig follows it (D-0276: found by who it follows, not by a search of the scene).</summary>
        public static ShoulderCamera Following(Transform part)
        {
            if (part == null) return null;
            for (int i = 0; i < Rigs.Count; i++)
            {
                ShoulderCamera rig = Rigs[i];
                if (rig != null && rig.target != null && (part == rig.target || part.IsChildOf(rig.target))) return rig;
            }
            return null;
        }

        private VehicleCameraSettings Vehicle
        {
            get
            {
                if (vehicle == null) vehicle = Resources.Load<VehicleCameraSettings>("VehicleCamera");
                if (vehicle == null) vehicle = ScriptableObject.CreateInstance<VehicleCameraSettings>();   // built-in defaults
                return vehicle;
            }
        }

        public float Yaw => _yaw;
        public float Pitch => _pitch;
        /// <summary>True while the on-foot camera is so close to the player's body that it would look out from inside it
        /// (CameraSettings.hideBodyWithin, with slack on the way back). BodyFade hides the body meanwhile.</summary>
        public bool InsideBody { get; private set; }
        /// <summary>The settings in use (BodyFade reads the fade time).</summary>
        public CameraSettings Settings => settings;
        /// <summary>Degrees added to the settings' field of view this frame. ShiftWarp punches it during a shift; 0 otherwise.</summary>
        public float FovOffset { get; set; }

        /// <summary>What is left of the running shake, 0..1.</summary>
        private float ShakeLevel
        {
            get
            {
                if (_shakeLeft <= 0f || _shakeTime <= 0f) return 0f;
                float k = _shakeLeft / _shakeTime;
                return _shakeAmount * k * k;
            }
        }

        /// <summary>The field-of-view kick now, degrees: out fast, back slower.</summary>
        private float PunchNow
        {
            get
            {
                if (_punchLeft <= 0f || _punchTime <= 0f) return 0f;
                float p = 1f - _punchLeft / _punchTime;   // 0 at the start, 1 at the end
                float k = p < PunchAttack ? p / PunchAttack : 1f - (p - PunchAttack) / (1f - PunchAttack);
                return _punchDegrees * k * k * (3f - 2f * k);
            }
        }

        /// <summary>
        /// Rattles the view for <paramref name="seconds"/>, dying away. <paramref name="amount"/> runs 0..1 (1 = the
        /// strongest the settings allow: VehicleCameraSettings.shakeOffset and shakeAngle). It is added after the camera
        /// has found its place, mostly as a tilt; the small sideways part stays inside the camera's own clearance and is
        /// dropped while a wall has pushed the camera in, so a shake never puts the view through anything. A weaker shake
        /// never cuts a stronger one short.
        /// </summary>
        public void Shake(float amount, float seconds)
        {
            amount = Mathf.Clamp01(amount);
            if (amount <= 0f || seconds <= 0f || amount < ShakeLevel) return;
            _shakeAmount = amount; _shakeTime = seconds; _shakeLeft = seconds;
        }

        private float _dip, _dipTo;
        /// <summary>D-0625: on foot, tilts the view down to about <paramref name="pitch"/> for as long as something needs it seen from lower (the monkey bars, which
        /// would lie right across the body); null eases it back. It is added to the look: the mouse and the stick go on working, and find their own view again after.</summary>
        public void Dip(float? pitch) => _dipTo = pitch.HasValue ? Mathf.Max(0f, _pitch - pitch.Value) : 0f;

        /// <summary>Kicks the field of view out by <paramref name="degrees"/> and eases it back over
        /// <paramref name="seconds"/> (a boost starting). A smaller kick never cuts a bigger one short.</summary>
        public void PunchFov(float degrees, float seconds)
        {
            if (degrees <= 0f || seconds <= 0f || degrees < PunchNow) return;
            _punchDegrees = degrees; _punchTime = seconds; _punchLeft = seconds;
        }

        /// <summary>
        /// D-0258: jolts the view along a melee hit, <paramref name="way"/> (world), by <paramref name="sizes"/> of the
        /// player's size and tipped <paramref name="degrees"/> toward it, out fast and eased back over
        /// <paramref name="seconds"/>. Added after the camera has found its place, as a shake is: the sideways part stays
        /// inside the camera's own clearance (none while a wall has pushed the camera in), so it never puts the view
        /// through anything. A smaller jolt never cuts a bigger one short.
        /// </summary>
        public void Push(Vector3 way, float sizes, float degrees, float seconds)
        {
            if (seconds <= 0f || (sizes <= 0f && degrees <= 0f) || way.sqrMagnitude < 1e-8f) return;
            if (_pushLeft > 0f && _pushTime > 0f && sizes < _pushSizes * PushLevel && degrees < _pushDegrees * PushLevel) return;
            _pushWay = way.normalized; _pushSizes = sizes; _pushDegrees = degrees; _pushTime = seconds; _pushLeft = seconds;
        }

        /// <summary>How far out the jolt is now, 0..1: out fast, back slower (the punch's shape).</summary>
        private float PushLevel
        {
            get
            {
                if (_pushLeft <= 0f || _pushTime <= 0f) return 0f;
                float p = 1f - _pushLeft / _pushTime;
                float k = p < PunchAttack ? p / PunchAttack : 1f - (p - PunchAttack) / (1f - PunchAttack);
                return k * k * (3f - 2f * k);
            }
        }

        /// <summary>
        /// The shake for this frame, added to a finished pose. <paramref name="unit"/> is the length shakeOffset is a share
        /// of (the car's length, or the player's size on foot); <paramref name="clearance"/> is the free room known to be
        /// round the camera (its probe's radius), 0 when a wall has pushed it in.
        /// </summary>
        private void AddShake(ref Vector3 position, ref Quaternion rotation, float unit, float clearance, float dt)
        {
            AddPush(ref position, ref rotation, unit, clearance, dt);
            if (_shakeLeft <= 0f) return;
            _shakeLeft = Mathf.Max(0f, _shakeLeft - dt);
            float level = ShakeLevel;
            if (level <= 0f) return;
            var v = Vehicle;
            float t = Time.unscaledTime * v.shakeFrequency;
            float x = Mathf.PerlinNoise(t, 0.37f) * 2f - 1f, y = Mathf.PerlinNoise(0.71f, t) * 2f - 1f, z = Mathf.PerlinNoise(t, 7.13f) * 2f - 1f;
            float reach = Mathf.Min(unit * v.shakeOffset * level, clearance * ShakeRoom);
            if (reach > 0f) position += rotation * new Vector3(x * reach, y * reach, 0f);   // never along the view
            float tilt = v.shakeAngle * level;
            rotation *= Quaternion.Euler(y * tilt, x * tilt, z * tilt * ShakeRoll);
        }

        /// <summary>D-0258: the melee jolt for this frame (Push), on the finished pose like the shake: its move stays inside
        /// <paramref name="clearance"/>, its tip turns the view toward the hit.</summary>
        private void AddPush(ref Vector3 position, ref Quaternion rotation, float unit, float clearance, float dt)
        {
            if (_pushLeft <= 0f) return;
            float level = PushLevel;
            _pushLeft = Mathf.Max(0f, _pushLeft - dt);
            if (level <= 0f) return;
            float reach = Mathf.Min(unit * _pushSizes * level, clearance * ShakeRoom);
            if (reach > 0f) position += _pushWay * reach;
            Vector3 ahead = rotation * Vector3.forward;
            Vector3 axis = Vector3.Cross(ahead, _pushWay);
            if (_pushDegrees > 0f && axis.sqrMagnitude > 1e-6f) rotation = Quaternion.AngleAxis(_pushDegrees * level, axis.normalized) * rotation;
        }

        private void Awake()
        {
            if (!Rigs.Contains(this)) Rigs.Add(this);
            _camera = GetComponent<Camera>();
            if (shifter == null && target != null) shifter = target.GetComponent<Shifter>();
            if (target != null)
            {
                _holder = target.GetComponent<WeaponHolder>();
                _carrier = target.GetComponent<Carrier>();
                _stance = target.GetComponent<PlayerStance>();
                _capsule = target.GetComponent<CharacterController>();
                _motor = target.GetComponent<PlayerMotor>();
            }
        }

        private void Start()
        {
            if (target != null) _glider = target.GetComponent<Glider>();   // added by the Shifter in its Awake: here, after every Awake
            _yaw = target != null ? target.eulerAngles.y : 0f;
            _pitch = settings.startPitch;
            SetCursorLocked(true);
        }

        private void OnEnable()
        {
            SetCursorLocked(!_menuHold); _trailReady = false; _blockShare = 1f; _followWeight = 0f;   // coming back from a menu, Build Mode or first person: the give starts afresh
            // A Flat Zone's rail (D-0198), with no rail in use both lines do nothing. Given the rail while switched
            // off (a pause, the title, first person), or switched off part-way through the swing in: the swing starts
            // from where the camera is now, not from where it was when the rail was given.
            if (_rail != null && _railIn < 1f) { _railIn = 0f; _railFromPos = transform.position; _railFromRot = transform.rotation; if (_camera != null) _railFromFov = _camera.fieldOfView; }
            // Taken off the rail while switched off, or switched off part-way through the swing back (first person
            // started inside a zone): that swing is dropped. Kept, it would play from the old side-on place whenever
            // the camera next came on, however far the player had walked since.
            if (_rail == null && _leaveBlend > 0f) _leave = 0f;
        }
        private void OnDisable() { SetCursorLocked(false); InsideBody = false; }
        private void OnDestroy() => Rigs.Remove(this);

        private bool _menuHold;

        /// <summary>The garage menu holds the mouse (PauseMenu leaves Esc and Start to it).</summary>
        public bool MenuHeld => _menuHold;

        /// <summary>
        /// A menu on screen (the garage) holds the mouse: the cursor stays free and a click goes to the menu instead of
        /// locking the mouse again. The camera keeps running (it follows the car, mouse look is off while the cursor is
        /// free). Released, it takes the mouse back if it is running; if Build Mode switched it off, its OnEnable will.
        /// </summary>
        public void SetMenuHold(bool held)
        {
            _menuHold = held;
            if (!held) _showroomZoom = 1f;   // leaving the garage: back to the driving distance (a body swap keeps the zoom)
            if (held) SetCursorLocked(false);
            else if (isActiveAndEnabled) SetCursorLocked(true);
        }

        private void Update()
        {
            if (_menuHold) return;
            // Escape opens the pause menu, which frees the mouse by switching this camera off (D-0044); a click in the
            // game view takes the mouse back if it got free some other way. "Free" is read from the cursor itself, not
            // only from what was last asked for: the editor can drop or never grant the capture without telling us.
            if (OwnsCursor && (!_cursorLocked || Cursor.lockState != CursorLockMode.Locked) && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) SetCursorLocked(true);
        }

        /// <summary>False for a party player on a pad (D-0110): the cursor belongs to the mouse's player, so this camera
        /// never locks or frees it.</summary>
        public bool OwnsCursor { get; set; } = true;

        /// <summary>This rig's own camera (a party player's view; Camera.main is only the first player's).</summary>
        public Camera View => _camera != null ? _camera : GetComponent<Camera>();

        /// <summary>The player this camera follows.</summary>
        public Transform Target => target;

        /// <summary>Follow another player (D-0111: the online player is spawned after the scene's camera woke): takes its
        /// input and finds its holder, stance, capsule, glider and shifter again, as Awake and Start did.</summary>
        public void Bind(Transform newTarget, PlayerInput newInput)
        {
            target = newTarget; input = newInput;
            shifter = target != null ? target.GetComponent<Shifter>() : null;
            _holder = target != null ? target.GetComponent<WeaponHolder>() : null;
            _carrier = target != null ? target.GetComponent<Carrier>() : null;
            _stance = target != null ? target.GetComponent<PlayerStance>() : null;
            _capsule = target != null ? target.GetComponent<CharacterController>() : null;
            _glider = target != null ? target.GetComponent<Glider>() : null;
            _grapple = null; _grappleAsked = false; _line = null; _grind = null;
            _motor = target != null ? target.GetComponent<PlayerMotor>() : null;
            if (target != null) _yaw = target.eulerAngles.y;
            _viewReady = false; _aimReady = false;
        }

        private void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            if (!OwnsCursor) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void LateUpdate()
        {
            if (target == null || settings == null) return;
            float scale = shifter != null ? shifter.Scale : 1f;
            float dt = Time.unscaledDeltaTime;
            // 0 at toy size, 1 at kid size, in between while shifting (on the same geometric curve as the scale).
            float kid = 0f;
            if (shifter != null)
            {
                float toyScale = shifter.ScaleOf(ShiftSize.Toy), kidScale = shifter.ScaleOf(ShiftSize.Kid);
                if (kidScale > toyScale) kid = Mathf.InverseLerp(Mathf.Log(toyScale), Mathf.Log(kidScale), Mathf.Log(Mathf.Max(scale, 1e-4f)));
            }
            float distanceMul = Mathf.Lerp(1f, settings.kidDistanceMultiplier, kid);
            float fov = Mathf.Lerp(settings.fieldOfView, settings.kidFieldOfView, kid);

            Vector2 look = input != null ? input.ConsumeLook(settings.mouseSensitivity * PlayerOptions.LookScale, settings.padSensitivity * PlayerOptions.LookScale, dt) : Vector2.zero;
            if (look.sqrMagnitude > 0.0001f) _lastLookTime = Time.unscaledTime;
            if (_chase != null) { InsideBody = false; _viewReady = false; VehicleView(look, fov, dt); return; }
            if (_rail != null) { InsideBody = false; RailView(scale, dt); return; }   // a Flat Zone (D-0198): the look is read and dropped
            if (_cursorLocked && Time.timeScale > 0f)
            {
                // With aim held the view is narrower, so the same turn carries a target further across the screen: the
                // look turns less by as much as the view has narrowed (D-0174).
                look *= AimLookScale(fov);
                _yaw = Mathf.Repeat(_yaw + look.x, 360f);
                float up = settings.invertY != PlayerOptions.InvertY ? look.y : -look.y;
                _pitch = Mathf.Clamp(_pitch + up, LeastPitch(kid), settings.maxPitch);
            }

            // Which view: wide with empty hands, over the shoulder with a weapon drawn, closer and narrower while aiming.
            // A flashlight in hand is held as a pistol is, so it takes the same views (D-0141).
            bool gunOut = _holder != null && _holder.Armed;
            bool armed = gunOut || (_carrier != null && _carrier.ToolUp);
            bool aiming = (gunOut && _holder.AimHeld) || (_carrier != null && _carrier.AimHeld);
            // Not while holding a heavy thing (D-0160): the grip walks the player round it, the camera swung to follow, and a
            // thing steered by the view turned on by itself.
            if (!armed && !(_motor != null && _motor.HoldAt.HasValue)) FollowBehind(dt);
            else _followWeight = 0f;
            float wantSide = armed ? settings.armedShoulderOffset : settings.shoulderOffset;
            float wantRise = armed ? settings.armedRise : 0f;
            float wantReach = aiming ? settings.aimDistance : armed ? settings.armedDistance : settings.distance;
            float wantShare = _stance != null ? _stance.HeightShare : 1f;   // a crouch lowers the pivot with the head
            bool settled = _viewReady;   // false on the first frame of this view (the start, a new player, out of a car): nothing eases, everything is put in place
            float ease = _viewReady ? 1f - Mathf.Exp(-Mathf.Max(0.01f, settings.viewBlend) * dt) : 1f;
            _viewReady = true;
            _side = Mathf.Lerp(_side, wantSide, ease);
            _rise = Mathf.Lerp(_rise, wantRise, ease);
            _reach = Mathf.Lerp(_reach, wantReach, ease);
            _armedView = Mathf.Lerp(_armedView, armed ? 1f : 0f, ease);
            _aimView = Mathf.Lerp(_aimView, aiming ? 1f : 0f, ease);
            _glideView = Mathf.Lerp(_glideView, _glider != null && _glider.Gliding ? 1f : 0f, ease);
            _heightShare = Mathf.Lerp(_heightShare, wantShare, ease);
            // The wide view keeps its own field of view (toy or kid); a weapon out and aim each have theirs, at either size.
            fov = Mathf.Lerp(Mathf.Lerp(fov, settings.armedFieldOfView, _armedView), settings.aimFieldOfView, _aimView);
            // On the glider the view widens with speed, most in a dive (GlideSettings > Juice; eased by the glider, 0 off it).
            if (_glider != null) fov += _glider.ViewWiden;
            if (_grapple == null && target != null && !_grappleAsked) { _grappleAsked = true; _grapple = target.GetComponent<Grapple>(); }
            if (_grapple != null) fov += _grapple.ViewWiden;   // reeled in or swinging, wider with speed (D-0572)
            if (_motor != null && _motor.Pull.HasValue && _line == null) _line = target.GetComponent<LineRider>();
            if (_line != null) fov += _line.ViewWiden;   // down a zipline (D-0581)
            if (_motor != null && _motor.Pull.HasValue && _grind == null) _grind = target.GetComponent<GrindJuice>();
            if (_grind != null) fov += _grind.ViewWiden;   // along a rail (D-0645)

            _dip = Mathf.Lerp(_dip, _dipTo, 1f - Mathf.Exp(-4f * dt));
            Quaternion rotation = Quaternion.Euler(_dip > 0.01f ? Mathf.Max(LeastPitch(kid), _pitch - _dip) : _pitch, _yaw, 0f);
            Quaternion heading = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 back = rotation * Vector3.back;

            // The ball the way to the camera is swept with: at least as big as the reach of the near plane's corners, so
            // the camera stops short of a wall instead of on it with its near plane through it.
            float near = Mathf.Max(0.001f, settings.nearClip * scale);
            float half = Mathf.Tan(Mathf.Clamp(fov + FovOffset + PunchNow, 1f, 179f) * 0.5f * Mathf.Deg2Rad);
            float nearReach = near * Mathf.Sqrt(1f + half * half * (1f + _camera.aspect * _camera.aspect));
            float ball = Mathf.Max(settings.collisionRadius * scale, nearReach * settings.wallGap);

            // Up from the body's middle (free: inside the capsule), sideways to the shoulder, then back. Each leg is cut
            // short by what is in the way, so a low ceiling, a wall on the shoulder side or one behind never has the
            // camera start inside it.
            float middleHeight = _capsule != null ? _capsule.center.y * scale : settings.pivotHeight * 0.5f * scale;
            Vector3 middle = target.position + Vector3.up * middleHeight;
            float lift = Mathf.Max(0f, (settings.pivotHeight * _heightShare + _rise) * scale - middleHeight);
            Vector3 pivot = middle + Vector3.up * Sweep(middle, Vector3.up, lift, ball);
            Vector3 right = heading * Vector3.right * Mathf.Sign(_side);
            pivot += right * Sweep(pivot, right, Mathf.Abs(_side) * scale, ball);
            float wanted = _reach * scale * distanceMul * (1f + (_glider != null ? _glider.PullBack : 0f) * _glideView);   // a little further back on the glider
            float swept = Sweep(pivot, back, wanted, ball);
            // A wall takes the camera in at once; the way back out is eased (D-0177), so a thing passing behind the
            // player is not a jump in and a jump out. It is the share of the wanted distance the wall leaves that is
            // eased, so the views' own changes of distance (aim in, aim out) are not slowed by it.
            float block = wanted > 1e-5f ? Mathf.Clamp01(swept / wanted) : 1f;
            if (!settled || block <= _blockShare || settings.wallReturnSeconds <= 0f) _blockShare = block;
            else _blockShare = Mathf.Lerp(_blockShare, block, 1f - Mathf.Exp(-2.3f / settings.wallReturnSeconds * dt));
            float distance = Mathf.Min(swept, wanted * _blockShare);
            // D-0634: at life size with empty hands a wall is looked through instead: the camera keeps its place, and the near plane lies behind the body.
            float through = kid > 0.5f && !armed && !aiming && swept < wanted && (settings.seeThroughWalls || TryThroughWalls) ? WallCut.Share(_pitch) * Mathf.InverseLerp(0.5f, 1f, kid) : 0f;
            _throughShare = !settled || swept >= wanted || through >= _throughShare ? through : Mathf.MoveTowards(_throughShare, through, dt / ThroughSeconds);   // a weapon drawn: eased back in
            if (_throughShare > 0f)
            {
                float plane = Mathf.Max(swept, WallCut.BodyRoom(_pitch, settings.seeThroughBody.x * scale, settings.seeThroughBody.y * scale));
                float keep = WallCut.Distance(wanted, plane, pivot.y - target.position.y, _pitch, (fov + FovOffset + PunchNow) * 0.5f);
                _throughAt = settled ? Mathf.Lerp(_throughAt, keep, 1f - Mathf.Exp(-ThroughRate * dt)) : keep;   // on from where the camera was, so a wall coming in moves nothing at once
                distance = Mathf.Lerp(distance, Mathf.Max(distance, _throughAt), _throughShare);
                if (distance > plane) near = Mathf.Max(near, distance - plane);
                if (wanted > 1e-5f) _blockShare = Mathf.Clamp01(distance / wanted);   // and the way back out starts here, not at the wall
            }
            else _throughAt = distance;

            Vector3 position = pivot + back * distance;
            position += Give(position, scale, ball, settled, dt);
            float leaveK = 0f;
            if (_leave > 0f)
            {
                // just got out (of a car, or off a Flat Zone's rail): ease from that framing to the shoulder instead of cutting
                _leave = Mathf.Max(0f, _leave - dt / Mathf.Max(0.01f, _leaveBlend > 0f ? _leaveBlend : Vehicle.leaveBlend));
                leaveK = _leave * _leave * (3f - 2f * _leave);
                position = Vector3.Lerp(position, _leavePos, leaveK); rotation = Quaternion.Slerp(rotation, _leaveRot, leaveK);
            }
            // a shake still running (thrown out of a wreck) dies away on foot too; tilt only while a wall or the blend
            // from the car decides where the camera is
            bool free = _leave <= 0f && distance >= wanted - 1e-4f;
            // On the glider the view rolls a little into a turn (GlideSettings > Juice > Camera Roll): about the view's own
            // axis, after the place is found, so it moves nothing and is never against a wall.
            float roll = _glider != null ? _glider.ViewRoll : 0f;
            if (roll != 0f) rotation *= Quaternion.Euler(0f, 0f, roll);
            AddShake(ref position, ref rotation, scale, free ? settings.collisionRadius * scale : 0f, dt);
            transform.SetPositionAndRotation(position, rotation);
            // Inside the player's own body? Measured to the body's middle line, feet to the top of the capsule.
            float tall = _capsule != null ? _capsule.height * scale : settings.pivotHeight * scale;
            float along = Mathf.Clamp(position.y - target.position.y, 0f, tall);
            float gap = Vector3.Distance(position, target.position + Vector3.up * along);
            float limit = settings.hideBodyWithin * scale;
            InsideBody = gap < (InsideBody ? limit * (1f + settings.hideBodySlack) : limit);
            if (_punchLeft > 0f) _punchLeft = Mathf.Max(0f, _punchLeft - dt);
            _camera.fieldOfView = (_leaveFov > 0f ? Mathf.Lerp(fov, _leaveFov, leaveK) : fov) + FovOffset + PunchNow;
            _camera.nearClipPlane = near;
        }

        /// <summary>How far up the view turns (minus is up): further for a toy with the grappling hook, whose holds are overhead (D-0575).</summary>
        private float LeastPitch(float kid) => _grapple != null && _grapple.Owned ? Mathf.Lerp(Mathf.Min(settings.minPitch, settings.hookMinPitch), settings.minPitch, kid * 3f) : settings.minPitch;

        /// <summary>The share of the look that is kept while the view is narrowed for aim (D-0174; CameraSettings > Aim
        /// Look Match): the narrowed view's half-height over the plain view's (the tangents of half their angles), so a
        /// target crosses the screen at the same speed for the same hand movement with aim held as without. It eases in
        /// and out with the view itself (the blend as it stood last frame: the look is read before this frame's).
        /// 1 with no aim. <paramref name="wideFov"/>: the wide view's field of view at this size.</summary>
        private float AimLookScale(float wideFov)
        {
            if (_aimView <= 0.0001f || settings.aimLookMatch <= 0f) return 1f;
            float plain = Mathf.Lerp(wideFov, settings.armedFieldOfView, _armedView);
            float narrowed = Mathf.Lerp(plain, settings.aimFieldOfView, _aimView);
            float kept = Mathf.Tan(Mathf.Clamp(narrowed, 1f, 179f) * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Mathf.Clamp(plain, 1f, 179f) * 0.5f * Mathf.Deg2Rad);
            return Mathf.Lerp(1f, kept, settings.aimLookMatch);
        }

        /// <summary>On foot with no look input for a moment (D-0124, his "it doesn't turn behind me"): ease the yaw round
        /// toward the way the player is moving, faster the faster they go; not when backing toward the camera, not while
        /// the mouse is free or the game is paused. CameraSettings: followBehind, followDelay, followRate,
        /// followMaxAngle, followMinSpeed.</summary>
        /// <remarks>The turn eases in and settles (D-0177): it builds up over Follow Ease Seconds instead of starting at
        /// its full rate, slows over the last Follow Settle Angle instead of stopping dead when it is lined up, and dies
        /// away as the player slows to a stop. A look, a menu or a pause still ends it at once.</remarks>
        private void FollowBehind(float dt)
        {
            bool may = settings.followBehind && _motor != null && _motor.isActiveAndEnabled && _cursorLocked && Time.timeScale > 0f
                && Time.unscaledTime - _lastLookTime >= settings.followDelay;
            if (!may) { _followWeight = 0f; return; }
            Vector3 planar = _motor.PlanarVelocity;
            float scale = Mathf.Max(1e-4f, _motor.Scale);
            float share = Mathf.Clamp01(planar.magnitude / scale / Mathf.Max(0.01f, _motor.SprintSpeed));
            bool moving = share >= settings.followMinSpeed;
            if (moving)
            {
                float moveYaw = Mathf.Atan2(planar.x, planar.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(_yaw, moveYaw)) > settings.followMaxAngle) { _followWeight = 0f; return; }   // backing up toward the camera
                _followYaw = moveYaw;
            }
            _followWeight = settings.followEaseSeconds > 0f
                ? Mathf.Lerp(_followWeight, moving ? 1f : 0f, 1f - Mathf.Exp(-2.3f / settings.followEaseSeconds * dt))
                : moving ? 1f : 0f;
            if (_followWeight < 0.001f) return;
            float left = Mathf.Abs(Mathf.DeltaAngle(_yaw, _followYaw));
            float settle = settings.followSettleAngle > 0f ? Mathf.Clamp(left / settings.followSettleAngle, 0.05f, 1f) : 1f;
            float pace = moving ? share : settings.followMinSpeed;   // slowed under the least speed: what is left of the turn dies away at that pace
            _yaw = Mathf.MoveTowardsAngle(_yaw, _followYaw, settings.followRate * pace * _followWeight * settle * dt);
        }

        private const float GiveBlend = 0.25f;   // seconds the give takes to fade out, or back in, round a rope, the glider or a line

        /// <summary>The give in the follow (D-0177): how far the finished camera position is moved back toward where the
        /// body just was. The camera takes the body to be at a point that trails it: across the floor by Give Seconds
        /// (never further than Give Most), in height by Give Height Seconds (never more than Give Height Most). So a
        /// start, a stop or a turn of the body is not a start, a stop or a turn of the whole picture, and a step, a
        /// jump or a landing does not jolt it. The camera's place is first worked out on the body as it really is (so
        /// walls are met exactly as before); the give is added after, cut short by anything in its way.
        /// With a weapon out only Give Armed Share of the floor give is kept, and with aim held none of either, so the
        /// dot stays fixed to the hand. On a rope, on the glider and on a line the camera is fixed to the body, as
        /// those were made and judged. Put in place with no easing on this view's first frame, during a shift, and
        /// after a warp (the body is suddenly far from where it was).</summary>
        private Vector3 Give(Vector3 from, float scale, float ball, bool settled, float dt)
        {
            Vector3 at = target.position;
            bool held = (_glider != null && _glider.Gliding) || RopeRider.Holds(target.gameObject) || (_motor != null && _motor.Pull.HasValue);
            _giveShare = settled ? Mathf.MoveTowards(_giveShare, held ? 0f : 1f, dt / GiveBlend) : held ? 0f : 1f;
            float most = settings.giveMost * scale, mostRise = settings.giveHeightMost * scale;
            Vector3 flat = new Vector3(_trail.x, 0f, _trail.z), flatAt = new Vector3(at.x, 0f, at.z);
            bool off = (settings.giveSeconds <= 0f || most <= 0f) && (settings.giveHeightSeconds <= 0f || mostRise <= 0f);
            float far = Mathf.Max(4f * Mathf.Max(most, mostRise), 2f * scale);   // further than this in one frame is a warp, not a move
            bool jumped = (flat - flatAt).sqrMagnitude > far * far || Mathf.Abs(_trail.y - at.y) > far;
            if (off || !settled || !_trailReady || jumped || (shifter != null && shifter.Shifting))
            {
                _trail = at; _trailVelocity = Vector3.zero; _trailRiseVelocity = 0f; _trailReady = true;
                return Vector3.zero;
            }
            flat = settings.giveSeconds > 0f && most > 0f ? Vector3.SmoothDamp(flat, flatAt, ref _trailVelocity, settings.giveSeconds, Mathf.Infinity, dt) : flatAt;
            Vector3 behind = Vector3.ClampMagnitude(flat - flatAt, most);
            float rise = settings.giveHeightSeconds > 0f && mostRise > 0f ? Mathf.SmoothDamp(_trail.y, at.y, ref _trailRiseVelocity, settings.giveHeightSeconds, Mathf.Infinity, dt) : at.y;
            rise = Mathf.Clamp(rise, at.y - mostRise, at.y + mostRise);
            _trail = new Vector3(flatAt.x + behind.x, rise, flatAt.z + behind.z);

            float shown = _giveShare * (1f - _aimView);
            float floor = shown * Mathf.Lerp(1f, settings.giveArmedShare, _armedView);
            Vector3 give = new Vector3(behind.x * floor, (rise - at.y) * shown, behind.z * floor);
            float length = give.magnitude;
            if (length < 1e-5f) return Vector3.zero;
            Vector3 way = give / length;
            return way * Sweep(from, way, length, ball);
        }

        /// <summary>The share of the ball's radius a leg of the sweep stops short of what it meets. Without it the ball
        /// rests on the wall that cut the sideways step, the step back then starts in contact and gets nowhere, and a
        /// wall beside the player puts the camera in the player's head.</summary>
        private const float SweepSkin = 0.15f;

        /// <summary>See-through walls, tried from the editor's menu (D-0634).</summary>
        internal static bool TryThroughWalls;
        private const float ThroughSeconds = 0.2f, ThroughRate = 10f;
        private float _throughShare, _throughAt;   // how much of it shows now, and the distance it holds

        /// <summary>How far a ball of <paramref name="radius"/> gets from <paramref name="from"/> along <paramref name="direction"/>
        /// before it meets something (never further than <paramref name="length"/>), stopping a skin short of it so the
        /// next leg starts clear. The player's own colliders do not count. A ball that is already in something at the
        /// start gets nowhere.</summary>
        private float Sweep(Vector3 from, Vector3 direction, float length, float radius)
        {
            if (length <= 1e-5f) return 0f;
            float skin = radius * SweepSkin;
            float free = length;
            int count = Physics.SphereCastNonAlloc(from, radius, direction, _hits, length + skin, Layers.Seen(collisionMask), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].transform.IsChildOf(target)) continue;
                free = Mathf.Min(free, _hits[i].distance - skin);
            }
            return Mathf.Max(0f, free);
        }

        /// <summary>The rail in use (a Flat Zone, D-0198), or null.</summary>
        public FlatRail Rail => _rail;
        /// <summary>D-0263: true while it follows a vehicle (SetChase), not the player on foot.</summary>
        public bool Chasing => _chase != null;

        /// <summary>True while the camera swings back from a rail to behind the player (ClearRail, over the zone's
        /// blend). The zone keeps its cutaway until this is over: the camera is outside the cut wall for most of it.</summary>
        public bool LeavingRail => _rail == null && _chase == null && _leave > 0f && _leaveBlend > 0f;

        /// <summary>Side-on along a Flat Zone's lane (D-0198) until ClearRail: the camera swings out from wherever it is to
        /// the rail over the zone's blend, then follows the player along the lane with a lead the way it runs, and its
        /// height only past a dead zone while in the air. Mouse look is dropped meanwhile. A car's chase wins over it.</summary>
        public void SetRail(FlatRail rail)
        {
            if (rail == null) { ClearRail(); return; }
            if (_rail == null)
            {
                _railIn = 0f; _railFromPos = transform.position; _railFromRot = transform.rotation;
                _railFromFov = _camera != null ? _camera.fieldOfView : settings.fieldOfView;
                _leave = 0f;
            }
            _rail = rail; _railReady = false;
        }

        /// <summary>Off the rail: back behind the player (the way it faces), eased from the side view over the zone's blend,
        /// the field of view with it.</summary>
        public void ClearRail()
        {
            if (_rail == null) return;
            if (_chase == null)   // in a car the chase has the camera already (and getting out starts its own blend)
            {
                _leave = 1f; _leavePos = transform.position; _leaveRot = transform.rotation;
                _leaveBlend = Mathf.Max(0.01f, _rail.View.blendSeconds);
                _leaveFov = _camera != null ? _camera.fieldOfView : -1f;
            }
            _rail = null;
            if (target != null) _yaw = target.eulerAngles.y;
            _pitch = settings.startPitch;
            _viewReady = false; _trailReady = false; _followWeight = 0f; _blockShare = 1f;
        }

        /// <summary>The rail camera (D-0198): a long lens on the lane's plane, framing Frame Height of the world, leading the
        /// player the way it runs, kept between the rail's ends and (where it fits) its floor and ceiling. Where it
        /// stands and how it is turned are FlatRail's sums (Pose), the same ones FlatZone.ViewFor answers with in the
        /// editor; this adds only the easing: the trail along the lane, the lead, the height that waits in the air,
        /// and the swing in.</summary>
        private void RailView(float scale, float dt)
        {
            FlatRail r = _rail;
            FlatViewSettings v = r.View;
            Vector3 feet = target.position;
            float at = r.AlongOf(feet);
            // On a line (a rope swings back and forth, a zip line pulls): the lead and the height do not wait or flip.
            bool onLine = (_motor != null && _motor.Pull.HasValue) || RopeRider.Holds(target.gameObject);
            float run = _motor != null ? Vector3.Dot(_motor.PlanarVelocity, r.Along) : 0f;
            float leadWant = !onLine && Mathf.Abs(run) > RailRunAtLeast * scale ? Mathf.Sign(run) * v.lead * scale : _railLead;   // standing or swinging: the lead stays where it was
            float heightWant = r.HeightFor(feet.y, scale);
            bool settledHeight = _motor == null || _motor.Grounded || onLine;
            if (!_railReady || dt <= 0f)
            {
                _railLead = 0f; _railAlong = at; _railHeight = heightWant; _railHeightGoal = heightWant;
                _railAlongVelocity = _railLeadVelocity = _railHeightVelocity = 0f; _railReady = true;
            }
            else
            {
                _railLead = Mathf.SmoothDamp(_railLead, leadWant, ref _railLeadVelocity, v.leadSeconds, Mathf.Infinity, dt);
                float want = at + _railLead;
                _railAlong = v.followSeconds > 0f ? Mathf.SmoothDamp(_railAlong, want, ref _railAlongVelocity, v.followSeconds, Mathf.Infinity, dt) : want;
                // In the air the height waits for the landing, unless the player leaves the band round it.
                float band = v.heightDeadZone * scale;
                if (settledHeight || band <= 0f) _railHeightGoal = heightWant;
                else if (heightWant > _railHeightGoal + band) _railHeightGoal = heightWant - band;
                else if (heightWant < _railHeightGoal - band) _railHeightGoal = heightWant + band;
                _railHeight = v.heightSeconds > 0f ? Mathf.SmoothDamp(_railHeight, _railHeightGoal, ref _railHeightVelocity, v.heightSeconds, Mathf.Infinity, dt) : _railHeightGoal;
            }
            r.Pose(_railAlong, _railHeight, scale, out Vector3 position, out Quaternion rotation);
            float fov = r.FieldOfView;

            if (_railIn < 1f)
            {
                _railIn = Mathf.Min(1f, _railIn + dt / Mathf.Max(0.01f, v.blendSeconds));
                float k = _railIn * _railIn * (3f - 2f * _railIn);
                position = Vector3.Lerp(_railFromPos, position, k);
                rotation = Quaternion.Slerp(_railFromRot, rotation, k);
                fov = Mathf.Lerp(_railFromFov, fov, k);
            }
            AddShake(ref position, ref rotation, scale, 0f, dt);
            transform.SetPositionAndRotation(position, rotation);
            if (_punchLeft > 0f) _punchLeft = Mathf.Max(0f, _punchLeft - dt);
            _camera.fieldOfView = fov + FovOffset + PunchNow;
            _camera.nearClipPlane = Mathf.Max(0.001f, settings.nearClip * scale);
        }

        /// <summary>Chase a vehicle while it is driven (null stops): the camera frames the car by its own size
        /// (VehicleCameraSettings). <paramref name="yawOffset"/> turns the vehicle's yaw into its nose's yaw.
        /// <paramref name="distanceMultiplier"/> is from before the vehicle camera and is no longer used.</summary>
        public void SetChase(Transform vehicle, float yawOffset = 0f, float distanceMultiplier = 1.6f)
        {
            if (vehicle == null && _chase != null) { _leave = 1f; _leavePos = transform.position; _leaveRot = transform.rotation; _leaveBlend = -1f; _leaveFov = -1f; }
            if (vehicle != null) _leave = 0f;
            _chase = vehicle; _chaseYawOffset = yawOffset;
            _lastLookTime = -10f; _aimReady = false; _yawVelocity = 0f;
            _overShare = 0f;
            _chaseInfo = vehicle != null ? vehicle.GetComponentInParent<IChaseTarget>() : null;
            _chaseHold = _chaseInfo as IChaseHold; _holdShare = 0f; _holdReady = false;
            if (vehicle != null) MeasureChase();
        }

        /// <summary>The car's middle (in its own space) and its length and height, from what is drawn (the driver left out).</summary>
        private void MeasureChase()
        {
            if (_chaseInfo is IChaseFrame own) { _chaseCentreLocal = own.ChaseCentre; _chaseLength = Mathf.Max(0.1f, own.ChaseLength); _chaseHeight = Mathf.Max(0.05f, own.ChaseHeight); return; }   // wings are no part of it (D-0588)
            Bounds local = default; bool any = false;
            Matrix4x4 toLocal = _chase.worldToLocalMatrix;
            foreach (var r in _chase.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.GetComponentInParent<PlayerMotor>(true) != null) continue;
                Bounds wb = r.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 c = wb.center + Vector3.Scale(wb.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    Vector3 p = toLocal.MultiplyPoint3x4(c);
                    if (!any) { local = new Bounds(p, Vector3.zero); any = true; } else local.Encapsulate(p);
                }
            }
            if (!any) local = new Bounds(Vector3.zero, Vector3.one);
            _chaseCentreLocal = local.center;
            Vector3 lossy = _chase.lossyScale;
            Vector3 size = Vector3.Scale(local.size, new Vector3(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
            _chaseLength = Mathf.Max(0.1f, Mathf.Max(size.x, size.z));
            _chaseHeight = Mathf.Max(0.05f, size.y);
        }

        /// <summary>The vehicle camera: aim at the car's middle (trailing it a little), swing in behind the way it travels when
        /// the mouse rests, slower in the air; wider, closer and flatter with speed, and more so past top speed (a boost);
        /// the garage menu turns it into an orbit. The shake and the field-of-view kick go on last.</summary>
        private void VehicleView(Vector2 look, float baseFov, float dt)
        {
            var v = Vehicle;
            Vector3 centre = _chase.TransformPoint(_chaseCentreLocal);
            Vector3 want = centre + Vector3.up * (_chaseHeight * v.lookHeight);
            Vector3 velocity = _chaseInfo != null ? _chaseInfo.ChaseVelocity : (_aimReady && dt > 1e-5f ? (centre - _lastChasePos) / dt : Vector3.zero);
            _lastChasePos = centre;
            if (!_aimReady) { _aim = want; _aimVelocity = Vector3.zero; _aimReady = true; }
            if (dt > 0f)
            {
                _aim.x = Mathf.SmoothDamp(_aim.x, want.x, ref _aimVelocity.x, v.positionLag, Mathf.Infinity, dt);
                _aim.z = Mathf.SmoothDamp(_aim.z, want.z, ref _aimVelocity.z, v.positionLag, Mathf.Infinity, dt);
                _aim.y = Mathf.SmoothDamp(_aim.y, want.y, ref _aimVelocity.y, v.heightLag, Mathf.Infinity, dt);
            }

            Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float top = _chaseInfo != null ? _chaseInfo.ChaseTopSpeed : _chaseLength * 6f;
            float raw = top > 1e-3f ? flat.magnitude / top : 0f;   // 1 = top speed; a boost goes past it
            float share = Mathf.Clamp01(raw);
            _speedShare = Mathf.MoveTowards(_speedShare, share, dt * 2f);
            _overShare = Mathf.MoveTowards(_overShare, Mathf.InverseLerp(1f, Mathf.Max(1.01f, v.boostAt), raw), dt * Mathf.Max(0.1f, v.boostResponse));

            bool showroom = _menuHold;   // the garage menu is up and the car parked
            if (showroom) Showroom(look, v, dt);
            else
            {
                if (_cursorLocked && Time.timeScale > 0f)
                {
                    _yaw = Mathf.Repeat(_yaw + look.x, 360f);
                    float up = settings.invertY != PlayerOptions.InvertY ? look.y : -look.y;
                    _pitch = Mathf.Clamp(_pitch + up, settings.minPitch, settings.maxPitch);
                }
                if (Time.unscaledTime - _lastLookTime > v.recenterDelay)
                {
                    // where the nose points; at speed, going forwards, where the car is going (reversing keeps the nose)
                    float noseYaw = _chase.eulerAngles.y + _chaseYawOffset;
                    float behind = noseYaw;
                    Vector3 nose = Quaternion.Euler(0f, noseYaw, 0f) * Vector3.forward;
                    if (flat.sqrMagnitude > 1e-4f && Vector3.Dot(flat, nose) > 0f)
                    {
                        float travel = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                        behind = Mathf.LerpAngle(noseYaw, travel, Mathf.InverseLerp(v.followTravelFrom, Mathf.Min(1f, v.followTravelFrom + 0.15f), share));
                    }
                    bool grounded = _chaseInfo == null || _chaseInfo.ChaseGrounded;
                    float lag = Mathf.Max(0.01f, v.turnLag * (grounded ? 1f : Mathf.Max(1f, v.airTurnSlowdown)));
                    if (dt > 0f) _yaw = Mathf.SmoothDampAngle(_yaw, behind, ref _yawVelocity, lag, Mathf.Infinity, dt);
                    // settles flatter (lower behind the car) as speed rises
                    _pitch = Mathf.MoveTowards(_pitch, v.pitch - v.speedPitch * _speedShare - v.boostPitch * _overShare, v.pitchReturn * dt);
                }
                else _yawVelocity = 0f;
            }

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            // closer as speed rises: with the wider view the car keeps its size while the room rushes past
            float closer = Mathf.Max(0.3f, 1f - v.speedCloser * _speedShare - v.boostCloser * _overShare);
            float wanted = _chaseLength * v.distance * (showroom ? _showroomZoom : closer);
            float distance = wanted;
            float probe = Mathf.Max(0.02f, _chaseHeight * 0.12f);
            int count = Physics.SphereCastNonAlloc(_aim, probe, back, _hits, wanted, Layers.Seen(collisionMask), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.transform.IsChildOf(_chase) || (target != null && hit.transform.IsChildOf(target)) || ToyCar.OwnsBall(hit.rigidbody)) continue;
                distance = Mathf.Min(distance, Mathf.Max(_chaseLength * v.minDistance, hit.distance));
            }
            Vector3 position = _aim + back * distance;
            bool free = distance >= wanted - 1e-4f;

            // On road the car holds on to (a loop, a spiral, a banked bend) the camera rides in the road's own frame: behind
            // the car and above it by the ROAD's up, rolling with it. The upright view above looks along the flat part of the
            // car's travel, which turns back on itself at the top of a loop; this one sees the loop from behind all the way
            // round. The two are blended, so going on and coming off is one move.
            bool holds = !showroom && _chaseHold != null && _chaseHold.ChaseHolds;
            _holdShare = Mathf.MoveTowards(_holdShare, holds ? 1f : 0f, dt * Mathf.Max(0.1f, v.holdBlend));
            if (_holdShare > 0f)
            {
                Vector3 roadUp = _chase.up;
                Quaternion road = Quaternion.LookRotation(Quaternion.AngleAxis(_chaseYawOffset, roadUp) * _chase.forward, roadUp);
                _holdRot = _holdReady && dt > 0f ? Quaternion.Slerp(_holdRot, road, 1f - Mathf.Exp(-Mathf.Max(0.1f, v.holdFollow) * dt)) : road;
                _holdReady = true;
                Quaternion held = _holdRot * Quaternion.Euler(_pitch, 0f, 0f);
                Vector3 heldAim = centre + _holdRot * Vector3.up * (_chaseHeight * v.lookHeight), heldBack = held * Vector3.back;
                float heldDistance = wanted;
                count = Physics.SphereCastNonAlloc(heldAim, probe, heldBack, _hits, wanted, Layers.Seen(collisionMask), QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var hit = _hits[i];
                    if (hit.transform.IsChildOf(_chase) || (target != null && hit.transform.IsChildOf(target)) || ToyCar.OwnsBall(hit.rigidbody)) continue;
                    heldDistance = Mathf.Min(heldDistance, Mathf.Max(_chaseLength * v.minDistance, hit.distance));
                }
                float k = _holdShare * _holdShare * (3f - 2f * _holdShare);
                position = Vector3.Lerp(position, heldAim + heldBack * heldDistance, k);
                rotation = Quaternion.Slerp(rotation, held, k);
                free = free && heldDistance >= wanted - 1e-4f;
                // while the car is the right way up the upright view keeps facing its nose, so coming off the held road
                // blends into a view that is already behind the car
                if (roadUp.y > 0.5f) { _yaw = _chase.eulerAngles.y + _chaseYawOffset; _yawVelocity = 0f; }
            }
            else _holdReady = false;

            // the shake goes on the finished pose; its sideways part only where the probe found the camera free room
            AddShake(ref position, ref rotation, _chaseLength, free ? probe : 0f, dt);
            transform.SetPositionAndRotation(position, rotation);
            if (_punchLeft > 0f) _punchLeft = Mathf.Max(0f, _punchLeft - dt);
            _camera.fieldOfView = baseFov + v.speedFov * _speedShare + v.boostFov * _overShare + PunchNow + FovOffset;
            _camera.nearClipPlane = Mathf.Max(0.001f, _chaseLength * 0.02f);
        }

        /// <summary>Garage: right or middle drag orbits and tilts (the cursor stays free for the menu), A/D or the left stick
        /// orbit, W/S tilt, the wheel zooms when not over the menu. Nothing swings back meanwhile.</summary>
        private void Showroom(Vector2 look, VehicleCameraSettings v, float dt)
        {
            var mouse = Mouse.current;
            bool drag = mouse != null && (mouse.rightButton.isPressed || mouse.middleButton.isPressed);
            if (drag)
            {
                _yaw = Mathf.Repeat(_yaw + look.x, 360f);
                float up = settings.invertY != PlayerOptions.InvertY ? look.y : -look.y;
                _pitch = Mathf.Clamp(_pitch + up, settings.minPitch, settings.maxPitch);
            }
            Vector2 move = input != null ? input.Move : Vector2.zero;
            _yaw = Mathf.Repeat(_yaw + move.x * v.showroomOrbitSpeed * dt, 360f);
            _pitch = Mathf.Clamp(_pitch + move.y * v.showroomOrbitSpeed * 0.5f * dt, settings.minPitch, settings.maxPitch);
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            bool overMenu = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Mathf.Abs(wheel) > 0.01f && !overMenu)
                _showroomZoom = Mathf.Clamp(_showroomZoom * (1f - Mathf.Sign(wheel) * v.showroomZoomStep), v.showroomZoom.x, v.showroomZoom.y);
            _yawVelocity = 0f;
        }

        /// <summary>Points the camera the given way at once, for spawns and portals. While it follows a car it also jumps to
        /// the car instead of gliding across the room (a car portal).</summary>
        public void Warp(float yaw, float? pitch = null)
        {
            _yaw = yaw;
            _yawVelocity = 0f;
            _aimReady = false;
            _trailReady = false; _blockShare = 1f; _followWeight = 0f;   // the give starts afresh where the player now is
            if (pitch.HasValue) _pitch = Mathf.Clamp(pitch.Value, settings.minPitch, settings.maxPitch);
        }
    }
}
