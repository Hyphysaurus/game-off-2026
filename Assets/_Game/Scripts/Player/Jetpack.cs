using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The jetpack (D-0627, D-0628): worn, Jump in the air is one burst straight up instead of the paper plane; let go early and it is a short one, hold on and
    /// it hovers for a moment after the top. Found once, it is kept in the save slot (Give), and B takes it off or puts it on. The ground fills it again, and so does whatever else holds the toy: a line, a rail, the bars, a bounce pad. The sideways speed stays
    /// as it is. The motor does the rising (SetLift), Glider hands it the press, JetpackLook shows it. Toy size only. Numbers: Resources/Jetpack.
    /// </summary>
    [DefaultExecutionOrder(-4)]   // before the motor moves the body
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class Jetpack : MonoBehaviour
    {
        private JetpackSettings _s; private PlayerMotor _motor; private PlayerInput _input; private Shifter _shifter; private PlayerMoves _moves; private Glider _glider; private JetpackLook _look;
        private bool _burns, _hovers, _open; private float _burn, _fuel, _hung, _held, _from, _top, _dryAt = -10f; private int _left, _began, _used;

        /// <summary>It is on the back.</summary>
        public bool Worn { get; private set; }
        /// <summary>It pushes now.</summary>
        public bool Burning => _burns;
        /// <summary>The burst is done, and it holds him up.</summary>
        public bool Hovering => _burns && _hovers;
        /// <summary>Bursts left before the ground.</summary>
        public int Left => _left;
        public JetpackSettings Settings => _s;
        /// <summary>A press would fire it. In the air only; the motor asks past the coyote time.</summary>
        public bool CanBurst => Worn && !_burns && _left > 0 && Free && !_motor.Grounded && !_motor.JumpLocked && !_motor.Pull.HasValue && !_motor.HoldAt.HasValue && !_motor.InAssistedStairwayDrop;
        private bool Free => _motor.isActiveAndEnabled && GameMode.OnFoot && Time.timeScale > 0f && (_moves == null || _moves.Free) && (_shifter == null || _shifter.Size == ShiftSize.Toy && !_shifter.Shifting);
        private float Scale => Mathf.Max(1e-4f, _motor.Scale);

        private void Awake() { _s = JetpackSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); TryGetComponent(out _shifter); TryGetComponent(out _moves); TryGetComponent(out _respawn); _party = gameObject.scene.name == NetSession.PartyScene || GetComponentInParent<NetPlayer>() != null; }
        private const string SaveKey = "item:jetpack", OffKey = "slot:jetpack-off";   // cleared along with the slot's other finds (SaveGame.Clear)
        private bool _party, _slotOwned; private bool? _live; private int _slot = -1; private Respawn _respawn; private ItemSlot _items;

        // ---------- having it ----------

        /// <summary>It is his: the slot's, or a local grant (a chest to try out, the console).</summary>
        public bool Owned => _s != null && (_live ?? (_slotOwned && UsesSlot));
        private bool UsesSlot => Application.isPlaying && !_party && !NetSession.InParty && PartyJoin.Current == null;

        /// <summary>Found: kept, and on the back at once.</summary>
        public void Give() { if (_s == null) return; _live = true; Wear(true); if (UsesSlot) { SaveGame.Forget(SaveGame.Slot, OffKey); SaveGame.MarkSeen(SaveGame.Slot, SaveKey); } }

        /// <summary>Changes it live, without the save (a chest to try out, the Device Lab, New Game's reset).</summary>
        public void SetOwned(bool owned) { _live = owned; if (!owned) Wear(false); }
        internal void RestoreSlotOwnership(int slot) => Read(slot, true);
        private void OnSave() => Read(SaveGame.Slot, false);

        private void Read(int slot, bool force)
        {
            if (!UsesSlot) return; bool owned = SaveGame.Seen(slot, SaveKey); if (!force && _slot == slot && _slotOwned == owned) return;
            _slot = slot; _slotOwned = owned; bool had = Owned; _live = null; if (owned) Wear(!SaveGame.Seen(slot, OffKey), quiet: true); else if (had || force) Wear(false, quiet: true);
        }

        /// <summary>B, or the D-pad held down: off, and Jump opens the plane again; and on.</summary>
        private void OnSwap()
        {
            if (_s == null) return; if (_left < _s.bursts && Worn && !_motor.Grounded) return;   // off and on again must not fill it in the air
            if (!Owned || _burns || !Free || PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen || MiniGameSession.Sitting != null) return;
            if (_items == null) TryGetComponent(out _items); if (_items != null && _items.Settings != null && _items.Settings.mustEquip) return;   // then the key is the item slot's
            Wear(!Worn, tells: false); if (!UsesSlot || !_slotOwned) return; if (Worn) SaveGame.Forget(SaveGame.Slot, OffKey); else SaveGame.MarkSeen(SaveGame.Slot, OffKey);
        }

        // ---------- the moments ----------

        private void OnEnable() { _input.SwapItem += OnSwap; SaveGame.Changed += OnSave; OnSave(); _motor.Landed += OnLanded; _motor.Knocked += OnKnocked; _motor.Warped += OnWarped; LaunchPad.Launched += OnPad; }
        private void OnDisable() { _input.SwapItem -= OnSwap; SaveGame.Changed -= OnSave; _slot = -1; Stop("switched off", 1f); Wear(false, quiet: true); _motor.Landed -= OnLanded; _motor.Knocked -= OnKnocked; _motor.Warped -= OnWarped; LaunchPad.Launched -= OnPad; }

        private void OnLanded(float speed) { Stop("landed", 1f); Tells(); Fill(); }
        private void OnKnocked(Vector3 way) => Stop("knocked", 1f);
        private void OnWarped(Vector3 at, Quaternion turn) { Stop("warped", 1f); _open = false; Fill(); }
        private void OnPad(LaunchPad pad, Shifter who, bool firstPerson) { if (who != null && who == _shifter) { Stop("a bounce pad", 1f); Fill(); } }

        /// <summary>On the back, in the plane's place, or off it.</summary>
        /// <param name="tells">Say how it works.</param> <param name="quiet">No sound and no words (a save read).</param>
        public void Wear(bool on, bool tells = true, bool quiet = false)
        {
            if (_s == null || Worn == on) return; if (!on) Stop("taken off", 1f);
            Worn = on; _left = _s.bursts; _open = false; if (_glider == null) TryGetComponent(out _glider); if (_glider != null) _glider.Pack = on ? this : null;
            if (_look == null && on && !TryGetComponent(out _look)) _look = gameObject.AddComponent<JetpackLook>(); if (_look != null) _look.Wears(on, quiet);
            if (!quiet) PlayLog.Tell(on ? "jetpack: put on" : "jetpack: taken off"); if (!on || quiet || !tells) return;
            if (TryGetComponent(out ShiftCharge charge)) charge.ShowHint(string.Format(_s.gotWords, DrivingHud.UsingPad() ? "A" : "Jump") + (Owned ? " " + string.Format(_s.swapWords, ItemSlot.KeyName) : ""), ToastKind.Got, _s.gotTitle);
        }

        /// <summary>The press is its: up it goes. False: it could not.</summary>
        internal bool Burst()
        {
            if (!CanBurst) return false;
            _left--; _used++; _hovers = false; _hung = 0f; _burns = _open = true; _burn = _s.seconds; _held = 0f; _began = Time.frameCount; if (_used == 1) _from = _top = transform.position.y;
            _motor.SetLift(new PlayerMotor.Thrust { push = _s.push, catches = _s.catches, most = _s.fastest }); if (_look != null) _look.Fires(_left <= 0); return true;
        }

        /// <summary>A press now is the next jump's: the ground is a moment away, and landing on it does no harm. Without this a run of jumps lost
        /// one now and then to a burst that ended on the floor (3 of 35 in his play of 27 Dec).</summary>
        internal bool Lands
        {
            get
            {
                float s = Scale, falls = -_motor.Velocity.y; if (!Worn || _burns || _s.landsIn <= 0f || falls <= 0f || _motor.Grounded || _motor.Pull.HasValue) return false;
                float far = falls * _s.landsIn; return WallFeeler.Under(transform, transform.position, far, 0.2f * s) && (_respawn == null || !_respawn.Breaks(_motor.LandingSpeedAfter(far / s)));
            }
        }

        /// <summary>The burst is done and Jump is held: from the top on it sinks only slowly. The rise itself runs out as it always did, so no height is won.</summary>
        private void Hover()
        {
            _hovers = true; _fuel = _s.hover; _motor.SetLift(new PlayerMotor.Thrust { push = _s.push, catches = _s.catches, most = -_s.hoverSink }); if (_look != null) _look.Hovers();
        }

        /// <summary>A press with nothing left in it.</summary>
        internal void Dry() { if (!Worn || _left > 0 || _burns || Time.time - _dryAt < 0.35f) return; _dryAt = Time.time; if (_look != null) _look.Dry(); }

        /// <summary>It is stopping this fall by itself: no parachute.</summary>
        internal bool Stops(float fall, float drop) => _burns && fall * fall < 2f * _s.catches * drop * 0.9f;

        private void Update()
        {
            if (!Worn) return; if (_glider == null && TryGetComponent(out _glider)) _glider.Pack = this;   // read from a save before the plane was there
            float dt = Time.deltaTime; if (dt <= 0f) return; if (_open) _top = Mathf.Max(_top, transform.position.y);
            if (_burns && _began != Time.frameCount)
            {
                if (_hovers) { if (_motor.Velocity.y <= 0f) { _fuel -= dt; _hung += dt; if (_look != null) _look.Runs(_fuel); } }
                else if (_motor.Velocity.y >= 0f) { _burn -= dt; _held += dt; }   // the time it takes to catch a fall is not the burst's
                if (!_motor.Lift.HasValue || _motor.Glide != null || !Free) Stop("something else has him", 1f); 
                else if (_hovers) { if (!_input.JumpHeld) Stop("let go", 1f); else if (_fuel <= 0f) Stop("ran dry", 1f); }
                else if (!_input.JumpHeld && _held >= _s.least) Stop("let go", _s.cut);
                else if (_burn <= dt * 0.5f) { if (_s.hover > 0f && _input.JumpHeld) Hover(); else Stop("full", 1f); }
            }
            if (_left < _s.bursts && !_burns && (_motor.Grounded || _motor.Pull.HasValue || _motor.HoldAt.HasValue)) { Tells(); Fill(); }
        }

        private string _why = "";
        private void Stop(string why, float keeps) { if (!_burns) return; _burns = _hovers = false; _why = why; _motor.EndLift(keeps); if (_look != null) _look.Ends(); }
        private void Tells() { if (!_open) return; _open = false; PlayLog.Tell($"jetpack: {_used} burst{(_used == 1 ? "" : "s")}, {_why}, rose {(_top - _from) / Scale:F1}, hovered {_hung:F1} s"); }
        private void Fill() { _used = 0; if (_s == null || _left >= _s.bursts) return; _left = _s.bursts; if (_look != null) _look.Filled(); }
    }
}
