using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Jumps that feed on each other (D-0618, his "aim for mario odyssey like movement"). Triple jump: three jumps in rhythm while running, each higher,
    /// the third with a flip. Long jump: Crouch, then Jump, at a sprint: low, far and fast. Kept speed: whatever lands faster than a sprint (a long jump,
    /// a wall kick, a rail's end) keeps that for a moment, and a jump or a roll in that moment carries it on; otherwise it wears off to the sprint.
    /// D-0631: a backflip (Crouch held, standing, then Jump) and a side flip (running, turn right round, then Jump). The motor asks before each jump off the ground (TakeOff) and lets the walk hold the extra speed (Momentum). Numbers: Resources/Acrobat.
    /// </summary>
    [DefaultExecutionOrder(-11)]   // after the stance (-20), before the moves (-10): a roll left here is over before they give the motor its orders
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class Acrobat : MonoBehaviour
    {
        private const float Settle = 0.25f;   // seconds the body gets to reach a speed it has just been given
        private const float Blink = 0.1f;     // off the ground for less than this (a step, a slope) is no landing

        private AcrobatSettings _s; private PlayerMotor _motor; private PlayerInput _input; private PlayerMoves _moves; private PlayerStance _stance; private PlayerAntics _antics; private Shifter _shifter;
        private PlayerBody _body; private PlayerAnimation _animation; private AudioSource _ear;
        private float _landedAt = -10f, _setAt = -10f, _pressedAt = -10f, _air, _lean; private int _count; private bool _long;
        private float _turnedAt = -10f, _ranAt = -10f, _flip = 1f; private float _flipYaw, _flipSide; private Vector3 _turnTo, _ran, _flipWay; private WeaponHolder _holder;

        /// <summary>Which jump of the three the last one was (0: none).</summary>
        public int Count => _count;
        /// <summary>Going over in a flip now; and from a backflip on until he is down again: he goes the way his back points (FlatBody keeps him facing as he was).</summary>
        public bool Flipping => _flip < 1f;
        public bool Backwards { get; private set; }
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private float Own => _motor.PlanarVelocity.magnitude / Scale;
        private bool May => _s != null && _motor.isActiveAndEnabled && GameMode.OnFoot && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = AcrobatSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>();
            TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _antics); TryGetComponent(out _shifter); TryGetComponent(out _body); TryGetComponent(out _animation); TryGetComponent(out _holder);
        }

        private void OnEnable() { _motor.TakeOff = OnTakeOff; _motor.Landed += OnLanded; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; _input.Jump += OnJump; }
        private void OnDisable() { if (_motor.TakeOff == (System.Func<bool>)OnTakeOff) _motor.TakeOff = null; _motor.Landed -= OnLanded; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; _input.Jump -= OnJump; Forget(); }
        private void OnJump() { if (_moves != null && _moves.Rolling) _pressedAt = Time.time; }
        private void OnWarped(Vector3 at, Quaternion turn) { Forget(); _flip = 1f; _turnedAt = _ranAt = -10f; }
        /// <summary>The body stands up out of a long jump's lean (a spin has it now, D-0631).</summary>
        internal void Upright() => _long = false;
        private void OnKnocked(Vector3 way) => Forget();

        /// <summary>Nothing kept, nothing counted: the walk is its plain self.</summary>
        private void Forget() { _motor.Momentum = 0f; _count = 0; _long = Backwards = false; if (_moves != null) _moves.KeepsSpeed = false; if (_stance != null) _stance.SlowsAfter = 0f; }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (!May) { Forget(); return; }
            float own = Own, sprint = _motor.SprintSpeed; bool rolls = _moves != null && _moves.Rolling;
            if (_moves != null) _moves.KeepsSpeed = own > sprint + 0.3f || _motor.Momentum > 0f;   // said before the landing: the roll out of it asks at once
            if (_stance != null) _stance.SlowsAfter = _s.longJump && own >= _s.longFrom || _stance.Crouched && _stance.SlowsAfter > 0f ? _s.longWindow : 0f;
            if (_motor.Grounded) _air = 0f; else _air += dt;
            if (Backwards && (_motor.Pull.HasValue || _motor.Glide != null || _motor.Grounded && _flip > 0.2f)) Backwards = false;
            if (!_motor.Grounded && (_motor.Pull.HasValue || _motor.Glide != null)) { _count = 0; _long = false; }   // a line, a wall or the plane: the count starts again
            if (rolls && Time.time - _pressedAt <= 0.3f && _moves.LeaveRoll(_s.leavesRoll)) { _pressedAt = -10f; _motor.PressJump(); rolls = false; }
            if (_s.sideFlip && _motor.Grounded && !rolls) Turns(own);
            Wear(own, sprint, rolls, dt);
        }

        private void Wear(float own, float sprint, bool rolls, float dt)
        {
            float has = _motor.Momentum; if (has <= 0f) return;
            if (rolls) { _setAt = Time.time; _landedAt += dt; return; }   // a roll has its own speed; what was kept waits for its end
            if (Time.time - _setAt > Settle) has = Mathf.Min(has, own + 0.5f);   // turned about, ran into something, let the stick go: it is gone
            if (_motor.Grounded && Time.time - _landedAt > _s.holds) has -= _s.wears * dt;
            _motor.Momentum = has > sprint ? has : 0f;
        }

        private void OnLanded(float speed)
        {
            _long = false; if (!May || _air < Blink) return;
            _landedAt = Time.time; float own = Own; if (own > _motor.SprintSpeed) Keep(Mathf.Max(_motor.Momentum, own));
        }

        private void Keep(float own) { _motor.Momentum = Mathf.Min(_s.fastest, own); _setAt = Time.time; }

        // ---------- the jumps ----------

        /// <summary>The motor asks as a jump leaves the ground. True: this one is ours.</summary>
        private bool OnTakeOff()
        {
            if (!May || _moves != null && _moves.HandsFull) { _count = 0; return false; }
            float own = Own; if (Back(own) || Side() || Long(own)) return true;
            bool goesOn = _s.triple && own >= _s.leastSpeed && _input.Move.sqrMagnitude > 0.1f && _count > 0 && _count < 3 && Time.time - _landedAt <= _s.rhythm;
            _count = goesOn ? _count + 1 : 1; if (_count == 1) return false;
            bool third = _count == 3; if (own > _motor.WalkSpeed + 0.5f) Keep(Mathf.Max(own, _motor.Momentum) + _s.gains);
            _motor.Leap(third ? _s.third : _s.second, !(third && _s.thirdFull));
            if (third) { if (_antics != null) _antics.FlipNow(); Shows(_s.view, MoveJuice.Move.Third); } else Shows(0f, MoveJuice.Move.Second);
            Playtest.PlayLog.Tell($"jump: {(third ? "third" : "second")} in a row at {own:F0}"); return true;
        }

        private bool Long(float own)
        {
            if (!_s.longJump || _stance == null || !_stance.Crouched || own < _s.longFrom || Time.time - _stance.CrouchedAt > _s.longWindow) return false;
            float s = Scale; Vector3 way = _motor.Stick(_input.Move); if (way.sqrMagnitude < 0.05f) way = _motor.PlanarVelocity; way.y = 0f;
            _motor.Kick(way.normalized * (Mathf.Min(_s.fastest, Mathf.Max(own, _s.longSpeed)) * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.longHeight * s), _s.steer * s, _s.drag);
            _stance.SpendCrouch(); _count = 0; _long = true; Shows(_s.view, MoveJuice.Move.Long);
            Playtest.PlayLog.Tell($"jump: long, from {own:F0}"); return true;
        }

        // ---------- the flips (D-0631) ----------

        /// <summary>Running, and the stick has just gone right round: he skids, and for a moment Jump is the side flip.</summary>
        private void Turns(float own)
        {
            Vector3 wish = _motor.Stick(_input.Move); wish.y = 0f; bool asks = wish.sqrMagnitude >= 0.2f;
            if (own >= _s.sideFrom && (!asks || Vector3.Angle(wish, _motor.PlanarVelocity) < 90f)) { _ran = _motor.PlanarVelocity; _ranAt = Time.time; }   // kept a moment: between two keys the stick is let go, and he brakes hard
            if (!asks || Time.time - _ranAt > 0.2f || Vector3.Angle(wish, _ran) < _s.sideAngle) return;
            _ranAt = -10f; _turnedAt = Time.time; _turnTo = wish.normalized; if (!MoveJuice.Did(this, MoveJuice.Move.Skid, _ran)) MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * Scale), _s.dustSize * Scale); if (_s.skid != null) { Ear.pitch = Random.Range(0.95f, 1.1f); Ear.PlayOneShot(_s.skid, _s.skidLoud); }
        }

        /// <summary>Over along his way, side on, and round to face it by the end (D-0632).</summary>
        private bool Side()
        {
            if (!_s.sideFlip || Time.time - _turnedAt > _s.sideWindow) return false; Vector3 way = _motor.Stick(_input.Move); way.y = 0f; if (way.sqrMagnitude < 0.05f || Vector3.Angle(way, _turnTo) > 60f) return false; way.Normalize();
            _turnedAt = -10f; bool turns = !_motor.ViewYaw.HasValue && !_motor.FaceYaw.HasValue; float from = turns ? Vector3.SignedAngle(way, transform.forward, Vector3.up) : 0f; if (turns) transform.rotation = Quaternion.LookRotation(way, Vector3.up);
            Flips(way * _s.sideSpeed, _s.sideHigh, way, from, !turns ? 0f : Mathf.Abs(from) > 5f ? Mathf.Sign(from) * 90f : 90f); Playtest.PlayLog.Tell("jump: side flip"); return true;
        }

        private bool Back(float own)
        {
            if (!_s.backflip || _stance == null || !_stance.Crouched || own > _s.backMost) return false; Vector3 back = _motor.FlatWish(-transform.forward); back.y = 0f; if (back.sqrMagnitude < 0.01f) back = -_motor.LaneAlong; back.Normalize();   // side-on he may be facing out of the picture
            _stance.SpendCrouch(); Flips(back * _s.backSpeed, _s.backHigh, back); Backwards = true; Playtest.PlayLog.Tell("jump: backflip"); return true;
        }

        private void Flips(Vector3 goes, float high, Vector3 over, float from = 0f, float side = 0f) { _flipYaw = from; _flipSide = side; Backwards = false; float s = Scale; _count = 0; _motor.Kick(goes * s + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * high * s), _s.steer * s, _s.drag); _flip = 0f; _flipWay = over; Shows(_s.view, side != 0f || from != 0f ? MoveJuice.Move.Side : MoveJuice.Move.Back); }

        // ---------- what is seen and heard ----------

        private AudioSource Ear { get { if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; } return _ear; } }

        private void Shows(float view, MoveJuice.Move move)
        {
            _motor.KeepAirJump(_s.planeWaits); if (MoveJuice.Did(this, move)) return; MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * Scale), _s.dustSize * Scale);
            if (view > 0f) { ShoulderCamera rig = PlayerSlot.RigFor(_input); if (rig != null) rig.PunchFov(view, 0.35f); }
            AudioClip c = _s.jumps.Length > 0 ? _s.jumps[Random.Range(0, _s.jumps.Length)] : null; if (c == null) return;
            Ear.pitch = Random.Range(0.94f, 1.08f); Ear.PlayOneShot(c, _s.loud);
        }

        /// <summary>How far the drawn body is turned from its way: from where it faced, side on in the middle, facing it at the end.</summary>
        internal static float Yaw(float t, float from, float side) { bool first = t < 0.5f; float a = first ? t * 2f : t * 2f - 1f; a = a * a * (3f - 2f * a); return first ? Mathf.Lerp(from, side, a) : Mathf.Lerp(side, 0f, a); }

        private void LateUpdate()
        {
            if (_s == null) return;
            if (_flip < 1f)
            {
                _flip = Mathf.Min(1f, _flip + Time.deltaTime / _s.flipSeconds * (_motor.Pull.HasValue || _motor.Glide != null || _motor.Grounded && _flip > 0.2f ? 3f : 1f));   // caught by something: quickly round and upright
                if (_flip < 1f) FlipPose.Turns(Body, transform.position, _flipWay, 360f * _flip * _flip * (3f - 2f * _flip), _stance != null ? _stance.BodyHeight : 1.8f * Scale, Mathf.Sin(_flip * Mathf.PI) * (_flipSide != 0f ? 0.7f : 1f), _holder == null || !_holder.Armed, Yaw(_flip, _flipYaw, _flipSide));
            }
            bool lies = _long && !_motor.Grounded && !_motor.Pull.HasValue; _lean = Mathf.MoveTowards(_lean, lies ? 1f : 0f, Time.deltaTime / _s.leanSeconds); if (_lean <= 0f) return;
            BodyLean.Tip(Body, transform.position, transform.forward, _s.longLean * _lean * _lean * (3f - 2f * _lean), Vector3.zero);
        }
    }
}
