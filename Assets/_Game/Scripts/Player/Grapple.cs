using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's grappling hook (D-0572), his "my Goblin Adventure ... has a strong grappling hook setup that we can import": his Hookshot's
    /// feel (the hook whips out, bites, the rope snaps taut, the winch hauls the toy in; Jump lets go with the speed, near the end it
    /// vaults; firing again on the way chains to the next hold) on this game's motor. In his Goblin game it holds on placed points only;
    /// here it is also the way out of a sudden fall, so it holds on anything solid:
    /// - the top of something, or a side whose top is not far above: hauled up and over the edge, onto its feet;
    /// - a bare wall or a ceiling: the toy swings from it (the stick pumps, Jump flings).
    /// Q (pad: LB) in the air fires it where the view looks; with nothing there it looks round the middle of the view for a hold by itself.
    /// - a place made for it (HookSpot, D-0575) comes before all of these, from further off, and from the ground too.
    /// GrappleHud marks where it would go. Toys only: at life size these heights are a step. It works on its own button beside whatever is
    /// in the hands; found once (HookPickup), kept in the save slot as the paper plane is. In a Flat Zone (D-0648) it aims along the lane, where
    /// FlatAim aims, no further than the picture shows; what it pulls to and swings about is taken straight across on to the lane.
    /// WHY a line pull: PlayerMotor already has a mode where another script moves the body (ropes, the ledge grip), with its landing, its
    /// fling and the glider's rules worked out. What it looks and sounds like is GrappleLook, which this adds. Added to every player by the
    /// Shifter. Numbers: Resources/Grapple. (The Dart Line, D-0109, was never put into the game: this takes its place.)
    /// </summary>
    [DefaultExecutionOrder(-5)]   // with the rope: after the moves have said whether the body is free, before the motor moves it
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class Grapple : MonoBehaviour, IHangs
    {
        public enum State { Idle, Flying, Back, Latched, Pulling, Over, Swinging }
        public enum Moment { Fired, Bit, Chained, Taut, Missed, Home, Up, Vaulted, LetGo, Flung, Dropped }

        /// <summary>A place the hook would hold, or holds.</summary>
        public struct Hold
        {
            public Transform on;             // what it is in: it may move, so the points are in its own space
            public Vector3 tip, land;
            public Vector3 normal, inward;   // world: the face's way out; flat, from the edge on over the top
            public bool stands;              // somewhere to stand: hauled up onto it. Otherwise it swings from there
            public float cost;
            public HookSpot spot;            // a place made for it, or null
            public bool Gone => on == null || !on.gameObject.activeInHierarchy || (spot != null && !spot.Open);
            public Vector3 Tip => on != null ? on.TransformPoint(tip) : tip;
            public Vector3 Land => on != null ? on.TransformPoint(land) : land;
        }

        private const string SaveKey = "item:grappling-hook";   // cleared along with the slot's other finds (SaveGame.Clear)
        private const float Early = 0.15f, MaxStep = 1f / 60f, StandSlope = 0.62f, WallSlope = 0.45f, Never = float.NegativeInfinity;
        private static readonly HashSet<GameObject> Users = new HashSet<GameObject>();
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        private GrappleSettings _s;
        private PlayerMotor _motor; private PlayerInput _input; private CharacterController _cc; private Shifter _shifter; private PlayerMoves _moves;
        private PlayerStance _stance; private PlayerAnimation _animation; private Glider _glider; private RopeRider _rope; private Carrier _carrier;
        private Carryable _pocketed;
        private ItemSlot _slot;
        private bool _free, _partyPlayer, _slotOwned; private bool? _localOwnership; private int _restoredSlot = -1;

        private State _state;
        private Hold _to, _seen;
        private HookSpot _on;            // the made place it hangs on
        private bool _hits, _carried, _sees, _viaEdge, _posed;
        private Vector3 _tip, _missAt, _velocity, _edge, _hopFrom, _expected, _tipWas;
        private float _pressedAt = Never, _at, _pullFrom, _best, _stuck, _ropeLength, _ropeWant, _yaw, _nextLook, _widen;
        private bool _jump;

        public event Action<Moment, Vector3, Vector3> Happened;

        // ---------- what the look, the marker and the body read ----------

        public GrappleSettings Settings => _s;
        public State Now => _state;
        /// <summary>The hook is out of the gun.</summary>
        public bool Out => _state != State.Idle;
        /// <summary>It holds, and the toy hangs from it.</summary>
        public bool Riding => _state == State.Latched || _state == State.Pulling || _state == State.Swinging;
        public bool Reeling => _state == State.Back || _state == State.Pulling || (_state == State.Swinging && _ropeLength > _ropeWant + 0.01f);
        public Vector3 Tip => _tip;
        public Vector3 Velocity => _velocity;
        public Vector3 HandPoint => transform.TransformPoint(Hands);
        private static readonly Vector3 Hands = new Vector3(0f, 1.68f, 0.24f);   // overhead, so the body hangs from them (D-0590; before, in front of the face)
        public Vector3 Line { get; private set; } = Vector3.down;
        public Vector3 Push { get; private set; }
        private float _ropeLimit;
        private int _adjust;
        public bool Climbing => _state == State.Swinging && _adjust < 0;
        public bool Sliding => _state == State.Swinging && _adjust > 0;
        public float Scale => Mathf.Max(1e-4f, _motor.Scale);
        /// <summary>Degrees the view widens by now: more with speed (ShoulderCamera).</summary>
        public float ViewWiden => _widen;
        /// <summary>Where the next shot would hold; false when it could not be fired now or nothing is in reach.</summary>
        public bool Sees(out Hold hold) { hold = _seen; return _sees; }
        /// <summary>True while <paramref name="who"/>'s hook is out: both hands are on it, the weapon is away.</summary>
        public static bool Holds(GameObject who) => who != null && Users.Contains(who);
        /// <summary>This PC's player's hook, or null (the made places glint for it).</summary>
        public static Grapple Local { get; private set; }
        /// <summary>It could be fired this moment: in the air, or on the ground at a place made for it.</summary>
        public bool Ready => Able && (InTheAir || _motor.Grounded) && (_state == State.Idle || _state == State.Back || _state == State.Pulling || _state == State.Swinging);

        /// <summary>The player has one: their slot's, or a local grant (the console, a party, the Workshop's loan).</summary>
        public bool Owned => _s != null && (_free || (_localOwnership ?? (_slotOwned && UsesSaveSlot)));
        /// <summary>It is in the item slot, so its button fires it (D-0610).</summary>
        public bool Worn => Owned && (_slot == null || _slot.Wears(ItemSlot.Item.Hook));
        private bool UsesSaveSlot => Application.isPlaying && !_free && !_partyPlayer && !NetSession.InParty && PartyJoin.Current == null;

        private void Awake()
        {
            _s = GrappleSettings.Load();
            _motor = GetComponent<PlayerMotor>(); _input = _motor.Controls != null ? _motor.Controls : GetComponent<PlayerInput>(); _cc = GetComponent<CharacterController>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _animation); TryGetComponent(out _rope); TryGetComponent(out _carrier);
            string sceneName = gameObject.scene.name;
            _free = sceneName == TitleMenu.WorkshopScene;
            _partyPlayer = sceneName == NetSession.PartyScene || GetComponentInParent<NetPlayer>() != null;
            if (_s != null && !TryGetComponent(out GrappleLook _)) gameObject.AddComponent<GrappleLook>();
            if (_s != null && !TryGetComponent(out GrappleHud _)) gameObject.AddComponent<GrappleHud>();
            if (_s != null && !_free && !_partyPlayer && !TryGetComponent(out HookHint _)) gameObject.AddComponent<HookHint>();
        }

        private void Start() { TryGetComponent(out _glider); TryGetComponent(out _slot); }

        private void OnEnable()
        {
            if (_input != null) { _input.BlockPressed += OnFire; _input.Jump += OnJump; }
            _motor.Warped += OnWarped;
            _motor.Knocked += OnKnocked;
            if (Local == null || !Local.isActiveAndEnabled) Local = this;
            if (_shifter != null) _shifter.ShiftStarted += OnShiftStarted;
            SaveGame.Changed += OnSaveChanged;
            OnSaveChanged();
        }

        private void OnDisable()
        {
            Stop(Moment.Dropped, Vector3.zero, false);
            PutAway();
            if (_input != null) { _input.BlockPressed -= OnFire; _input.Jump -= OnJump; }
            _motor.Warped -= OnWarped;
            _motor.Knocked -= OnKnocked;
            if (Local == this) Local = null;
            if (_shifter != null) _shifter.ShiftStarted -= OnShiftStarted;
            SaveGame.Changed -= OnSaveChanged;
        }

        // ---------- having it ----------

        /// <summary>Found: kept in the active slot, and it says how to use it.</summary>
        public void Give()
        {
            if (_s == null || Owned) return;
            SetOwned(true);
            if (UsesSaveSlot) SaveGame.MarkSeen(SaveGame.Slot, SaveKey);
            if (_slot != null && _slot.Settings.newHookGoesIn) _slot.Wear(ItemSlot.Item.Hook);
            if (TryGetComponent(out ShiftCharge charge)) charge.ShowHint(string.Format(_s.gotWords, KeyName), ToastKind.Got, _s.gotTitle);
        }

        /// <summary>Changes it live, without the save (the console, New Game's reset).</summary>
        public void SetOwned(bool owned) { _localOwnership = owned; if (!Owned && Out) { Stop(Moment.Dropped, Vector3.zero, false); PutAway(); } }
        internal void RestoreSlotOwnership(int slot) => ReadSlot(slot, true);
        private void OnSaveChanged() => ReadSlot(SaveGame.Slot, false);
        private void ReadSlot(int slot, bool force)
        {
            if (!UsesSaveSlot) return;
            bool owned = SaveGame.Seen(slot, SaveKey);
            if (!force && _restoredSlot == slot && _slotOwned == owned) return;
            _restoredSlot = slot; _slotOwned = owned; _localOwnership = null;
        }

        /// <summary>The button's name on the device used last.</summary>
        public static string KeyName => DrivingHud.UsingPad() ? "LB" : "Q";

        // ---------- the presses ----------

        private void OnFire()
        {
            if (Time.timeScale <= 0f || !Owned) return;
            if (Worn) _pressedAt = Time.time;
            else if (!_motor.Grounded && InTheAir && (_glider == null || !_glider.Gliding) && CanUse) _slot.Missed(ItemSlot.Item.Hook);
        }
        private void OnJump() { if (Time.timeScale > 0f && (Riding || _state == State.Over || _carried)) { _jump = true; _motor.KeepAirJump(_s.planeWaits); } }   // D-0623: a second quick press opens nothing
        /// <summary>The hook is on its way to something it will hold (D-0623: no parachute in that moment).</summary>
        public bool Reaching => _state == State.Flying && _hits;
        private void OnWarped(Vector3 at, Quaternion facing) { Stop(Moment.Dropped, Vector3.zero, false); PutAway(); }
        /// <summary>A hit that shoves it knocks it off the line, the way it was shoved.</summary>
        private void OnKnocked(Vector3 shove) { if (Mine && shove.sqrMagnitude > 1f) Stop(Moment.Dropped, shove + _velocity * 0.25f, true); }
        private void OnShiftStarted(ShiftSize size) { Stop(Moment.LetGo, _velocity, true); if (size != ShiftSize.Toy) PutAway(); }

        private bool Mine => Riding || _state == State.Over || _carried;   // the motor's pull is ours
        private bool InTheAir => Mine || (!_motor.Grounded && !_motor.HoldAt.HasValue && (!_motor.Pull.HasValue || (_rope != null && _rope.Riding)));
        private bool Able => Worn && CanUse;
        private bool CanUse => isActiveAndEnabled && _motor.isActiveAndEnabled && _cc.enabled && (_shifter == null || (_shifter.Size == ShiftSize.Toy && (!_shifter.Shifting || _shifter.Progress > 0.6f)))
            && GameMode.OnFoot && !PauseMenu.IsOpen && !TitleMenu.IsOpen && (_moves == null || _moves.Free || _moves.Current == PlayerMoves.Move.Block) && !Grabbable.Holds(gameObject);

        // ---------- every frame ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _s == null) return;
            float s = Scale;
            if (Out && !Able) { bool gone = !_motor.isActiveAndEnabled || !_cc.enabled; Stop(Moment.Dropped, _velocity * 0.3f, !gone); PutAway(); }
            float fast = Riding || _state == State.Over ? Mathf.Clamp01(_velocity.magnitude / (_s.pullSpeed * s)) : 0f;
            _widen = Mathf.Lerp(_widen, _s.viewWiden * fast, 1f - Mathf.Exp(-(fast > 0f ? 7f : 4f) * dt));
            if (_widen < 0.01f) _widen = 0f;

            bool fire = Time.time - _pressedAt <= Early, ready = Ready;
            if (!ready) _sees = false;
            else if (fire || Time.time >= _nextLook) { _nextLook = Time.time + 0.045f; _sees = Look(s, out _seen); }

            switch (_state)
            {
                case State.Idle:
                    if (fire && ready && (_sees || InTheAir)) Fire(s, false);
                    break;
                case State.Back:
                    _tip = Vector3.MoveTowards(_tip, Muzzle, _s.hookSpeed * 1.4f * s * dt);
                    if ((_tip - Muzzle).sqrMagnitude < 0.09f * s * s) { PutAway(); Tell(Moment.Home, Muzzle); }
                    if (fire && ready && (_sees || InTheAir)) Fire(s, false);
                    break;
                case State.Flying: Fly(s, dt); break;
                case State.Latched:
                    if (_to.Gone) { Stop(Moment.Dropped, _velocity, true); break; }
                    _tip = _to.Tip; Aim();
                    _motor.SetPull(_velocity * 0.15f);
                    if (Time.time - _at >= _s.latchPause) { _state = State.Pulling; _at = Time.time; _best = float.MaxValue; _stuck = 0f; Tell(Moment.Taut, _tip); }
                    break;
                case State.Pulling:
                    if (_jump) { if ((Goal(s) - transform.position).magnitude <= _s.vaultNear * s) Vault(s); else LetGo(s); break; }
                    if (fire && _sees) { Fire(s, true); break; }
                    Pull(s, dt);
                    break;
                case State.Over:
                    if (_jump && Time.time - _at < _s.hopSeconds * 0.6f) Vault(s); else Hop(s, dt);
                    break;
                case State.Swinging:
                    if (_jump) { Vector3 v = _velocity; v.y = Mathf.Max(v.y, 0f) + _s.swingHop * s; Stop(Moment.Flung, v, true); break; }
                    if (fire && _sees) { Fire(s, true); break; }
                    Swing(s, dt);
                    break;
            }
            _jump = false;
        }

        private Vector3 Muzzle => transform.TransformPoint(new Vector3(0.1f, 1.35f, 0.75f));
        private void Tell(Moment what, Vector3 at, Vector3 normal = default) => Happened?.Invoke(what, at, normal);

        // ---------- firing ----------

        private void Fire(float s, bool chain)
        {
            _pressedAt = Never;
            Leave();
            if (!Out) { Users.Add(gameObject); if (_carrier != null) { Carryable tool = _carrier.Pocket(); if (tool != null) _pocketed = tool; } }
            _hits = _sees;
            if (_hits) _to = _seen;
            else
            {
                Transform view = _motor.View;
                Vector3 way = _motor.InFlat ? FlatWay(out _) : view != null ? view.forward : transform.forward, from = _motor.OnLane(Chest);
                _missAt = Cast(from, way, Reach * s, out RaycastHit hit) ? hit.point : from + way * (Reach * s);
            }
            _tip = Muzzle;
            _carried = chain;
            _state = State.Flying; _at = Time.time;
            if (chain && _posed) { _posed = false; if (_animation != null && _animation.Playing) _animation.ResumeInto(PlayerAnimation.Air); }
            Tell(Moment.Fired, _tip);
        }

        private void Fly(float s, float dt)
        {
            if (_carried)
            {
                if (_jump) { LetGo(s); return; }
                _velocity += Vector3.down * (_motor.Gravity * _s.coastGravity * dt);
                _motor.SetPull(_velocity);
            }
            if (_hits && _to.Gone) { _hits = false; _missAt = _tip; }
            Vector3 to = _hits ? _to.Tip : _missAt;
            // what it is after may move, and faster than the hook (a blade of the running fan): the longer it is out, the faster it goes
            _tip = Vector3.MoveTowards(_tip, to, (_s.hookSpeed + (_hits ? Mathf.Max(0f, Time.time - _at - 0.45f) * 1200f : 0f)) * s * dt);
            if ((_tip - to).sqrMagnitude > 1e-4f * s * s) return;
            if (_hits) { Bite(s); return; }
            Tell(Moment.Missed, _tip);
            if (_carried) Stop(Moment.LetGo, _velocity, true); else _state = State.Back;
        }

        /// <summary>It holds: whatever had the body lets go, and the line takes it with the speed it came in with.</summary>
        private void Bite(float s)
        {
            Vector3 came = _carried ? _velocity : _motor.Pull ?? _motor.Velocity;
            if (!_to.stands && _motor.Grounded) came.y = Mathf.Max(came.y, 7f * s);   // off the ground first, so the feet do not catch
            _on = _to.spot; if (_on != null) _on.Bitten(transform);
            if (_rope != null && _rope.Riding) _rope.LetGo();
            if (_glider != null && _glider.Gliding) _glider.FoldNow("line");
            if (_stance != null && _stance.Crouched && _stance.StandFits()) _stance.Set(false);
            Tell(_carried ? Moment.Chained : Moment.Bit, _to.Tip, _to.normal);
            _carried = false;
            _velocity = came;
            _motor.SetPull(came * 0.15f);
            _motor.PullOwnsJump = true;
            _at = Time.time;
            _expected = HandPoint;
            Aim();
            int hang = _animation != null && _animation.Has(PlayerAnimation.HookSwing) ? PlayerAnimation.HookSwing : PlayerAnimation.RopeHang;   // D-0590: the body swings (RopeBody says how far)
            _posed = _animation != null && _animation.Has(hang);
            if (_posed) _animation.Play(hang, 1f);
            if (!_to.stands) { StartSwing(s); return; }
            FindEdge(s);
            _pullFrom = Mathf.Clamp(Vector3.Dot(came, (Goal(s) - transform.position).normalized), _s.pullStart * s, _s.pullSpeed * s);
            _state = State.Latched;
        }

        /// <summary>The way the line runs and the body faces.</summary>
        private void Aim()
        {
            Vector3 along = HandPoint - _tip;
            if (along.sqrMagnitude > 1e-6f) Line = along.normalized;
            Vector3 flat = new Vector3(-along.x, 0f, -along.z);
            if (_state != State.Swinging && flat.sqrMagnitude > 0.05f) _yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            _motor.PullYaw = _yaw;
        }

        // ---------- hauled up onto something ----------

        /// <summary>From below, the way up is round the edge: under it first, then over. The edge is where the top ends on the toy's side.</summary>
        private void FindEdge(float s)
        {
            Vector3 land = _motor.OnLane(_to.Land), feet = transform.position, back = new Vector3(feet.x - land.x, 0f, feet.z - land.z);
            float far = back.magnitude;
            _viaEdge = false; _edge = land;
            if (_to.spot != null && _to.spot.Edge(out Vector3 given))   // a made place says which edge
            {
                Vector3 over = _motor.FlatWish(new Vector3(land.x - given.x, 0f, land.z - given.z));
                if (over.sqrMagnitude > 1e-4f && feet.y < land.y + 0.3f * s) { _viaEdge = true; _to.inward = over.normalized; _edge = _to.on != null ? _to.on.InverseTransformPoint(given) : given; }
                return;
            }
            if (feet.y > land.y + 0.3f * s || far < 0.2f * s) { if (feet.y > land.y + 0.3f * s) return; back = -_to.inward; far = 6f * s; }
            back.Normalize();
            Vector3 last = land;
            for (float d = 0.4f * s; d < far; d += 0.4f * s)
            {
                if (!Cast(land + back * d + Vector3.up * (0.9f * s), Vector3.down, 1.9f * s, out RaycastHit top) || top.normal.y < StandSlope) { _viaEdge = true; break; }
                last = land + back * d;
            }
            if (!_viaEdge) return;
            _edge = last + back * (0.4f * s); _edge.y = land.y;
            _to.inward = -back;
            _edge = _to.on != null ? _to.on.InverseTransformPoint(_edge) : _edge;
        }

        private Vector3 Edge => _to.on != null ? _to.on.TransformPoint(_edge) : _edge;

        /// <summary>Where the pull takes the feet: under the edge (the hands at it), or straight to the spot.</summary>
        private Vector3 Goal(float s) => _motor.OnLane(_viaEdge ? Edge - _to.inward * ((_cc.radius + 0.35f) * s) + Vector3.down * (1.15f * s) : _to.Land + Vector3.up * (0.05f * s));

        private void Pull(float s, float dt)
        {
            if (_to.Gone) { Stop(Moment.Dropped, _velocity, true); return; }
            _tip = _to.Tip; Aim();
            Vector3 feet = transform.position, to = Goal(s) - feet;
            float left = to.magnitude, ramp = Mathf.SmoothStep(0f, 1f, (Time.time - _at) / Mathf.Max(0.01f, _s.pullRamp)), speed = Mathf.Lerp(_pullFrom, _s.pullSpeed * s, ramp);
            if (left < _s.easeIn * s) speed *= Mathf.Lerp(0.5f, 1f, left / (_s.easeIn * s));
            if (left <= speed * dt + 0.25f * s) { if (_viaEdge) StartHop(); else Arrive(s); return; }
            if (left < _best - 0.05f * s) { _best = left; _stuck = 0f; }
            else if ((_stuck += dt) > _s.snagSeconds)
            {
                // caught on something: over it if the edge is right there, else off with a hop
                if ((_to.Land - feet).magnitude < 7f * s) StartHop(); else LetGo(s);
                return;
            }
            _velocity = to / left * speed;
            _motor.SetPull(_velocity);
        }

        private void StartHop()
        {
            _state = State.Over; _at = Time.time; _hopFrom = transform.position;
            if (_posed && _animation != null && _animation.Playing) _animation.ResumeInto(PlayerAnimation.Air);
            _posed = false;
        }

        /// <summary>Up, then over the edge, onto its feet.</summary>
        private void Hop(float s, float dt)
        {
            if (_to.Gone) { Stop(Moment.Dropped, _velocity, true); return; }
            _tip = _to.Tip;
            float k = Mathf.Clamp01((Time.time - _at + dt) / Mathf.Max(0.05f, _s.hopSeconds));
            Vector3 land = _motor.OnLane(_to.Land) + Vector3.up * (0.04f * s), p = Vector3.Lerp(_hopFrom, land, Mathf.SmoothStep(0f, 1f, k));
            float rim = _viaEdge ? Mathf.Max(0f, Edge.y - land.y) : 0f;   // an edge higher than what is behind it (a ship's bow)
            p.y = Mathf.Lerp(_hopFrom.y, land.y, Mathf.Sin(k * Mathf.PI * 0.5f)) + Mathf.Sin(k * Mathf.PI) * (_s.hopRise * s + rim * 1.7f);
            _velocity = Vector3.ClampMagnitude((p - transform.position) / dt, 70f * s);
            _motor.SetPull(_velocity);
            if (k >= 1f) Arrive(s);
        }

        private void Arrive(float s)
        {
            Vector3 on = _viaEdge ? _to.inward * (3f * s) : Vector3.zero;
            Stop(Moment.Up, on + Vector3.down * (2f * s), true);
        }

        // ---------- swinging ----------

        private void StartSwing(float s)
        {
            Vector3 tip = _motor.OnLane(_to.Tip);
            _state = State.Swinging; _tipWas = _to.Tip; _stuck = 0f;
            _ropeLength = Mathf.Max(_s.swingRopeLeast * s, Vector3.Distance(HandPoint, tip));
            // no longer than leaves the feet off the floor at the bottom
            float under = 0f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 clear = i == 2 ? transform.position + Vector3.up * (0.3f * s) : tip + new Vector3(_to.normal.x, 0f, _to.normal.z) * ((i == 0 ? 1.4f : 5f) * s) + Vector3.down * (0.3f * s);
                under = Mathf.Max(under, Cast(clear, Vector3.down, 200f * s, out RaycastHit floor) ? tip.y - floor.point.y : 200f * s);
            }
            float most = _to.spot != null && _to.spot.Rope > 0f ? _to.spot.Rope : _s.swingRope;
            _ropeWant = Mathf.Clamp(under - (_s.swingFloor + Hands.y) * s, Mathf.Min(_s.swingRopeLeast, most) * s, most * s);
            // Keep the original landing clearance, including any shorter authored rope.
            _ropeLimit = _ropeWant;
            _ropeWant = Mathf.Min(_ropeLength, _ropeLimit);
            _adjust = 0;
            Vector3 v = new Vector3(_velocity.x, 0f, _velocity.z);
            if (v.sqrMagnitude < s * s) v = new Vector3(tip.x - transform.position.x, 0f, tip.z - transform.position.z);
            if (v.sqrMagnitude > 1e-4f) _yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            Tell(Moment.Taut, tip);
        }

        /// <summary>A pendulum on a rope that can go slack: gravity and the stick's push on the hands, the rope pulls only when it is
        /// tight, the winch takes it in. What the body meets on the way takes the speed and gives some back.</summary>
        private void Swing(float s, float dt)
        {
            if (_to.Gone) { Stop(Moment.Dropped, _velocity, true); return; }
            if (_on != null && _on.Frees) { Stop(Moment.LetGo, _on.Throw != Vector3.zero ? _on.Throw * s : new Vector3(_velocity.x * 0.5f, 2f * s, _velocity.z * 0.5f), true); return; }   // the ride's end
            _tip = _to.Tip;
            Vector3 drift = _on != null && _on.Shakes ? Vector3.zero : _motor.FlatWish(Vector3.ClampMagnitude((_tip - _tipWas) / dt, 60f * s)); _tipWas = _tip;   // what it hangs from may be on its way (a trolley, a fan's blade): the swing is about that
            Vector3 anchor = _motor.OnLane(_tip + new Vector3(_to.normal.x, 0f, _to.normal.z) * (0.7f * s)), hands = _motor.OnLane(HandPoint);   // a body's width off the wall, so it does not scrape along it
            Vector3 missed = _motor.OnLane(_expected) - hands;
            if (missed.sqrMagnitude > 0.0025f * s * s && Time.time - _at > 0.05f)
            {
                Vector3 off = missed.normalized; float into = Vector3.Dot(_velocity, off);
                if (into > 0f) _velocity -= off * (into * (1f + _s.wallBounce));
                if (into > 9f * s) Tell(Moment.Missed, hands + off * (0.6f * s));   // a knock
            }
            _adjust = 0;
            // Finish the automatic catch before accepting a climb. A snag can leave
            // more line out than is safe to pay out again.
            if (_input != null && _ropeLength <= _ropeWant + 0.001f * s && _s.swingClimbSpeed > 0f)
            {
                int direction = (_input.CrouchHeld ? 1 : 0) - (_input.Sprint ? 1 : 0);
                float least = Mathf.Min(_ropeLimit, _s.climbLeast * s);
                if ((direction < 0 && _ropeLength > least) || (direction > 0 && _ropeLength < _ropeLimit))
                {
                    _adjust = direction;
                    _ropeWant = Mathf.MoveTowards(_ropeLength, direction < 0 ? least : _ropeLimit,
                        _s.swingClimbSpeed * s * dt);
                    if (direction > 0) _ropeLength = _ropeWant;
                }
            }
            float over = Mathf.Max(0f, _ropeLength - _ropeWant);   // still to be wound in
            if (over < 0.5f * s && _on != null) _on.Hung();
            if (over < 0.1f * s && Time.time - _at > 0.8f) Toasts.OnceFor(this, "hook-rope", "<b>Sprint</b> climbs the rope, <b>Crouch</b> slides down it. <b>Jump</b> lets go with your swing.", ToastKind.Tip, "On the rope");   // D-0664, his "climb up and down it": it could, and nothing said so
            if (_cc.isGrounded && over < 0.5f * s && Time.time - _at > 0.25f && _velocity.y <= 0.5f * s) { Stop(Moment.Dropped, new Vector3(_velocity.x, 0f, _velocity.z) * 0.6f, true); return; }

            // caught under something on the way in: the winch gives up, and it hangs there on as much rope as there is
            float reachNow = Vector3.Distance(hands, anchor);
            if (reachNow > _ropeLength + 1.2f * s && missed.sqrMagnitude > 0.0025f * s * s) { if ((_stuck += dt) > _s.snagSeconds) { _stuck = 0f; _ropeLength = _ropeWant = reachNow; _velocity = drift; } }
            else _stuck = 0f;

            Push = _input != null ? _motor.Stick(_input.Move) : Vector3.zero;
            _ropeLength = Mathf.MoveTowards(_ropeLength, Mathf.Min(_ropeLength, _ropeWant), Mathf.Min(_s.swingReel * s + over * _s.swingReelMore, _s.swingMost * s) * dt);
            Vector3 at = hands;
            int slices = Mathf.Max(1, Mathf.CeilToInt(dt / MaxStep));
            float h = dt / slices;
            for (int i = 0; i < slices; i++)
            {
                Vector3 hook = anchor - drift * (dt - h * (i + 1)), along = at - hook; float r = along.magnitude; Vector3 rope = r > 1e-4f ? along / r : Vector3.down;
                bool taut = r >= _ropeLength - 0.05f * s;
                Vector3 push = Push * (_s.swingPush * s);
                _velocity += (Vector3.down * (_motor.Gravity * _s.swingGravity) + (taut ? Vector3.ProjectOnPlane(push, rope) : push * 0.5f)) * h;
                _velocity /= 1f + _s.swingDamping * h;
                if (taut)
                {
                    float wide = Vector3.Angle(Vector3.down, rope);
                    Vector3 up = Vector3.ProjectOnPlane(Vector3.up, rope);
                    if (wide > _s.swingAngle && up.sqrMagnitude > 1e-6f) { up.Normalize(); float rise = Vector3.Dot(_velocity - drift, up); if (rise > 0f) _velocity -= up * rise; }   // no wider than this
                }
                Vector3 next = at + _velocity * h, reach = next - hook;
                if (reach.magnitude > _ropeLength)
                {
                    Vector3 outward = reach.normalized, v = (hook + outward * _ropeLength - at) / h;
                    v = drift + Vector3.ClampMagnitude(v - drift, _s.swingMost * s);
                    next = at + v * h;
                    float inward = -Vector3.Dot(v - drift, outward);
                    if (inward > 0f) v += outward * (inward * 0.75f);   // the winch's pull is not thrown on past the hook
                    _velocity = v;
                }
                at = next;
            }
            _expected = at;
            _motor.SetPull((at - hands) / dt);
            Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z);
            if (Push.sqrMagnitude > 0.04f) flat = Push * (4f * s);
            if (flat.sqrMagnitude > 4f * s * s) _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 300f * dt);
            Aim();
        }

        // ---------- letting go ----------

        private void LetGo(float s)
        {
            Vector3 v = _velocity * _s.letGoCarry;
            v.y = Mathf.Max(v.y, 0f) * 0.5f + _s.letGoHop * s;
            Stop(Moment.LetGo, v, true);
        }

        private void Vault(float s) => Stop(Moment.Vaulted, _to.inward * (_s.vaultAhead * s) + Vector3.up * (_s.vaultUp * s), true);

        /// <summary>Off the line, at <paramref name="speed"/>; the hook winds back in by itself.</summary>
        private void Stop(Moment why, Vector3 speed, bool flies)
        {
            Leave();
            if (Mine)
            {
                bool hop = why != Moment.Up && why != Moment.Dropped;
                if (_motor.Pull.HasValue) { if (flies && hop) _motor.Fling(speed, _s.flingSteer, _s.flingDrag); else _motor.EndPull(flies ? speed : Vector3.zero); }
                if (_posed && _animation != null && _animation.Playing && (_moves == null || _moves.Free)) _animation.ResumeInto(PlayerAnimation.Air);
                _posed = false;
                Tell(why, transform.position);
            }
            _velocity = speed;
            _carried = false; _jump = false; Push = Vector3.zero;
            if (Out) { _state = State.Back; _at = Time.time; }
        }

        private void Leave() { HookSpot was = _on; _on = null; if (was != null) was.Loosed(); }

        /// <summary>The hook is home: the gun goes away, and the tool it took the place of comes back.</summary>
        private void PutAway()
        {
            _state = State.Idle; _carried = false; _sees = false;
            Users.Remove(gameObject);
            if (_pocketed != null && _carrier != null) _carrier.TakeBack(_pocketed);
            _pocketed = null;
        }

        // ---------- where it would hold ----------

        private Vector3 Chest => transform.position + Vector3.up * (1.2f * Scale);

        /// <summary>The spot in the middle of the view; with nothing to hold there, the best one round it.</summary>
        private bool Look(float s, out Hold best)
        {
            best = default;
            Transform view = _motor.View;
            if (view == null) return false;
            Vector3 eye = view.position, ahead = view.forward, chest = Chest;
            if (_motor.InFlat) return LookAlongLane(_motor.OnLane(chest), s, out best);
            if (Made(eye, ahead, chest, s, out best)) return true;
            if (!InTheAir) return false;
            if (Try(eye, ahead, chest, s, 0f, out best)) return true;
            bool found = false;
            for (int ring = 1; ring <= 4; ring++)
            {
                float off = _s.assistDegrees * ring / 4f; int n = 4 + ring * 2;
                if (found && best.cost < off) break;   // nothing further out can beat it
                for (int i = 0; i < n; i++)
                {
                    Vector3 way = Quaternion.AngleAxis(360f * i / n + ring * 17f, ahead) * (Quaternion.AngleAxis(off, view.up) * ahead);
                    if (!Try(eye, way, chest, s, off, out Hold h) || (found && h.cost >= best.cost)) continue;
                    best = h; found = true;
                }
            }
            return found;
        }

        // ---------- side-on (D-0648) ----------

        private FlatAim _flatAim;
        /// <summary>How far it holds, own units: side-on no further than the picture shows.</summary>
        private float Reach => _motor.InFlat ? Mathf.Min(_s.reach, _s.flatReach) : _s.reach;

        /// <summary>The way it is aimed along the lane: at the cursor or where the right stick points; with neither, up ahead of him.</summary>
        private Vector3 FlatWay(out bool aimed)
        {
            if (_flatAim == null) TryGetComponent(out _flatAim);
            aimed = _flatAim != null && _flatAim.Active && _flatAim.From != FlatAim.Source.Rest;
            if (aimed) return _flatAim.Forward;
            Vector3 along = _motor.LaneAlong; if (Vector3.Dot(transform.forward, along) < 0f) along = -along;
            float up = _s.flatRestDegrees * Mathf.Deg2Rad; return along * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
        }

        /// <summary>As Look, in the lane's plane: straight along the aim, then up and down from it.</summary>
        private bool LookAlongLane(Vector3 chest, float s, out Hold best)
        {
            Vector3 ahead = FlatWay(out bool aimed), turn = _motor.Flat.Value.normal;
            if (Made(chest, ahead, chest, s, out best)) return true;
            if (!InTheAir) return false;
            if (Try(chest, ahead, chest, s, 0f, out best)) return true;
            float wide = aimed ? _s.assistDegrees : _s.flatRestAssist; bool found = false;
            for (float off = 3f; off <= wide && !found; off += 3f)
                for (int side = -1; side <= 1; side += 2)
                    if (Try(chest, Quaternion.AngleAxis(off * side, turn) * ahead, chest, s, off, out Hold h) && (!found || h.cost < best.cost)) { best = h; found = true; }
            return found;
        }

        /// <summary>A made place counts side-on when it is by the lane, and he would come down on its top there.</summary>
        private bool ByLane(HookSpot spot, float s)
        {
            float most = _s.flatBeside * s; if ((spot.Point - _motor.OnLane(spot.Point)).sqrMagnitude > most * most) return false;
            return !spot.Stands || Cast(_motor.OnLane(spot.Land) + Vector3.up * (0.9f * s), Vector3.down, 1.9f * s, out RaycastHit top) && top.normal.y >= StandSlope;
        }

        /// <summary>Of the places made for it (HookSpot): the one nearest the middle of the view, if it is near enough to that, in reach and in sight.</summary>
        private bool Made(Vector3 eye, Vector3 ahead, Vector3 chest, float s, out Hold best)
        {
            best = default;
            float least = float.MaxValue, wide = InTheAir ? _s.spotDegrees : _s.spotDegreesStanding;
            foreach (HookSpot spot in HookSpot.All)
            {
                if (!spot.Open || spot == _on) continue;
                Vector3 to = spot.Point - chest; float far = to.magnitude;
                if (far > (_motor.InFlat ? Mathf.Min(spot.Reach, _s.flatReach * 1.4f) : spot.Reach) * s || far < _s.nearest * s) continue;
                float off = Vector3.Angle(ahead, spot.Point - eye), cost = off + far / s * 0.05f;
                if (off > wide || cost >= least || _motor.InFlat && !ByLane(spot, s)) continue;
                if (Cast(chest, to / far, Mathf.Max(0.1f, far - 1.8f * s), out _)) continue;   // something is in the way
                if (spot.Stands ? !Passes(chest, spot, s) : _motor.Grounded && !Fits(chest, to / far, far - (Mathf.Max(spot.Rope, _s.swingRopeLeast) + 1f) * s, s)) continue;
                Vector3 land = spot.Stands ? spot.Land : spot.Point, flat = new Vector3(land.x - chest.x, 0f, land.z - chest.z);
                least = cost;
                best = new Hold { on = spot.transform, normal = Vector3.down, spot = spot, cost = off };
                Keep(ref best, spot.Point, land, flat.sqrMagnitude > 1e-4f ? flat.normalized : transform.forward, spot.Stands);
            }
            return least < float.MaxValue;
        }

        /// <summary>The body gets through to under the edge of a made place: only then is it offered, so a haul does not end under a hoop's rim.</summary>
        private bool Passes(Vector3 chest, HookSpot spot, float s)
        {
            Vector3 land = spot.Land, goal = land + Vector3.up * (1.2f * s);
            if (transform.position.y < land.y + 0.3f * s && (spot.Edge(out Vector3 edge) || Rim(land, transform.position, s, out edge)))
            {
                Vector3 out_ = new Vector3(edge.x - land.x, 0f, edge.z - land.z);
                if (out_.sqrMagnitude > 1e-4f) goal = edge + out_.normalized * ((_cc.radius + 0.35f) * s) + Vector3.up * (0.05f * s);
            }
            Vector3 way = goal - chest; float far = way.magnitude;
            return far < 0.5f * s || Fits(chest, way / far, far, s);
        }

        /// <summary>Where the top it would land on ends on the toy's side.</summary>
        private bool Rim(Vector3 land, Vector3 feet, float s, out Vector3 edge)
        {
            edge = default;
            Vector3 back = new Vector3(feet.x - land.x, 0f, feet.z - land.z); float far = back.magnitude;
            if (far < 0.2f * s) return false;
            back /= far;
            for (float d = 0.4f * s; d < far; d += 0.4f * s)
                if (!Cast(land + back * d + Vector3.up * (0.9f * s), Vector3.down, 1.9f * s, out RaycastHit top) || top.normal.y < StandSlope) { edge = land + back * d; return true; }
            return false;
        }

        /// <summary>Nothing solid in the way of a body as wide as the toy's; loose things do not count.</summary>
        private bool Fits(Vector3 from, Vector3 way, float far, float s)
        {
            if (far <= 0f) return true;
            int n = Physics.SphereCastNonAlloc(from, 0.27f * s, way, Hits, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = Hits[i];
                if (h.distance <= 0.01f * s || h.transform.IsChildOf(transform) || (h.rigidbody != null && !h.rigidbody.isKinematic)) continue;
                return false;
            }
            return true;
        }

        private bool Try(Vector3 eye, Vector3 way, Vector3 chest, float s, float off, out Hold hold)
        {
            hold = default;
            Vector3 from = eye + way * Mathf.Max(0f, Vector3.Dot(chest - eye, way));   // from beside the toy on: not what is between it and the camera
            float reach = Reach * s;
            if (!Cast(from, way, reach * 1.15f, out RaycastHit hit) || !Bites(hit)) return false;
            float far = (hit.point - chest).magnitude;
            if (far > reach || far < _s.nearest * s) return false;
            if (Riding && (hit.point - _tip).sqrMagnitude < 9f * s * s) return false;   // the hold it is on
            if (!Judge(hit, chest, s, out hold)) return false;
            hold.cost = off + (hold.stands ? 0f : 5f) + Mathf.Max(0f, (chest.y - hold.Tip.y) / s - 4f) * 0.3f;   // helping out: up rather than down, on its feet rather than hanging
            return true;
        }

        private bool Judge(RaycastHit hit, Vector3 chest, float s, out Hold hold)
        {
            hold = new Hold { on = hit.transform, normal = hit.normal };
            Vector3 away = new Vector3(hit.point.x - chest.x, 0f, hit.point.z - chest.z);
            Vector3 inward = away.sqrMagnitude > 1e-4f ? away.normalized : transform.forward;
            if (hit.normal.y >= StandSlope)
            {
                if (!Room(hit.point, inward, s, out Vector3 feet) && !Room(hit.point, -inward, s, out feet)) return false;
                Keep(ref hold, hit.point, feet, inward, true);
                return true;
            }
            if (hit.normal.y > -WallSlope)
            {
                Vector3 face = _motor.FlatWish(new Vector3(-hit.normal.x, 0f, -hit.normal.z)).normalized; if (face.sqrMagnitude < 0.5f) face = inward;
                if (Top(hit, face, chest, s, out Vector3 lip, out Vector3 feet)) { Keep(ref hold, lip, feet, face, true); return true; }
            }
            // a bare wall: well above the toy, so there is a rope to swing on; a ceiling: where it is
            Vector3 tip = hit.point;
            float least = chest.y + _s.wallRise * s;
            if (hit.normal.y > -WallSlope && tip.y < least)
            {
                Vector3 higher = new Vector3(tip.x, least, tip.z) - chest;
                higher = Vector3.ClampMagnitude(higher, Reach * s);
                if (Cast(chest, higher.normalized, higher.magnitude + 3f * s, out RaycastHit high) && Bites(high) && high.normal.y < 0.3f) { tip = high.point; hold.on = high.transform; hold.normal = high.normal; }
            }
            if (tip.y < chest.y + 3f * s) return false;
            Keep(ref hold, tip, tip, inward, false);
            return true;
        }

        private static void Keep(ref Hold hold, Vector3 tip, Vector3 land, Vector3 inward, bool stands)
        {
            hold.tip = hold.on != null ? hold.on.InverseTransformPoint(tip) : tip;
            hold.land = hold.on != null ? hold.on.InverseTransformPoint(land) : land;
            hold.inward = inward; hold.stands = stands;
        }

        /// <summary>A side was hit: the lowest place to stand on that is no more than Ledge Up above the spot, seen from the toy.</summary>
        private bool Top(RaycastHit hit, Vector3 inward, Vector3 chest, float s, out Vector3 lip, out Vector3 feet)
        {
            lip = feet = default;
            float up = _s.ledgeUp * s, best = float.MaxValue;
            for (int deep = 0; deep < 2; deep++)
            {
                Vector3 over = hit.point + inward * ((deep == 0 ? 0.7f : 2f) * s);
                int n = Physics.RaycastNonAlloc(over + Vector3.up * up, Vector3.down, Hits, up + 0.2f * s, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (n == 0) continue;
                _tops.Clear();
                for (int i = 0; i < n; i++) if (Hits[i].normal.y >= StandSlope && Hits[i].point.y > hit.point.y - 0.3f * s && Bites(Hits[i]) && !Hits[i].transform.IsChildOf(transform)) _tops.Add(Hits[i].point);
                foreach (Vector3 top in _tops)
                {
                    if (top.y >= best || !Room(top, inward, s, out Vector3 stand)) continue;
                    // where that top ends on this side: it may stick out over the face that was hit (a desk's, a mattress)
                    Vector3 edge = stand; bool ends = false;
                    for (float d = 0.4f * s; d < 15f * s && !ends; d += 0.4f * s)
                    {
                        if (Cast(stand - inward * d + Vector3.up * (0.9f * s), Vector3.down, 1.9f * s, out RaycastHit on) && on.normal.y >= StandSlope) edge = on.point; else ends = true;
                    }
                    if (!ends) continue;
                    edge -= inward * (0.2f * s);
                    Vector3 see = edge - inward * (0.5f * s) + Vector3.up * (0.15f * s) - chest;
                    if (Cast(chest, see.normalized, see.magnitude, out _)) continue;   // something is in the way
                    best = top.y; lip = edge; feet = stand;
                }
                if (best < float.MaxValue) return true;
            }
            return false;
        }
        private static readonly List<Vector3> _tops = new List<Vector3>();

        /// <summary>A spot on the floor at <paramref name="at"/>, or a little further that way, where the toy fits.</summary>
        private bool Room(Vector3 at, Vector3 inward, float s, out Vector3 feet)
        {
            float r = _cc.radius * 0.92f * s, tall = _cc.height * s;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = at + inward * (i * 0.5f * s);
                if (!Cast(p + Vector3.up * (1.1f * s), Vector3.down, 2f * s, out RaycastHit floor) || floor.normal.y < StandSlope || !Bites(floor)) continue;
                Vector3 low = floor.point + Vector3.up * (r + 0.08f * s), high = floor.point + Vector3.up * (tall - r);
                if (Physics.CheckCapsule(low, high, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                feet = floor.point;
                return true;
            }
            feet = default;
            return false;
        }

        /// <summary>The nearest solid thing that way which is not the player.</summary>
        private bool Cast(Vector3 from, Vector3 way, float far, out RaycastHit best)
        {
            best = default; float near = float.MaxValue;
            int n = Physics.RaycastNonAlloc(from, way, Hits, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = Hits[i];
                if (h.distance >= near || h.distance <= 0f || h.transform.IsChildOf(transform)) continue;
                near = h.distance; best = h;
            }
            return near < float.MaxValue;
        }

        /// <summary>It holds in what stays put: not in a loose prop, nor in anybody.</summary>
        private static bool Bites(RaycastHit hit)
        {
            if (hit.collider is CharacterController || (hit.rigidbody != null && !hit.rigidbody.isKinematic)) return false;
            int id = hit.collider.GetInstanceID();
            if (Known.TryGetValue(id, out bool holds)) return holds;
            if (Known.Count > 4000) Known.Clear();
            Damageable hurt = hit.collider.GetComponentInParent<Damageable>();
            string name = hit.collider.name;
            holds = (hurt == null || hurt.GetComponentInChildren<Animator>() == null) && !name.StartsWith("ClearWall") && !name.StartsWith("Guard");   // the see-through walls of a shut gate, a turn's side rails
            Known[id] = holds;
            return holds;
        }
        private static readonly Dictionary<int, bool> Known = new Dictionary<int, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Users.Clear(); Known.Clear(); Local = null; }
    }
}
