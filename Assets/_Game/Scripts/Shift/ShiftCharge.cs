using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>What refilled the shift charge (D-0257): only a core or a star can trigger the carried Shift control hint
    /// (ShiftMoments); a reset, a loaded save, a door or a pickup never does.</summary>
    public enum RefillFrom { Other, Core, Star, Reset, Load }

    /// <summary>
    /// The shift you carry (D-0045): the Shift action (F, pad RB) grows or shrinks you anywhere and spends a charge.
    /// Cores still shift you as before and also refill the charge (cores are batteries, D-0013); a fall reset or a loaded
    /// save refills it too, so nobody is ever stuck at the wrong size with none. The rules: on foot in Play, a short wait
    /// after each shift, never inside a NoShiftZone, and growing needs room for a kid-size body: beside a wall or a piece of
    /// furniture the feet slide to the nearest clear spot as the body grows (D-0570); "No room to grow" (the charge is kept)
    /// only when there is none near. Shrinking always fits. On the ground the feet stay put, as always. In the air (D-0094) the body
    /// changes size round its middle: the toy appears where the kid's chest was, the kid grows round the toy (and stands on
    /// the floor below if the floor is nearer than a kid's half height), and the speed carries over in proportion.
    /// ShiftSettings tunes the charges, wait and refills. A refused press says why on the HUD and plays the "refused"
    /// sound; since D-0221 the words point the way when they can ("No charge" names the nearest core that would refill you,
    /// "No room to grow" says where there is room: RefusalPointer, words on Resources/ObjectiveSet).
    /// Added to the player by the Shifter at start; draws its own HUD (ShiftChargeHud).
    /// </summary>
    [RequireComponent(typeof(Shifter))]
    public sealed class ShiftCharge : MonoBehaviour
    {
        private const float GroundGrace = 0.15f;

        // Placeholder wording (his to change).
        public const string NoRoom = "No room to grow", Empty = "No charge: a core refills it";

        [SerializeField] private ShiftSettings settings;

        private Shifter _shifter; private PlayerMotor _motor; private PlayerInput _input; private CharacterController _controller;
        private Respawn _respawn;
        private ShiftChargeHud _hud;
        private float _readyAt, _lastGrounded = -10f;
        private bool _free;   // this scene's shift costs no charge (TitleMenu.IsFreeShift)
        /// <summary>The shift costs nothing here: a free-shift scene, or online (D-0125: the house as a sandbox; the host's
        /// charge was set up on the title, before the party, so this is read at each press).</summary>
        private bool Free => _free || NetSession.InParty;
        private static readonly Collider[] Hits = new Collider[32];
        private static readonly RaycastHit[] Below = new RaycastHit[16];

        public int Charges { get; private set; }
        public int Max => settings != null ? Mathf.Max(0, settings.maxCharges) : 1;

        /// <summary>Called by the Shifter when it adds this component, before Start.</summary>
        public void Init(ShiftSettings shiftSettings) => settings = shiftSettings;

        private void Awake()
        {
            _shifter = GetComponent<Shifter>();
            TryGetComponent(out _motor); TryGetComponent(out _input); TryGetComponent(out _controller); TryGetComponent(out _respawn);
        }

        private void Start()
        {
            // A sandbox (the Workshop, the Raceway) is full from the start. The course starts empty; the first core fills it.
            Charges = TitleMenu.IsSandbox(SceneManager.GetActiveScene().name) ? Max : 0;
            _free = TitleMenu.IsFreeShift(SceneManager.GetActiveScene().name);
            _hud = ShiftChargeHud.Create(this);
        }

        private void OnEnable()
        {
            if (_input != null) _input.Shift += OnShiftPressed;
            if (_shifter != null) _shifter.Shifted += OnShifted;
            GameEvents.PlayerReset += OnPlayerReset;
        }

        private void OnDisable()
        {
            if (_input != null) _input.Shift -= OnShiftPressed;
            if (_shifter != null) _shifter.Shifted -= OnShifted;
            GameEvents.PlayerReset -= OnPlayerReset;
        }

        private void OnDestroy() { if (_hud != null) Destroy(_hud.gameObject); }

        private void Update()
        {
            if (_motor != null && _motor.Grounded) _lastGrounded = Time.time;
        }

        /// <summary>Raised when a refill fills at least one charge. ShiftMoments uses the source to decide when to show
        /// the carried Shift control hint.</summary>
        public event System.Action<RefillFrom> Refilled;

        /// <summary>Back to full after a core, a star, a fall reset, or a save load. <paramref name="from"/> says which.</summary>
        public void Refill(RefillFrom from = RefillFrom.Other)
        {
            int before = Charges;
            Charges = Max;
            if (_hud != null) _hud.Refresh();
            if (Charges > before) Refilled?.Invoke(from);
        }

        /// <summary>A toast for this player (the glider's "how to", D-0095): only on the screen where it is played.</summary>
        public void ShowHint(string text, ToastKind kind = ToastKind.Tip, string title = null) { if (_hud != null) _hud.ShowHint(text, kind, title); }

        /// <summary>True on the PC where this player is played: its HUD exists (D-0162 toasts check it).</summary>
        public bool HasHud => _hud != null;

        /// <summary>Exactly this many (clamped to 0..Max): what a door between the house's rooms carried over (D-0091).</summary>
        public void SetCharges(int charges) { Charges = Mathf.Clamp(charges, 0, Max); if (_hud != null) _hud.Refresh(); }

        /// <summary>Down to none: New Game starts here.</summary>
        public void Drain() { Charges = 0; if (_hud != null) _hud.Refresh(); }

        private void OnPlayerReset(Respawn who) { if (who != null && who.gameObject == gameObject) Refill(RefillFrom.Reset); }
        private void OnShifted(ShiftSize size) => _readyAt = Time.time + (settings != null ? settings.freeShiftWait : 0.5f);

        /// <summary>As the Shift key does (the toy box's button, D-0576).</summary>
        internal void Press() => OnShiftPressed();

        private void OnShiftPressed()
        {
            // Not on foot in Play (driving, a menu, the console, Build Mode, first person): the press is not ours. Silent.
            if (!_shifter.enabled || _shifter.Shifting || Time.time < _readyAt || Time.timeScale <= 0f) return;
            // Not while a fall reset's black cut runs (D-0212 fix, his 25 Nov play): the reset has just refilled the charge,
            // and a grow taken in the pit he fell into put a kid-size body back into the toy-only hallway, out through its ceiling.
            if (_respawn != null && _respawn.Busy) return;
            if (GameMode.Current != GameMode.Mode.Play || PauseMenu.IsOpen || TitleMenu.IsOpen || DebugConsole.IsOpen) return;
            if (_motor == null || !_motor.enabled || _controller == null || !_controller.enabled) return;
            var moves = GetComponent<PlayerMoves>();   // no size shift mid-roll (or mid-punch, block, hit)
            if (moves != null && !moves.Free) return;

            ShiftSize to = _shifter.Size == ShiftSize.Toy ? ShiftSize.Kid : ShiftSize.Toy;
            // On the ground (with the same short grace that once refused the air): the feet stay put, as always. In the air
            // the body changes round its middle (D-0094).
            bool inAir = Time.time - _lastGrounded > GroundGrace, round = inAir;
            Vector3 slide = Vector3.zero;
            string refused =
                settings != null && settings.HeldOnline ? settings.notOnlineWords   // D-0267: no shifting online yet
                : to == ShiftSize.Kid && TeamMatch.Running ? TeamMatch.NoGrowing   // toy size only in a team match (D-0182)
                : Charges <= 0 && !Free ? Empty
                : NoShiftZone.Covering(transform.position) is { } zone ? zone.Message
                : to == ShiftSize.Kid && ToySizedHere() ? (settings != null && !string.IsNullOrWhiteSpace(settings.noGrowWords) ? settings.noGrowWords : NoRoom)
                : to == ShiftSize.Kid && !RoomFor(ref round, out slide) ? NoRoom
                : null;
            if (refused != null)
            {
                // The toast points the way (D-0221): the nearest core that would refill this player, or where there is room
                // to grow; the old words when nothing is known. The event keeps the old words (the play log, the sounds).
                if (_hud != null) _hud.ShowNotice(RefusalPointer.Point(refused, transform.position, _shifter.Size));
                GameEvents.RaiseShiftRefused(_shifter, refused);
                return;
            }
            if (!Free) Charges--;
            _shifter.ShiftTo(to, round, slide);
            Playtest.PlayLog.Tell("shift by F to " + to + " at " + transform.position);
            if (_hud != null) _hud.Refresh();
        }

        /// <summary>D-0570: a core found no room for the kid: the same words the Shift key says, pointing to where there is some.</summary>
        public void SayNoRoom() { if (_hud != null) _hud.ShowNotice(RefusalPointer.Point(NoRoom, transform.position, _shifter.Size)); }

        /// <summary>A press would shift now, as far as the charge goes (the status panel's words, D-0570).</summary>
        public bool Ready => (Charges > 0 || Free) && FlatZone.Current == null && (settings == null || !settings.HeldOnline);
        public ShiftSettings Settings => settings;
        public ShiftSize Size => _shifter != null ? _shifter.Size : ShiftSize.Toy;

        /// <summary>D-0366: a toy-sized place: a Flat Zone holds this player, or the room it stands in is on Shift Settings >
        /// No Grow Zones (the hallway). Growing there is refused; shrinking never is.</summary>
        public bool ToySizedHere()
        {
            if (FlatZone.Current != null && FlatZone.Current.Holds(_shifter)) return true;
            if (settings == null || settings.noGrowZones == null || settings.noGrowZones.Length == 0 || !Objectives.Live) return false;
            ChartZone[] zones = Objectives.Set != null ? Objectives.Set.zones : null;
            if (zones == null) return false;
            int row = ZoneBox.ZoneAt(ZoneBox.PointOf(transform), gameObject.scene.handle, zones);
            if (row < 0 || zones[row] == null) return false;
            foreach (string id in settings.noGrowZones) if (!string.IsNullOrEmpty(id) && id == zones[row].id) return true;
            return false;
        }

        /// <summary>Room for the kid: in the air round the toy's middle (D-0094); else, and always from the ground, at the feet or the
        /// nearest clear spot (D-0570). <paramref name="round"/> comes back false when the feet are what counts.</summary>
        private bool RoomFor(ref bool round, out Vector3 slide)
        {
            slide = Vector3.zero;
            if (round && RoomToGrowInAir()) return true;
            round = false;
            return RoomNear(out slide);
        }

        /// <summary>Whether a kid-size body fits where the toy stands, or near: <paramref name="slide"/> is how far its feet go to get
        /// there (<see cref="FindRoom"/>). Always true in a box that bursts. <paramref name="core"/>: the core it grows at, no obstacle.</summary>
        public bool RoomNear(out Vector3 slide, Transform core = null)
        {
            slide = Vector3.zero;
            if (_controller == null || BoxBurst.Holds(transform.position + Vector3.up * (_controller.center.y * _shifter.Scale))) return true;
            Vector3 feet = transform.position + Vector3.up * ((_controller.center.y - _controller.height * 0.5f) * _shifter.Scale);
            float reach = settings != null ? settings.roomReach : 0f, drop = settings != null ? settings.roomDrop : 0f;
            return FindRoom(feet, transform.eulerAngles.y, _controller, _shifter.Scale, _shifter.ScaleOf(ShiftSize.Kid), reach, drop, transform, out slide, core);
        }

        /// <summary>
        /// D-0570 (the jam page: "growing is unclear", "stuck in the scenery"): the nearest spot to <paramref name="feet"/> where a
        /// kid-size body fits: right there, else on rings round it out to <paramref name="reach"/>, the way the toy faces first. A spot
        /// counts when the toy could go there in a straight line (its own body swept there: never through a wall) and has a floor no
        /// more than <paramref name="drop"/> lower. False: none.
        /// </summary>
        public static bool FindRoom(Vector3 feet, float yaw, CharacterController body, float toy, float kid, float reach, float drop, Transform self, out Vector3 slide, Transform core = null)
        {
            slide = Vector3.zero;
            if (KidFits(feet, body, kid, self)) return true;
            const int rings = 6, ways = 16;
            float r = body.radius * toy * 0.9f;
            Vector3 low = feet + Vector3.up * (r + body.stepOffset * toy), high = feet + Vector3.up * Mathf.Max(r, body.height * toy - r);
            if (high.y < low.y) high = low;
            for (int ring = 1; ring <= rings; ring++)
                for (int i = 0; i < ways; i++)
                {
                    float far = reach * ring / rings;
                    if (far <= 0f) return false;
                    Vector3 way = Quaternion.Euler(0f, yaw + (i + 1) / 2 * (360f / ways) * (i % 2 == 0 ? 1f : -1f), 0f) * Vector3.forward;
                    Vector3 over = high + way * far;
                    if (!Nearest(Physics.RaycastNonAlloc(over, Vector3.down, Below, high.y - feet.y + drop, ~0, QueryTriggerInteraction.Ignore), self, core, out RaycastHit floor)) continue;
                    var spot = new Vector3(over.x, floor.point.y, over.z);
                    if (!KidFits(spot, body, kid, self) || NoShiftZone.Covering(spot) != null) continue;
                    if (Nearest(Physics.CapsuleCastNonAlloc(low, high, r, way, Below, far, ~0, QueryTriggerInteraction.Ignore), self, core, out _)) continue;   // something stands between
                    slide = spot - feet;
                    return true;
                }
            return false;
        }

        /// <summary>The nearest solid thing among the first <paramref name="n"/> of Below: not <paramref name="self"/>, the core, a loose prop or a hit shape.</summary>
        private static bool Nearest(int n, Transform self, Transform core, out RaycastHit hit)
        {
            hit = default; bool any = false;
            for (int i = 0; i < n; i++)
            {
                Collider c = Below[i].collider;
                if ((self != null && c.transform.IsChildOf(self)) || (core != null && c.transform.IsChildOf(core))) continue;
                if ((c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) || HitShapes.IsShape(c)) continue;
                if (!any || Below[i].distance < hit.distance) { hit = Below[i]; any = true; }
            }
            return any;
        }

        /// <summary>
        /// In the air the kid grows round the toy: the two middles together (D-0094). If that kid would reach into what is
        /// under the toy (a floor nearer than a kid's half height), it stands on it instead, the toy's middle still inside
        /// its body. Either has to fit, or "No room to grow".
        /// </summary>
        private bool RoomToGrowInAir()
        {
            float kid = _shifter.ScaleOf(ShiftSize.Kid), centre = _controller.center.y;
            Vector3 middle = transform.position + Vector3.up * (centre * _shifter.Scale);
            Vector3 feet = middle - Vector3.up * (centre * kid);
            if (KidFits(feet, _controller, kid, transform)) return true;
            float reach = middle.y - feet.y;
            int n = Physics.RaycastNonAlloc(middle, Vector3.down, Below, reach, ~0, QueryTriggerInteraction.Ignore);
            float ground = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                Collider c = Below[i].collider;
                if (c.transform.IsChildOf(transform) || (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)) continue;
                ground = Mathf.Max(ground, Below[i].point.y);
            }
            return !float.IsNegativeInfinity(ground) && KidFits(new Vector3(feet.x, ground, feet.z), _controller, kid, transform);
        }

        /// <summary>The room-to-grow test on its own: does this controller's capsule at the given scale fit standing at
        /// <paramref name="feet"/>? Colliders under <paramref name="self"/> and loose props are left out.</summary>
        public static bool KidFits(Vector3 feet, CharacterController controller, float scale, Transform self)
        {
            float radius = controller.radius * scale * 0.95f;
            float height = Mathf.Max(controller.height * scale, radius * 2f);
            Vector3 up = Vector3.up;
            float lift = Mathf.Max(controller.stepOffset * scale * 0.5f, radius * 0.1f);
            Vector3 bottom = feet + up * (radius + lift);
            Vector3 top = feet + up * (height - radius);
            if (top.y < bottom.y) top = bottom;
            int n = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = Hits[i];
                if (self != null && c.transform.IsChildOf(self)) continue;
                Rigidbody body = c.attachedRigidbody;
                if (body != null && !body.isKinematic) continue;
                if (HitShapes.IsShape(c)) continue;   // a figure's hit shape stops nothing
                return false;
            }
            return true;
        }
    }
}
