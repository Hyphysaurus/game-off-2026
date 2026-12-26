using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0588: a dragon to ride, for toys. E gets on. On its feet the stick walks it where the view looks and Sprint runs; Jump takes off. In the air the
    /// stick flies it the same way, Jump climbs, Crouch dives (which makes it faster), Sprint goes fast, and with the stick let go it hovers. Down onto the
    /// ground is a landing. E gets off: near the ground it lands first, high up the rider jumps, with the parachute on X as ever. Left alone, it flies home.
    /// The rider is parked as a driver is (<see cref="CarSeat"/>) and sits on the skeleton's own bone, so he goes with every stroke of the wings.
    /// Every kind of dragon has bones of the same names, so this carries all of them. Numbers, looks and sounds: Resources/DragonSettings.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(40)]   // its LateUpdate poses the rider after the body's own poses
    public sealed class DragonRide : MonoBehaviour, IInteractable, IChaseTarget, IChaseFrame
    {
        public enum Does { Rests, Walks, Flies, Lands, GoesHome }
        private static readonly int Idle = Animator.StringToHash("Idle"), Walk = Animator.StringToHash("Walk"), Run = Animator.StringToHash("Run"), Fly = Animator.StringToHash("Fly"), Hover = Animator.StringToHash("Hover"),
            Glide = Animator.StringToHash("Glide"), Dive = Animator.StringToHash("Dive"), TakeOff = Animator.StringToHash("TakeOff"), Land = Animator.StringToHash("Land"), Pace = Animator.StringToHash("Pace");
        private const float Down = 3000f;

        [SerializeField, Tooltip("Resources/DragonSettings if empty.")] private DragonSettings settings;
        [SerializeField] private Animator body;
        [SerializeField, Tooltip("Leans into bends and climbs; the model hangs under it, at the height of its belly.")] private Transform leans;
        [SerializeField, Tooltip("The bone the rider sits on, and the one he holds on to.")] private Transform seat, grip;
        [SerializeField, Tooltip("From the shoulders to the head, and from the hips to the tip.")] private Transform[] neck = new Transform[0], tail = new Transform[0];
        [SerializeField, Tooltip("The tips of the wings.")] private Transform[] tips = new Transform[0];
        [Header("This one")]
        [SerializeField, Tooltip("Its name, and what is said of it the first time it is ridden.")] private string title = "the dragon", says = "";
        [SerializeField, Min(0.1f), Tooltip("How big its model is drawn; how fast it goes, climbs and turns, against the settings.")] private float size = 1f, pace = 1f, lift = 1f, nimble = 1f;
        [SerializeField, Min(0.1f), Tooltip("How fast the ground goes by under its steps as they were made, walking and running, at the model's own size: the steps are played so that a foot that is down stays where it is.")] private float walks = 7.2f, runs = 20f;
        [SerializeField, Tooltip("When, in one round of its steps, feet come down (0 to 1), walking and running. Empty: it has none, or does not use them.")] private float[] treadsWalk = { 0f, 0.5f }, treadsRun = { 0.04f, 0.5f };

        private DragonSettings _s; private CharacterController _cc; private readonly RiderPose _pose = new RiderPose();
        private Transform _rider, _riderParent; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _riderCc; private Shifter _shifter; private Animator _riderBody; private ShoulderCamera _view; private Carryable _pocketed;
        private readonly List<Behaviour> _parked = new List<Behaviour>(); private Transform _last;
        private Vector3 _home, _leansAt; private Quaternion _homeTurn, _lean = Quaternion.identity, _seatTurn = Quaternion.identity;
        private float _speed, _rise, _turn, _off, _air, _spring = -1f, _level, _alone, _since, _look, _phase, _bob, _away; private int _said; private bool _sails;
        private AudioSource _sound, _wind; private TrailRenderer[] _trails = new TrailRenderer[0];
        private readonly RaycastHit[] _hits = new RaycastHit[12]; private readonly Collider[] _near = new Collider[12];

        public Does Now { get; private set; } = Does.Rests;
        public bool Occupied => _rider != null;
        public Vector3 ChaseVelocity => transform.forward * _speed + Vector3.up * _rise;
        public float ChaseTopSpeed => _s != null ? (Now == Does.Walks ? _s.run : _s.fast) * pace : 1f;
        public bool ChaseGrounded => true;   // the view turns after it in the air as on the ground
        public Vector3 ChaseCentre => _s.viewAt * size;
        public float ChaseLength => _s.viewLength * size;
        public float ChaseHeight => _s.viewHeight * size;

        private void Awake()
        {
            _s = settings != null ? settings : DragonSettings.Load(); _cc = GetComponent<CharacterController>(); _home = transform.position; _homeTurn = transform.rotation;
            if (leans != null) _leansAt = leans.localPosition; if (seat == null) return;
            Vector3 way = grip != null ? Vector3.ProjectOnPlane(grip.position - seat.position, transform.up) : transform.forward;   // as the model was made, before the first move plays: he faces along its back, which on a long one is not straight ahead
            _seatTurn = Quaternion.Inverse(seat.rotation) * Quaternion.LookRotation(way.sqrMagnitude > 1e-6f ? way : transform.forward, transform.up);
        }

        private void OnDisable() { if (Occupied) Leave(false); }

        // ---------- getting on ----------

        private string Ride => "Ride " + title;

        public string PromptFor(Interactor who)
        {
            if (!isActiveAndEnabled || Occupied || who == null || (Now != Does.Rests && Now != Does.Walks) || GameMode.Current != GameMode.Mode.Play || Driving.Vehicle != null) return null;
            if (who.Shifter != null && who.Shifter.Size != ShiftSize.Toy) return "Shift to toy size to ride";
            return who.TryGetComponent(out Carrier hands) && !hands.CanPocket ? "Put down what you're carrying first" : Ride;
        }

        public void Interact(Interactor who)
        {
            string say = PromptFor(who); if (say == null) return;
            if (say != Ride) { GameEvents.RaiseUseRefused(who, say); Toasts.ShowFor(who, say, ToastKind.Refused); return; }
            if (who.Shifter != null && who.Shifter.Shifting || !who.TryGetComponent(out _motor) || !who.TryGetComponent(out _input)) return;
            _pocketed = who.TryGetComponent(out Carrier hands) ? hands.Pocket() : null;
            _rider = who.transform; _last = _rider; _riderParent = _rider.parent; who.TryGetComponent(out _riderCc); _shifter = who.Shifter;
            _riderBody = who.TryGetComponent(out PlayerBody worn) && worn.Animator != null ? worn.Animator : who.GetComponentInChildren<Animator>();
            _parked.Clear(); Park(_motor); Park(who); Park(hands); Park(who.GetComponent<WeaponHolder>()); Park(who.GetComponent<BodyFade>());
            if (_riderCc != null) _riderCc.enabled = false;
            _rider.SetParent(transform, true); Still(_riderBody);
            _input.Interact += OnE; _input.Jump += OnJump; if (_shifter != null) _shifter.ShiftStarted += OnShift; _motor.Warped += OnWarp;
            _view = PlayerSlot.RigFor(_input); if (_view != null) _view.SetChase(transform); Driving.Set(transform);
            Now = Does.Walks; _since = Time.time; _off = 0f; _spring = -1f; Say(_s.calls, _s.callsLoud);
            Toasts.OnceFor(who, "dragon", "<b>Jump</b> takes off and climbs, <b>Crouch</b> or aiming dives, <b>Sprint</b> goes fast. <b>E</b> gets off; high up you jump, and the parachute is on <b>X</b>.", ToastKind.Tip, "Riding a dragon");
            if (says.Length > 0) Toasts.OnceFor(who, "dragon:" + title, says, ToastKind.Got, title);
            Playtest.PlayLog.Tell("dragon: " + title + " ridden");
        }

        private void Park(Behaviour b) { if (b == null || !b.enabled) return; b.enabled = false; _parked.Add(b); }

        /// <summary>The rider's own Animator stands still under the sitting pose.</summary>
        private static void Still(Animator a)
        {
            if (a == null || !a.isActiveAndEnabled) return;
            foreach (AnimatorControllerParameter p in a.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Float && (p.name == "Speed" || p.name == "VerticalVelocity" || p.name == "MoveX" || p.name == "MoveZ")) a.SetFloat(p.nameHash, 0f);
                else if (p.type == AnimatorControllerParameterType.Bool && p.name == "Grounded") a.SetBool(p.nameHash, true);
                else if (p.type == AnimatorControllerParameterType.Bool && p.name == "Crouched") a.SetBool(p.nameHash, false);
            }
            if (a.HasState(0, PlayerAnimation.Locomotion)) a.CrossFadeInFixedTime(PlayerAnimation.Locomotion, 0.12f, 0);
        }

        // ---------- getting off ----------

        private void OnE()
        {
            if (!Occupied || Time.time - _since < 0.3f || Time.timeScale <= 0f) return;
            if (Now == Does.Walks) { GetOff(Beside(), Vector3.zero, false); return; }
            if (Now != Does.Flies) return;
            if (Under(out float high) && high < _s.landsWithin && SwimWater.At(transform.position) == null) { Now = Does.Lands; return; }
            Vector3 on = ChaseVelocity * 0.8f; on.y = Mathf.Max(on.y, 0f) * 0.4f + _s.jumpOff; GetOff(seat.position + Vector3.up * 0.5f, on, true);
        }

        /// <summary>A change of size throws the rider off: grown, he is far too heavy.</summary>
        private void OnShift(ShiftSize to) { if (Occupied) GetOff(_rider.position + Vector3.up * 0.2f, ChaseVelocity * 0.5f, Now != Does.Walks); }
        private void OnWarp(Vector3 at, Quaternion turn) { if (Occupied) Leave(true); }

        private void GetOff(Vector3 at, Vector3 speed, bool inTheAir)
        {
            PlayerMotor motor = _motor; CharacterController cc = _riderCc; Leave(false); _alone = 0f; if (inTheAir) { Now = Does.GoesHome; _away = 0f; _cc.enabled = false; }
            if (motor != null) { motor.Warp(at, Quaternion.Euler(0f, transform.eulerAngles.y, 0f)); if (inTheAir) motor.Fling(speed, _s.jumpSteer, _s.jumpDrag); }
            Apart(cc); Playtest.PlayLog.Tell(inTheAir ? $"dragon: jumped off at {at.y:F0}" : "dragon: got off");
        }

        /// <summary>Gives the rider back to himself. <paramref name="warped"/>: something else has put him where he is.</summary>
        private void Leave(bool warped)
        {
            Transform rider = _rider; _rider = null; if (_input != null) { _input.Interact -= OnE; _input.Jump -= OnJump; } if (_shifter != null) _shifter.ShiftStarted -= OnShift; if (_motor != null) _motor.Warped -= OnWarp;
            if (rider != null)
            {
                Vector3 at = rider.position; Quaternion turn = rider.rotation;
                if (!Driving.Quitting && gameObject.activeInHierarchy) { rider.SetParent(_riderParent, true); rider.SetPositionAndRotation(at, warped ? turn : Quaternion.Euler(0f, turn.eulerAngles.y, 0f)); }
                if (_riderCc != null) { _riderCc.enabled = true; Apart(_riderCc); }
                foreach (Behaviour b in _parked) if (b != null) b.enabled = true;
                if (_pocketed != null && rider.TryGetComponent(out Carrier hands)) hands.TakeBack(_pocketed);
            }
            _parked.Clear(); _pocketed = null; if (_view != null) _view.SetChase(null); if (Driving.Vehicle == transform) Driving.Set(null);
            Now = Now == Does.Walks ? Does.Rests : Does.GoesHome; _away = 0f; _motor = null; _input = null; _riderCc = null; _shifter = null; _riderBody = null; _view = null;
        }
        private CharacterController _apart; private float _apartTill;

        /// <summary>For a moment the two pass through each other: he stands up inside it. (Switching a body off and on forgets it, so this comes last.)</summary>
        private void Apart(CharacterController cc) { if (cc == null || !cc.enabled || !_cc.enabled) return; Physics.IgnoreCollision(cc, _cc, true); _apart = cc; _apartTill = Time.time + 1.2f; }

        /// <summary>A free place to stand: beside it, behind it, else its back.</summary>
        private Vector3 Beside()
        {
            float wide = _cc.radius + 1f; Vector3 side = transform.right, ahead = transform.forward;
            foreach (Vector3 to in new[] { -side * wide, side * wide, -side * wide - ahead * 2f, side * wide - ahead * 2f, ahead * (wide + 2.6f), -ahead * (wide + 3f) })
            {
                Vector3 from = transform.position + to + Vector3.up * 3f; float best = 6f; bool any = false;
                int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, best, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!Mine(_hits[i].transform) && _hits[i].normal.y > 0.6f && _hits[i].distance < best) { best = _hits[i].distance; any = true; }
                if (!any) continue; Vector3 feet = from + Vector3.down * best; bool free = true;
                n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.4f, 0.3f, _near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!Mine(_near[i].transform) && !HitShapes.IsShape(_near[i])) free = false;
                if (free) return feet + Vector3.up * 0.05f;
            }
            return seat.position + Vector3.up * 0.4f;
        }

        private bool Mine(Transform t) => t.IsChildOf(transform) || _rider != null && t.IsChildOf(_rider);

        /// <summary>How high it is over whatever lies under it.</summary>
        private bool Under(out float high)
        {
            high = Down; Vector3 from = transform.position + Vector3.up * 1.5f; int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(_hits[i].transform)) high = Mathf.Min(high, _hits[i].distance - 1.5f);
            return high < Down;
        }

        // ---------- moving ----------

        private void OnJump() { if (Now == Does.Walks && _spring < 0f && Time.timeScale > 0f) Spring(); }

        /// <summary>It crouches and springs; the ground is let go a moment later.</summary>
        private void Spring() { _spring = Time.time + _s.springs; Move(TakeOff, 1f, 0.07f, 0.17f); }

        private void Up()
        {
            _spring = -1f; Now = Does.Flies; _air = 0f; _level = 0f; _rise = _s.climbs * lift * 0.9f; Say(_s.wings, 1f); Puff(1f); if (_view != null) _view.PunchFov(_s.kick, 0.5f);
            Playtest.PlayLog.Tell("dragon: takes off");
        }

        private void Touch()
        {
            float hard = Mathf.Clamp01(-_rise / _s.dives); bool off = Now == Does.Lands; Now = Does.Walks; _off = 0f; _rise = 0f; Say(_s.lands, _s.landsLoud * Mathf.Lerp(0.5f, 1f, hard)); Puff(0.7f + 0.5f * hard); if (_view != null) _view.Shake(_s.shake * (0.4f + hard), 0.22f);
            if (_speed < _s.walk) Move(Land, 1.25f, 0.1f, 0.42f); Playtest.PlayLog.Tell($"dragon: lands at {_speed:F0}"); if (off) GetOff(Beside(), Vector3.zero, false);
        }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (_apart != null && Time.time > _apartTill) { if (_apart.enabled && _cc.enabled) Physics.IgnoreCollision(_apart, _cc, false); _apart = null; }
            if (Now >= Does.Walks && Now <= Does.Lands && _rider == null) { Now = Now == Does.Walks ? Does.Rests : Does.GoesHome; _away = 0f; }   // the rider is gone (a scene closing)
            switch (Now)
            {
                case Does.Rests: Rest(dt); break;
                case Does.Walks: OnFeet(dt); break;
                case Does.GoesHome: Homewards(dt); break;
                default: InTheAir(dt); break;
            }
            Leaning(dt); Heard(dt); Trails();
        }

        private void Rest(float dt)
        {
            _speed = 0f; _rise = 0f; _turn = 0f; if (Quiet(Land)) Move(Idle, 1f, 0.3f);
            if ((transform.position - _home).sqrMagnitude < 4f) return;
            _alone += dt; if (_alone > _s.waits && (_last == null || (_last.position - transform.position).sqrMagnitude > _s.farther * _s.farther)) { Now = Does.GoesHome; _away = _air = 0f; Move(TakeOff, 1f, 0.1f); Say(_s.wings, 1f); Puff(1f); }
        }

        private void OnFeet(float dt)
        {
            Vector3 wish = _motor.Stick(_input.Move); float push = Mathf.Clamp01(wish.magnitude); bool springs = _spring >= 0f; if (springs && Time.time >= _spring) { Up(); return; }
            Turn(push > 0.1f && !springs ? wish : transform.forward, _s.turns, dt);
            float want = push > 0.1f ? push * (_input.Sprint ? _s.run : _s.walk) * pace * Mathf.Clamp(Vector3.Dot(transform.forward, wish.normalized), 0.25f, 1f) : 0f;
            _speed = Mathf.MoveTowards(_speed, want, _s.gathers * (want < _speed ? 1.5f : 1f) * dt); _rise = _cc.isGrounded ? -5f : _rise - _s.falls * dt; Go(dt);
            _off = _cc.isGrounded ? 0f : _off + dt; SwimWater water = SwimWater.At(transform.position);
            if (_off > _s.catchesItself && Now == Does.Walks && (!Under(out float drop) || drop > 1.6f) || water != null && transform.position.y < water.Surface + 0.1f) { Up(); return; }
            if (springs) return; if (_speed < 0.6f) { if (Quiet(Land)) Move(Idle, 1f, 0.25f); return; }
            bool fast = _speed > Mathf.Lerp(_s.walk, _s.run, _said == Run ? 0.25f : 0.4f); Move(fast ? Run : Walk, _speed / ((fast ? runs : walks) * size), 0.2f);
        }

        private void InTheAir(float dt)
        {
            _air += dt; bool lands = Now == Does.Lands; Vector3 wish = lands ? Vector3.zero : _motor.Stick(_input.Move); float push = Mathf.Clamp01(wish.magnitude); bool fast = !lands && _input.Sprint;
            bool up = !lands && (_input.JumpHeld || _air < _s.risesFirst), down = lands || (_input.CrouchHeld || _input.AimHeld) && !up; float dive = Mathf.Clamp01(-_rise / _s.dives), to = up ? _s.climbs * lift : lands ? -9f : down ? -_s.dives : 0f;
            float room = _s.ceiling - transform.position.y; if (to > 0f || _rise > 0f) to = Mathf.Min(to, room * 2f);
            _rise = Mathf.MoveTowards(_rise, to, _s.liftGathers * dt); if (_rise > room * 3f) _rise = Mathf.Max(0f, room * 3f);
            Turn(push > 0.1f ? wish : transform.forward, Mathf.Lerp(_s.turnsAir, _s.turnsFast, Mathf.InverseLerp(_s.cruise * 0.6f, _s.fast, _speed)) * nimble, dt);
            float want = push > 0.1f ? push * (fast ? _s.fast : _s.cruise) * pace * (1f + _s.diveSpeed * dive) * Mathf.Clamp(Vector3.Dot(transform.forward, wish.normalized), 0.3f, 1f) : 0f;
            _speed = Mathf.MoveTowards(_speed, want, (want > _speed ? _s.gathersAir : _s.slowsAir) * dt); float was = _rise; CollisionFlags hit = Go(dt);
            SwimWater water = SwimWater.At(transform.position); if (water != null && transform.position.y < water.Surface + _s.overWater) { _cc.Move(Vector3.up * (water.Surface + _s.overWater - transform.position.y)); if (_rise < 0f) _rise = 0f; Skims(water, dt); }
            if ((hit & CollisionFlags.Below) != 0 && was <= 0f && _air > 0.45f) { _rise = was; Touch(); return; }
            if ((hit & CollisionFlags.Above) != 0) _rise = Mathf.Min(_rise, 0f);
            Wings(dt, _s.cruise);
        }

        /// <summary>Which of its moves it flies with: it hovers when slow, dives, beats its wings to climb, and on the level beats them a while and then sails.</summary>
        private void Wings(float dt, float cruise)
        {
            if (_air < 0.62f && _said == TakeOff) return; bool slow = _speed < cruise * (_said == Hover ? 0.42f : 0.3f), climbs = _rise > 2.5f;
            if (_rise < -_s.dives * (_said == Dive ? 0.35f : 0.5f)) { Move(Dive, 1f, 0.28f); _level = 0f; return; }
            if (slow) { Move(Hover, 1f + 0.35f * Mathf.Clamp(_rise / _s.climbs, -0.4f, 1f), 0.3f); _level = 0f; return; }
            if (climbs) _level = 0f; else _level += dt; _sails = !climbs && (_rise < -2f || Mathf.Repeat(_level, _s.beats + _s.sails) > _s.beats);
            Move(_sails ? Glide : Fly, _sails ? 1f : 1f + 0.35f * Mathf.Clamp01(_rise / _s.climbs) + 0.15f * Mathf.InverseLerp(cruise, _s.fast, _speed), 0.35f);
        }

        /// <summary>By itself, over everything and through nothing that is looked at closely: up, straight there, down.</summary>
        private void Homewards(float dt)
        {
            _air += dt; _away += dt; if (_cc.enabled) _cc.enabled = false; Vector3 to = _home - transform.position; float far = new Vector2(to.x, to.z).magnitude;
            if (_away > 12f && !Seen() || far > 260f && !Seen()) { transform.SetPositionAndRotation(_home, _homeTurn); Home(); return; }
            float want = _home.y + Mathf.Clamp((far - 6f) * 0.8f, 0f, _s.homeHeight); _rise = Mathf.MoveTowards(_rise, Mathf.Clamp((want - transform.position.y) * 1.3f, -_s.dives * 0.6f, _s.climbs), _s.liftGathers * dt);
            if (far < 6f) { transform.position = Vector3.MoveTowards(transform.position, _home, 7f * dt); Quaternion was = transform.rotation; transform.rotation = Quaternion.RotateTowards(was, _homeTurn, 120f * dt); _speed = 3f; _turn = 0f; if ((transform.position - _home).sqrMagnitude < 0.01f && Quaternion.Angle(transform.rotation, _homeTurn) < 1f) { Home(); Move(Land, 1.2f, 0.12f, 0.45f); Say(_s.lands, _s.landsLoud * 0.6f); Puff(0.7f); return; } }
            else { Turn(new Vector3(to.x, 0f, to.z), _s.turnsAir, dt); _speed = Mathf.MoveTowards(_speed, Mathf.Clamp(far * 0.9f, 8f, _s.homeSpeed) * Mathf.Clamp(Vector3.Dot(transform.forward, to.normalized), 0.35f, 1f), _s.gathersAir * dt); transform.position += (transform.forward * _speed + Vector3.up * _rise) * dt; }
            Wings(dt, _s.homeSpeed * 0.8f);
        }

        private void Home() { Now = Does.Rests; _cc.enabled = true; _speed = _rise = _turn = 0f; _alone = 0f; Move(Idle, 1f, 0.2f); }
        private bool Seen() { foreach (Renderer r in GetComponentsInChildren<Renderer>()) if (r.isVisible) return true; return false; }

        private void Turn(Vector3 to, float most, float dt)
        {
            to.y = 0f; if (to.sqrMagnitude < 1e-6f) { _turn = Mathf.MoveTowards(_turn, 0f, 600f * dt); return; }
            float off = Vector3.SignedAngle(transform.forward, to, Vector3.up), want = Mathf.Clamp(off * 5f, -most, most); _turn = Mathf.MoveTowards(_turn, want, most * 5f * dt);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + _turn * dt, 0f);
        }

        private CollisionFlags Go(float dt)
        {
            Vector3 was = transform.position; CollisionFlags hit = _cc.Move((transform.forward * _speed + Vector3.up * _rise) * dt);
            if ((hit & CollisionFlags.Sides) != 0) { Vector3 went = transform.position - was; went.y = 0f; _speed = Mathf.Min(_speed, went.magnitude / dt + 4f); }
            return hit;
        }

        // ---------- what is seen and heard ----------

        private void Move(int state, float pace, float blend, float from = 0f)
        {
            if (body == null || !body.isActiveAndEnabled) return; body.SetFloat(Pace, Mathf.Clamp(pace, 0.2f, 2.2f)); if (_said == state) return;
            _said = state; _phase = 0f; body.CrossFadeInFixedTime(state, blend, 0, from);
        }

        /// <summary>A move that is played once is over, or another one is on.</summary>
        private bool Quiet(int once) { if (_said != once || body == null) return true; AnimatorStateInfo a = body.IsInTransition(0) ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0); return a.shortNameHash == once && a.normalizedTime > 0.94f; }

        private void Leaning(float dt)
        {
            if (leans == null) return; bool air = Now == Does.Flies || Now == Does.Lands || Now == Does.GoesHome; float fast = Mathf.Clamp01(_speed / _s.cruise);
            float roll = air ? -Mathf.Clamp(_turn / _s.turnsAir, -1f, 1f) * _s.bank * fast : -Mathf.Clamp(_turn / _s.turns, -1f, 1f) * 7f * Mathf.Clamp01(_speed / _s.run);
            float pitch = !air ? 0f : _rise < 0f ? _s.noseDown * Mathf.Clamp01(-_rise / _s.dives) : -_s.noseUp * Mathf.Clamp01(_rise / _s.climbs) * (0.35f + 0.65f * fast);
            if (!air) { Slope(); pitch += _slope.x; roll += _slope.y; } else { _slope = Vector2.zero; _slopeAt = 0f; } _feet = Mathf.MoveTowards(_feet, air ? 0f : 1f, dt * 3f);
            _lean = Quaternion.Slerp(_lean, Quaternion.Euler(pitch, 0f, roll), 1f - Mathf.Exp(-_s.eases * dt)); _bob = Mathf.MoveTowards(_bob, air && fast < 0.4f ? 1f : 0f, dt);
            leans.localRotation = _lean; leans.localPosition = Vector3.Lerp(_leansAt, _lean * _leansAt, _feet) + Vector3.up * (Mathf.Sin(Time.time * 1.9f) * 0.22f * _bob);   // in the air it turns about its belly, on the ground about where it stands
        }

        private Vector2 _slope; private float _slopeAt, _feet = 1f; private Vector3 _slopeFor;
        /// <summary>On a slope it stands as the ground does: how much its nose goes down, how much its left side. Measured where its four feet stand, a few times a second and only while it moves.</summary>
        private void Slope()
        {
            if (Time.time < _slopeAt || (transform.position - _slopeFor).sqrMagnitude < 0.01f && _slopeAt > 0f) return; _slopeAt = Time.time + 0.08f; _slopeFor = transform.position;
            float far = _s.feetApart.y * size, wide = _s.feetApart.x * size; Vector3 ahead = transform.forward * far, right = transform.right * wide; float fl = Level(ahead - right), fr = Level(ahead + right), bl = Level(-ahead - right), br = Level(-ahead + right);
            Vector2 to = new Vector2(Mathf.Atan2(bl + br - fl - fr, far * 4f), Mathf.Atan2(fr + br - fl - bl, wide * 4f)) * Mathf.Rad2Deg; _slope = new Vector2(Mathf.Clamp(to.x, -_s.slopes, _s.slopes), Mathf.Clamp(to.y, -_s.slopes * 0.6f, _s.slopes * 0.6f));
        }

        /// <summary>The ground there against where it stands; level where there is none, or where it is a stone, a step or an edge and no slope.</summary>
        private float Level(Vector3 to)
        {
            const float Up = 1.6f; float best = 3.6f; Vector3 from = transform.position + to + Vector3.up * Up; int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, best, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); bool any = false;
            for (int i = 0; i < n; i++) if (!Mine(_hits[i].transform) && _hits[i].distance < best && _hits[i].normal.y > 0.5f) { best = _hits[i].distance; any = true; }
            float high = Up - best; return any && Mathf.Abs(high) < 0.75f ? high : 0f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime, look = 0f;
            if (Now == Does.Rests) { if (_last == null) FindSomebody(); if (_last != null) { Vector3 to = _last.position - transform.position; to.y = 0f; float a = Vector3.SignedAngle(transform.forward, to, Vector3.up); if (to.sqrMagnitude < _s.notices * _s.notices && Mathf.Abs(a) < 130f) look = Mathf.Clamp(a, -_s.looks, _s.looks); } }
            else look = Mathf.Clamp(_turn / _s.turnsAir, -1f, 1f) * _s.looks * 0.6f;
            _look = Mathf.Lerp(_look, look, 1f - Mathf.Exp(-4f * dt)); Vector3 up = leans != null ? leans.up : Vector3.up;
            if (Mathf.Abs(_look) > 0.2f) { foreach (Transform n in neck) if (n != null) n.rotation = Quaternion.AngleAxis(_look / neck.Length, up) * n.rotation; if (Now != Does.Rests) foreach (Transform t in tail) if (t != null) t.rotation = Quaternion.AngleAxis(-_look * 0.7f / tail.Length, up) * t.rotation; }
            if (!Occupied || seat == null) return;
            float quick = Mathf.Clamp01(_speed / _s.fast), dive = Mathf.Clamp01(-_rise / _s.dives); Quaternion face = Quaternion.Slerp(Quaternion.Euler(0f, transform.eulerAngles.y, 0f), seat.rotation * _seatTurn, 0.85f);
            Vector3 at = seat.position + face * _s.hips, hold = grip != null ? grip.position : at + face * _s.grip, out_ = face * Vector3.right * _s.handsApart; _pose.Astride(_rider, _riderBody, at, face, Mathf.Lerp(Mathf.Lerp(_s.leanSlow, _s.leanFast, quick), _s.leanDive, dive), _s.headUp, hold - out_, hold + out_);
        }

        private float _seeks;
        private void FindSomebody() { if (Time.time < _seeks) return; _seeks = Time.time + 2f; GameObject p = GameObject.Find("Player"); if (p != null) _last = p.transform; }

        /// <summary>A foot comes down: a soft thud, and running a little dust.</summary>
        private void Treads()
        {
            if (body == null || Now != Does.Walks || _said != Walk && _said != Run) return; AnimatorStateInfo a = body.IsInTransition(0) ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0); if (a.shortNameHash != _said) return;
            bool fast = _said == Run; float was = _phase, now = Mathf.Repeat(a.normalizedTime, 1f); _phase = now;
            foreach (float at in fast ? treadsRun : treadsWalk) { if (now >= was ? at <= was || at > now : at <= was && at > now) continue; Say(_s.steps, _s.stepsLoud * (fast ? 1f : 0.55f)); if (fast) Puff(_s.stepDust); }
        }

        private void Heard(float dt)
        {
            Treads();
            if (body != null && (_said == Fly || _said == Hover)) { AnimatorStateInfo a = body.IsInTransition(0) ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0); if (a.shortNameHash == _said) { float p = Mathf.Repeat(a.normalizedTime, 1f); if (p < _phase - 0.5f) Say(_s.wings, _said == Hover ? 0.7f : 0.85f); _phase = p; } }
            float want = Occupied && Now != Does.Walks ? _s.windLoud * Mathf.Clamp01((ChaseVelocity.magnitude - 6f) / _s.fast) : 0f; if (_wind == null) { if (want <= 0f || _s.wind == null) return; _wind = gameObject.AddComponent<AudioSource>(); _wind.clip = _s.wind; _wind.loop = true; _wind.playOnAwake = false; _wind.spatialBlend = 0f; _wind.volume = 0f; _wind.Play(); }
            _wind.volume = Mathf.MoveTowards(_wind.volume, want, dt * 0.9f); _wind.pitch = 0.85f + 0.4f * Mathf.Clamp01(_speed / _s.fast); if (_wind.volume <= 0f && want <= 0f) { if (_wind.isPlaying) _wind.Stop(); } else if (!_wind.isPlaying) _wind.Play();
        }

        private void Say(AudioClip[] any, float share)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_sound == null) { _sound = gameObject.AddComponent<AudioSource>(); _sound.playOnAwake = false; _sound.spatialBlend = 0.85f; _sound.rolloffMode = AudioRolloffMode.Linear; _sound.minDistance = 14f; _sound.maxDistance = 110f; Earshot.Fit(_sound); }
            _sound.pitch = Random.Range(0.92f, 1.08f); _sound.PlayOneShot(c, any == _s.wings ? _s.wingsLoud * share : share);
        }

        private void Puff(float share) => MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * 0.1f, _s.dustSize * size * share);

        private float _spray;
        /// <summary>Low over the water its wings throw it up.</summary>
        private void Skims(SwimWater water, float dt)
        {
            _spray -= dt; if (_spray > 0f || _speed < 6f) return; _spray = 0.16f; SwimSettings w = SwimSettings.Load(); Vector3 at = transform.position - transform.forward * 1.5f; at.y = water.Surface + 0.05f;
            MiniGameBursts.Play(w.splash, at, w.splashSize * 0.8f);
        }

        private void Trails()
        {
            if (_s.trail == null || tips.Length == 0) return; float share = Occupied && Now != Does.Walks ? Mathf.InverseLerp(_s.cruise * 0.8f, _s.fast, ChaseVelocity.magnitude) : 0f; if (_trails.Length == 0) { if (share <= 0f) return; MakeTrails(); }
            foreach (TrailRenderer t in _trails) { if (t == null) continue; t.emitting = share > 0.02f; t.startColor = new Color(1f, 1f, 1f, _s.trailAlpha * share); }
        }

        private void MakeTrails()
        {
            _trails = new TrailRenderer[tips.Length];
            for (int i = 0; i < tips.Length; i++)
            {
                if (tips[i] == null) continue; var g = new GameObject("Trail"); g.transform.SetParent(tips[i], false); TrailRenderer t = g.AddComponent<TrailRenderer>(); t.sharedMaterial = _s.trail; t.time = _s.trailSeconds; t.widthMultiplier = _s.trailWidth; t.minVertexDistance = 0.3f;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)); t.alignment = LineAlignment.View; t.numCapVertices = 2; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows = false; t.emitting = false; t.startColor = t.endColor = new Color(1f, 1f, 1f, 0f); _trails[i] = t;
            }
        }
    }
}
