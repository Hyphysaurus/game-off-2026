using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A monster that comes alive in the dark (D-0222, his "monsters under the bed", made readable, alive and beatable in
    /// D-0228): slimes and a spiked shell that live in the cave under the bed, met before the toy has the flashlight.
    /// - The light rule: while the wall switch's lights are on (RoomLights.On) it is an ordinary toy: its Animator settles
    ///   into a rest pose and stops, its eyes and glow are out, it does not move or bump. A hit TIPS IT OVER like a toy
    ///   (no health lost; it lies a few seconds and rights itself). In the star lamp's starlight (StarLamp.Woken, the
    ///   switch off) it is SLEEPY: awake and visible, slower, noticing the toy only nearer. A lit Continue finds it frozen
    ///   on the first frame.
    /// - In the dark it wanders a little round its spot, eyes glinting, a soft glow behind it so its shape reads.
    /// - It spots a toy-sized local player it can see within Sight: it stops and stares (its sense state), a "!" pops over
    ///   its head, it squeaks, its eyes and glow turn red; then it chases (never past its Leash, never out of the cave, never
    ///   near the flashlight; it may cross the way from the cave's mouth to the flashlight, but never stands, waits,
    ///   wanders or hides in it). In reach it winds up (its attack clip held a moment: the tell, time to step away), then
    ///   bumps: the toy is pushed away and a little up if still in reach (Knockback: the motor's Knock, or the first-person
    ///   body) and (D-0356) Bump Damage off its health; it backs off and waits its cooldown. All the monsters together bump no more
    ///   than Bumps At Most in any Bump Window seconds.
    /// - A flashlight's beam on its middle (LightQuery): it flinches (a squeak), runs toward the back of the cave and
    ///   cowers there while lit, home Return After seconds after the light has gone. A second of beam on it (added up)
    ///   makes it DIZZY for a few seconds (its dizzy clip, green eyes): any one hit knocks it down. A kid-sized player near
    ///   sends it running the same way (the kid cannot fit under the bed).
    /// - Knocked down through its Damageable (darts, punches, kicks: two or three hits, one while dizzy): its die clip, the
    ///   soldiers' burst and thud and a squeak, and it STAYS down for the rest of the visit (a reload, a New Game or the
    ///   console's "bedroom reset" brings it back). All of them down: GameEvents.MonstersAllDown (the gold star is an
    ///   ObjectiveHook on each one's On Died, wired by the maker).
    /// Stay Put (D-0223, the claw machine's prizes): only the light rule: idling with its eye glint in the dark and the
    /// starlight, frozen in the wall switch's light; it never looks, moves, bumps or takes a hit.
    /// D-0241, the start hub's new order (his "the monsters should never go calm unless in end game, they should always
    /// respawn and attack, we can stun them with the light"), each part behind its own MonsterSettings switch:
    /// - NEVER CALM (Never Calm): a cave monster ignores the wall switch's lights and the star lamp's starlight; it freezes
    ///   only once the game has ended (a Goal reached in its own scene: every Goal in the house ends the game). The prizes
    ///   keep the light rule above.
    /// - THE LIGHT STUNS (Light Stuns): a beam no longer sends it running to hide: Dizzy After seconds of beam make it DIZZY
    ///   (as above), and again Dizzy After seconds after it comes round if the beam is still on it. The kid near still
    ///   sends it running. The star lamp's sweep stuns it the same way (<see cref="Stun"/>).
    /// - THEY RESPAWN: with Stay Down off (the bedroom gate's maker turns it off once) a knocked-down monster gets up at its
    ///   spot after Down Seconds.
    /// - BORROWED (the gun snatch, <see cref="Borrow"/>): a scene moment runs it for a while: its own brain stops, nothing
    ///   hurts it, it does not move itself (the moment moves it, its collider off) and it shows the clip it is told; given
    ///   back, it walks home.
    /// D-0246 (his "we need to add some juice and feel to combatting the small monsters"), on Feel since D-0248 (his "lets
    /// FIX this by prioritizing Feel"): a cave monster finds the MonsterJuice on the MonsterFeel instance under it (made
    /// and wired by Shift Jam > Monsters > Land Monster Feel (D-0248)) and tells it each moment of a fight; each moment is
    /// a Feel player on that prefab (a hit: a white blink, a squash, goo from where it landed, a squish, a blink of
    /// hit-stop; knocked down: a bigger squash, more goo, a splat, the camera's shake, a longer hit-stop; dizzy: stars and
    /// a wobble; its bump landing: a boing, the camera's shake and a pink flash at the screen's edges; the wind-up's and the
    /// spotting's cries; getting up: a puff, a pop). The slide back from a hit stays ours: it moves through this monster's
    /// own controller. With the juice off (or no MonsterFeel under it) every moment plays its D-0228 cue as before. OFF
    /// SWITCH: MonsterSettings > Juice > Feel Juice On.
    /// Online: nothing is networked. Each PC's monsters react to that PC's own player (the one named Player, as the rest of
    /// the house finds it) and to any beam its own PC shows. MonsterSettings > Online off keeps them still toys online.
    /// D-0303 (his "break them up and disappear when knocked out, like toys popping"): knocked out, it squashes and POPS
    /// (ToyBreak: pieces of its own body fly, bounce and shrink away, a puff, a pop, a blink of hit-stop; a launched one
    /// pops where it lands). Then it is GONE FOR GOOD (ToyPop > Monsters Stay Gone), remembered per save slot (Continue
    /// finds it gone, the bedroom gate counts it; a New Game or the console's "bedroom reset" brings it back), unless a
    /// rule still needs it: a bedroom monster knocked out by anything but a dart while the gate is shut builds itself back
    /// at its spot after Down Seconds (it grows back in with the Gets Up puff). OFF SWITCH: ToyPop > On or > Monsters.
    /// D-0305 (his "the reveal must come first"): before the gun snatch has played, the snatch's monsters are HELD BACK
    /// (GunSnatch.HoldsBack): unseen, not solid, not thinking, at their spots; the snatcher is shown when the moment takes
    /// it, the others come out (a puff and a pop under the bed) a little after it.
    /// Numbers, colours and each kind's Animator state names: Resources/MonsterSettings. OFF SWITCH: MonsterSettings > On.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(Damageable))]
    public sealed partial class DarkMonster : MonoBehaviour, IResettable
    {
        /// <summary>Roam: the cave's monsters. Stay Put: the prizes (only the light rule).</summary>
        public enum Mode { Roam, StayPut }

        /// <summary>D-0241: what a borrowed monster shows (the gun snatch asks): on guard, running, taking something (its
        /// attack and a squeak), backing away.</summary>
        public enum Act { Watch, Run, Grab, Drag }

        private enum State { None, Frozen, Idle, Wander, Sense, Chase, Windup, Strike, Back, Flinch, Flee, Hide, Dizzy, Return, Hurt, Down, Borrowed }
        private enum Clip { None = -1, Idle, Alert, Walk, Run, Back, Attack, Hit, Hide, Die, Rest, Sense, Dizzy, Count }
        private enum Mood { None, Calm, Hunt, Dizzy }
        private enum Tip { None, Falling, Lying, Rising }

        [SerializeField, Tooltip("Its kind in MonsterSettings > Kinds (the Animator's state names and the eyes). Set by the maker on the prefab.")] private string kind = "Slime";
        [SerializeField, Tooltip("Roam: the cave's monsters (wander, spot, chase, bump, flee, go dizzy). Stay Put: the claw machine's prizes (idle in the dark, frozen in the wall switch's light, nothing else).")] private Mode mode = Mode.Roam;
        [SerializeField, Tooltip("The room's wall-switch lights: while they are on, it is an ordinary toy. Set by the maker. Empty: not this rule.")] private RoomLights roomLights;
        [SerializeField, Tooltip("The room's star lamp: while it is awake (and the switch's lights are off) it is sleepy. Set by the maker. Empty: never sleepy.")] private StarLamp starLamp;
        [SerializeField, Tooltip("The eye glints (small unlit spheres on its eyes): shown while it is awake. Set by the maker on the prefab.")] private Renderer[] glints;
        [SerializeField, Tooltip("The soft glow behind it (a square wearing the shift orb's glow shader; D-0228): shown while a cave monster is awake. Set by the maker on the prefab; switched off in the prefab and turned on here.")] private Renderer halo;
        [SerializeField, Tooltip("Its Animator. Found in its children if empty (the pack puts it on the prefab's root).")] private Animator animator;

        [Header("The cave (Roam; set by the maker)")]
        [SerializeField, Tooltip("The box (world) it never leaves: the floor under the bed, inset. Size 0 = no box.")] private Bounds cave = new Bounds(Vector3.zero, Vector3.zero);
        [SerializeField, Tooltip("The back of the cave (world): it runs toward here from a beam.")] private Vector3 caveBack;
        [SerializeField, Tooltip("The way kept open, from the cave's mouth (world)...")] private Vector3 laneFrom;
        [SerializeField, Tooltip("...to the flashlight (world). Its body never comes within MonsterSettings > Flashlight Clear of this point.")] private Vector3 laneTo;
        [SerializeField, Min(0f), Tooltip("Half the width of that way (toy units): it never stands, waits, wanders or hides in it (a chase may cross it). 0 = no way kept and no flashlight kept clear.")] private float laneHalfWidth;

        private static readonly RaycastHit[] Hits = new RaycastHit[12];
        private static readonly float[] Bumps = { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
        private static readonly List<DarkMonster> Roamers = new List<DarkMonster>();
        private static int _bumpNext;
        private static bool _allDownTold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetStatics()   // the editor may enter Play without reloading scripts
        {
            for (int i = 0; i < Bumps.Length; i++) Bumps[i] = float.NegativeInfinity;
            _bumpNext = 0;
            Roamers.Clear();
            _allDownTold = false;
        }

        private MonsterSettings _s;
        private MonsterSettings.Kind _kind;
        private CharacterController _cc;
        private Damageable _health;
        private AudioSource _audio;
        private MonsterJuice _juice;   // D-0248: the glue to its Feel players (the MonsterFeel instance under it; Roam only)
        private MonsterMark _mark;
        private readonly int[] _hash = new int[(int)Clip.Count];
        private bool _resolved;
        private Clip _want = Clip.Idle, _shown = Clip.None;
        private float _wantFade = 0.2f;
        private bool _restart;

        private State _state = State.None;
        private Mood _mood = Mood.None;
        private bool _sleepy, _bound;
        private bool _theEnd;   // D-0241: the game has ended (a Goal in this scene): still for good, never calm or not
        private Vector3 _home;
        private Quaternion _homeTurn;
        private float _stateAt, _downAt, _freezeAt, _vertical;
        private bool _bumped, _held;
        private float _bumpReady, _squeakReady;

        // D-0303: the pop and staying gone. D-0305: held back until the gun snatch has played.
        private ToyBreak _break;
        private bool _gone, _rebuild, _heldBack;
        private MonsterNest _nestBack;   // D-0373: comes back out of this nest (not its own spot)
        private float _heldAt;
        private string _goneKey;

        // What it knows of the player (looked at every Look Every seconds) and of the light.
        private PlayerMotor _player;
        private Shifter _shifter;
        private CharacterController _playerBody;
        private Transform _toy;            // the toy's body while it is tracked (the player, or the first-person body)
        private bool _seesToy, _kidNear, _beam;
        private Vector3 _kidAt, _beamFrom, _scareFrom, _fleeTo, _wanderTo;
        private float _lastSeen = -100f, _lastSpot = -100f, _lastScare = -100f, _nextLook, _nextLight, _lightCheckedAt, _findAgain;
        private float _beamFor, _wanderAt;

        // Getting home.
        private Vector3 _checkPos;
        private float _checkAt, _stuckFor;

        // The eyes.
        private Vector3[] _glintScale;
        private float _phase, _nextBlink, _blinkEnd;

        // Tipped over while frozen.
        private Tip _tip = Tip.None;
        private Vector3 _tipFromPos, _tipPivot, _tipAxis;
        private Quaternion _tipFromTurn;
        private float _tipAt, _tipUntil;

        /// <summary>Its kind's name (the maker reports it).</summary>
        public string Kind => kind;
        /// <summary>Roam or Stay Put (the maker reports it).</summary>
        public Mode Role => mode;
        /// <summary>True while it stands as an ordinary toy (the wall switch's lights are on).</summary>
        public bool Frozen => _state == State.Frozen;
        /// <summary>True while it lies knocked down.</summary>
        public bool Down => _state == State.Down;
        /// <summary>True while it is awake in the star lamp's starlight (slower, shorter sight).</summary>
        public bool Sleepy => _sleepy && _state != State.Frozen && _state != State.Down;
        /// <summary>True while it is dizzy (one hit knocks it down).</summary>
        public bool Dizzy => _state == State.Dizzy;
        /// <summary>Where it stands when it is at home.</summary>
        public Vector3 Spot => _home;
        /// <summary>The wall-switch lights it answers to (set by the maker; null when none).</summary>
        public RoomLights Lights => roomLights;
        /// <summary>The star lamp it answers to (set by the maker; null when none).</summary>
        public StarLamp Lamp => starLamp;
        /// <summary>The cave's monsters in play now (enabled, Roam).</summary>
        public static int RoamCount => Roamers.Count;
        /// <summary>The first cave monster in play now, or null (the console's "bedroom reset" finds the room's lights by it).</summary>
        public static DarkMonster FirstRoamer => Roamers.Count > 0 ? Roamers[0] : null;

        /// <summary>The cave's monsters knocked down now.</summary>
        public static int DownCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Roamers.Count; i++) if (Roamers[i] != null && Roamers[i].Down) n++;
                return n;
            }
        }


        /// <summary>The middle of its body (where a light must land on it).</summary>
        public Vector3 BodyMiddle => Middle;
        /// <summary>How tall its body stands, in the world.</summary>
        public float BodyTall => _cc != null ? _cc.height * BodyScale : BodyScale;

        private float BodyScale => Mathf.Max(0.001f, transform.lossyScale.y);
        private float BodyRadius => _cc != null ? _cc.radius * BodyScale : 0.5f * BodyScale;
        private Vector3 Middle => _cc != null ? transform.TransformPoint(_cc.center) : transform.position + Vector3.up * BodyScale;
        private float PlayerScale => _shifter != null ? Mathf.Max(0.001f, _shifter.Scale) : 1f;
        private float ToyRadius => _playerBody != null ? _playerBody.radius * Mathf.Max(0.001f, _playerBody.transform.lossyScale.x) : 0.5f * PlayerScale;
        private float Pace => _sleepy ? _s.sleepySpeed : 1f;
        private bool Hunting => _state == State.Sense || _state == State.Chase || _state == State.Windup || _state == State.Strike || _state == State.Back;

        private void Awake()
        {
            _s = MonsterSettings.Load();
            _kind = _s.Find(kind);
            _cc = GetComponent<CharacterController>();
            _health = GetComponent<Damageable>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            _health.Configure(_s.health, _s.hitSafeSeconds);
            _home = transform.position; _homeTurn = transform.rotation;
            _checkPos = _home;
            if (mode == Mode.Roam)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false; _audio.spatialBlend = 1f; _audio.dopplerLevel = 0f;
                _audio.rolloffMode = AudioRolloffMode.Linear;
                _audio.minDistance = _s.soundNear; _audio.maxDistance = Mathf.Max(_s.soundNear + 1f, _s.soundFar);
                _juice = GetComponentInChildren<MonsterJuice>(true);   // D-0248: its Feel players (none: the D-0228 cues as before)
                if (_juice != null) _juice.Init(this, _s);
            }
            _glintScale = new Vector3[glints != null ? glints.Length : 0];
            for (int i = 0; i < _glintScale.Length; i++) if (glints[i] != null) _glintScale[i] = glints[i].transform.localScale;
            ShowGlints(false);   // nothing shows until the first frame has read the room's lights
            if (halo != null) halo.enabled = false;
            _phase = Random.value * 10f;
            _nextBlink = Time.time + _s.blinkEvery * Random.Range(0.3f, 1.4f);
            _nextLook = Time.time + Random.value * _s.lookEvery;   // the monsters look in turn, not all on one frame
            _nextLight = Time.time + Random.value * _s.lightEvery;
            _lightCheckedAt = Time.time;
            _wanderAt = Time.time + Random.Range(_s.wanderPauseMin, Mathf.Max(_s.wanderPauseMin, _s.wanderPauseMax));
        }

        private void OnEnable()
        {
            if (_bound) return;
            _health.Damaged += OnDamaged; _health.Died += OnDied; _health.Blocked += OnBlocked;
            GameEvents.OpeningEnded += OnNewGame;
            GameEvents.GoalReached += OnGoalReached;   // D-0241: the game's end
            if (mode == Mode.Roam && !Roamers.Contains(this)) Roamers.Add(this);
            _bound = true;
        }

        private void OnDisable()
        {
            if (_bound)
            {
                _health.Damaged -= OnDamaged; _health.Died -= OnDied; _health.Blocked -= OnBlocked;
                GameEvents.OpeningEnded -= OnNewGame;
                GameEvents.GoalReached -= OnGoalReached;
                Roamers.Remove(this);
                _bound = false;
            }
            if (_state == State.Borrowed) { EndBorrow(); _state = State.None; }   // D-0241: switched off mid-moment
            if (_heldBack) Release(false);   // D-0305: switched off while held back: seen and solid again
            _health.DamageScale = 1f;
            if (animator != null) { if (!animator.enabled) animator.enabled = true; animator.speed = 1f; }
            _shown = Clip.None; _held = false;
            EndTip();
            if (_juice != null) _juice.Clear();   // D-0248: its Feel players stopped, its true size and colour back
            ShowGlints(false);
            SetMood(Mood.None);
            if (_mark != null) _mark.Hide();
            if (_state == State.Frozen) _state = State.None;
        }



        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _s == null) return;
            if (_state == State.Down) { TickDown(); ApplyClip(); return; }
            if (_state == State.Borrowed) { Glints(); ApplyClip(); return; }   // D-0241: a moment runs it
            // D-0305: the reveal comes first: unseen and still until the gun snatch has played.
            if (mode == Mode.Roam && GunSnatch.HoldsBack(this)) { HoldBack(); return; }
            if (_heldBack) Release(Time.time - _heldAt > 1f);

            // The wall switch (or switched off): an ordinary toy. Decided here, after every Start: the lights read the save there.
            // D-0241: a cave monster with Never Calm ignores the lights and the starlight; only the game's end stills it.
            bool still = !_s.on || (NetSession.InParty && !_s.online) || _theEnd;
            bool calmByLight = mode == Mode.StayPut || !_s.neverCalm;
            if (still || (calmByLight && roomLights != null && roomLights.On))
            {
                if (_state != State.Frozen) Freeze(_state == State.None);
                else if (animator != null && animator.enabled && _tip == Tip.None && Time.time >= _freezeAt) animator.enabled = false;   // settled: the pose stays
                TickTip();
                ApplyClip();
                return;
            }
            if (_state == State.Frozen || _state == State.None) Wake();
            _sleepy = calmByLight && starLamp != null && starLamp.Woken;
            if (GameMode.Current == GameMode.Mode.Build) { ApplyClip(); return; }   // held still while the room is edited

            Glints();
            if (mode == Mode.StayPut) { SetClip(Clip.Idle); SetMood(Mood.Calm); ApplyClip(); return; }   // a prize idles where it sits

            Senses();
            Vector3 velocity = Think(out Vector3 face, out bool leashed, out bool lane, out float speed);
            Move(velocity, face, leashed, lane, speed, dt);
            SetMood(_state == State.Dizzy ? Mood.Dizzy : Hunting ? Mood.Hunt : Mood.Calm);
            ApplyClip();
        }

        /// <summary>The glow sits just behind the body as the camera sees it, square to the camera.</summary>
        private void LateUpdate()
        {
            if (halo == null || !halo.enabled) return;
            Camera cam = GameView.Current;   // the view on the screen (D-0276)
            if (cam == null) return;
            Transform view = cam.transform;
            Vector3 middle = Middle;
            Vector3 away = middle - view.position;
            float far = away.magnitude;
            Vector3 at = far > 1e-4f ? middle + away / far * BodyRadius : middle;
            halo.transform.SetPositionAndRotation(at, Quaternion.LookRotation(view.forward, view.up));
        }
    }
}
