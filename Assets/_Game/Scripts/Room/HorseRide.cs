using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A horse to ride, for toys. E gets on and off. The stick takes it where the view looks at a trot, Sprint gallops, Jump jumps (a fence, a ditch).
    /// It stays where it is left; the reset key (F9 in the lab) takes it home. The rider is parked as a dragon's is and sits on the horse's own back
    /// (RiderPose), his hands where the reins are held. Numbers, looks and sounds: Resources/HorseSettings.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(40)]   // its LateUpdate poses the rider after the body's own poses
    public sealed class HorseRide : MonoBehaviour, IInteractable, IChaseTarget, IChaseFrame, IResettable
    {
        private static readonly int Idle = Animator.StringToHash("Idle"), Eat = Animator.StringToHash("Eat"), Walk = Animator.StringToHash("Walk"), Trot = Animator.StringToHash("Trot"), Gallop = Animator.StringToHash("Gallop"), Leap = Animator.StringToHash("Jump"),
            Pace = Animator.StringToHash("Pace"), Share = Animator.StringToHash("Share");

        [SerializeField, Tooltip("Resources/HorseSettings if empty.")] private HorseSettings settings;
        [SerializeField] private Animator body;
        [SerializeField, Tooltip("Leans into bends and follows slopes; the model hangs under it.")] private Transform leans;
        [SerializeField, Tooltip("The bone the rider sits on, and the one the reins are held at.")] private Transform seat, reins;
        [SerializeField] private string title = "the horse";
        [SerializeField, Min(0.1f), Tooltip("How big its model is drawn; how fast it is against the settings.")] private float size = 1f, pace = 1f;

        private HorseSettings _s; private CharacterController _cc; private readonly RiderPose _pose = new RiderPose(); private readonly List<Behaviour> _parked = new List<Behaviour>();
        private Transform _rider, _riderParent; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _riderCc, _apart; private Shifter _shifter; private Animator _riderBody; private ShoulderCamera _view; private Carryable _pocketed;
        private Vector3 _home; private Quaternion _homeTurn, _lean = Quaternion.identity; private Vector2 _slope;
        private float _speed, _rise, _turn, _since, _apartTill, _pressed = -10f, _ground = -10f, _phase, _off, _crouch, _nextIdle, _slopeAt; private int _said; private bool _leaps, _wasFast; private AudioSource _sound;
        private readonly RaycastHit[] _hits = new RaycastHit[12]; private readonly Collider[] _near = new Collider[12];

        public bool Occupied => _rider != null;
        public Vector3 ChaseVelocity => transform.forward * _speed + Vector3.up * _rise;
        public float ChaseTopSpeed => _s != null ? _s.gallop * pace : 1f;
        public bool ChaseGrounded => true;
        public Vector3 ChaseCentre => _s.viewAt * size;
        public float ChaseLength => _s.viewLength * size;
        public float ChaseHeight => _s.viewHeight * size;

        /// <summary>For the maker of the prefab.</summary>
        internal void Fit(Animator moves, Transform leaner, Transform back, Transform rein, string name, float big) { body = moves; leans = leaner; seat = back; reins = rein; title = name; size = big; }

        private void Awake() { _s = settings != null ? settings : HorseSettings.Load(); _cc = GetComponent<CharacterController>(); _home = transform.position; _homeTurn = transform.rotation; _nextIdle = Time.time + Random.Range(3f, 9f); if (_s == null) { Debug.LogWarning("HorseRide: no Resources/HorseSettings.", this); enabled = false; } }
        private void OnDisable() { if (Occupied) Leave(); }

        public void ResetState()
        {
            if (Occupied) GetOff(); bool on = _cc.enabled; _cc.enabled = false; transform.SetPositionAndRotation(_home, _homeTurn); _cc.enabled = on; _speed = _rise = _turn = 0f; _leaps = false;
        }

        // ---------- on and off ----------

        private string Ride => "Ride " + title;

        public string PromptFor(Interactor who)
        {
            if (!isActiveAndEnabled || Occupied || who == null || GameMode.Current != GameMode.Mode.Play || Driving.Vehicle != null) return null;
            if (who.Shifter != null && who.Shifter.Size != ShiftSize.Toy) return "Shift to toy size to ride";
            return who.TryGetComponent(out Carrier hands) && !hands.CanPocket ? "Put down what you're carrying first" : Ride;
        }

        public void Interact(Interactor who)
        {
            string say = PromptFor(who); if (say == null) return;
            if (say != Ride) { GameEvents.RaiseUseRefused(who, say); Toasts.ShowFor(who, say, ToastKind.Refused); return; }
            if (who.Shifter != null && who.Shifter.Shifting || !who.TryGetComponent(out _motor) || !who.TryGetComponent(out _input)) return;
            _pocketed = who.TryGetComponent(out Carrier hands) ? hands.Pocket() : null;
            _rider = who.transform; _riderParent = _rider.parent; who.TryGetComponent(out _riderCc); _shifter = who.Shifter;
            _riderBody = who.TryGetComponent(out PlayerBody worn) && worn.Animator != null ? worn.Animator : who.GetComponentInChildren<Animator>();
            _parked.Clear(); Park(_motor); Park(who); Park(hands); Park(who.GetComponent<WeaponHolder>()); Park(who.GetComponent<BodyFade>());
            if (_riderCc != null) _riderCc.enabled = false; _rider.SetParent(transform, true); Still(_riderBody);
            _input.Interact += OnE; _input.Jump += OnJump; if (_shifter != null) _shifter.ShiftStarted += OnShift; _motor.Warped += OnWarp;
            _view = PlayerSlot.RigFor(_input); if (_view != null) _view.SetChase(transform); Driving.Set(transform); _since = Time.time; _pressed = -10f;
            Toasts.OnceFor(who, "horse", "<b>Sprint</b> gallops, <b>Jump</b> jumps, <b>E</b> gets off.", ToastKind.Tip, "Riding a horse"); Playtest.PlayLog.Tell("horse: " + title + " ridden");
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

        private void OnE() { if (Occupied && Time.time - _since > 0.3f && Time.timeScale > 0f) GetOff(); }
        private void OnJump() { if (Time.timeScale > 0f) _pressed = Time.time; }
        private void OnShift(ShiftSize to) { if (Occupied) GetOff(); }
        private void OnWarp(Vector3 at, Quaternion turn) { if (Occupied) Leave(); }

        private void GetOff()
        {
            PlayerMotor motor = _motor; CharacterController cc = _riderCc; Vector3 at = Beside(); Leave();
            if (motor != null) motor.Warp(at, Quaternion.Euler(0f, transform.eulerAngles.y, 0f)); Apart(cc); Playtest.PlayLog.Tell("horse: got off");
        }

        /// <summary>Gives the rider back to himself.</summary>
        private void Leave()
        {
            Transform rider = _rider; _rider = null; if (_input != null) { _input.Interact -= OnE; _input.Jump -= OnJump; } if (_shifter != null) _shifter.ShiftStarted -= OnShift; if (_motor != null) _motor.Warped -= OnWarp;
            if (rider != null)
            {
                Vector3 at = rider.position; Quaternion turn = Quaternion.Euler(0f, rider.eulerAngles.y, 0f);
                if (!Driving.Quitting && gameObject.activeInHierarchy) { rider.SetParent(_riderParent, true); rider.SetPositionAndRotation(at, turn); }
                if (_riderCc != null) { _riderCc.enabled = true; Apart(_riderCc); }
                foreach (Behaviour b in _parked) if (b != null) b.enabled = true;
                if (_pocketed != null && rider.TryGetComponent(out Carrier hands)) hands.TakeBack(_pocketed);
            }
            _parked.Clear(); _pocketed = null; if (_view != null) _view.SetChase(null); if (Driving.Vehicle == transform) Driving.Set(null);
            _motor = null; _input = null; _riderCc = null; _shifter = null; _riderBody = null; _view = null;
        }

        /// <summary>For a moment the two pass through each other: he stands up inside it.</summary>
        private void Apart(CharacterController cc) { if (cc == null || !cc.enabled || !_cc.enabled) return; Physics.IgnoreCollision(cc, _cc, true); _apart = cc; _apartTill = Time.time + 1.2f; }
        private bool Mine(Transform t) => t.IsChildOf(transform) || _rider != null && t.IsChildOf(_rider);

        /// <summary>A free place to stand: beside it, behind it, else its back.</summary>
        private Vector3 Beside()
        {
            float wide = _cc.radius + 0.7f; Vector3 side = transform.right, ahead = transform.forward;
            foreach (Vector3 to in new[] { -side * wide, side * wide, -side * wide - ahead * 1.5f, side * wide - ahead * 1.5f, -ahead * 2.6f, ahead * 2.6f })
            {
                Vector3 from = transform.position + to + Vector3.up * 2.4f; float best = 6f; bool any = false; int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, best, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!Mine(_hits[i].transform) && _hits[i].normal.y > 0.6f && _hits[i].distance < best) { best = _hits[i].distance; any = true; }
                if (!any) continue; Vector3 feet = from + Vector3.down * best; bool free = true; n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.4f, 0.3f, _near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (!Mine(_near[i].transform) && !HitShapes.IsShape(_near[i])) free = false;
                if (free) return feet + Vector3.up * 0.05f;
            }
            return seat.position + Vector3.up * 0.4f;
        }

        // ---------- moving ----------

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (_apart != null && Time.time > _apartTill) { if (_apart.enabled && _cc.enabled) Physics.IgnoreCollision(_apart, _cc, false); _apart = null; }
            Vector3 wish = Occupied ? _motor.Stick(_input.Move) : Vector3.zero; float push = Mathf.Clamp01(wish.magnitude); bool fast = Occupied && _input.Sprint && push > 0.1f, down = _cc.isGrounded;
            if (down) _ground = Time.time;
            Turn(push > 0.1f ? wish : transform.forward, Mathf.Lerp(_s.turns, _s.turnsFast, Mathf.InverseLerp(_s.trot * 0.6f, _s.gallop, _speed / pace)) * (down ? 1f : 0.35f), dt);
            float want = push > 0.1f ? push * (fast ? _s.gallop : _s.trot) * pace * Mathf.Clamp(Vector3.Dot(transform.forward, wish.normalized), 0.2f, 1f) : 0f;
            if (down) _speed = Mathf.MoveTowards(_speed, want, (want < _speed ? _s.slows : _s.gathers) * dt);   // in the air it keeps what it has
            if (down && _rise <= 0f) { if (_leaps || _off > 0.25f) Land(); _rise = -5f; } else _rise = Mathf.Max(-60f, _rise - _s.falls * dt);
            _off = down ? 0f : _off + dt;
            if (Occupied && !_leaps && Time.time - _pressed <= _s.early && Time.time - _ground <= _s.late) Jump();
            Go(dt); if (fast && !_wasFast && down && _view != null) _view.PunchFov(_s.gallopView, 0.5f); _wasFast = fast; Shows(dt); Leaning(dt);
        }

        private void Jump()
        {
            _pressed = -10f; _ground = -10f; _leaps = true; _rise = Mathf.Sqrt(2f * _s.falls * _s.jumps); Say(_s.jumpsOff, _s.jumpsLoud, 1f); Puff(1.6f); Playtest.PlayLog.Tell($"horse: jumps at {_speed:F0}");
        }

        private void Land()
        {
            float hard = Mathf.Clamp01(-_rise / 20f); _leaps = false; Say(_s.lands, _s.landsLoud * Mathf.Lerp(0.5f, 1f, hard), 1.1f); Puff(1.2f + hard); if (Occupied && _view != null) _view.Shake(_s.landShake * (0.4f + hard), 0.2f);
        }

        private void Turn(Vector3 to, float most, float dt)
        {
            to.y = 0f; float off = to.sqrMagnitude > 1e-6f ? Vector3.SignedAngle(transform.forward, to, Vector3.up) : 0f; _turn = Mathf.MoveTowards(_turn, Mathf.Clamp(off * 6f, -most, most), most * 6f * dt);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + _turn * dt, 0f);
        }

        private void Go(float dt)
        {
            Vector3 was = transform.position; CollisionFlags hit = _cc.Move((transform.forward * _speed + Vector3.up * _rise) * dt);
            if ((hit & CollisionFlags.Sides) != 0) { Vector3 went = transform.position - was; went.y = 0f; _speed = Mathf.Min(_speed, went.magnitude / dt + 2f); }
            if ((hit & CollisionFlags.Above) != 0) _rise = Mathf.Min(_rise, 0f);
        }

        // ---------- what is seen and heard ----------

        private void Shows(float dt)
        {
            if (body == null || !body.isActiveAndEnabled) return;
            if (_leaps || _off > 0.2f)
            {
                float top = Mathf.Sqrt(2f * _s.falls * _s.jumps), k = Mathf.Clamp(_rise / top, -1f, 1f); body.SetFloat(Share, k >= 0f ? Mathf.Lerp(_s.clipTop, _s.clipOff, k) : Mathf.Lerp(_s.clipTop, _s.clipDown, -k)); Play(Leap, 0.08f); return;
            }
            float v = _speed / pace;
            if (v < 0.4f)
            {
                body.SetFloat(Pace, 1f); if (Occupied) { Play(Idle, 0.25f); return; }
                if (Time.time > _nextIdle) { bool eats = _said != Eat; Play(eats ? Eat : Idle, 0.4f); _nextIdle = Time.time + (eats ? Random.Range(4f, 8f) : Random.Range(5f, 12f)); } else if (_said != Eat) Play(Idle, 0.25f);
                return;
            }
            int now = v < _s.walksTo ? Walk : v < _s.trotsTo - (_said == Gallop ? 1.2f : 0f) ? Trot : Gallop; float made = now == Walk ? _s.walkClip : now == Trot ? _s.trotClip : _s.gallopClip;
            body.SetFloat(Pace, Mathf.Clamp(_speed / (made * size), 0.3f, 2.8f)); Play(now, 0.18f); Treads(now == Walk ? _s.treadsWalk : now == Trot ? _s.treadsTrot : _s.treadsGallop, now == Gallop);
        }

        private void Play(int state, float blend) { if (_said == state) return; _said = state; _phase = 0f; body.CrossFadeInFixedTime(state, blend, 0); }

        private void Treads(float[] on, bool fast)
        {
            AnimatorStateInfo a = body.IsInTransition(0) ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0); if (a.shortNameHash != _said) return; float was = _phase, now = Mathf.Repeat(a.normalizedTime, 1f); _phase = now;
            foreach (float at in on) { if (now >= was ? at <= was || at > now : at <= was && at > now) continue; Say(_s.hooves, _s.hoovesLoud * (fast ? 1f : 0.7f), _s.hoovesPitch); if (fast) Puff(0.6f); }
        }

        private void Leaning(float dt)
        {
            if (leans == null) return; bool air = _leaps || _off > 0.2f; if (Time.time >= _slopeAt) { _slopeAt = Time.time + 0.06f; _slope = air ? Vector2.zero : new Vector2(Mathf.Clamp(Mathf.Atan2(Level(-0.9f) - Level(0.9f), 1.8f * size) * Mathf.Rad2Deg, -_s.slopes, _s.slopes), 0f); }
            float roll = -Mathf.Clamp(_turn / _s.turnsFast, -1f, 1f) * _s.bank * Mathf.Clamp01(_speed / _s.gallop); _lean = Quaternion.Slerp(_lean, Quaternion.Euler(_slope.x, 0f, roll), 1f - Mathf.Exp(-9f * dt)); leans.localRotation = _lean;
        }

        /// <summary>The ground so far ahead of its middle, against where it stands; level where there is none, or a step.</summary>
        private float Level(float ahead)
        {
            Vector3 from = transform.position + transform.forward * (ahead * size) + Vector3.up * 1.2f; float best = 2.6f; bool any = false; int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, best, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(_hits[i].transform) && _hits[i].normal.y > 0.5f && _hits[i].distance < best) { best = _hits[i].distance; any = true; }
            float high = 1.2f - best; return any && Mathf.Abs(high) < 0.8f ? high : 0f;
        }

        private void LateUpdate()
        {
            if (!Occupied || seat == null) return; float quick = Mathf.InverseLerp(_s.trot, _s.gallop, _speed / pace); bool air = _leaps || _off > 0.2f; _crouch = Mathf.MoveTowards(_crouch, air ? 1f : 0f, Time.deltaTime * 6f);
            Quaternion face = (leans != null ? leans.rotation : transform.rotation); Vector3 at = seat.position + face * ((_s.hips + Vector3.up * (_s.standsUp * Mathf.Max(quick, _crouch))) * size);
            Vector3 hold = reins != null ? reins.position + face * (_s.grip * size) : at + face * new Vector3(0f, 0.2f, 0.5f), apart = face * Vector3.right * _s.handsApart;
            _pose.Astride(_rider, _riderBody, at, face, Mathf.Lerp(Mathf.Lerp(_s.leanSlow, _s.leanFast, quick), _s.leanJump, _crouch), _s.headUp, hold - apart, hold + apart);
        }

        private void Say(AudioClip[] any, float loud, float pitch)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_sound == null) { _sound = gameObject.AddComponent<AudioSource>(); _sound.playOnAwake = false; _sound.spatialBlend = 0.8f; _sound.rolloffMode = AudioRolloffMode.Linear; _sound.minDistance = 12f; _sound.maxDistance = 80f; Earshot.Fit(_sound); }
            _sound.pitch = pitch * Random.Range(0.93f, 1.07f); _sound.PlayOneShot(c, loud);
        }

        private void Puff(float share) => MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * 0.1f, _s.dustSize * size * share);
    }
}
