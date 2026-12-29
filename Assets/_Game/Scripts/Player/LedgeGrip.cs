using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The ledge grip (D-0416), his "our ledge grip" from the 2 Dec movement asks, on marked edges only (GripEdge): in the
    /// air, the hands coming level with a marked edge catch it; the body hangs against the wall below it. Hanging, the
    /// stick moves along the edge (shimmy); Jump, or the stick held toward the wall, climbs up over it; Jump with the stick
    /// pushed away kicks off backward (into a wall kick, a rope or the glider); Crouch lets go. Flying the paper plane into
    /// one catches it too (the plane folds). Hanging uses stamina (PlayerStamina): worn out, the hands let go.
    /// WHY a line pull: the motor already has a mode where another script moves the body and owns the Jump press (a rope,
    /// the Dart Line), with its landing, its fling and the glider's rules all worked out. The grip asks for the same mode,
    /// so nothing new is needed in the motor, and a rope and the grip can never both hold the body.
    /// Both sizes use it, each with its own feel (LedgeSettings: the toy nimble, the adult heavier); an edge says which
    /// size may catch it. Numbers in LedgeSettings (Resources/Ledge). Added to every player by the motor.
    /// The hang shows the rope's hang pose with both palms laid on the top of the edge (CarryPose); the pull-up shows the
    /// air pose as the body rises (its own clips are a later art pass).
    /// </summary>
    [DefaultExecutionOrder(-6)]   // after the moves (-10) have said whether the body is free, before the rope (-5) and the motor (0)
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class LedgeGrip : MonoBehaviour, ICarryHands
    {
        private enum Phase { None, Hang, Climb }

        private LedgeSettings _s;
        private PlayerMotor _motor;
        private PlayerInput _input;
        private CharacterController _cc;
        private Shifter _shifter;
        private PlayerMoves _moves;
        private PlayerStance _stance;
        private PlayerAnimation _animation;
        private PlayerBody _body;
        private Carrier _carrier;
        private Glider _glider;
        private PlayerStamina _stamina;
        private RopeRider _rope;
        private CarryPose _pose;
        private ShiftCharge _charge;          // has a HUD = the player played on this PC

        private Phase _phase;
        private GripEdge _edge;
        private float _along;                 // where the hands are along the edge, world units from its start
        private float _caughtAt;              // Time.time of the catch
        private Vector3 _caughtFrom;          // where the feet were at the catch
        private bool _jumpPressed;
        private bool _downWas;                // side-on: the stick was held down already (a fresh push lets go)
        private bool _crouchWas;              // Crouch held last frame (a fresh press lets go)
        private float _pushFor;               // seconds the stick has been held toward the wall
        private float _airFor;                // seconds in the air, ready to catch
        private Vector3 _groundPos = new Vector3(0f, float.NegativeInfinity, 0f);   // where the feet last stood
        private GripEdge _lastEdge;
        private float _releasedAt = -10f;
        private bool _mustLeave;
        private bool _posed;                  // the Animator shows the hold (the ledge's states, or the rope's hang without them)
        private bool _ledgeClips;             // the body's controller has the ledge states (D-0418)
        private int _shown;                   // the ledge state on now (LedgeHang, ShimmyLeft, ShimmyRight)
        private float _shimmyUntil;           // the shimmy keeps playing until then
        private float _loose;                 // 0..1: how far the hands' pin is let go for the shimmy
        private float _handsOffAt = -10f;
        private Vector3 _lastPalmA, _lastPalmB, _lastOut;
        // The climb.
        private float _climbStart;
        private Vector3 _climbFrom, _climbOver, _climbTo;

        /// <summary>Hanging from an edge (not climbing).</summary>
        public bool Hanging => _phase == Phase.Hang;
        /// <summary>On an edge at all: hanging or climbing up over it.</summary>
        public bool Holding => _phase != Phase.None;
        /// <summary>The edge held, or null.</summary>
        public GripEdge Current => _edge;
        /// <summary>Why the last hold ended: "climbed", "jump off", "let go", "tired", "shift", "hit", "hands", "mode",
        /// "parked", "warp", "line", "edge gone", "no room", "off".</summary>
        public string LastLetGo { get; private set; } = "";
        public LedgeSettings Settings => _s;

        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private ShiftSize Size => _shifter != null ? _shifter.Size : ShiftSize.Kid;
        private LedgeSettings.SizeFeel Feel => _s.For(Size);
        private bool Parked => !_motor.isActiveAndEnabled || !_cc.enabled;
        /// <summary>The capsule's radius, world units.</summary>
        private float Radius => _cc.radius * Mathf.Abs(transform.lossyScale.x);
        /// <summary>The capsule's height, world units.</summary>
        private float Height => _cc.height * Mathf.Abs(transform.lossyScale.y);

        private void Awake()
        {
            _s = LedgeSettings.Load();
            _motor = GetComponent<PlayerMotor>();
            _input = _motor.Controls != null ? _motor.Controls : GetComponent<PlayerInput>();
            _cc = GetComponent<CharacterController>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _stance);
            TryGetComponent(out _animation); TryGetComponent(out _body); TryGetComponent(out _carrier);
            TryGetComponent(out _rope);
        }

        private void Start() { TryGetComponent(out _glider); TryGetComponent(out _stamina); TryGetComponent(out _charge); }   // the Shifter adds them in its Awake

        private void OnEnable()
        {
            if (_input != null) _input.Jump += OnJump;
            _motor.Landed += OnLanded;
            _motor.Warped += OnWarped;
            if (_shifter != null) _shifter.ShiftStarted += OnShiftStarted;
            GameMode.Changed += OnModeChanged;
        }

        private void OnDisable()
        {
            End("off");
            if (_input != null) _input.Jump -= OnJump;
            _motor.Landed -= OnLanded;
            _motor.Warped -= OnWarped;
            if (_shifter != null) _shifter.ShiftStarted -= OnShiftStarted;
            GameMode.Changed -= OnModeChanged;
        }

        private void OnDestroy() { if (_pose != null) _pose.Remove(this); }

        // The press itself waits for Update (the motor hears it too and must still find the pull set).
        private void OnJump() { if (_phase == Phase.Hang && Time.timeScale > 0f) _jumpPressed = true; }
        private void OnLanded(float speed) { _mustLeave = false; }
        private void OnWarped(Vector3 position, Quaternion rotation) => End("warp");
        private void OnShiftStarted(ShiftSize size) => End("shift");
        private void OnModeChanged(GameMode.Mode from, GameMode.Mode to) { if (to != GameMode.Mode.Play) End("mode"); }

        // ---------- catching ----------

        /// <summary>Everything a catch needs that is not about one edge.</summary>
        private bool Ready()
        {
            if (_phase != Phase.None || Parked || _input == null || !_input.isActiveAndEnabled) return false;
            if (!GameMode.OnFoot || Time.timeScale <= 0f || _motor.Grounded) return false;
            if (_shifter != null && _shifter.Shifting) return false;
            if (_moves != null && (!_moves.Free || _moves.HandsFull)) return false;
            if (Grabbable.Holds(gameObject)) return false;
            if (_motor.Pull.HasValue || _motor.HoldAt.HasValue) return false;   // a rope, the Dart Line or a grip has the body
            if (_rope != null && _rope.Riding) return false;
            if (_stance != null && _stance.Crouched && !_stance.StandFits()) return false;
            if (_stamina != null && _stamina.Exhausted) return false;
            if (_glider != null && _glider.Gliding && !Feel.catchFromGlide) return false;
            if (_motor.Velocity.y > _s.catchRiseMost * Scale) return false;
            return true;
        }

        private void Update()
        {
            // The paint on every edge lights for the size played on this PC (GripEdge reads it).
            if (_shifter != null && _charge != null && _charge.HasHud) GripEdge.ViewerSize = _shifter.Size;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_motor.Grounded) _groundPos = transform.position;
            switch (_phase)
            {
                case Phase.None: Watch(dt); if (_phase == Phase.Hang) Hang(dt); break;
                case Phase.Hang: Hang(dt); break;
                case Phase.Climb: Climb(); break;
            }
            _crouchWas = _input != null && _input.CrouchHeld;
        }

        private Vector3 HandPoint => transform.position + Vector3.up * (_s.handsHigh * Scale);

        /// <summary>Not holding: the nearest marked edge whose lip the hands have come level with is caught.</summary>
        private void Watch(float dt)
        {
            float s = Scale;
            Vector3 hands = HandPoint;
            if (_mustLeave && _lastEdge != null && !InReach(_lastEdge, hands, s * 2f, out _, out _)) _mustLeave = false;
            _airFor = Ready() ? _airFor + dt : 0f;
            if (_airFor < _s.catchAirSeconds) return;

            GripEdge best = null; float bestDistance = float.PositiveInfinity, bestAlong = 0f;
            var all = GripEdge.All;
            for (int i = 0; i < all.Count; i++)
            {
                GripEdge edge = all[i];
                if (edge == null || !edge.Takes(Size)) continue;
                if (_motor.FacesDepth(edge.Out)) continue;   // side-on (D-0648): only an edge across the lane, whose top he can stand on
                if (ReferenceEquals(edge, _lastEdge) && (_mustLeave || Time.time - _releasedAt < _s.regrabSeconds)) continue;
                // Came from its own top (walked or jumped off it): no catch on the way past.
                if (StoodOnTop(edge, s)) continue;
                if (!InReach(edge, hands, 1f, out float along, out float distance)) continue;
                if (distance >= bestDistance) continue;
                best = edge; bestDistance = distance; bestAlong = along;
            }
            if (best != null) Catch(best, bestAlong);
        }

        /// <summary>True if the feet last stood on <paramref name="edge"/>'s own top: at its height, by its length, on the
        /// wall's side of it. Walking or jumping off an edge must not catch it on the way past; gliding down from
        /// somewhere higher onto another edge must.</summary>
        private bool StoodOnTop(GripEdge edge, float s)
        {
            Vector3 g = _groundPos;
            if (float.IsNegativeInfinity(g.y) || Mathf.Abs(g.y - edge.Top) > _s.fromTopBelow * s) return false;
            float along = edge.AlongOf(g);
            if (along < -Radius * 2f || along > edge.Length + Radius * 2f) return false;
            float inward = -Vector3.Dot(g - edge.Start, edge.Out);
            return inward > -Radius * 2f && inward < Radius * 8f;
        }

        /// <summary>True if <paramref name="hands"/> are at <paramref name="edge"/>'s lip (within the catch box, scaled by
        /// <paramref name="grow"/>), and where along it, kept inside its ends by the body's half width.</summary>
        private bool InReach(GripEdge edge, Vector3 hands, float grow, out float along, out float distance)
        {
            float s = Scale;
            float margin = Mathf.Min(edge.Length * 0.5f, Radius * 2f * _s.endMargin);
            float raw = edge.AlongOf(hands);
            along = Mathf.Clamp(raw, margin, edge.Length - margin);
            distance = float.PositiveInfinity;
            if (Mathf.Abs(raw - along) > margin * grow) return false;   // off the end
            Vector3 lip = edge.At(along);
            Vector3 d = hands - lip;
            float outward = Vector3.Dot(d, edge.Out);
            if (outward > _s.catchOut * s * grow || outward < -_s.catchIn * s * grow) return false;
            if (d.y > _s.catchAbove * s * grow || d.y < -_s.catchBelow * s * grow) return false;
            distance = d.magnitude;
            return true;
        }

        private void Catch(GripEdge edge, float along)
        {
            if (_stance != null)
            {
                if (_stance.Crouched) _stance.Set(false);   // Ready has checked there is room
                _stance.Frozen = true;
            }
            if (_glider != null && _glider.Gliding) _glider.FoldNow("ledge");
            if (_carrier != null) _carrier.Stow();   // a tool in hand goes to its slot, as on a rope
            _edge = edge;
            _along = along;
            _phase = Phase.Hang;
            _caughtAt = Time.time;
            _caughtFrom = transform.position;
            _jumpPressed = false;
            _pushFor = 0f;
            _crouchWas = _input.CrouchHeld;   // Crouch already held is not a let-go
            _downWas = _motor.StickUp(_input.Move) < 0f;
            // The motor is ours from now: a Jump pressed before the next Update must find the pull.
            _motor.SetPull(Vector3.zero);
            _motor.PullYaw = FacingYaw(edge);
            _motor.PullOwnsJump = true;

            Animator body = _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
            CarryPose pose = CarryPose.On(body);
            if (pose != _pose && _pose != null) _pose.Remove(this);
            _pose = pose;
            if (_pose != null) _pose.Add(this);
            _ledgeClips = _animation != null && _animation.Has(PlayerAnimation.LedgeHang) && _animation.Has(PlayerAnimation.ShimmyLeft)
                          && _animation.Has(PlayerAnimation.ShimmyRight) && _animation.Has(PlayerAnimation.LedgeClimb);
            _shown = _ledgeClips ? PlayerAnimation.LedgeHang : PlayerAnimation.RopeHang;
            _shimmyUntil = 0f;
            _loose = 0f;
            _posed = _animation != null && _animation.Has(_shown);
            if (_posed) _animation.Play(_shown, 1f);

            Toasts.OnceFor(this, "ledge-keys", _s.keysHint, ToastKind.Tip, _s.keysTitle);
        }

        private static float FacingYaw(GripEdge edge) { Vector3 f = -edge.Out; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }

        // ---------- hanging ----------

        /// <summary>Where the feet go to hang with the hands at <paramref name="along"/>.</summary>
        private Vector3 HangFeet(GripEdge edge, float along)
        {
            float s = Scale;
            Vector3 lip = edge.At(along);
            return lip - Vector3.up * (_s.handsHigh * s) + edge.Out * Mathf.Max(Radius + _s.hangOut * s, _s.handsForward * s);
        }

        /// <summary>Anything that ends a hold, checked first every frame. True = it ended.</summary>
        private bool Lost()
        {
            if (Parked) { End("parked"); return true; }
            if (_edge == null || !_edge.isActiveAndEnabled) { End("edge gone"); return true; }
            if (!_motor.Pull.HasValue) { End("line"); return true; }   // someone else ended the pull
            if (!GameMode.OnFoot) { End("mode"); return true; }
            if (!_edge.Takes(Size) || (_shifter != null && _shifter.Shifting)) { End("shift"); return true; }
            if (_moves != null && !_moves.Free) { End("hit"); return true; }   // a hit reaction, a death: its clip plays
            if ((_moves != null && _moves.HandsFull) || Grabbable.Holds(gameObject)) { End("hands"); return true; }
            return false;
        }

        private void Hang(float dt)
        {
            if (Lost()) return;
            if (_carrier != null && _carrier.Held != null) _carrier.Stow();
            if (_stamina != null && _stamina.Exhausted) { End("tired"); return; }
            float s = Scale;

            Vector3 stick = _motor.Stick(_input.Move);
            float toward = Vector3.Dot(stick, -_edge.Out), away = -toward, along = Vector3.Dot(stick, _edge.Along);
            float push = stick.magnitude;

            // Jump: climb, or (stick pushed away) kick off backward.
            if (_jumpPressed)
            {
                _jumpPressed = false;
                if (Feel.jumpOff && push > 0.1f && away > _s.stickInto * push) { JumpOff(); return; }
                TryClimb();
                return;
            }
            // Crouch, freshly pressed: let go.
            bool crouch = _input.CrouchHeld;
            if (crouch && !_crouchWas) { End("let go"); return; }
            // Side-on (D-0648): up on the stick climbs, down lets go.
            float rises = _motor.StickUp(_input.Move);
            if (rises < 0f && !_downWas) { End("let go"); return; }
            _downWas = rises < 0f;

            // The stick held toward the wall climbs too.
            _pushFor = rises > 0f || push > 0.1f && toward > _s.stickInto * push ? _pushFor + dt : 0f;
            if (_s.pushClimbSeconds > 0f && _pushFor >= _s.pushClimbSeconds) { _pushFor = 0f; TryClimb(); if (_phase != Phase.Hang) return; }

            // Along the edge.
            float margin = Mathf.Min(_edge.Length * 0.5f, Radius * 2f * _s.endMargin);
            float alongBefore = _along;
            if (Feel.shimmySpeed > 0f && Mathf.Abs(along) > 0.1f && Mathf.Abs(along) >= (1f - _s.stickInto) * push)
                _along = Mathf.Clamp(_along + along * Feel.shimmySpeed * s * dt, margin, _edge.Length - margin);
            else _along = Mathf.Clamp(_along, margin, _edge.Length - margin);
            Shimmy((_along - alongBefore) / dt, dt);

            Vector3 feet = HangFeet(_edge, _along);
            float since = Time.time - _caughtAt;
            if (since < _s.settleSeconds) feet = Vector3.Lerp(_caughtFrom, feet, Mathf.SmoothStep(0f, 1f, since / _s.settleSeconds));
            PullTo(feet, dt);
            if (_stance != null) { _stance.Frozen = true; if (_stance.Crouched && _stance.StandFits()) _stance.Set(false); }
        }

        /// <summary>The ledge states (D-0418): the shimmy the way the body moves along the edge, at the clip's pace for
        /// that speed, held a moment after it stops; the still hang otherwise. The hands' pin eases off while shimmying.</summary>
        private void Shimmy(float speed, float dt)
        {
            bool moving = Mathf.Abs(speed) > 0.05f * Scale;
            if (moving) _shimmyUntil = Time.time + _s.shimmyHold;
            bool shimmying = _ledgeClips && Time.time < _shimmyUntil;
            _loose = Mathf.MoveTowards(_loose, shimmying ? 1f : 0f, dt / Mathf.Max(0.01f, _s.handsFade));
            if (!_ledgeClips || !_posed || _animation == null) return;
            // The body faces the wall: moving its own right is the right shimmy. Just stopped: the shimmy on keeps going.
            float right = Vector3.Dot(transform.right, _edge.Along) >= 0f ? 1f : -1f;
            bool onShimmy = _shown == PlayerAnimation.ShimmyLeft || _shown == PlayerAnimation.ShimmyRight;
            int want = !shimmying ? PlayerAnimation.LedgeHang
                : moving ? (speed * right > 0f ? PlayerAnimation.ShimmyRight : PlayerAnimation.ShimmyLeft)
                : onShimmy ? _shown : PlayerAnimation.LedgeHang;
            float playback = 1f;
            if (want != PlayerAnimation.LedgeHang && _s.shimmyClipSpeed > 0f && moving)
                playback = Mathf.Clamp(Mathf.Abs(speed) / (Scale * _s.shimmyClipSpeed), _s.shimmyPlayback.x, _s.shimmyPlayback.y);
            if (want != _shown)
            {
                _shown = want;
                _animation.Play(want, want == PlayerAnimation.LedgeHang ? 1f : playback);
            }
            else if (want != PlayerAnimation.LedgeHang && moving) _animation.SetPlayback(playback);
        }

        private void PullTo(Vector3 feet, float dt)
        {
            Vector3 pull = Vector3.ClampMagnitude((feet - transform.position) / dt, _s.maxPullSpeed * Scale);
            _motor.SetPull(pull);
            _motor.PullYaw = FacingYaw(_edge);
            _motor.PullOwnsJump = true;
        }

        private void JumpOff()
        {
            float s = Scale;
            Vector3 velocity = _edge.Out * (_s.jumpOffOut * s) + Vector3.up * Mathf.Sqrt(2f * _motor.Gravity * _s.jumpOffHeight * s);
            GripEdge edge = _edge;
            End("jump off");
            _motor.Kick(velocity, _s.jumpOffSteer * s, _s.jumpOffDrag);
            transform.rotation = Quaternion.LookRotation(edge.Out, Vector3.up);
        }

        // ---------- climbing up ----------

        private void TryClimb()
        {
            float s = Scale;
            Vector3 lip = _edge.At(_along);
            float radius = Radius, height = Height;
            Vector3 over = new Vector3(transform.position.x, lip.y + 0.04f * s, transform.position.z);
            Vector3 to = lip - _edge.Out * (radius * 2f * _s.climbInShare) + Vector3.up * (0.02f * s);
            // Room to stand on top? (Anything there but the player itself.)
            Vector3 bottom = to + Vector3.up * (radius + 0.02f * s), top = to + Vector3.up * Mathf.Max(radius + 0.03f * s, height - radius);
            Collider[] hits = Physics.OverlapCapsule(bottom, top, radius * 0.9f, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider c in hits)
            {
                if (c == null || c.transform.IsChildOf(transform)) continue;
                LastLetGo = "no room";
                return;   // stays hanging
            }
            _lastPalmA = PalmAt(_edge, _along, -1f); _lastPalmB = PalmAt(_edge, _along, 1f); _lastOut = _edge.Out;
            _handsOffAt = Time.time;   // the hands come off the edge as the body rises over it
            _phase = Phase.Climb;
            _climbStart = Time.time;
            _climbFrom = transform.position;
            _climbOver = over;
            _climbTo = to;
            if (_ledgeClips && _posed && _animation != null)
            {
                // The climb clip, timed to the climb (D-0418); the hold stays posed until End.
                float playback = _s.climbClipSeconds > 0f ? _s.climbClipSeconds / Mathf.Max(0.05f, Feel.climbSeconds) : 1f;
                _animation.Play(PlayerAnimation.LedgeClimb, playback);
                _shown = PlayerAnimation.LedgeClimb;
                return;
            }
            if (_posed && _animation != null && _animation.Playing) _animation.ResumeInto(PlayerAnimation.Air);
            _posed = false;
        }

        private void Climb()
        {
            if (Lost()) return;
            float dt = Time.deltaTime;
            float k = Mathf.Clamp01((Time.time - _climbStart) / Mathf.Max(0.05f, Feel.climbSeconds));
            float up = Mathf.Clamp(_s.climbUpShare, 0.1f, 0.9f);
            Vector3 feet = k < up
                ? Vector3.Lerp(_climbFrom, _climbOver, Mathf.SmoothStep(0f, 1f, k / up))
                : Vector3.Lerp(_climbOver, _climbTo, Mathf.SmoothStep(0f, 1f, (k - up) / (1f - up)));
            PullTo(feet, dt);
            if (k >= 1f) End("climbed");
        }

        // ---------- letting go ----------

        /// <summary>The one way a hold ends: gives the motor, the stance, the hands and the Animator back.</summary>
        private void End(string reason)
        {
            if (_phase == Phase.None) return;
            GripEdge edge = _edge;
            bool climbed = reason == "climbed";
            if (edge != null && _phase == Phase.Hang)
            {
                _lastPalmA = PalmAt(edge, _along, -1f); _lastPalmB = PalmAt(edge, _along, 1f); _lastOut = edge.Out;
                _handsOffAt = Time.time;
            }
            _phase = Phase.None;
            _edge = null;
            _jumpPressed = false;
            _pushFor = 0f;
            _airFor = 0f;
            if (_motor.Pull.HasValue) _motor.EndPull(Vector3.zero);
            if (_stance != null) _stance.Frozen = false;
            _lastEdge = edge;
            _releasedAt = Time.time;
            _mustLeave = !climbed;
            LastLetGo = reason;
            if (_posed && _animation != null && _animation.Playing && (_moves == null || _moves.Free))
            {
                // Climbed: standing on top, back to the legs (the climb clip ends crouched; the controller blends out).
                if (climbed) _animation.Resume();
                else _animation.ResumeInto(PlayerAnimation.Air);
            }
            _posed = false;
            _loose = 0f;
        }

        // ---------- the hands (CarryPose asks) ----------

        private float HandsShow => _phase == Phase.Hang
            ? Mathf.Clamp01((Time.time - _caughtAt) / Mathf.Max(0.01f, _s.handsFade))
            : 1f - Mathf.Clamp01((Time.time - _handsOffAt) / Mathf.Max(0.01f, _s.handsFade));

        public float CarryWeight
        {
            get
            {
                if (!isActiveAndEnabled) return 0f;
                float k = HandsShow;
                return k * k * (3f - 2f * k) * (1f - _s.shimmyHandsLoose * _loose);
            }
        }

        private Vector3 PalmAt(GripEdge edge, float along, float side)
        {
            float s = Scale;
            return edge.At(along + side * _s.handsApart * 0.5f * s) - edge.Out * (0.08f * s);
        }

        /// <summary>Both palms flat on the top of the edge, the fingers over it (away from the body), shoulder width apart.</summary>
        public bool CarryGoals(out HandGoal right, out HandGoal left)
        {
            right = left = default;
            if (_phase == Phase.Hang && _edge != null)
            {
                Vector3 inward = -_edge.Out;
                // The body faces the wall: its right is the edge's way that points to its right.
                float rightSide = Vector3.Dot(transform.right, _edge.Along) >= 0f ? 1f : -1f;
                right = new HandGoal { palm = PalmAt(_edge, _along, rightSide), fingers = inward, normal = Vector3.down };
                left = new HandGoal { palm = PalmAt(_edge, _along, -rightSide), fingers = inward, normal = Vector3.down };
                return true;
            }
            if (Time.time - _handsOffAt >= _s.handsFade || _lastOut == Vector3.zero) return false;
            bool aRight = Vector3.Dot(transform.right, _lastPalmA - _lastPalmB) >= 0f;
            right = new HandGoal { palm = aRight ? _lastPalmA : _lastPalmB, fingers = -_lastOut, normal = Vector3.down };
            left = new HandGoal { palm = aRight ? _lastPalmB : _lastPalmA, fingers = -_lastOut, normal = Vector3.down };
            return true;
        }
    }
}
