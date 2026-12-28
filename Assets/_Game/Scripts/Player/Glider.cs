using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The paper-plane glider (D-0095), the toy's way down from height. Once taken (GliderPickup), Jump in the air opens it
    /// and the toy rides on top of the plane like a surfer; Jump again, or landing, folds it. A kid is too heavy for paper:
    /// a kid never opens it, and growing folds it. While it is open the motor sinks at a fixed rate and the stick steers
    /// (GlideSettings); the fall rule reads the landing speed (D-0096), so a glide lands soft by itself. A solo pickup
    /// belongs to its save slot; the Workshop lends a plane without changing the save. Added to every shifting player by
    /// the Shifter: nothing to place. How it feels (the snap open, the view widening with speed, the wing-tip trails, the
    /// flutter, the landing's squash and dust) is GlideJuice, which this adds; it changes nothing of the flight.
    /// D-0571, his "the player is suddenly airborne ... parachutes": without the plane, Jump in the air pulls the toy's parachute
    /// out of its backpack: slowly down, the stick drifting it any way (a third as far as the plane goes), no stamina. The plane, once found, takes its place (it goes far).
    /// Its numbers and looks: Resources/Parachute; the canopy and the hands on its lines: Parachute.cs.
    /// D-0623, his "should any of these be automated", "only trigger when we want it to ... and a button to activate": the parachute has its own
    /// button (X, pad B), and opens by itself only when the landing would break the toy. Jump in the air is the paper plane's alone.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class Glider : MonoBehaviour
    {
        // Placeholder wording (his to change).
        public const string TakeHint = "<b>Jump</b> in the air to glide (Space / A). Three flights, then the paper is worn out.";
        private const string PaperPlaneKey = "item:paper-plane";   // cleared along with the slot's other finds (SaveGame.Clear)
        private const string UsedKey = "item:paper-plane-used:";   // and how many of its flights are gone (D-0611)
        private const int NoSlot = -1;

        private GlideSettings _settings;             // the paper plane's
        private GlideSettings _chute, _worn;         // the parachute's (null = none in the game); the one that is open, or was last
        private Parachute _canopy;
        private Carryable _pocketed;   // D-0378: the tool put away for the glide, back in the hand when it ends
        private PlayerMotor _motor; private Shifter _shifter; private PlayerMoves _moves; private PlayerAnimation _animation;
        private RopeBody _ropeBody;
        private bool _free, _partyPlayer, _slotOwned;
        private int _restoredSlot = NoSlot;
        private bool? _localOwnership;   // a party pickup or debug override, never a source for the save
        private Transform _rig;                      // the plane under the feet, made the first time it opens
        private Transform _plane; private Vector3 _planeBase;   // the plane model, and where it sits before the live ride offset
        private Transform _model;                    // the body, banked with the plane
        private Quaternion _modelRot; private Vector3 _modelPos; private bool _modelHeld;
        private float _bank, _pitch, _lastYaw;
        private AudioSource _wind, _cue;
        private GlideJuice _juice;
        private readonly RaycastHit[] _hits = new RaycastHit[8];

        /// <summary>The player can use a glider: their slot's plane, a local grant, or the Workshop loan.</summary>
        public bool Owned => _free || (_localOwnership ?? (_slotOwned && UsesSaveSlot));
        internal bool UsesSaveSlot => Application.isPlaying && !_free && !_partyPlayer && !NetSession.InParty && PartyJoin.Current == null;
        /// <summary>Flights in a fresh plane (D-0611); 0 = it is never worn out.</summary>
        public int Flights => _free || _settings == null ? 0 : _settings.flights;
        /// <summary>Flights this one still has (0 when there is none, or it is never worn out).</summary>
        public int FlightsLeft => Owned && Flights > 0 ? Mathf.Clamp(_left, 1, Flights) : 0;
        /// <summary>A paper stack has something for this player: no plane yet, or a used one.</summary>
        public bool WantsPaper => !Owned || (Flights > 0 && FlightsLeft < Flights);
        private int _left;
        private bool _flew;   // the plane was flown since the feet were last on the ground: one flight, however often it was opened (D-0623)
        private ItemSlot _slot; private Respawn _respawn; private Grapple _hook;
        /// <summary>The parachute is in the item slot, so its button opens it (D-0610).</summary>
        public bool ChuteReady => _chute != null && (_slot == null || _slot.Wears(ItemSlot.Item.Parachute));
        /// <summary>What Jump in the air opens: the plane, or nothing (D-0623; the parachute has its own button).</summary>
        private GlideSettings OnJump => Owned && Pack == null ? _settings : null;
        /// <summary>The jetpack that is worn, in place of the plane (D-0627): Jump in the air is its.</summary>
        public Jetpack Pack { get; internal set; }
        /// <summary>The parachute opens by itself before a landing that would break the toy (D-0623).</summary>
        public bool SavesItself => ChuteReady && _chute.opensItself;
        /// <summary>What is open, or was open last, opened by itself.</summary>
        public bool OpenedItself { get; private set; }
        /// <summary>True while the plane, or the parachute, is open.</summary>
        public bool Gliding { get; private set; }
        /// <summary>It is the parachute that is open (D-0571).</summary>
        public bool Chuting => Gliding && _worn != null && _worn == _chute;
        /// <summary>What was open last was the parachute (it may just have been let go).</summary>
        public bool WasParachute => _worn != null && _worn == _chute;
        /// <summary>The toy has a parachute: X in the air, pad B, with the plane or without it (D-0579).</summary>
        public bool HasParachute => _chute != null;
        /// <summary>X would open the parachute right now.</summary>
        public bool CanPull => !Gliding && ChuteReady && CanOpen(_chute);
        /// <summary>No plane: what there is to open is the parachute, on its own button.</summary>
        public bool OpensParachute => OnJump == null && ChuteReady;
        /// <summary>A press would open something right now.</summary>
        public bool CanSave => !Gliding && ((ChuteReady && CanOpen(_chute)) || (OnJump != null && CanOpen(_settings)));
        /// <summary>The camera's pull-back share while gliding.</summary>
        public float PullBack => _settings != null ? _settings.cameraPullBack : 0f;
        /// <summary>Degrees the camera widens its view by now: more with speed, most in a dive (GlideJuice; 0 = none).</summary>
        public float ViewWiden => _juice != null ? _juice.ViewWiden : 0f;
        /// <summary>Degrees the camera rolls into a turn now: the plane's bank, scaled to Camera Roll (0 = none).</summary>
        public float ViewRoll => _settings != null && _settings.juiceOn && _settings.bankDegrees > 0f ? _bank / _settings.bankDegrees * _settings.cameraRoll : 0f;
        public GlideSettings Settings => _settings;
        /// <summary>Where and when the last glide opened (the play log reads them).</summary>
        public Vector3 OpenedAt { get; private set; }
        public float OpenedTime { get; private set; }
        /// <summary>Why the last glide ended: "landed", "jump", "grew", "stopped", "tired" (out of stamina, D-0257).</summary>
        public string LastFold { get; private set; } = "";

        private void Awake()
        {
            _settings = GlideSettings.Load();
            _chute = GlideSettings.LoadParachute();
            _motor = GetComponent<PlayerMotor>();
            TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _animation); TryGetComponent(out _slot); TryGetComponent(out _respawn);
            string sceneName = gameObject.scene.name;
            _free = sceneName == TitleMenu.WorkshopScene;   // his sandbox: yours from the start
            _partyPlayer = sceneName == NetSession.PartyScene || GetComponentInParent<NetPlayer>() != null;
            _juice = GetComponent<GlideJuice>();   // plain form for Fast Script Reload
            if (_juice == null) _juice = gameObject.AddComponent<GlideJuice>();
            if (!TryGetComponent(out GliderDeployHud _)) gameObject.AddComponent<GliderDeployHud>();
        }

        private void OnEnable()
        {
            _motor.AirJump = OnAirJump;
            if (TryGetComponent(out PlayerInput keys)) keys.AirDrop = OnAirDrop;
            _motor.Landed += OnLanded;
            _motor.Warped += OnWarped;
            SaveGame.Changed += OnSaveChanged;
            OnSaveChanged();   // even when Respawn skips the checkpoint warp (for example, a house door arrival)
        }

        private void OnDisable()
        {
            SaveGame.Changed -= OnSaveChanged;
            if (_motor.AirJump == (System.Func<bool>)OnAirJump) _motor.AirJump = null;
            if (TryGetComponent(out PlayerInput keys) && keys.AirDrop == (System.Func<bool>)OnAirDrop) keys.AirDrop = null;
            _motor.Landed -= OnLanded;
            _motor.Warped -= OnWarped;
            Fold("stopped", false, true); _flew = false;
            ReleaseModel();
        }

        private void Start() { TryGetComponent(out _ropeBody); TryGetComponent(out _slot); TryGetComponent(out _respawn); TryGetComponent(out _hook); }   // the RopeRider adds the first in its Awake

        /// <summary>The paper plane is taken: record a solo pickup in the active slot and show how to fly it.</summary>
        public void Give()
        {
            if (!WantsPaper) return;
            bool refill = Owned;
            _left = Flights;
            if (refill) { SaveFlights(); PlayCue(_settings.fresh); return; }   // a fresh sheet for a used one: the HUD's pips say it
            SetOwned(true);
            SaveFlights();
            if (UsesSaveSlot) SaveGame.MarkSeen(SaveGame.Slot, PaperPlaneKey);
            PlayCue(_settings != null ? _settings.open : default);
            if (TryGetComponent(out ShiftCharge charge)) charge.ShowHint(TakeHint, ToastKind.Got, "Got a paper plane!");
            GameEvents.RaiseGliderTaken(this);
        }

        /// <summary>Changes live ownership quietly without changing the save (debug or New Game's live reset).</summary>
        public void SetOwned(bool owned) => SetLocalOwnership(owned);

        /// <summary>Quietly restores the loaded slot and discards live overrides.</summary>
        internal void RestoreSlotOwnership(int slot) => ReadSlotOwnership(slot, force: true);

        private void OnSaveChanged() => ReadSlotOwnership(SaveGame.Slot, force: false);

        private void ReadSlotOwnership(int slot, bool force)
        {
            if (!UsesSaveSlot) return;
            bool owned = SaveGame.Seen(slot, PaperPlaneKey);
            // Changed also fires for unrelated finds and hints; those shouldn't undo a debug toggle.
            if (!force && _restoredSlot == slot && _slotOwned == owned) return;
            _restoredSlot = slot;
            _slotOwned = owned;
            _left = Flights;
            for (int used = 1; used < Flights; used++) if (SaveGame.Seen(slot, UsedKey + used)) _left = Flights - used;   // an old save has none of these: a full plane
            SetLocalOwnership(null);
        }

        private void SetLocalOwnership(bool? owned)
        {
            _localOwnership = owned;
            if (Owned && _left <= 0) _left = Flights;
            if (!Owned && !Chuting) Fold("stopped", false, true);
        }

        /// <summary>The motor asks on a Jump press in the air (past the coyote time) and on every press while gliding.
        /// True: the press was the glider's (it opened or folded) and is no jump.</summary>
        private bool OnAirJump()
        {
            if (Pack == null) return Pull(OnJump);
            if (!Gliding && Pack.Lands) return false;   // the motor remembers the press: it is the next jump's
            if (!Pack.CanBurst) { if (!Gliding) Pack.Dry(); return Pull(null); }   // spent: Jump still lets go of the parachute
            if (Gliding) Fold("changed", true, true);
            return Pack.Burst();
        }

        /// <summary>X in the air, pad B: the parachute (D-0579, his "the parachute and paper airplane buttons conflict with each other": both
        /// were on Jump, so with the plane found the parachute was out of reach). False: the press is what it is on the ground.</summary>
        private bool OnAirDrop()
        {
            if (_chute == null || _motor.Grounded) return false;
            if (ChuteReady) return Pull(_chute);
            if (!CanOpen(_chute)) return Gliding;
            _slot.Missed(ItemSlot.Item.Parachute);   // it is in the bag: the slot says which key gets it (D-0610)
            return true;
        }

        /// <summary>Feet on the ground after a flight: one less in the plane, and after the last one it crumples (D-0611). One for the whole
        /// trip through the air, however often the plane was opened on it (D-0623).</summary>
        private void Spend()
        {
            if (!_flew) return;
            _flew = false;
            if (Flights <= 0 || !Owned) return;
            _left = FlightsLeft - 1;
            if (_left > 0) { SaveFlights(); return; }
            SetLocalOwnership(false);
            SaveFlights();
            if (UsesSaveSlot) SaveGame.Forget(SaveGame.Slot, PaperPlaneKey);
            PlayCue(_settings.crumple);
            float scale = Mathf.Max(1e-4f, _motor.Scale);
            PaperBits.Crumple(transform.position + Vector3.up * (0.3f * scale) - transform.forward * (0.6f * scale), _motor.Velocity, 0.8f * scale, _settings.ballLook);
            if (TryGetComponent(out ShiftCharge charge) && charge.HasHud) Toasts.ShowFor(this, _settings.crumpledWords);
        }

        private void SaveFlights()
        {
            if (!UsesSaveSlot) return;
            int now = Flights - _left;   // kept apart: each change to the save is heard here too
            for (int used = 1; used < Flights; used++) if (used != now) SaveGame.Forget(SaveGame.Slot, UsedKey + used);
            if (now > 0 && now < Flights) SaveGame.MarkSeen(SaveGame.Slot, UsedKey + now);
        }

        /// <summary>One button, one thing: it opens it, lets go of it, and changes over from the other one in the air.</summary>
        private bool Pull(GlideSettings which)
        {
            if (Gliding && _worn == which) { Fold("jump", true, false); return true; }
            if (!CanOpen(which))
            {
                if (!Gliding) return false;
                if (which != _chute) Fold("jump", true, false);   // too low for the plane, or worn out: Jump still lets go of the parachute
                return true;
            }
            if (Gliding) Fold("changed", true, true);
            Open(which);
            return true;
        }

        // ---------- the parachute, by itself (D-0623) ----------

        /// <summary>True when the parachute has to open now: what the toy comes down on is as near as the braking needs, and landing on it
        /// like this would break the toy. Never for a fall it survives, nor over water, a launch pad or anything that catches it.</summary>
        private bool MustSave()
        {
            if (Gliding || _respawn == null || !SavesItself || _motor.Grounded) return false;
            float scale = Mathf.Max(1e-4f, _motor.Scale), fall = -_motor.Velocity.y / scale;
            if (fall < _respawn.FatalLandingSpeed * 0.3f || (_hook != null && _hook.Reaching)) return false;
            float need = Mathf.Max(0f, fall * fall - _chute.sinkSpeed * _chute.sinkSpeed) / (2f * Mathf.Max(1f, _chute.brake)) + fall * Time.deltaTime + _chute.opensItselfSpare;
            // Where the flight goes first (a ledge ahead); with nothing to stand on that way, what is straight below.
            Vector3 way = _motor.Velocity.normalized;
            if (!Floor(way, need, scale, out float drop, out bool soft) && !Floor(Vector3.down, need, scale, out drop, out soft)) return false;
            return !soft && drop <= need && !(Pack != null && Pack.Stops(fall, drop)) && _respawn.Breaks(_motor.LandingSpeedAfter(drop) * 1.03f) && CanOpen(_chute);   // a hair early: better opened than broken
        }

        private readonly RaycastHit[] _below = new RaycastHit[32]; private CharacterController _cc;
        /// <summary>What it comes down on, flying that way: how far below the feet it is, own units, and whether it catches a fall. A wall in the way stops
        /// it there, and it is what lies under that place that counts (a fling into the castle's wall, D-0623).</summary>
        private bool Floor(Vector3 way, float need, float scale, out float drop, out bool soft)
        {
            drop = 0f; soft = false; if (_cc == null && !TryGetComponent(out _cc)) return false;
            // As wide as the body: an edge it touches on the way down is a landing, however steep the edge.
            float radius = _cc.radius * 0.98f * transform.lossyScale.x, up = radius + 0.05f * scale; Vector3 feet = transform.position, from = feet + Vector3.up * up;
            if (!First(from, radius, way, need * scale / Mathf.Max(0.2f, -way.y), out RaycastHit hit, out soft)) return false;
            if (hit.normal.y < 0.1f)
            {
                Vector3 stop = from + way * Mathf.Max(0f, hit.distance - 0.05f * scale); float left = need * scale - (from.y - stop.y);
                if (left <= 0f || !First(stop, radius, Vector3.down, left + up, out hit, out soft)) return false;
            }
            drop = Mathf.Max(0f, (feet.y - hit.point.y) / scale);
            SwimWater water = SwimWater.At(hit.point);
            soft |= water != null && water.Surface < feet.y && water.Surface - hit.point.y > scale;
            return true;
        }

        /// <summary>The first solid thing that way; soft: something that catches a fall comes before it.</summary>
        private bool First(Vector3 from, float radius, Vector3 way, float reach, out RaycastHit hit, out bool soft)
        {
            hit = default; float solid = float.MaxValue, caught = float.MaxValue;
            int n = Physics.SphereCastNonAlloc(from, radius, way, _below, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = _below[i];
                if (h.distance <= 0f || h.transform.IsChildOf(transform)) continue;   // 0: it began inside it
                if (h.collider.isTrigger) { if (h.distance < caught && (h.collider.TryGetComponent(out SoftFall _) || h.collider.GetComponentInParent<LaunchPad>() != null)) caught = h.distance; continue; }
                if (h.distance < solid) { solid = h.distance; hit = h; }
            }
            soft = caught < solid; return solid < float.MaxValue;
        }

        /// <summary>The deploy cue is for actual freefall in the sprint-gap shaft, not every aerial hop.</summary>
        internal bool CanShowDeployPrompt => isActiveAndEnabled && !Gliding && _motor.InAssistedStairwayDrop
            && _motor.Velocity.y < 0f && _motor.PastCoyoteTime && CanOpen(OnJump != null ? _settings : ChuteReady ? _chute : null);

        private bool CanOpen(GlideSettings opens)
        {
            if (opens == null || !_motor.isActiveAndEnabled || _motor.Grounded) return false;
            // Air Jump is dispatched before the motor clears a stance-locked jump in Update. Don't open through a
            // low ceiling, or while a line or grip has the body. These checks don't prevent folding an open plane.
            if (_motor.JumpLocked || _motor.Pull.HasValue || _motor.HoldAt.HasValue) return false;
            if (_shifter != null && _shifter.Size != ShiftSize.Toy) return false;   // a kid is too heavy for paper
            if (!GameMode.OnFoot || PauseMenu.IsOpen || TitleMenu.IsOpen || Time.timeScale <= 0f) return false;   // on foot in either view (D-0194)
            if (_moves != null && !_moves.Free) return false;
            var stamina = GetComponent<PlayerStamina>();   // worn out (D-0257): no plane until the meter is full again
            if (opens != _chute && stamina != null && !stamina.CanGlide) return false;   // the parachute asks for no strength
            // Not this near the ground: the press stays a jump on landing (the jump buffer).
            float scale = Mathf.Max(1e-4f, _motor.Scale), reach = opens.minOpenHeight * scale;
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * (0.2f * scale), Vector3.down, _hits, reach + 0.2f * scale, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!_hits[i].transform.IsChildOf(transform)) return false;
            return true;
        }

        private void Open(GlideSettings which, bool itself = false)
        {
            Gliding = true; OpenedItself = itself;
            OpenedAt = transform.position; OpenedTime = Time.time;
            if (TryGetComponent(out Carrier hands)) _pocketed = hands.Pocket();   // both hands on the plane (D-0378)
            _worn = which;
            _motor.Glide = _worn;
            if (Chuting)
            {
                Vector3 now = _motor.Velocity;
                _lastYaw = new Vector2(now.x, now.z).sqrMagnitude > 1e-6f ? Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
                if (_canopy == null) _canopy = gameObject.AddComponent<Parachute>();
                _canopy.Open(_chute);
                PlayCue(_chute.open);
                PlayCue(_chute.openWhoosh);
                EnsureSound();
                if (_wind != null && _wind.clip != null && !_wind.isPlaying) _wind.Play();
                if (_juice != null) _juice.ChuteOpened(_chute);
                GameEvents.RaiseGlideChanged(this, true);
                return;
            }
            EnsureRig();
            if (_rig != null) _rig.gameObject.SetActive(true);
            if (_animation != null) _animation.Ride(true);
            Vector3 v = _motor.Velocity;
            _lastYaw = new Vector2(v.x, v.z).sqrMagnitude > 1e-6f ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            FallToForward(v);
            PlayCue(_settings.open);
            if (_settings.juiceOn) PlayCue(_settings.openWhoosh);
            EnsureSound();
            if (_wind != null && _wind.clip != null && !_wind.isPlaying) _wind.Play();
            if (_juice != null) _juice.Opened();
            GameEvents.RaiseGlideChanged(this, true);
        }

        /// <summary>Opened mid-fall, a share of the fall becomes forward speed (Open Fall To Forward): a late open off a bed
        /// bursts away instead of stopping dead in the air. Added along the flight (the facing if there is none), never past
        /// the dive's top speed; the motor's glide then bleeds the extra off at Slow Down, as after a ring. Through Knock,
        /// as the BoostPad's push on a glider is: it only adds sideways speed when there is no upward part.</summary>
        private void FallToForward(Vector3 velocity)
        {
            float scale = Mathf.Max(1e-4f, _motor.Scale);
            float fall = Mathf.Max(0f, -velocity.y / scale);
            if (fall <= 0f || _settings.openFallToForward <= 0f) return;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z) / scale;
            Vector3 heading = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (heading.sqrMagnitude < 0.5f) return;
            float top = _settings.glideSpeed * Mathf.Max(1f, _settings.diveSpeed);
            float add = Mathf.Min(fall * _settings.openFallToForward, Mathf.Max(0f, top - flat.magnitude));
            if (add > 0f) _motor.Knock(heading * (add * scale));
        }

        /// <summary>Closes the plane from outside (the Dart Line latching on, D-0109), as a Jump in the air does.</summary>
        public void FoldNow(string why) => Fold(why, ease: true, silent: false);

        /// <summary>Closes the plane. <paramref name="ease"/>: the body tips back upright over a moment (folded in the air by
        /// Jump); otherwise at once (landed, grew, parked: first person must find the body as it was).</summary>
        private void Fold(string why, bool ease, bool silent)
        {
            if (!Gliding) return;
            bool chute = Chuting;
            Gliding = false;
            LastFold = why;
            if (_pocketed != null && TryGetComponent(out Carrier hands)) hands.TakeBack(_pocketed);
            _pocketed = null;
            if (_motor != null) _motor.Glide = null;
            if (chute && _canopy != null) _canopy.Fold(why);
            if (_rig != null) _rig.gameObject.SetActive(false);
            if (!chute && _animation != null) _animation.Ride(false);
            Transform rider = why == "landed" ? _model : null;   // the landing's squash, before the body is let go
            if (!ease) { _bank = _pitch = 0f; ReleaseModel(); }
            if (!silent && _worn != null) PlayCue(_worn.fold);
            if (_juice != null) _juice.Folded(rider);
            GameEvents.RaiseGlideChanged(this, false);
            if (!chute && why != "stopped" && Time.time - OpenedTime >= _settings.countsAfter) _flew = true;   // not when a menu, a car or a respawn ended it; counted on the ground (Spend)
        }

        private void OnLanded(float speed) { if (Gliding) Fold("landed", false, false); Spend(); }
        private void OnWarped(Vector3 position, Quaternion rotation) { Fold("stopped", false, true); _flew = false; }

        private void Update()
        {
            if (Gliding)
            {
                // Folded by what happens to the body: growing (a kid is too heavy), parked (driving, first person, a menu), a hit.
                if (_shifter != null && _shifter.Size != ShiftSize.Toy) Fold("grew", false, false);
                else if (!_motor.isActiveAndEnabled || !GameMode.OnFoot || (_moves != null && !_moves.Free)) Fold("stopped", false, true);
            }
            else if (MustSave()) Open(_chute, itself: true);
            else if (_flew && _motor.isActiveAndEnabled && _motor.Grounded) Spend();   // set down by something that raises no landing
            if (_wind == null || _settings == null) return;
            float scale = Mathf.Max(1e-4f, _motor.Scale);
            Vector3 v = _motor.Velocity / scale;
            float speed = new Vector2(v.x, v.z).magnitude;
            float want = Gliding ? _settings.windVolume * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(speed / Mathf.Max(0.01f, _settings.glideSpeed))) : 0f;
            _wind.volume = Mathf.MoveTowards(_wind.volume, want, Time.unscaledDeltaTime * (Gliding ? 0.8f : 1.6f));
            _wind.pitch = Mathf.Lerp(0.9f, 1.15f, Mathf.Clamp01(speed / Mathf.Max(0.01f, _settings.glideSpeed)));
            if (!Gliding && _wind.isPlaying && _wind.volume <= 0f) _wind.Stop();
        }

        /// <summary>The bank into turns and the nose along the flight path, on the plane and the body together (about the feet).</summary>
        private void LateUpdate()
        {
            if (_settings == null) return;
            if (!Gliding && _modelHeld && _ropeBody != null && _ropeBody.PosingRide)
            {
                // The rider has already applied its pose in Update. Don't restore over it.
                _modelHeld = false;
                _bank = _pitch = 0f;
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            // The plane points the way it flies (the body may turn on it, to shoot); the bank follows how fast that turns.
            Vector3 v = _motor.Velocity / Mathf.Max(1e-4f, _motor.Scale);
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            float yaw = flat.sqrMagnitude > 1e-4f ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            float wantBank = 0f, wantPitch = 0f;
            if (Gliding)
            {
                float turn = Mathf.DeltaAngle(_lastYaw, yaw) / dt;   // degrees a second, + to the right
                wantBank = -Mathf.Clamp(turn / Mathf.Max(1f, _worn.turnRate), -1f, 1f) * _worn.bankDegrees;
                float path = Mathf.Atan2(-v.y, Mathf.Max(0.01f, flat.magnitude)) * Mathf.Rad2Deg;   // + nose down
                wantPitch = Mathf.Clamp(path * _worn.pitchShare, -_worn.maxPitch, _worn.maxPitch);
            }
            _lastYaw = yaw;
            // Folded with no body found to tilt: nothing eases back, so the bank is dropped here (the camera's roll reads it).
            if (!Gliding && !_modelHeld) { _bank = _pitch = 0f; return; }
            float k = 1f - Mathf.Exp(-(Gliding ? 6f : 14f) * dt);
            _bank = Mathf.Lerp(_bank, wantBank, k);
            _pitch = Mathf.Lerp(_pitch, wantPitch, k);
            if (!Gliding && Mathf.Abs(_bank) < 0.3f && Mathf.Abs(_pitch) < 0.3f) { _bank = _pitch = 0f; ReleaseModel(); return; }
            Quaternion tilt = Quaternion.Euler(_pitch, 0f, _bank);
            // The paper's flutter (GlideJuice) rolls the plane only: the rider stands steady on a shivering sheet.
            float flutter = _juice != null ? _juice.Flutter : 0f;
            if (_rig != null && Gliding) _rig.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(_pitch, 0f, _bank + flutter);
            if (_plane != null) _plane.localPosition = _planeBase - _settings.rideOffset;   // live: the rider against the plane
            TiltModel(Gliding ? tilt * Quaternion.Euler(_worn.rideLean, 0f, 0f) : tilt);
        }

        private void TiltModel(Quaternion tilt)
        {
            if (_model == null)
            {
                var body = GetComponent<PlayerBody>();
                Animator a = body != null && body.Animator != null ? body.Animator : GetComponentInChildren<Animator>();
                _model = a != null && a.transform != transform ? a.transform : null;
                if (_model == null) return;
            }
            if (!_modelHeld) { TryGetComponent(out PlayerBody worn); PlayerBody.Upright(worn, _model, out _modelRot, out _modelPos); _modelHeld = true; }
            _model.localRotation = tilt * _modelRot;
            _model.localPosition = tilt * _modelPos;
        }

        private void ReleaseModel()
        {
            if (!_modelHeld || _model == null) { _modelHeld = false; return; }
            _model.localRotation = _modelRot;
            _model.localPosition = _modelPos;
            _modelHeld = false;
        }

        /// <summary>The plane, made once: the pack's model with its colliders taken off (the capsule must never meet its
        /// own glider), turned nose-ahead, sized to Plane Length, its top under the feet.</summary>
        private void EnsureRig()
        {
            if (_rig != null || _settings == null || _settings.planePrefab == null) return;
            _rig = new GameObject("GlideRig").transform;
            _rig.SetParent(transform, false);
            _rig.gameObject.SetActive(false);   // no frame with a collider under the feet
            GameObject plane = Instantiate(_settings.planePrefab, _rig, false);
            plane.name = "PaperPlane";
            foreach (Collider c in plane.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            Transform t = plane.transform;
            t.localRotation = Quaternion.Euler(_settings.planeEuler);
            t.localScale = Vector3.one;
            t.localPosition = Vector3.zero;
            Bounds b = BoundsIn(t, _rig);
            float s = b.size.z > 1e-4f ? _settings.planeLength / b.size.z : 1f;
            float length = _settings.planeLength;
            t.localScale = Vector3.one * s;
            // The deck: the mesh's top right under the feet (the box's top is the wing tips', well above the body of a
            // paper plane, and the toy stood on air). Taken from the vertices near the standing spot.
            Vector3 mid = b.center * s; float standZ = mid.z - _settings.standBack * length;
            float deck = DeckHeight(t, _rig, s, mid.x, standZ, length * 0.14f, out bool found);
            if (!found) deck = b.max.y * s;
            _planeBase = new Vector3(-mid.x, _settings.sinkIn * length - deck, _settings.standBack * length - mid.z);
            t.localPosition = _planeBase;
            _plane = t;
            if (_juice != null) _juice.Rigged(_rig, BoundsIn(t, _rig));   // the wing tips, for the trails
        }

        /// <summary>The highest point of the plane's meshes within <paramref name="half"/> of (x, z), in the rig's space
        /// with the plane scaled by <paramref name="s"/> but not yet moved.</summary>
        private static float DeckHeight(Transform plane, Transform rig, float s, float x, float z, float half, out bool found)
        {
            found = false; float top = float.MinValue;
            Matrix4x4 toRig = rig.worldToLocalMatrix;
            Vector3 shift = plane.localPosition;   // zero while measuring
            foreach (MeshFilter mf in plane.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh; if (m == null || !m.isReadable) continue;   // only readable meshes give vertices (editor and build alike); Paper_Plane_01 is set readable
                Matrix4x4 toLocal = toRig * mf.transform.localToWorldMatrix;
                foreach (Vector3 v in m.vertices)
                {
                    Vector3 p = toLocal.MultiplyPoint3x4(v) - shift;
                    if (Mathf.Abs(p.x - x) > half || Mathf.Abs(p.z - z) > half) continue;
                    if (p.y > top) { top = p.y; found = true; }
                }
            }
            return top;
        }

        /// <summary>The meshes' box under <paramref name="root"/>, in <paramref name="space"/>'s own coordinates.</summary>
        internal static Bounds BoundsIn(Transform root, Transform space)
        {
            Bounds b = default; bool any = false;
            Matrix4x4 toSpace = space.worldToLocalMatrix;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Matrix4x4 toLocal = toSpace * mf.transform.localToWorldMatrix;
                Bounds mb = m.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f));
                    Vector3 p = toLocal.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        private void EnsureSound()
        {
            if (_wind != null || _settings == null) return;
            var go = new GameObject("GlideSound");
            go.transform.SetParent(transform, false);
            _wind = go.AddComponent<AudioSource>();
            _wind.playOnAwake = false; _wind.loop = true; _wind.spatialBlend = 0f; _wind.volume = 0f; _wind.clip = _settings.windLoop;
            _cue = go.AddComponent<AudioSource>();
            _cue.playOnAwake = false; _cue.spatialBlend = 0f;
        }

        private void PlayCue(CourseSounds.Cue cue)
        {
            if (cue.clip == null || cue.volume <= 0f) return;
            EnsureSound();
            if (_cue == null) return;
            _cue.pitch = 1f + Random.Range(-cue.pitchSpread, cue.pitchSpread);
            _cue.PlayOneShot(cue.clip, cue.volume);
        }
    }
}
