using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The rail grind: come down on a GrindRail and the feet lock on. It rolls the way you were going; downhill gathers speed, Sprint pushes, Crouch brakes.
    /// The stick leans the body to a side, and Jump goes to that side: a rail there is aimed at by itself. Off the end you fly on with the speed there is.
    /// The hands stay free, so a blaster can be used on the way. It works as LineRider does: the way is worked out here and the motor only takes the body
    /// there (SetPull). The stance is one clip laid over the Animator (OverlayClip). Numbers, looks, sounds: Resources/Grind.
    /// </summary>
    [DefaultExecutionOrder(-5)]   // with the lines: before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class RailGrinder : MonoBehaviour, ITravels
    {
        private const float Settle = 0.1f;

        private GrindSettings _s; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves; private PlayerAnimation _animation; private PlayerBody _body;
        private readonly OverlayClip _stance = new OverlayClip(); private AudioSource _ear; private GrindJuice _juice; private float _lateTill = -1f;
        private GrindRail _left; private float _leftAt = -100f, _since, _sign = 1f, _lean, _bend, _spark, _stuck; private bool _jump, _hops; private Vector3 _expected, _side = Vector3.right, _from;

        private static readonly System.Collections.Generic.List<RailGrinder> Live = new System.Collections.Generic.List<RailGrinder>();
        /// <summary>Everybody here who can ride (one, or a party's).</summary>
        public static System.Collections.Generic.IReadOnlyList<RailGrinder> All => Live;
        public GrindRail Current { get; private set; }
        public bool Riding => Current != null;
        /// <summary>How far along the rail, and how fast (world units).</summary>
        public float At { get; private set; }
        public float Speed { get; private set; }
        public int Rides { get; private set; }
        /// <summary>The way it goes now, and how hard the rail works, 0..1: a bend, the brake.</summary>
        public Vector3 Way { get; private set; } = Vector3.forward;
        public float Strain { get; private set; }
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;

        private void Awake()
        {
            _s = GrindSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _animation); TryGetComponent(out _body); if (!TryGetComponent(out _juice)) _juice = gameObject.AddComponent<GrindJuice>();
        }

        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); _input.Jump += OnJump; _motor.Warped += OnWarped; _motor.Knocked += OnKnocked; _motor.Landed += OnLanded; if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { Live.Remove(this); Off(null, "switched off"); _stance.Drop(); _input.Jump -= OnJump; _motor.Warped -= OnWarped; _motor.Knocked -= OnKnocked; _motor.Landed -= OnLanded; if (_shifter != null) _shifter.ShiftStarted -= OnShift; }
        private void OnJump() { if (Time.timeScale <= 0f) return; if (Riding) _jump = true; else if (Time.time < _lateTill && !_motor.Grounded && May) Late(); }
        private void OnWarped(Vector3 at, Quaternion turn) { Off(null, "warped"); _hops = false; _lateTill = -1f; }
        private void OnKnocked(Vector3 way) => Off(Vector3.zero, "knocked off");
        private void OnShift(ShiftSize to) => Off(Velocity, "shifts");
        private void OnLanded(float speed) => _hops = false;

        private Vector3 Velocity { get { if (Current == null) return Vector3.zero; Current.Point(At, out Vector3 ahead); return ahead * (_sign * Speed); } }

        bool ITravels.Travelling => Riding;
        Vector3 ITravels.Going => Velocity;
        bool ITravels.Slow => false;
        /// <summary>A boost on the rail (D-0641): at least so fast; what is over the cruising speed wears off as ever.</summary>
        void ITravels.Push(TravelSettings with) => Speed = Mathf.Max(Speed, Mathf.Min(with.railSpeed, _s.fastest) * Scale);

        private bool May => _s != null && _motor.isActiveAndEnabled && _cc.enabled && _input.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free) && !Grabbable.Holds(gameObject)
            && (_shifter == null || !_shifter.Shifting && (_shifter.Size == ShiftSize.Toy ? _s.toy : _s.lifeSize));

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return;
            if (!Riding) { _jump = false; if (May) Look(dt); }
            else if (!Current.isActiveAndEnabled) Off(Vector3.zero, "the rail is gone");
            else if (!May) Off(Velocity, "not free");
            else if (!_motor.Pull.HasValue) Off(null, "taken over");
            else Ride(dt);
            _stance.Tick(Body, _s.stance, Riding ? 1f : 0f, _s.stanceSeconds, dt);
        }

        // ---------- getting on ----------

        private void Look(float dt)
        {
            if (_motor.Grounded || _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.Glide != null) return; float s = Scale, falls = _motor.Velocity.y; if (falls > 1.5f * s) return;   // on the way down, or nearly
            Vector3 feet = transform.position; float wide = (_hops ? _s.catchWideHop : _s.catchWide) * s, over = _s.catchAbove * s + Mathf.Max(0f, -falls) * dt, under = _s.catchBelow * s;
            GrindRail best = null; float near = float.MaxValue, at = 0f;
            foreach (GrindRail r in GrindRail.All)
            {
                if (r == _left && Time.time - _leftAt < _s.again || r.Length <= 0f) continue;
                Bounds box = r.Box; box.Expand(2f * (wide + over + under + r.Thick)); if (!box.Contains(feet)) continue;
                float along = r.Nearest(feet, out Vector3 p); if (!r.Closed && (along <= 0f || along >= r.Length)) continue;   // past its end
                Vector3 off = feet - p; float high = off.y - r.Thick; off.y = 0f; if (off.magnitude > wide || high > over || high < -under || off.sqrMagnitude >= near) continue; near = off.sqrMagnitude; best = r; at = along;
            }
            if (best == null) return; if (_skates == null) TryGetComponent(out _skates); if (_skates != null && !_skates.Owned) { _skates.Missed(); return; }   // D-0657
            On(best, at);
        }

        private void On(GrindRail rail, float at)
        {
            float s = Scale; Vector3 came = _motor.Velocity; rail.Point(at, out Vector3 ahead); float with = Vector3.Dot(came, ahead); if (Mathf.Abs(with) < 0.5f * s) with = Vector3.Dot(transform.forward, ahead);
            Current = rail; At = at; _sign = rail.OneWay || with >= 0f ? 1f : -1f; Speed = Mathf.Clamp(Mathf.Abs(Vector3.Dot(came, ahead)) + _s.landPush * s, _s.slowest * s, _s.fastest * s); Way = ahead * _sign; Strain = 0f; _lateTill = -1f;
            _jump = false; _hops = false; _since = Time.time; _stuck = 0f; _lean = 0f; _bend = 0f; _from = _expected = transform.position; Rides++;
            _motor.SetPull(ahead * (_sign * Speed)); _motor.PullOwnsJump = true; Say(_s.lands, _s.landsLoud); Spark(2f); Animator body = Body; _juice.Lands(body != null ? body.transform : null, Mathf.InverseLerp(2f, 16f, -came.y / s));
            Toasts.OnceFor(this, "grind", "<b>Jump</b> hops off, to the side you hold: another rail there is aimed at. <b>Sprint</b> pushes, <b>Crouch</b> brakes.", ToastKind.Tip, "Grinding");
            Playtest.PlayLog.Tell($"rail: on {rail.name} at {at:F0} of {rail.Length:F0}, speed {Speed:F0}");
        }

        // ---------- on the rail ----------

        private void Ride(float dt)
        {
            float s = Scale; if (_jump) { Jump(s); return; }
            GrindRail r = Current; r.Point(At, out Vector3 ahead); Vector3 way = ahead * _sign;
            Speed -= way.y * _s.slope * s * dt;
            float to = (_input.CrouchHeld ? _s.braked : _input.Run ? _s.sprint : _s.cruise) * s; Speed = Mathf.MoveTowards(Speed, to, (Speed < to ? _s.gathers : _input.CrouchHeld ? _s.gathers * 2f : _s.loses) * s * dt);
            Speed = Mathf.Clamp(Speed, (_input.CrouchHeld ? _s.braked : _s.slowest) * s, _s.fastest * s);
            At += _sign * Speed * dt; if (r.Closed) At = Mathf.Repeat(At, r.Length);
            else if (At <= 0f || At >= r.Length) { Off(way * Speed + Vector3.up * (_s.endLift * s), "the end of " + r.name); _lateTill = Time.time + _s.lateJump; return; }
            Vector3 p = r.Point(At, out ahead); Vector3 next = ahead * _sign; Vector3 flat = new Vector3(next.x, 0f, next.z).normalized; _side = Vector3.Cross(Vector3.up, flat);
            // the lean: the stick's, and the bend's own
            float push = Mathf.Clamp(Vector3.Dot(_motor.Stick(_input.Move), _side), -1f, 1f), turned = Vector3.SignedAngle(new Vector3(way.x, 0f, way.z), flat, Vector3.up) * Mathf.Deg2Rad / dt;
            float bend = Mathf.Clamp(Mathf.Atan2(turned * Speed, _motor.Gravity) * Mathf.Rad2Deg * _s.bendLean, -_s.bendMost, _s.bendMost);
            _lean = Mathf.Lerp(_lean, push * _s.lean, 1f - Mathf.Exp(-9f * dt)); _bend = Mathf.Lerp(_bend, bend, 1f - Mathf.Exp(-7f * dt)); Way = next; Strain = Mathf.Max(Mathf.Abs(_bend) / Mathf.Max(1f, _s.bendMost), _input.CrouchHeld && Speed > (_s.braked + 1f) * s ? 1f : 0f);
            // something in the way: for a moment it is pushed past, then it lets go
            if (Time.time - _since > Settle && (transform.position - _expected).sqrMagnitude > s * s) { _stuck += dt; if (_stuck > 0.25f) { Off(-flat * (3f * s) + Vector3.up * (3f * s), "ran into something"); return; } } else _stuck = 0f;
            Vector3 feet = p + Vector3.up * (r.Thick + (0.02f + (_skates != null ? _skates.Lift : 0f)) * s); float on = (Time.time - _since) / Settle; if (on < 1f) feet = Vector3.Lerp(_from + (feet - _from) * on, feet, on);
            Vector3 pull = Vector3.ClampMagnitude((feet - transform.position) / dt, _s.fastest * 2f * s); _expected = transform.position + pull * dt;
            _motor.SetPull(pull); _motor.PullYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg; _motor.PullOwnsJump = true;
            if (_s.juice && _s.stream != null) return; _spark -= dt * Speed / Mathf.Max(0.1f, _s.cruise * s); if (_spark <= 0f) { _spark = _s.sparksEvery; Spark(1f); }   // (without the stream: single sparks)
        }

        private void Jump(float s)
        {
            Vector3 way = Velocity; float up = Mathf.Sqrt(2f * _motor.Gravity * _s.jumpHeight * s), push = Mathf.Clamp(Vector3.Dot(_motor.Stick(_input.Move), _side), -1f, 1f); Vector3 ahead = new Vector3(way.x, 0f, way.z), across = Vector3.zero;
            if (Mathf.Abs(push) > 0.3f) across = Aim(ahead, up, Mathf.Sign(push), s, out Vector3 aimed) ? aimed : _side * (Mathf.Sign(push) * _s.sideways * s);
            Off(null, across == Vector3.zero ? "jumps" : "jumps to a side", keeps: true); _hops = true; _motor.Kick(ahead + across + Vector3.up * (up + Mathf.Max(0f, way.y) * 0.5f), across == Vector3.zero ? _s.steer * s : 0f, 0f);
            Leaps();
        }

        private void Leaps() { Say(_s.jumps, _s.jumpsLoud); Spark(1.5f); _juice.Jumps(); }

        /// <summary>Jump a moment after the end of a rail: the jump off it all the same.</summary>
        private void Late()
        {
            _lateTill = -1f; float s = Scale; Vector3 on = _motor.Velocity; on.y = 0f; _hops = true; _motor.Kick(on + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.jumpHeight * s), _s.steer * s, 0f); Leaps(); Playtest.PlayLog.Tell("rail: jumps, just past its end");
        }

        /// <summary>A rail on that side that this jump can come down on: the speed sideways that takes the feet to it.</summary>
        private bool Aim(Vector3 ahead, float up, float side, float s, out Vector3 across)
        {
            across = Vector3.zero; if (_s.aims <= 0f) return false; float g = _motor.Gravity, least = float.MaxValue; Vector3 from = transform.position;
            foreach (GrindRail r in GrindRail.All)
            {
                if (r == Current || r.Length <= 0f) continue; float t = 2f * up / g; Vector3 need = Vector3.zero; bool fits = false;
                for (int i = 0; i < 4; i++)   // when the feet are down at its height, and where it is by then
                {
                    float along = r.Nearest(from + ahead * t + _side * (side * 2f * s), out Vector3 p); float drop = p.y + r.Thick - from.y, under = up * up - 2f * g * drop; if (under < 0f) { fits = false; break; }
                    t = (up + Mathf.Sqrt(under)) / g; Vector3 gap = p - (from + ahead * t); gap.y = 0f; float over = Vector3.Dot(gap, _side); need = _side * (over / t);
                    fits = (r.Closed || along > 0.5f * s && along < r.Length - 0.5f * s) && over * side > 0.6f * s && Mathf.Abs(over / t) <= _s.aims * s && (gap - _side * over).magnitude < 1.5f * s;
                }
                if (fits && need.sqrMagnitude < least) { least = need.sqrMagnitude; across = need; }
            }
            return least < float.MaxValue;
        }

        /// <summary>The one way off: <paramref name="speed"/> to fly on with; null: something else has the body, or <paramref name="keeps"/>: the caller throws it.</summary>
        private void Off(Vector3? speed, string why, bool keeps = false)
        {
            if (!Riding) return;
            _motor.KeepAirJump(_s.planeWaits); _left = Current; _leftAt = Time.time; Current = null; _jump = false; _spark = 0f;
            if (_motor.Pull.HasValue && !keeps && why != "taken over") { if (speed.HasValue) _motor.Fling(speed.Value, _s.steer * Scale, 0f); else _motor.EndPull(Vector3.zero); }
            Playtest.PlayLog.Tell("rail: " + why);
        }

        // ---------- what is seen and heard ----------

        private void LateUpdate()
        {
            if (_s == null || _stance.Weight <= 0f) return;
            BodyLean.AlongFeet(Body, transform.position, Way, _stance.Weight);   // both skates on the rail (D-0657)
            float lean = (_lean + _bend + _juice.Sway) * _stance.Weight;
            if (Mathf.Abs(lean) >= 0.1f)
                BodyLean.Tip(Body, transform.position, _side * Mathf.Sign(lean), Mathf.Abs(lean), Vector3.zero);
            if (Riding && _s.showShoes && (_skates == null || !_skates.Shown)) _shoes.Draw(Body, _s, Scale);
        }

        private readonly GrindShoes _shoes = new GrindShoes(); private Skates _skates;

        private void Spark(float share) => MiniGameBursts.Play(_s.sparks, transform.position, _s.sparksSize * Scale * share);

        private void Say(AudioClip[] any, float loud)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            _ear.pitch = Random.Range(0.95f, 1.06f); _ear.PlayOneShot(c, loud);
        }
    }
}
