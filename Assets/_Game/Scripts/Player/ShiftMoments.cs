using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's moments round shifting (D-0251), on every shifting player (Shifter adds it); only the one played on this
    /// PC (its shift charge has a HUD) speaks or warns. Words and switches on Resources/ShiftMoments.
    /// - The first shift of a save: time to register the bedroom before the gun snatch can interrupt.
    /// - Shrinking in the air breaks the toy (the fall rule, D-0016/D-0096; his 26 Nov: "keep the death and show the
    ///   warning, its an incentive to use shift strategically"): while the kid is in the air with a shift ready and no
    ///   paper plane, and a shrink now would drop the toy further than Respawn's Fatal Fall Height, <see cref="Danger"/> is
    ///   true and the status panel's shift row flashes. A shift in the air keeps the body's middle (D-0094), so the toy
    ///   starts where the kid's chest was: about 30 over the kid's feet, past the toy's 12.
    /// - The first time such a shrink breaks the toy, a line points at the paper plane on the bed.
    /// - After the first shift and the first core or gold-star refill, the status panel's shift orb pulses with the
    ///   Shift control beside it (<see cref="Realizing"/>), after dialogue and before the monster encounter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShiftMoments : MonoBehaviour
    {
        private const string FirstShiftId = "moment:first-shift", FallId = "moment:shrink-fall", RealizeId = "moment:realize";
        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        /// <summary>True while this PC's kid would break the toy by shrinking now (the HUD flashes the shift row).</summary>
        public static bool Danger { get; private set; }

        /// <summary>True while the realization's pulse lasts (the HUD pulses the shift orb and shows the Shift key).</summary>
        public static bool Realizing => Time.unscaledTime < _realizeUntil && !ToastHud.Reading;
        private static float _realizeUntil = -1f;

        private Shifter _shifter;
        private ShiftCharge _charge;
        private PlayerMotor _motor;
        private Respawn _respawn;
        private Glider _glider;
        private CharacterController _body;
        private float _shrankAt = -100f;
        private readonly System.Collections.Generic.List<(float at, string line, string wobble, bool afterSnatch)> _lines = new System.Collections.Generic.List<(float, string, string, bool)>();
        private GunSnatch _snatch;
        private float _snatchEnded = -1f;
        private bool _snatchSeen;
        private bool _shrankInAir;
        private float _realizeAt = -1f;      // the realization waits to be said from then (unscaled), -1 = not waiting
        private float _lastLineAt = -100f;   // when this player last said one of these lines (unscaled)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetAll() { Danger = false; _realizeUntil = -1f; }

        private void Awake()
        {
            _shifter = GetComponent<Shifter>();
            _charge = GetComponent<ShiftCharge>();
            _motor = GetComponent<PlayerMotor>();
            _respawn = GetComponent<Respawn>();
            _glider = GetComponent<Glider>();
            _body = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            if (_shifter != null) { _shifter.ShiftStarted += OnShiftStarted; _shifter.Shifted += OnShifted; }
            if (_respawn != null) _respawn.Fell += OnFell;
            if (_charge != null) _charge.Refilled += OnRefilled;
            GameEvents.OpeningEnded += NewOpening;
        }

        private void OnDisable()
        {
            if (_shifter != null) { _shifter.ShiftStarted -= OnShiftStarted; _shifter.Shifted -= OnShifted; }
            if (_respawn != null) _respawn.Fell -= OnFell;
            if (_charge != null) _charge.Refilled -= OnRefilled;
            GameEvents.OpeningEnded -= NewOpening;
            if (Mine) Danger = false;
        }

        /// <summary>This player is the one played on this PC.</summary>
        private bool Mine => _charge != null && _charge.HasHud;
        private void NewOpening(bool skipped)
        {
            _lines.Clear(); _snatchSeen = false; _snatchEnded = -1f;
            _realizeAt = -1f; _lastLineAt = -100f; _shrankInAir = false;
            if (Mine) { Danger = false; _realizeUntil = -1f; }
        }

        private void OnShiftStarted(ShiftSize size)
        {
            if (size != ShiftSize.Toy) return;
            _shrankAt = Time.time;
            _shrankInAir = _shifter.AroundMiddle;
        }

        private void OnShifted(ShiftSize size)
        {
            if (!Mine) return;
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            if (!s.firstShiftOn || SaveGame.Seen(SaveGame.Slot, FirstShiftId)) return;
            SaveGame.MarkSeen(SaveGame.Slot, FirstShiftId);
            // Let the player register the room and their new size before the monster is allowed to interrupt.
            _snatch = FindFirstObjectByType<GunSnatch>();
            Later(s.firstShiftLine2, s.firstShiftWobble2, Mathf.Max(2.5f, s.firstShiftDelay));
        }

        private void OnFell()
        {
            if (!Mine || !_shrankInAir || Time.time - _shrankAt > ShiftMomentsSettings.Load().fallLineWindow) return;
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            _shrankInAir = false;
            if (!s.fallLineOn || SaveGame.Seen(SaveGame.Slot, FallId)) return;
            SaveGame.MarkSeen(SaveGame.Slot, FallId);
            Later(s.fallLine, s.fallLineWobble, s.fallLineDelay);
        }

        private void OnRefilled(RefillFrom from)
        {
            if (!Mine || (from != RefillFrom.Core && from != RefillFrom.Star) || _realizeAt >= 0f) return;
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            if (!s.realizeOn || SaveGame.Seen(SaveGame.Slot, RealizeId)) return;
            _realizeAt = Time.unscaledTime + s.realizeDelay;
        }

        /// <summary>Shows the carried Shift control after the refill and the bedroom reveal.</summary>
        private void Realize(bool snatching)
        {
            if (_realizeAt < 0f || Time.unscaledTime < _realizeAt || !Mine) return;
            // Waking the first core can refill the charge before the player has ever shifted. Wait for that first shift.
            if (!SaveGame.Seen(SaveGame.Slot, FirstShiftId)) return;
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            if (_lines.Count > 0 || snatching || ToastHud.Busy || (_shifter != null && _shifter.Shifting)) return;
            if (Time.unscaledTime - _lastLineAt < s.realizeAfterLine) return;
            if (_snatchEnded >= 0f && Time.unscaledTime - _snatchEnded < s.afterSnatchGap) return;
            _realizeAt = -1f;
            if (!s.realizeOn || SaveGame.Seen(SaveGame.Slot, RealizeId)) return;
            SaveGame.MarkSeen(SaveGame.Slot, RealizeId);
            _realizeUntil = Time.unscaledTime + s.realizePulse;
        }

        private void Later(string line, string wobble, float delay, bool afterSnatch = false)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            _lines.Add((Time.unscaledTime + delay, line, wobble, afterSnatch));
        }

        private void Update()
        {
            if (Opening.Playing || TitleMenu.IsOpen || PauseMenu.IsOpen || KeyHelp.IsOpen || StickerChart.IsOpen ||
                StarGot.TakesScreen || DebugConsole.IsOpen || ToastHud.Reading || Time.timeScale <= 0f)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < _lines.Count; i++) { var line = _lines[i]; _lines[i] = (line.at + dt, line.line, line.wobble, line.afterSnatch); }
                if (_realizeAt >= 0f) _realizeAt += dt;
                if (Mine && Time.unscaledTime < _realizeUntil) _realizeUntil += dt;
                return;
            }
            // While the gun snatch plays, the lines waiting for it hold, and keep their spacing after it.
            bool snatching = _snatch != null && _snatch.Playing;
            if (snatching) { _snatchSeen = true; _snatchEnded = -1f; }
            else if (_snatchSeen && _snatchEnded < 0f) _snatchEnded = Time.unscaledTime;
            for (int i = 0; i < _lines.Count; i++)
            {
                var l = _lines[i];
                if (l.afterSnatch && snatching) { _lines[i] = (l.at + Time.unscaledDeltaTime, l.line, l.wobble, true); continue; }
                if (l.afterSnatch && _snatchEnded >= 0f && Time.unscaledTime - _snatchEnded < ShiftMomentsSettings.Load().afterSnatchGap) { _lines[i] = (l.at + Time.unscaledDeltaTime, l.line, l.wobble, true); continue; }
                if (Time.unscaledTime < _lines[i].at) continue;
                Toasts.Say(_lines[i].line, ShiftMomentsSettings.Style(_lines[i].wobble));
                _lastLineAt = Time.unscaledTime;
                _lines.RemoveAt(i);
                i--;
            }
            Realize(snatching);
            if (Mine) Danger = WouldBreak();
        }

        /// <summary>A shrink right now would drop the toy further than the fall rule allows.</summary>
        private bool WouldBreak()
        {
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            if (!s.warnOn || _shifter == null || _motor == null || _respawn == null || _body == null) return false;
            if (_shifter.Size != ShiftSize.Kid || _shifter.Shifting || _motor.Grounded || _charge.Charges <= 0) return false;
            if (_glider != null && (_glider.Owned || _glider.SavesItself)) return false;   // D-0623: the parachute opens before it breaks
            float fatal = _respawn.FatalFallHeight;
            if (fatal <= 0f) return false;
            // Where the toy's feet would start: the body's middle stays (D-0094), so the feet rise by the middle's height
            // times the size change; then down to whatever is under them.
            float kid = _shifter.ScaleOf(ShiftSize.Kid), toy = _shifter.ScaleOf(ShiftSize.Toy);
            Vector3 feet = transform.position;
            float start = feet.y + _body.center.y * (kid - toy);
            float floor = FloorUnder(new Vector3(feet.x, start, feet.z), fatal * toy + (start - feet.y) + 1f);
            if (float.IsNegativeInfinity(floor)) return true;   // nothing under it within reach: a long way down
            return (start - floor) / Mathf.Max(0.0001f, toy) >= fatal;
        }

        /// <summary>The highest solid surface under <paramref name="from"/> within <paramref name="reach"/>, not this player's
        /// own colliders; negative infinity when none.</summary>
        private float FloorUnder(Vector3 from, float reach)
        {
            int n = Physics.RaycastNonAlloc(from, Vector3.down, Hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity, nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (Hits[i].transform.IsChildOf(transform)) continue;
                if (Hits[i].distance < nearest) { nearest = Hits[i].distance; best = Hits[i].point.y; }
            }
            return best;
        }
    }
}
