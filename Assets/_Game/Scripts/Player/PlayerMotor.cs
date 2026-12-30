using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Turns intents into movement of the capsule: camera-relative walking and sprinting with acceleration,
    /// a jump with coyote time and a buffer, gravity, and the numbers the Animator reads.
    /// Every speed, height and gravity is multiplied by the Shifter's scale, so a toy-sized player
    /// moves at toy speed and still jumps with the same timing as a kid-sized one.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int AirPhaseHash = Animator.StringToHash("AirPhase");
        // The air pose follows the jump (D-0169): the Air state shows its clip at the time AirPhase says, not at the clock's.
        private const float AirPhaseRate = 4f;       // most the phase moves a second once the air pose shows: a cut jump, a glider or a line opened in mid-jump catches up in a few frames without a pop
        private const float AirPhaseFloor = 0.18f;   // least phase when no jump is under way (a pad, a knock, a fling off a line): just airborne, not the planted push-off
        private const float AirPhaseHeld = 0.5f;     // gliding or on a line: the top of the arc, neither going up nor coming down
        private const float LeastTakeOff = 0.01f;    // own units a second: a jump height of 0 in the settings must not divide by 0

        [SerializeField] private MovementSettings settings;
        [SerializeField] private PlayerInput input;
        [SerializeField, Tooltip("Movement is relative to this camera's facing. Main Camera if empty.")]
        private Transform cameraTransform;
        [SerializeField, Tooltip("Found in children if empty. Reads Speed (0..1), Grounded, VerticalVelocity and AirPhase (0 take-off, 0.5 the top, 1 landing).")]
        private Animator animator;
        [SerializeField, Tooltip("Optional. Without one the player is always kid size.")]
        private Shifter shifter;

        private CharacterController _controller;
        private Respawn _respawn;
        private Vector3 _planar;            // horizontal velocity, world space
        private float _vertical;            // vertical speed, positive up
        private float _lastScale;           // the size the speeds above were last moving at
        private float _lastGroundedTime = -10f;
        private float _jumpPressedTime = -10f;
        private bool _jumping;              // a jump started and has not landed yet
        private bool _jumpCut;              // this jump was already shortened by an early release
        private Vector3 _windTarget; private float _windAccel; private int _windFrame = -10;   // this frame's wind, from an Updraft
        private float _airPhase;            // where the air pose is in the jump's arc: 0 take-off, 0.5 the top, 1 landing
        private bool _toldGrounded = true;  // what the Animator was last told of the ground (the controller's Grounded starts true)
        private Animator _airPhaseFor;      // the Animator the answer below was worked out for (the body can be swapped)
        private bool _hasAirPhase;          // that Animator lists AirPhase (a controller built before D-0169 does not)
        private bool _flung;                // flung off a line (Fling) and not landed yet: the sideways speed is its own, not the walk's
        private float _flingSteer;          // own units a second per second the stick may bend that flight by
        private float _flingDrag;           // per second: how fast that flight's sideways speed wears off
        private float _fallShare = 1f;      // D-0391: how many times gravity pulled on the last step down (1 on the plane, in wind, in a fling)

        public bool Grounded { get; private set; }
        public Vector3 Velocity => _planar + Vector3.up * _vertical;
        /// <summary>Gravity at the current size, world units per second squared (pads work out their throws from it).</summary>
        public float Gravity => settings.gravity * Scale;
        /// <summary>Gravity on the way down at the current size, world units per second squared (D-0391: a fall is
        /// quicker than a rise by the settings' Fall Gravity Share). What a pad works out a throw's way down with.</summary>
        public float FallGravity => settings.gravity * settings.FallShare * Scale;
        /// <summary>The current shift scale (ShiftSettings: 1 at toy size, 35 at kid size).</summary>
        public float Scale => shifter != null ? shifter.Scale : 1f;
        /// <summary>Raised when a jump starts.</summary>
        public event Action Jumped;
        /// <summary>Raised as a hit shoves the player, before the shove counts (D-0575: whoever holds them on a line lets go).</summary>
        public event Action<Vector3> Knocked;
        /// <summary>Raised at the end of every Warp (respawn, portal, console tp): whoever holds the player elsewhere (first
        /// person) follows it instead of undoing it.</summary>
        public event Action<Vector3, Quaternion> Warped;
        /// <summary>Raised on landing with the speed it came down at, in the player's own units a second (the world speed over
        /// its size at the moment it touched down). A free fall lands at its fastest; a glide lands at its sink (D-0096).
        /// D-0391: a fall under the quicker fall gravity is told as the speed the SAME HEIGHT gives under the settings'
        /// gravity (its real speed over the root of the Fall Gravity Share), so every rule that reads it (the fall rule,
        /// the roll out of a landing, the stomp, the landing sounds, the console's last drop) still judges by height.</summary>
        public event Action<float> Landed;
        /// <summary>The speed of the last landing, own units a second (what Landed said).</summary>
        public float LandingSpeed { get; private set; }
        /// <summary>The <see cref="LandingSpeed"/> it would come down with if nothing slowed it, <paramref name="height"/> own units further down (D-0623).</summary>
        internal float LandingSpeedAfter(float height)
        {
            float v = Mathf.Max(0f, -_vertical / Mathf.Max(1e-4f, Scale)), most = settings.maxFallSpeed * Mathf.Sqrt(_fallShare);
            float falls = Mathf.Min(Mathf.Sqrt(v * v + 2f * settings.gravity * _fallShare * Mathf.Max(0f, height)), Mathf.Max(v, most)) / Mathf.Sqrt(_fallShare);
            return _owed > 0f ? Mathf.Sqrt(falls * falls + _owed * _owed) : falls;
        }
        /// <summary>Gravity in the player's own units (MovementSettings.gravity): the fall rule turns a height into a landing speed with it.</summary>
        public float OwnGravity => settings.gravity;
        /// <summary>The paper plane's numbers while it is open under the toy (D-0095; the Glider sets it, null = not gliding):
        /// a fixed sink and a forward glide the stick steers, in place of gravity and the walk.</summary>
        public GlideSettings Glide { get; set; }
        /// <summary>Asked on a Jump press in the air (past the coyote time) and on every press while gliding. True: the press
        /// opened or folded the glider and is no jump. The Glider sets it.</summary>
        public Func<bool> AirJump { get; set; }
        /// <summary>D-0618: a move on the player asked first on a Jump press in the air past the coyote time (the wall run: a kick just after the
        /// wall's end, or a press a moment before the wall that is kept for it). True: the press was its own and is no jump. Null = nobody.</summary>
        public Func<bool> AirPress { get; set; }
        /// <summary>D-0618: asked as a jump leaves the ground (a triple or a long jump). True: it has set the body off itself (Leap, Kick); false or
        /// null: the plain jump.</summary>
        public Func<bool> TakeOff { get; set; }
        /// <summary>D-0630: asked before <see cref="TakeOff"/> (the high jump out of a ground pound). True: it has set the body off itself.</summary>
        public Func<bool> FirstTakeOff { get; set; }
        /// <summary>D-0630: a move stopped a fall in the air (a ground pound, a dive out of one) and that must save nobody: the next landing weighs this landing speed (own
        /// units) on top of its own, as heights add up. Say it after the call that sets the body going; whatever really catches the body (a line, the plane, the
        /// jetpack, a spring, a pad, the ground) clears it.</summary>
        public void Owe(float landingSpeed) => _owed = Mathf.Max(0f, landingSpeed);
        private float _owed;
        /// <summary>D-0633: what a new move in the air (a spin, a pound's flip, a dive) may still lift him, own units, out of the <paramref name="rises"/> it would like. All of them
        /// together go no higher than the settings' Most Up over where he last stood or held on. <paramref name="adds"/>: it comes on top of a rise that is still going.</summary>
        internal float MoveRise(float rises, bool adds) => _air.Move(transform.position.y + (adds ? High(_vertical) : 0f), rises * Scale, settings.mostUp * Scale) / Scale;
        /// <summary>The same for a wall kick or the spring shoes: whole, unless a new move has lifted him in this flight.</summary>
        internal float JumpRise(float rises) => _air.Jump(transform.position.y, rises * Scale, settings.mostUp * Scale) / Scale;
        private float High(float up) => up <= 0f ? 0f : up * up / (2f * Mathf.Max(0.01f, Gravity));
        private void Stands() => _air.Stand(transform.position.y, settings.jumpHeight * Scale);
        private AirRoom _air;
        /// <summary>D-0618: a speed over the sprint's that the walk may hold, own units a second (0 = none). Whoever sets it wears it off.</summary>
        public float Momentum { get; set; }
        /// <summary>D-0618: for so long a Jump press in the air opens no plane and no parachute; it is kept for the landing instead.</summary>
        public void KeepAirJump(float seconds) => _airJumpFrom = Mathf.Max(_airJumpFrom, Time.time + seconds);
        /// <summary>D-0618: for so long the stick does not steer a fling back into a wall it has just left (<paramref name="normal"/>: out from it).</summary>
        public void KeepOff(Vector3 normal, float seconds) { _offNormal = normal; _offTill = Time.time + seconds; }
        /// <summary>D-0618: a Jump press, as if made now (a roll on its way out had the real one).</summary>
        public void PressJump() => _jumpPressedTime = Time.time;
        private float _airJumpFrom, _offTill; private Vector3 _offNormal;
        /// <summary>D-0350: asked first on a Jump press in the air (before the glider): true = the press kicked off a wall
        /// (WallKick) and is no jump and no glide.</summary>
        public Func<bool> WallJump { get; set; }
        /// <summary>D-0582: asked on a Jump press in the air after the wall kick and before the glider (not while gliding): true = the
        /// spring shoes jumped once more (SpringShoes) and the press is not the glider's.</summary>
        public Func<bool> DoubleJump { get; set; }
        /// <summary>D-0582: asked before the wall kick, with the stick's way: true = something low stands there and the spring shoes get over
        /// it, so the press is theirs. Off a high wall it stays the wall kick's.</summary>
        public Func<Vector3, bool> HopsOver { get; set; }
        /// <summary>D-0350: the movement numbers in use (the wall kick reads its own from them).</summary>
        public MovementSettings Settings => settings;
        /// <summary>Seconds since the feet were last on the ground.</summary>
        public float AirTime => Grounded ? 0f : Time.time - _lastGroundedTime;
        /// <summary>Whether a fresh Jump press can go to the glider rather than a coyote jump.</summary>
        internal bool PastCoyoteTime => !Grounded && Time.time - _lastGroundedTime > settings.coyoteTime;
        /// <summary>The input this motor listens to, so the deploy cue follows this player's controls.</summary>
        internal PlayerInput Controls => input;
        /// <summary>Whether the player is still descending through the authored, assisted sprint-gap shaft.</summary>
        internal bool InAssistedStairwayDrop => _respawn != null && _respawn.InStairwayDrop;

        // What the moves ask of the motor (PlayerStance and PlayerMoves write these; left alone they change nothing).
        /// <summary>Top speed in the player's own units a second (a crouch); infinity = the motor's own walk and sprint.</summary>
        public float SpeedCap { get; set; } = float.PositiveInfinity;
        /// <summary>A share of the walk, sprint and crouch speeds: a heavy gun in the hands is a little slower (the
        /// WeaponHolder sets it). 1 = all of it.</summary>
        public float SpeedShare { get; set; } = 1f;
        /// <summary>Stuck in something (a cobweb, spilled oil: D-0569): for a moment only this share of the speed is left. Whatever holds them says so again every step.</summary>
        public void Slow(float share) { _slow = Mathf.Clamp(share, 0.02f, 1f); _slowTill = Time.time + 0.12f; }
        private float _slow = 1f, _slowTill;
        /// <summary>No jump: no headroom over a crouch, or a move is under way. A press meanwhile is dropped.</summary>
        public bool JumpLocked { get; set; }
        /// <summary>True while a Jump press is still remembered and waiting for the ground (the jump buffer). A roll that
        /// starts by itself out of a landing gives way to it, so that press hops as it always did (D-0171).</summary>
        public bool JumpWaiting => Time.time - _jumpPressedTime <= settings.jumpBuffer;
        /// <summary>The stick is ignored: the body stands its ground (a block, a strike, a hit, dead).</summary>
        public bool SteerLocked { get; set; }
        /// <summary>Sprint is ignored (aim is held).</summary>
        public bool SprintLocked { get; set; }
        /// <summary>Sprint is a walk: worn out (PlayerStamina sets it, D-0257).</summary>
        public bool SprintTired { get; set; }
        /// <summary>True on a frame the walk ran at the sprint's speed: on the ground, steering, Sprint held and allowed
        /// (PlayerStamina uses stamina up while it is).</summary>
        public bool Sprinting { get; private set; }
        /// <summary>The sideways velocity is this, world units a second, whatever the stick says (a dodge roll).</summary>
        public Vector3? Drive { get; set; }
        /// <summary>The body turns to this heading instead of the way it travels (aiming: it steps sideways and backwards).</summary>
        public float? FaceYaw { get; set; }
        /// <summary>The body IS at this heading, at once, every step: first person on the player itself (D-0194), where the
        /// body faces wherever the eyes look and steps sideways and backwards under them. Before Face Yaw; after a grip's
        /// Hold Yaw. A line that has the body (a rope) still turns it its own way.</summary>
        public float? ViewYaw { get; set; }
        /// <summary>Share of the top speed kept while aiming (D-0141; PlayerMoves sets it). 1 = full speed.</summary>
        public float AimShare { get; set; } = 1f;

        /// <summary>Held at a grip (D-0156, a Grabbable): the body is moved to this point each step and faces Hold Yaw; the
        /// stick goes to the held thing, not the walk. Before every other rule (a roll's Drive, an aim's facing).</summary>
        public Vector3? HoldAt { get; set; }
        public float HoldYaw { get; set; }
        /// <summary>The body's sideways velocity, world units a second.</summary>
        public Vector3 PlanarVelocity => _planar;
        /// <summary>The fastest the body runs, own units a second (the legs' playback is worked out against it).</summary>
        public float SprintSpeed => settings.Sprint;
        /// <summary>The walk's top speed, own units a second.</summary>
        public float WalkSpeed => settings.Walk;
        /// <summary>How high a full jump goes, own units.</summary>
        public float JumpHeight => settings.jumpHeight;
        /// <summary>The fastest the body falls, own units a second.</summary>
        public float MaxFallSpeed => settings.maxFallSpeed;
        /// <summary>How fast a shoved loose thing is set moving, own units a second.</summary>
        public float PushSpeed => settings.pushSpeed;
        /// <summary>The camera the stick is read against.</summary>
        public Transform View => cameraTransform;
        /// <summary>A Flat Zone holds the body to a plane (D-0198): the stick's depth part, the sideways speed along the
        /// plane's normal and any drift off it are taken away. Null = free, as always. The zone sets it every frame it
        /// holds the body. The moment it comes on or goes off, a stick that is held is kept (see <see cref="Stick"/>).</summary>
        public FlatLock? Flat
        {
            get => _flat;
            set
            {
                bool was = _flat.HasValue;
                _flat = value;
                if (value.HasValue) _keepStickCos = value.Value.keepStick > 0f ? Mathf.Cos(value.Value.keepStick * Mathf.Deg2Rad) : NeverKept;
                if (was != value.HasValue) KeepStick();
            }
        }
        /// <summary>A vector on the ground with a Flat Zone's depth part taken away; unchanged with no zone.</summary>
        public Vector3 FlatWish(Vector3 wish) => _flat.HasValue ? _flat.Value.Flatten(wish) : wish;
        /// <summary>D-0351: true while a Flat Zone holds the body to its lane; Lane Along is the lane's way (flat, unit).</summary>
        public bool InFlat => _flat.HasValue;
        public Vector3 LaneAlong => _flat.HasValue ? Vector3.Cross(Vector3.up, -_flat.Value.normal).normalized : Vector3.zero;


        // ---------- side-on moves (D-0648) ----------

        /// <summary>That point straight across on the lane while a Flat Zone holds the body; unchanged with no zone.</summary>
        public Vector3 OnLane(Vector3 at) => _flat.HasValue ? _flat.Value.OnPlane(at) : at;
        /// <summary>Side-on, and this face looks at the camera or away from it: a wall behind the lane, not one across it.</summary>
        public bool FacesDepth(Vector3 normal) { normal.y = 0f; return _flat.HasValue && normal.sqrMagnitude > 1e-4f && Mathf.Abs(Vector3.Dot(normal.normalized, _flat.Value.normal)) > 0.7f; }
        /// <summary>Side-on, the stick's own up and down (-1 to 1): climbing up, letting go. 0 with no zone, and 0 for a stick
        /// that is still kept from the way in (there up means onward).</summary>
        public float StickUp(Vector2 move) => _flat.HasValue && !_stickKept && Mathf.Abs(move.y) > 0.35f && Mathf.Abs(move.y) >= Mathf.Abs(move.x) * 0.6f ? move.y : 0f;
        /// <summary>The stick for a climber on a wall with this face: as Stick, where "at the wall" is up. Side-on, up on the stick is up the wall as well.</summary>
        public Vector3 StickAt(Vector2 move, Vector3 normal)
        {
            Vector3 wish = Stick(move); normal.y = 0f; if (!_flat.HasValue || normal.sqrMagnitude < 1e-4f) return wish;
            normal.Normalize(); float up = StickUp(move), into = -Vector3.Dot(wish, normal);
            if (up == 0f) up = Mathf.Max(0f, into);   // away from it is not down: with Jump that is the leap off
            return Vector3.ClampMagnitude(wish + normal * (into - up), 1f);
        }

        private FlatLock? _flat;
        // The kept stick (D-0198). The stick is read against the camera, and a Flat Zone's camera turns a quarter round
        // on the way in and on the way out: W held on the way in would fade to a stop, D held at the finish would turn
        // into "south" as the camera goes back behind the toy. So a stick that is held at that moment keeps meaning
        // the way the player was going, until it is let go or moved by more than the zone's Keep Stick Angle.
        private const float NeverKept = 2f;            // a cosine no stick can reach: nothing is kept (and with no zone ever met)
        private const float KeepStickAtLeast = 0.3f;   // the stick must be pushed this far to be kept, and to stay kept
        private float _keepStickCos = NeverKept;       // the cosine of the last zone's Keep Stick Angle
        private bool _stickKept;                       // a stick is being kept now
        private Vector2 _keptStick;                    // where the stick itself pointed then (unit)
        private Vector3 _keptWay;                      // and what it meant in the world (unit, on the ground)

        /// <summary>Where the stick points on the ground, by the camera: forward is the way the camera looks.</summary>
        private Vector3 CameraWish(Vector2 move)
        {
            Vector3 forward = cameraTransform != null ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return forward * move.y + right * move.x;
        }

        /// <summary>Where the stick (<paramref name="move"/>) points, in the world on the ground, as the motor steers by
        /// it: relative to its camera; in a Flat Zone without the depth part; and a stick held through a zone's start
        /// or end keeps the way it had. The walk and the rope both read the stick here. With no zone it is the
        /// camera's answer, as it always was.</summary>
        public Vector3 Stick(Vector2 move)
        {
            if (_stickKept)
            {
                float push = move.magnitude;
                // First person steers by the eyes at once; a stick let go or moved is read afresh.
                if (ViewYaw.HasValue || push < KeepStickAtLeast || Vector2.Dot(move / push, _keptStick) < _keepStickCos) _stickKept = false;
                else return _keptWay * push;
            }
            return FlatWish(CameraWish(move));
        }

        /// <summary>A Flat Zone's hold came on or went off: the camera has not moved yet, so what the stick means right now
        /// is what the player means. Kept if it is pushed, and (coming on) if it has a real part along the lane. A way
        /// that is already being kept stays the one kept (W held all the way through a zone still means "onward" at
        /// its end, where the side-on camera would read it as "into the wall").</summary>
        private void KeepStick()
        {
            if (_keepStickCos > 1f || input == null) { _stickKept = false; return; }
            Vector2 move = input.Move;
            float pushSquared = move.sqrMagnitude;
            if (pushSquared < KeepStickAtLeast * KeepStickAtLeast) { _stickKept = false; return; }
            bool was = _stickKept;
            Vector3 wish = Stick(move);   // a way still kept, else the camera's (its length is the stick's push, less what a zone took out)
            bool same = was && _stickKept;
            if (_flat.HasValue) wish = _flat.Value.Flatten(wish);
            if (wish.sqrMagnitude < 0.25f * pushSquared) { _stickKept = false; return; }   // pushed mostly into the depth: nothing along the lane to keep
            _keptWay = wish.normalized;
            if (!same) _keptStick = move.normalized;   // a way already kept keeps the stick it was kept for
            _stickKept = true;
        }

        /// <summary>A Flat Zone: a driven move (a dodge roll) goes along the lane with all of its speed. One aimed mostly
        /// into the depth (the roll takes its way from the camera, and the camera is side-on) goes the way the kept
        /// stick points, else the way the body was already going, else the way it faces.</summary>
        private Vector3 DriveAlongLane(FlatLock hold, Vector3 drive, Vector3 goingBefore)
        {
            drive.y = 0f;
            float speed = drive.magnitude;
            Vector3 along = hold.Flatten(drive);
            if (along.sqrMagnitude >= 0.25f * speed * speed) return along.normalized * speed;
            Vector3 hint = _stickKept ? _keptWay : hold.Flatten(goingBefore).sqrMagnitude > 1e-4f * speed * speed ? goingBefore : transform.forward;
            return hold.Along(hint) * speed;
        }

        private const float SteerLeastSpeed = 0.5f;   // own units a second: slower than this the body is starting, not turning

        /// <summary>The sideways speed after this step, on the ground with the stick pushed (D-0179): the way the body
        /// travels turns toward the stick at Steer Turn Speed and how fast it goes moves toward the stick's speed, each
        /// on its own, so a corner is an arc that keeps its speed. Before, the speed cut straight across to the new
        /// direction: a square corner at a sprint took 0.27 s, sagged to 71 % of the speed on the way and showed the
        /// legs running sideways; now it takes 0.13 s at full speed. Unchanged: a start from rest (straight off, at
        /// once), a turn-about sharper than Steer Reverse Angle (it brakes through a stop and comes back), letting go
        /// of the stick, and everything in the air. Steer Turn Speed 0 = the old rule everywhere.</summary>
        private Vector3 Steered(Vector3 wish, float topSpeed, float rate, float scale, float dt)
        {
            Vector3 straight = Vector3.MoveTowards(_planar, wish * topSpeed, rate * dt);
            float speed = _planar.magnitude, push = wish.magnitude;
            if (settings.steerTurnSpeed <= 0f || speed < SteerLeastSpeed * scale || push < 1e-4f) return straight;
            Vector3 heading = _planar / speed, wanted = wish / push;
            if (Vector3.Angle(heading, wanted) > settings.steerReverseAngle) return straight;
            Vector3 turned = Vector3.RotateTowards(heading, wanted, settings.steerTurnSpeed * Mathf.Deg2Rad * dt, 0f);
            turned.y = 0f;
            if (turned.sqrMagnitude < 1e-8f) return straight;
            return turned.normalized * Mathf.MoveTowards(speed, push * topSpeed, rate * dt);
        }

        /// <summary>Steer by this camera from now on (D-0111: the online player meets its camera after Awake).</summary>
        public void UseCamera(Transform view) => cameraTransform = view;
        /// <summary>A line pulls the body (D-0109, the Dart Line: reeled up to a target, or riding a zip line): its whole
        /// velocity is this, world units a second, in place of the stick, gravity and jumping. Null = not pulled. Its
        /// landings are not falls. End it with EndPull, which sets the velocity it lets go with, or with Fling (a rope).</summary>
        public Vector3? Pull { get; private set; }
        /// <summary>While pulled the body faces this heading instead of the way it travels (D-0170, a rope: a swing goes
        /// back and forth, and a body that turned to its travel would spin round at each end). Null = face the travel
        /// (the Dart Line). Cleared when the pull ends.</summary>
        public float? PullYaw { get; set; }
        /// <summary>While pulled, a Jump press belongs to whoever pulls (a rope lets go on it): it is no jump, it is not
        /// remembered, and the glider is not asked, so the press that lets go does not also open the plane. Cleared
        /// when the pull ends.</summary>
        public bool PullOwnsJump { get; set; }
        /// <summary>D-0630: the pull is a move of the body's own (a ground pound): nothing holds it, so nothing it has used up in the air comes back.</summary>
        public bool PullIsItself { get; private set; }
        /// <summary>A line, a rope, a wall or a bar has the body: what it used up in the air is there again.</summary>
        public bool OnLine => Pull.HasValue && !PullIsItself;
        public void SetPull(Vector3 velocity, bool itself = false) { Pull = velocity; PullIsItself = itself; _flung = false; _owed = 0f; }
        /// <summary>The line lets go: the body moves on at <paramref name="velocity"/> (world units a second).</summary>
        public void EndPull(Vector3 velocity)
        {
            if (OnLine) _air.Reaches(transform.position.y + High(velocity.y));   // D-0633: a line, a bar or a wall throws as high as it throws
            Pull = null;
            PullYaw = null; PullOwnsJump = false; PullIsItself = false; _flung = false; _owed = 0f;
            _planar = new Vector3(velocity.x, 0f, velocity.z);
            _vertical = velocity.y;
            _jumping = false; _jumpCut = true; _lastGroundedTime = -10f; _jumpPressedTime = -10f;
        }
        /// <summary>The line lets go as a fling (D-0170, a rope let go on a swing): EndPull, and until the next landing the
        /// sideways speed it left with is its own. WHY: the walk's air rule moves the sideways speed toward stick x walk
        /// speed at 25 to 30 a second per second, so a fling of 12 would be at walking speed in a fifth of a second.
        /// <paramref name="steer"/>: own units a second per second the stick may bend the flight by (never faster than
        /// it left, or than a sprint); <paramref name="drag"/>: per second, how fast the speed wears off. The fall is
        /// the motor's own, so the landing is judged like any other (the fall rule, the roll out of a landing). It ends
        /// on landing, and when something else takes the speed over: the glider, a grip, a pad, a warp, another line.</summary>
        public void Fling(Vector3 velocity, float steer, float drag)
        {
            EndPull(velocity);
            _flung = true;
            _flingSteer = Mathf.Max(0f, steer);
            _flingDrag = Mathf.Max(0f, drag);
        }

        /// <summary>D-0350, a wall kick: a fling (its sideways speed its own until it lands) that counts as a jump: the air
        /// pose runs the jump's arc, and whatever listens for a jump (its sound, its puff) hears it. Letting Jump go does
        /// not cut it short.</summary>
        public void Kick(Vector3 velocity, float steer, float drag)
        {
            if (!OnLine && High(velocity.y) > (settings.jumpHeight + 0.01f) * Scale) _air.Big();   // D-0633: a flip off the ground
            Fling(FlatWish(velocity), steer, drag);
            _jumping = true;
            _jumpCut = true;
            Jumped?.Invoke();
        }

        /// <summary>A jump off the ground, so many own units high, the sideways speed as it is. <paramref name="cuts"/>: letting Jump go early cuts it short.</summary>
        public void Leap(float height, bool cuts)
        {
            if (height > settings.jumpHeight + 0.01f) _air.Big();
            _vertical = Mathf.Sqrt(2f * Gravity * Mathf.Max(0.01f, height * Scale));
            _jumping = true; _jumpCut = !cuts;
            Jumped?.Invoke();
        }

        /// <summary>D-0631, the spin: a fall is stopped and turned into a small rise, a rise goes that much higher, and <paramref name="keeps"/> of the sideways speed is left. No jump:
        /// whatever listens for one hears nothing, and letting Jump go does not cut it.</summary>
        public void Whirl(float rises, float keeps) { _vertical = BallMotion.Lifts(_vertical / Scale, settings.gravity, rises) * Scale; _planar *= keeps; _jumpCut = true; _jumpPressedTime = -10f; }

        /// <summary>D-0631: how hard the feet are held to the ground, own units a second: a ball at speed down a slope stays on it. 0 = as always.</summary>
        public float Presses { get; set; }

        /// <summary>The jetpack's push (D-0627), own units: the rise grows by <see cref="push"/> a second up to <see cref="most"/>; a fall is caught at <see cref="catches"/> a second.</summary>
        public struct Thrust { public float push, catches, most; }
        /// <summary>While set it takes the place of gravity. A line, a grip or a warp ends it.</summary>
        public Thrust? Lift { get; private set; }
        /// <summary>The sideways speed stays as it is, and letting Jump go does not cut the rise: whoever pushes says when it ends.</summary>
        public void SetLift(Thrust thrust) { Lift = thrust; _owed = 0f; _jumpPressedTime = -10f; _lastGroundedTime = -10f; _jumping = true; _jumpCut = true; }
        /// <param name="keeps">The share of the rise that is left.</param>
        public void EndLift(float keeps) { if (!Lift.HasValue) return; Lift = null; if (_vertical > 0f) _vertical *= keeps; }

        /// <summary>D-0582: a jump in the air, so many own units high. The fall there was is gone, the sideways speed stays as it is (a
        /// fling's stays its own); letting Jump go early cuts it short, as on the ground, and whatever listens for a jump hears it.</summary>
        public void AirHop(float height)
        {
            _vertical = Mathf.Max(_vertical, Mathf.Sqrt(2f * Gravity * Mathf.Max(0.01f, JumpRise(height) * Scale)));
            _owed = 0f; _jumpPressedTime = -10f; _lastGroundedTime = -10f; _jumping = true; _jumpCut = false;
            Jumped?.Invoke();
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            TryGetComponent(out _respawn);
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (shifter == null) shifter = GetComponent<Shifter>();
            if (cameraTransform == null) { Camera view = PlayerSlot.ViewFor(this); if (view != null) cameraTransform = view.transform; }   // a party player's own camera (D-0110)
            if (animator != null) animator.applyRootMotion = false;
            if (!TryGetComponent(out WallKick _)) gameObject.AddComponent<WallKick>();   // D-0350 (no prefab change)
            if (!TryGetComponent(out FlatBody _)) gameObject.AddComponent<FlatBody>();   // D-0351 (no prefab change)
            if (!TryGetComponent(out LedgeGrip _)) gameObject.AddComponent<LedgeGrip>();   // D-0416 (no prefab change)
            if (settings != null && settings.propGravity > 0f) Physics.gravity = Vector3.down * settings.propGravity;
            _lastScale = Scale;
        }

        /// <summary>Walking into a loose prop shoves it: a velocity change along the way we were moving, capped at the push
        /// speed for our size, only if the prop's weight class allows this size. Standing on it is not a push.</summary>
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body = hit.rigidbody;
            if (body == null || body.isKinematic || hit.moveDirection.y < -0.3f) return;
            if (!body.TryGetComponent(out Pushable pushable)) return;
            if (!pushable.PushableBy(shifter != null ? shifter.Size : ShiftSize.Kid)) return;
            Vector3 dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();
            float want = Mathf.Min(_planar.magnitude, settings.pushSpeed * Scale);
            float have = Vector3.Dot(body.linearVelocity, dir);
            if (have < want) body.AddForce(dir * (want - have), ForceMode.VelocityChange);
        }

        private void OnEnable()
        {
            input.Jump += OnJumpPressed;
            Stands();
            Layers.AllowFloorCrossing(_controller);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnFloorLoaded;
        }

        private void OnFloorLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name == "Greybox") Layers.AllowFloorCrossing(_controller);
        }
        private void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnFloorLoaded;
            input.Jump -= OnJumpPressed;
            _flung = false;   // parked (a car seat, first person): whatever comes after is not that fling
            if (_respawn != null) _respawn.EndStairwayDrop();
        }

        private void OnJumpPressed()
        {
            // On a line whose owner takes Jump (a rope lets go on it, D-0170): no jump is remembered and the glider is not asked.
            if (Pull.HasValue && PullOwnsJump) { _jumpPressedTime = -10f; return; }
            // D-0618: a move of its own (the wall run) has the first word in the air.
            if (PastCoyoteTime && !Pull.HasValue && Glide == null && !JumpLocked && AirPress != null && AirPress()) { _jumpPressedTime = -10f; return; }
            // D-0582: pushed against a step or a box the springs get over: over it, not off it.
            if (PastCoyoteTime && !Pull.HasValue && Glide == null && !JumpLocked && HopsOver != null && DoubleJump != null && HopsOver(Stick(input.Move)) && DoubleJump()) { _jumpPressedTime = -10f; return; }
            // D-0350: in the air beside a wall (not gliding, not on a line), the press kicks off it.
            if (!Grounded && !Pull.HasValue && Glide == null && !JumpLocked && WallJump != null && WallJump()) { _jumpPressedTime = -10f; return; }
            // D-0582: the spring shoes' second jump, before the plane.
            if (PastCoyoteTime && !Pull.HasValue && Glide == null && !JumpLocked && DoubleJump != null && DoubleJump()) { _jumpPressedTime = -10f; return; }
            // In the air past the coyote time, or while gliding, the press may be the glider's (it opens or folds it): no jump then.
            if ((PastCoyoteTime || Glide != null) && (Glide != null || Time.time >= _airJumpFrom) && AirJump != null && AirJump()) { _jumpPressedTime = -10f; return; }
            _jumpPressedTime = Time.time;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float scale = Scale;
            // A shift changes the body's size mid-motion, and its speeds change with it: a kid's speeds are not a toy's. Kept
            // at the old size, a shrink that lost the ground for a frame fell at a kid's speed, which the fall rule read as a
            // toy's fatal fall, and the player went back to the checkpoint (D-0041). The direction is kept: a kid's leap
            // becomes a toy-sized leap and a toy's hop a kid-sized one.
            Sprinting = false;
            float pivot = 0f;
            if (_lastScale > 0f && !Mathf.Approximately(scale, _lastScale))
            {
                float k = scale / _lastScale;
                _planar *= k;
                _vertical *= k;
                // A shift in the air keeps the body's middle where it is (D-0094): the toy appears where the kid's chest was
                // and the kid grows round the toy. The feet move by what the middle would have; near a floor the capsule's
                // own move stops them on it, and the kid stands there instead.
                if (shifter != null && shifter.AroundMiddle) pivot = -_controller.center.y * (scale - _lastScale);
                _air.Reaches(transform.position.y + pivot);
            }
            _lastScale = scale;

            if (Pull.HasValue || HoldAt.HasValue) Lift = null;
            if (Glide != null || HoldAt.HasValue) _owed = 0f;
            if (OnLine || HoldAt.HasValue) Stands(); else if (Lift.HasValue || _windFrame >= Time.frameCount - 1) _air.Reaches(transform.position.y);   // D-0633
            if (Pull.HasValue)
            {
                if (_respawn != null) _respawn.EndStairwayDrop();
                // On the line: it moves the body, nothing else does. Facing the heading its owner asks for (a rope), or
                // the way it travels, across the ground.
                Vector3 v = Pull.Value;
                Vector3 pullFix = Vector3.zero;
                if (_flat.HasValue) { v = _flat.Value.Flatten(v); pullFix = _flat.Value.Correction(transform.position, dt); }   // a Flat Zone: the line pulls along the lane only
                _planar = new Vector3(v.x, 0f, v.z); _vertical = v.y;
                if (PullYaw.HasValue) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, PullYaw.Value, 0f), settings.turnSpeed * dt);
                else if (_planar.sqrMagnitude > 1e-4f * scale * scale) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_planar, Vector3.up), settings.turnSpeed * dt);
                _controller.Move(v * dt + Vector3.up * pivot + pullFix);
                Grounded = false;
                _jumping = false; _jumpCut = true; _lastGroundedTime = -10f; _jumpPressedTime = -10f;
                if (animator != null)
                {
                    animator.SetFloat(SpeedHash, 0f, 0.08f, dt); animator.SetBool(GroundedHash, false); animator.SetFloat(VerticalHash, 0f);
                    WriteAirPhase(toldGrounded: false, held: true, scale, dt);
                }
                return;
            }

            // Where the stick points, on the ground, relative to the camera (Stick: in a Flat Zone, along its lane only).
            // Read even while the stick is locked out, so a stick kept through a zone's start is not dropped by a hit.
            Vector3 wish = Stick(input.Move);
            if (SteerLocked || Drive.HasValue || HoldAt.HasValue) wish = Vector3.zero;
            bool steering = wish.sqrMagnitude > 0.0001f;
            // A Flat Zone holds the body unless a grip has it (the grip's rule comes before every other).
            bool flat = _flat.HasValue && !HoldAt.HasValue;
            Vector3 goingBefore = _planar;

            // A fling is over once the plane or a grip has the sideways speed: after them the walk's rule is back.
            if (_flung && (Glide != null || HoldAt.HasValue)) _flung = false;
            if (HoldAt.HasValue)
            {
                Vector3 gap = HoldAt.Value - transform.position; gap.y = 0f;
                _planar = Vector3.ClampMagnitude(gap / Mathf.Max(dt, 1e-4f), 30f * scale);   // at the grip, walking round with the thing
            }
            else if (Glide != null && !Drive.HasValue) _planar = GlidePlanar(wish, steering, scale, dt);
            else if (_flung && !Grounded && !Drive.HasValue)
            {
                // Flung off a line (D-0170): the speed it left with is kept. The stick bends the path but never makes it
                // faster than it already is (or than a sprint), and the speed wears off slowly. With the stick locked
                // (a hit) wish is zero, and the body flies on its arc.
                if (Time.time < _offTill) { float into = Vector3.Dot(wish, _offNormal); if (into < 0f) wish -= _offNormal * into; }   // D-0618
                float most = Mathf.Max(_planar.magnitude, settings.Sprint * scale);
                _planar = Vector3.ClampMagnitude(_planar + wish * (_flingSteer * scale * dt), most) / (1f + _flingDrag * dt);
            }
            else
            {
                // Horizontal speed eases toward the target instead of snapping: that is the "weight".
                bool sprint = input.Run && !SprintLocked && !SprintTired;
                float topSpeed = Mathf.Min(sprint ? Mathf.Max(settings.Sprint, Momentum) : settings.Walk, SpeedCap) * SpeedShare * AimShare * (Time.time < _slowTill ? _slow : 1f) * scale;
                Sprinting = sprint && steering && Grounded && !Drive.HasValue && SpeedCap > settings.Walk;
                float rate = (steering ? settings.acceleration : settings.deceleration) * scale;
                if (!Grounded) rate *= settings.AirControl;
                if (Drive.HasValue) _planar = flat ? DriveAlongLane(_flat.Value, Drive.Value, goingBefore) : Drive.Value;
                else if (Grounded && steering) _planar = Steered(wish, topSpeed, rate, scale, dt);
                else _planar = Vector3.MoveTowards(_planar, wish * topSpeed, rate * dt);
            }

            if (HoldAt.HasValue)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, HoldYaw, 0f), settings.turnSpeed * dt);
            else if (ViewYaw.HasValue)
                transform.rotation = Quaternion.Euler(0f, ViewYaw.Value, 0f);
            else if (FaceYaw.HasValue)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, FaceYaw.Value, 0f), settings.turnSpeed * dt);
            else if (Glide != null && _planar.sqrMagnitude > 1e-6f * scale * scale)   // on the plane: facing the way it flies
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_planar, Vector3.up), settings.turnSpeed * dt);
            else if (flat && Drive.HasValue && _planar.sqrMagnitude > 1e-6f * scale * scale)   // a Flat Zone: a roll faces the way it goes along the lane
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_planar, Vector3.up), settings.turnSpeed * dt);
            else if (steering)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wish, Vector3.up), settings.turnSpeed * dt);

            // Vertical: a small downward push while grounded keeps isGrounded steady on slopes and steps.
            float gravity = settings.gravity * scale;
            if (Grounded && _vertical < 0f) _vertical = -Mathf.Max(2f, Presses) * scale;

            bool mayJump = Time.time - _lastGroundedTime <= settings.coyoteTime;
            bool wantsJump = Time.time - _jumpPressedTime <= settings.jumpBuffer;
            if (JumpLocked) _jumpPressedTime = -10f;
            else if (mayJump && wantsJump)
            {
                _jumpPressedTime = -10f;
                _lastGroundedTime = -10f;
                if ((FirstTakeOff == null || !FirstTakeOff()) && (TakeOff == null || !TakeOff())) Leap(settings.jumpHeight, true);
            }

            // Let go of Jump early and the rise is cut short: a tap hops, a hold clears the full height.
            if (_jumping && !_jumpCut && _vertical > 0f && !input.JumpHeld && Glide == null)
            {
                _vertical *= settings.jumpCutMultiplier;
                _jumpCut = true;
            }

            // On the plane the fall is brought to its steady sink (and a rise braked to it), in place of gravity.
            _fallShare = 1f;
            if (Glide != null)
            {
                float sink = Glide.sinkSpeed * GlideSinkShare;
                if (_respawn != null) sink = Mathf.Max(sink, _respawn.StairwayGlideSink(transform.position));
                _vertical = Mathf.MoveTowards(_vertical, -sink * scale, Glide.brake * scale * dt);
            }
            else if (Lift.HasValue && _vertical <= Lift.Value.most * scale)
                _vertical = LiftStep(_vertical, Lift.Value, scale, dt);
            else
            {
                // D-0391: the way down is quicker than the way up. Not in a rope's fling or a wall kick (their arcs are
                // their own, and the next rope was hung by them), and not in a fan's wind (it was set against this gravity).
                bool inWind = _windFrame >= Time.frameCount - 1;
                if (_vertical <= 0f && !_flung && !inWind) _fallShare = settings.FallShare;
                _vertical = VerticalStep(_vertical, gravity, _fallShare, settings.maxFallSpeed * scale, dt);
            }
            // Wind, after gravity, so a column only lifts when it blows harder than gravity pulls.
            if (_windFrame >= Time.frameCount - 1)
            {
                Vector3 v = Vector3.MoveTowards(_planar + Vector3.up * _vertical, _windTarget, _windAccel * dt);
                _planar = new Vector3(v.x, 0f, v.z); _vertical = v.y;
                if (_vertical > 0f) { _jumping = false; _jumpCut = true; _lastGroundedTime = -10f; _owed = 0f; }
            }

            // A Flat Zone: nothing moves the body along the plane's normal (a knock, a fling, wind, the glider's heading),
            // and any drift off the plane is eased away (never faster than the zone's snap speed).
            Vector3 flatFix = Vector3.zero;
            if (flat) { _planar = _flat.Value.Flatten(_planar); flatFix = _flat.Value.Correction(transform.position, dt); }
            Vector3 from = transform.position;
            bool walking = Grounded && _vertical <= 0f && pivot == 0f && Glide == null && !HoldAt.HasValue;
            CollisionFlags flags = _controller.Move((_planar + Vector3.up * _vertical) * dt + Vector3.up * pivot + flatFix);
            // D-0565: the controller's step does not grow with the body, so a life-size one steps up and down by itself.
            if (walking && settings.lifeSizeSteps && !BigStep.Up(_controller, _planar * dt + flatFix - (transform.position - from), scale) && !_controller.isGrounded)
                BigStep.Down(_controller, scale);
            // The authored sprint-gap drop gets a one-time head start once the toy is below the lip.
            // Use actual motion, not the input or a trigger callback; a jump that clears the gap gets nothing.
            if (_respawn != null)
            {
                _respawn.EndStairwayDropIfReturned(transform.position);
                if (_vertical < 0f && (flags & CollisionFlags.Below) == 0
                    && _respawn.BeginStairwayDrop(from, transform.position) && Glide == null)
                    _vertical = Mathf.Min(_vertical, -Mathf.Min(_respawn.StairwayDropSpeed, settings.maxFallSpeed) * scale);
            }
            if ((flags & CollisionFlags.Above) != 0 && _vertical > 0f) _vertical = 0f;
            // A fling that meets a wall keeps only what the wall let through (the walk re-aims its speed every frame; a
            // fling does not, and would push into the wall all the way down).
            if (_flung && (flags & CollisionFlags.Sides) != 0)
            {
                Vector3 went = _controller.velocity;
                _planar = Vector3.ClampMagnitude(new Vector3(went.x, 0f, went.z), _planar.magnitude);
            }

            bool wasGrounded = Grounded;
            Grounded = _controller.isGrounded;
            if (Grounded)
            {
                _lastGroundedTime = Time.time; Stands();
                _jumping = false;
                _flung = false;   // a fling ends where it lands (before Landed is raised: a roll out of the landing takes the speed from here)
                if (!wasGrounded)
                {
                    // The speed it came down at, in its own units (D-0096). A free fall gathers speed all the way down, so this
                    // is its fastest, as the fall rule always read; a glide comes down at its sink.
                    LandingSpeed = Mathf.Max(0f, -_vertical / scale) / Mathf.Sqrt(_fallShare);
                    if (_owed > 0f) { LandingSpeed = Mathf.Sqrt(LandingSpeed * LandingSpeed + _owed * _owed); _owed = 0f; }   // D-0630
                    Landed?.Invoke(LandingSpeed);
                }
            }

            if (animator != null)
            {
                // 0 = still, 0.5 = full walk, 1 = full sprint: the blend tree's thresholds. On the plane: standing still on it.
                float planarSpeed = Glide != null ? 0f : new Vector3(_planar.x, 0f, _planar.z).magnitude / scale;
                float walk = Mathf.Max(0.01f, settings.Walk);
                float sprint = Mathf.Max(walk + 0.01f, settings.Sprint);
                float speed01 = planarSpeed <= walk
                    ? 0.5f * planarSpeed / walk
                    : 0.5f + 0.5f * Mathf.InverseLerp(walk, sprint, planarSpeed);
                animator.SetFloat(SpeedHash, Mathf.Clamp01(speed01), 0.08f, dt);
                // The capsule's isGrounded blinks off for a frame on steps and slopes; the Animator gets a steadier answer.
                // A jump clears _lastGroundedTime, so the grace never delays a jump's take-off.
                // The rider stands on the plane: grounded as far as the Animator knows, so the crouch it rides in holds.
                bool steadyGrounded = Glide != null || Grounded || Time.time - _lastGroundedTime <= settings.groundedGrace;
                animator.SetBool(GroundedHash, steadyGrounded);
                animator.SetFloat(VerticalHash, Glide != null ? 0f : _vertical / scale);
                WriteAirPhase(steadyGrounded, held: Glide != null, scale, dt);
            }
        }

        /// <summary>
        /// Moves the air pose's phase and hands it to the Animator (D-0169), so the body pushes off, hangs at the top and
        /// reaches for the floor in step with the jump itself instead of holding one pose. Called wherever the Animator
        /// is told of the ground, with the same answer it was given (<paramref name="toldGrounded"/>): on the frame that
        /// answer turns to "in the air" the phase starts at where the jump is; after that it follows at no more than
        /// AirPhaseRate, so a cut jump or a bumped head catches up without a pop. On the ground it is left alone: the
        /// air pose is still blending out there and must not run backwards. <paramref name="held"/>: on the glider or on
        /// a line, where the body neither rises nor comes down: the phase goes to AirPhaseHeld, and at the same rate,
        /// because both can start in the middle of a jump with the air pose on screen (the line leaves the body in Air;
        /// the glider's crouch fades in over it).
        /// </summary>
        private void WriteAirPhase(bool toldGrounded, bool held, float scale, float dt)
        {
            bool lostGround = _toldGrounded && !toldGrounded;
            if (held || !toldGrounded)
            {
                float target = held ? AirPhaseHeld : AirPhaseTarget(scale);
                // Only the frame the ground is lost may jump: the air pose is not on screen yet. Anything later is walked to,
                // so opening the glider or firing the line in mid-jump does not pop the pose.
                _airPhase = lostGround ? target : Mathf.MoveTowards(_airPhase, target, AirPhaseRate * dt);
            }
            _toldGrounded = toldGrounded;
            if (ListsAirPhase()) animator.SetFloat(AirPhaseHash, _airPhase);
        }

        /// <summary>
        /// Where the body is in a jump's arc, from its vertical speed alone (own units, so a toy and a kid agree): 0 while it
        /// rises at a jump's take-off speed, 0.5 at the top, 1 when it comes down as fast as it took off. Anything that is
        /// not a jump (a pad, a knock, a fling off a line) can rise much faster and for longer: it never shows less than
        /// AirPhaseFloor, so a long rise holds a just-airborne pose and not the push-off with a foot planted.
        /// </summary>
        private float AirPhaseTarget(float scale)
        {
            float takeOff = Mathf.Max(LeastTakeOff, Mathf.Sqrt(Mathf.Max(0f, 2f * settings.gravity * settings.jumpHeight)));
            float own = _vertical / scale;
            if (own < 0f) own /= Mathf.Sqrt(_fallShare);   // D-0391: a quicker fall reaches the floor at the same phase a slow one did
            float target = Mathf.Clamp01((takeOff - own) / (2f * takeOff));
            return _jumping ? target : Mathf.Max(target, AirPhaseFloor);
        }

        /// <summary>
        /// True if the Animator in use has the AirPhase parameter. A controller built before D-0169 does not, and Unity
        /// logs a warning every frame for a parameter it does not know. Worked out once for each Animator (the list is
        /// only there once the Animator is running, so it is asked again until then), never by name each frame.
        /// </summary>
        private bool ListsAirPhase()
        {
            if (ReferenceEquals(animator, _airPhaseFor)) return _hasAirPhase;
            if (!animator.isInitialized) return false;
            _airPhaseFor = animator;
            _hasAirPhase = false;
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == AirPhaseHash && p.type == AnimatorControllerParameterType.Float) _hasAirPhase = true;
            return _hasAirPhase;
        }

        /// <summary>One step of the rise or the fall (D-0391), speeds positive up, in world units: going up, gravity as it
        /// is; coming down (<paramref name="fallShare"/> above 1), that many times gravity, and never faster than the
        /// fastest fall times the root of the share, so the height a fall tops out from is the one it always was. The
        /// motor steps with this, and so does whatever measures a jump.</summary>
        public static float VerticalStep(float vertical, float gravity, float fallShare, float maxFall, float dt)
        {
            if (vertical > 0f || fallShare <= 1f) return Mathf.Max(vertical - gravity * dt, -maxFall);
            return Mathf.Max(vertical - gravity * fallShare * dt, -maxFall * Mathf.Sqrt(fallShare));
        }

        /// <summary>One step under a jetpack's push (D-0627), world units: a fall is caught, then the rise grows to its fastest.</summary>
        public static float LiftStep(float vertical, Thrust t, float scale, float dt) => Mathf.MoveTowards(vertical, t.most * scale, (vertical < 0f ? t.catches : t.push) * scale * dt);

        /// <summary>The glider's forward flight (D-0095): the heading turns toward where the stick points at the glide's turn
        /// rate, and the speed eases toward the glide speed (less with the stick at rest: a paper plane never stops in the air).</summary>
        private Vector3 GlidePlanar(Vector3 wish, bool steering, float scale, float dt)
        {
            GlideSettings g = Glide;
            Vector3 flat = new Vector3(_planar.x, 0f, _planar.z);
            if (g.drifts)
            {
                // The parachute (D-0571, his "influence the parachute direction while using it"): no heading to turn, the stick is where it goes.
                Vector3 to = (steering ? wish * g.glideSpeed : Vector3.zero) * ((GlideDiving ? g.diveSpeed : GlideFloating ? g.floatSpeed : 1f) * scale);
                return Vector3.MoveTowards(flat, to, (steering ? g.acceleration : g.slowDown) * scale * dt);
            }
            float speed = flat.magnitude;
            Vector3 heading = speed > 0.05f * scale ? flat / speed : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (_flat.HasValue)
            {
                // A Flat Zone: the plane flies along the lane. A heading into the depth (opened facing the wall) would
                // be flattened to no speed at all, every frame: it takes the lane's way instead (the stick's, if pushed).
                Vector3 along = _flat.Value.Flatten(heading);
                heading = along.sqrMagnitude > 0.01f ? along.normalized : _flat.Value.Along(steering ? wish : heading);
            }
            if (steering)
            {
                float from = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg, to = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                heading = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(from, to, g.turnRate * dt), 0f) * Vector3.forward;
            }
            float want = g.glideSpeed * (steering ? Mathf.Lerp(g.idleShare, 1f, Mathf.Clamp01(wish.magnitude)) : g.idleShare) * scale;
            if (GlideDiving) want = g.glideSpeed * g.diveSpeed * scale;
            else if (GlideFloating) want *= g.floatSpeed;
            // speeding up comes at the glide's acceleration; extra speed (a dive, a ring) bleeds off slowly: it carries
            float rate = (want >= speed ? g.acceleration : Mathf.Max(0.1f, g.slowDown)) * scale;
            return heading * Mathf.MoveTowards(speed, want, rate * dt);
        }

        /// <summary>Gliding and Sprint held: the nose down, faster and sinking faster (D-0104).</summary>
        public bool GlideDiving => Glide != null && input != null && input.Sprint;
        /// <summary>Gliding and Crouch held (not diving): slower, and a gentle sink.</summary>
        public bool GlideFloating => Glide != null && input != null && input.CrouchHeld && !input.Sprint;
        private float GlideSinkShare => GlideDiving ? Glide.diveSink : GlideFloating ? Glide.floatSink : 1f;

        /// <summary>Throws the player straight up as if from a spring: a pad calls this. Height is in the player's own
        /// units, so a toy and a kid get the same look. Not a jump: no jump cut, no buffer.</summary>
        public void Launch(float height)
        {
            if (Pull.HasValue && PullIsItself) EndPull(Vector3.zero);   // D-0630: pounded onto the pad
            float gravity = settings.gravity * Scale; _owed = 0f; _air.Throw(transform.position.y, Mathf.Max(0.01f, height) * Scale);
            _vertical = Mathf.Sqrt(2f * gravity * Mathf.Max(0.01f, height) * Scale);
            _jumping = false;
            _jumpCut = true;
            _flung = false;             // a pad's throw is steered as it always was, not as a fling
            Grounded = false;
            _lastGroundedTime = -10f;   // no coyote jump on top of a launch
        }

        /// <summary>Wind for this frame: the velocity eases toward <paramref name="velocity"/> (world units, already scaled)
        /// at <paramref name="acceleration"/> per second. An Updraft calls this every frame the player is inside it.</summary>
        public void Blow(Vector3 velocity, float acceleration)
        {
            _windTarget = velocity; _windAccel = acceleration; _windFrame = Time.frameCount;
        }

        /// <summary>A hit's shove: adds a velocity (world units per second, already scaled by whoever hit). Any upward part
        /// lifts the player off the ground like a small launch; the sideways part fades with the usual deceleration.</summary>
        public void Knock(Vector3 velocity)
        {
            Knocked?.Invoke(velocity);   // the grappling hook lets go first (D-0575)
            _planar += new Vector3(velocity.x, 0f, velocity.z);
            if (velocity.y > 0f)
            {
                _vertical = Mathf.Max(_vertical, velocity.y); _owed = 0f; _air.Reaches(transform.position.y + High(_vertical));
                _jumping = false;
                _jumpCut = true;
                Grounded = false;
                _lastGroundedTime = -10f;
            }
        }

        /// <summary>Moves the player somewhere else with no travel and no leftover momentum. Used by spawns and portals.</summary>
        public void Warp(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = wasEnabled;
            if (wasEnabled) Layers.AllowFloorCrossing(_controller);
            _planar = Vector3.zero;
            _vertical = 0f; Lift = null; _owed = 0f; Stands();
            _lastScale = Scale;   // at rest at its size as it is now: a hit in this same frame is not blown up by a change of size just before
            _jumpPressedTime = -10f;
            _jumping = false;
            _flung = false;
            Warped?.Invoke(position, rotation);
        }
    }
}
