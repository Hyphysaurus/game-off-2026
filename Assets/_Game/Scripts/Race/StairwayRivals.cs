using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Rivals on the Stairway Run (D-0335..D-0337, his "the race up should have a competitor racer ... or at least a few
    /// competitors"). Three rival cars wait on the start grid in the living room. The player's car standing on the grid
    /// (from the track's start to just past the line; getting into the parked car there counts) arms a race: every car is
    /// lined up (the player on pole, the rivals a little ahead, so there is someone to catch at once), held, counted 3-2-1,
    /// and at GO the clock (RaceState, one lap: the driving HUD's time) and the field (RaceField: the HUD's place, the
    /// countdown, the results card) start together. The rivals drive the Raceway's way (RivalDriver, RivalLane) along a
    /// RacePath baked from the track's own pieces, with a rubber band of their own; they pass through the player's car
    /// (StairwayRivalSettings > Ghost Player) and still steer round it. Home first = the star 'stairway-sprint' (one star
    /// for the run: StairwayTimer stands down while this runs); home later = a toast with the place and the way to try
    /// again. Leaving the car, Build Mode, F9 or another race starting calls the race off. After a race the rivals stop
    /// where they finished and are put back on the grid once the player is well away. Offline only, as the timer.
    /// Placed by Shift Jam > House > Land Stairway Rivals (D-0335). Numbers: Resources/StairwayRivals.
    /// </summary>
    [DefaultExecutionOrder(-20)]   // every car is followed along the road before the rivals steer by it (as RaceGrid)
    public sealed class StairwayRivals : MonoBehaviour, IResettable
    {
        private enum Phase { Idle, Countdown, Racing, Results }

        [SerializeField, Tooltip("The road, baked by the lander from the track's pieces: the line is the start line.")] private RacePath path;
        [SerializeField, Tooltip("The rival cars, front row first.")] private ArcadeCar[] rivals = new ArcadeCar[0];
        [SerializeField, Tooltip("Each rival's grid slot, same order.")] private Transform[] slots = new Transform[0];
        [SerializeField, Tooltip("Each rival's name on the results card, same order.")] private string[] names = new string[0];
        [SerializeField, Tooltip("Where the player's car is lined up.")] private Transform pole;
        [SerializeField, Tooltip("A place behind the pole: another car standing on the pole is moved here (the parked bottom car, when he came down in the top one).")] private Transform poleBack;
        [SerializeField, Tooltip("The finish, as a distance along the path (the foot of the last ramp, on the hallway's floor).")] private float finishAt;
        [SerializeField, Tooltip("A RaceRescue of its own, used only when the scene has no other awake (the Raceway's grid has one).")] private RaceRescue spareRescue;
        [SerializeField] private string starId = "stairway-sprint";
        [SerializeField] private string playerName = "YOU";

        private static StairwayRivals _current;

        /// <summary>A rival race is set up and switched on in this scene: the D-0319 time trial stands down (one star).</summary>
        public static bool TakesOver => _current != null && _current.isActiveAndEnabled && _current.Ready && _current._settings != null && _current._settings.on;

        private readonly List<Racer> _racers = new List<Racer>();
        private readonly List<Collider> _rivalColliders = new List<Collider>();
        private readonly List<Collider> _ghosted = new List<Collider>();   // the player's car colliders the rivals pass through now
        private StairwayRivalSettings _settings;
        private RivalSettings _driving;   // the Raceway's numbers with this race's rubber band and rail margin
        private Phase _phase;
        private Racer _player;
        private CarSeat _seat;
        private ArcadeCar _ghostCar;
        private Coroutine _count;
        private AudioSource _audio;
        private AudioClip _madeChime;
        private float _armHeld, _closeAt;
        private bool _needsExit, _checkDriver, _rescueMine;
        private int _placeWas;

        private bool Ready => path != null && path.Ready && pole != null && rivals != null && rivals.Length > 0 && finishAt > path.LineDistance;

#if UNITY_EDITOR
        /// <summary>The lander's way in.</summary>
        public void Setup(RacePath road, ArcadeCar[] cars, Transform[] grid, string[] carNames, Transform polePlace, Transform poleBackPlace, float finish, RaceRescue rescue, string star)
        {
            path = road; rivals = cars; slots = grid; names = carNames; pole = polePlace; poleBack = poleBackPlace; finishAt = finish; spareRescue = rescue; starId = star;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _current = null; }

        private void Awake()
        {
            _settings = StairwayRivalSettings.Load();
            _driving = Instantiate(RivalSettings.Load());
            _driving.name = "Rivals (Stairway Run)";
            _driving.wallMargin = _settings.wallMargin;
            _driving.rubberBand = _settings.rubberBand;
            _driving.rubberDistance = _settings.rubberDistance;
            _driving.rubberEase = _settings.rubberEase;
            _driving.rubberPush = _settings.rubberPush;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;   // the race's sounds are heard wherever the car is
            foreach (var car in rivals)
                if (car != null)
                    foreach (var c in car.GetComponentsInChildren<Collider>(true))
                        if (!c.isTrigger) _rivalColliders.Add(c);
            if (spareRescue != null) spareRescue.enabled = false;
        }

        private void Start()
        {
            // switched off: the grid stands empty (the run is the time trial)
            if (_settings != null && !_settings.on)
                foreach (var car in rivals) if (car != null) car.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _current = this;
            Driving.Changed += OnDrivingChanged;
            GameMode.Changed += OnModeChanged;
            RaceState.Stopped += OnClockStopped;
            Ghost(PlayersCar());
        }

        private void OnDisable()
        {
            Driving.Changed -= OnDrivingChanged;
            GameMode.Changed -= OnModeChanged;
            RaceState.Stopped -= OnClockStopped;
            if (_phase != Phase.Idle) End(false);
            Ghost(null);
            if (_current == this) _current = null;
        }

        private void OnDestroy()
        {
            if (_madeChime != null) Destroy(_madeChime);
            if (_driving != null) Destroy(_driving);
        }

        /// <summary>F9: a race being counted or run is over.</summary>
        public void ResetState() { if (_phase != Phase.Idle) End(true); }

        private static ArcadeCar PlayersCar() => Driving.Vehicle != null ? Driving.Vehicle.GetComponent<ArcadeCar>() : null;

        private void OnDrivingChanged() { _checkDriver = true; _needsExit = false; }
        private void OnModeChanged(GameMode.Mode from, GameMode.Mode to) { _checkDriver = true; }

        /// <summary>The player's clock was stopped by someone else (another race began, the Raceway's grid): ours is over.</summary>
        private void OnClockStopped()
        {
            if (_phase == Phase.Racing && RaceField.Player != _player) End(false);
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (!Ready || _settings == null) return;
            if (_checkDriver)
            {
                // looked at after the change, not in it (a garage body swap gets out of one car and into the next at once)
                _checkDriver = false;
                Ghost(PlayersCar());
                if (_phase == Phase.Countdown || _phase == Phase.Racing)
                {
                    bool gone = GameMode.Current != GameMode.Mode.Play || _player == null || _player.Car == null || Driving.Vehicle != _player.Car.transform;
                    if (gone) { End(true); return; }
                }
            }
            // another race took the field over (the Raceway's grid opened its own): ours is over, quietly
            if (_phase != Phase.Idle && (RaceField.Player != _player || RaceField.Now == RaceField.Stage.None)) { End(false); return; }

            switch (_phase)
            {
                case Phase.Idle: WatchGrid(); SendHome(); break;
                case Phase.Countdown: RaceField.Tick(Time.deltaTime); break;
                case Phase.Racing: Race(); break;
                case Phase.Results:
                    RaceField.Tick(Time.deltaTime);
                    RaceField.Refresh();
                    CheckHome();
                    if (Time.time >= _closeAt) End(false);
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (_phase == Phase.Idle) return;
            for (int i = 0; i < _racers.Count; i++)
            {
                Racer r = _racers[i];
                if (r.Car == null) continue;
                if (_phase == Phase.Countdown) r.Car.ForceBrake = true;   // held still until GO (a seat may have let go of it)
                else r.Follow(path);
            }
        }

        // ---------- the grid ----------

        /// <summary>Idle: the player's car standing on the grid arms a race.</summary>
        private void WatchGrid()
        {
            ArcadeCar car = PlayersCar();
            bool can = _settings.on && car != null && !NetSession.InParty && GameMode.Current == GameMode.Mode.Play && !Garage.MenuOpen
                && Time.timeScale > 0f && !car.Wrecked && !car.Parked && !RaceState.Running
                && (RaceField.Now == RaceField.Stage.None);
            bool onGrid = car != null && OnGrid(car.transform.position);
            if (!onGrid) _needsExit = false;
            if (!can || !onGrid || _needsExit || Mathf.Abs(Vector3.Dot(car.Body.linearVelocity, car.transform.forward)) > _settings.armSpeed * car.Scale)
            {
                _armHeld = 0f;
                return;
            }
            _armHeld += Time.deltaTime;
            if (_armHeld >= _settings.armSeconds) { _armHeld = 0f; Arm(car); }
        }

        /// <summary>On the road from the track's start to just past the start line, not under or over it.</summary>
        private bool OnGrid(Vector3 at)
        {
            if ((at - pole.position).sqrMagnitude > 60f * 60f) return false;   // nowhere near: no road search
            float d = path.Nearest(at);
            if (d > path.LineDistance + 3f) return false;
            path.Track(at, d, out _, out float lateral, out float height);
            return Mathf.Abs(lateral) <= path.HalfWidthAt(d) + 1.5f && Mathf.Abs(height) <= 4f;
        }

        /// <summary>Lines the field up and starts the count.</summary>
        private void Arm(ArcadeCar mine)
        {
            _racers.Clear();
            _player = new Racer(mine, true, playerName, 0);
            _racers.Add(_player);
            for (int i = 0; i < rivals.Length && i < slots.Length; i++)
            {
                ArcadeCar car = rivals[i];
                if (car == null || slots[i] == null || car == mine || !car.gameObject.activeInHierarchy || car.Parked || car.Occupied) continue;
                var racer = new Racer(car, false, i < names.Length && !string.IsNullOrEmpty(names[i]) ? names[i] : car.name, i + 1);
                if (!car.TryGetComponent(out RivalDriver driver)) driver = car.gameObject.AddComponent<RivalDriver>();
                racer.Driver = driver;
                _racers.Add(racer);
                LineUp(racer, slots[i]);
                driver.enabled = true;
                driver.Take(racer, path, _driving, _settings.Profile(i));
                car.Drive(driver);
                car.ForceBrake = true;
            }
            if (_racers.Count < 2) { _racers.Clear(); _player = null; _needsExit = true; return; }   // no rival can start: nothing to race

            // another car on the pole (the parked bottom car, when he came down in the top one): it is moved back a place,
            // so the player starts in front of it, not inside it
            Transform place = pole;
            ArcadeCar blocker = TakenBy(pole, mine);
            if (blocker != null && poleBack != null)
            {
                if (!blocker.Occupied && !blocker.Parked) blocker.PlaceAt(poleBack.position, poleBack.rotation);
                else place = poleBack;
            }
            LineUp(_player, place);
            mine.ForceBrake = true;
            if (mine.TryGetComponent(out _seat)) _seat.KeepDriverInWreck = true;
            ShoulderCamera cam = PlayerSlot.RigFor(_seat != null ? _seat.Driver : null);   // the driver's own camera (D-0276)
            if (cam != null) cam.Warp(place.eulerAngles.y);
            Ghost(mine);

            RaceField.Open(_racers, _player, null, path, 1);
            _phase = Phase.Countdown;
            _placeWas = 0;
            _count = StartCoroutine(CountDown());
            Debug.Log($"[StairwayRivals] race armed: {_racers.Count - 1} rivals");
        }

        private readonly Collider[] _overlap = new Collider[16];

        /// <summary>Another car (not <paramref name="mine"/>, not a rival) standing on <paramref name="place"/>, or null.</summary>
        private ArcadeCar TakenBy(Transform place, ArcadeCar mine)
        {
            float s = mine.Scale;
            Vector3 half = new Vector3(1.3f, 1f, 2.4f) * s;
            int n = Physics.OverlapBoxNonAlloc(place.position + place.up * half.y, half, _overlap, place.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody body = _overlap[i].attachedRigidbody;
                ArcadeCar other = body != null ? body.GetComponent<ArcadeCar>() : null;
                if (other == null || other == mine || System.Array.IndexOf(rivals, other) >= 0) continue;
                return other;
            }
            return null;
        }

        /// <summary>The car on its place, whole, still, its nitro empty, and found on the road.</summary>
        private void LineUp(Racer racer, Transform place)
        {
            racer.Car.ResetState();
            racer.Car.PlaceAt(place.position, place.rotation);
            racer.Seat(path);
        }

        private IEnumerator CountDown()
        {
            if (_settings.lineUpSeconds > 0f) yield return new WaitForSeconds(_settings.lineUpSeconds);
            for (int n = Mathf.Max(1, _settings.counts); n >= 1; n--)
            {
                RaceField.Show(n);
                Sound(_settings.countClip, _settings.countPitch, _settings.volume);
                yield return new WaitForSeconds(_settings.countSeconds);
            }
            _count = null;
            foreach (var r in _racers) if (r.Car != null) r.Car.ForceBrake = false;
            RaceState.Begin(1, 0);   // the player's clock: the driving HUD's time
            RaceField.Go();
            foreach (var r in _racers) RaceField.Cross(r);   // everyone is over the line together: lap one (the only one) starts
            _phase = Phase.Racing;
            UseRescue(true);
            Sound(_settings.goClip, _settings.goPitch, _settings.volume);
        }

        // ---------- the race ----------

        private void Race()
        {
            RaceState.Tick(Time.deltaTime);
            RaceField.Tick(Time.deltaTime);
            CheckHome();
            RaceField.Refresh();
            if (_phase != Phase.Racing) return;   // the player came home this frame
            int place = _player.Place;
            if (_placeWas > 0 && place < _placeWas) Sound(_settings.passClip, _settings.passPitch, _settings.passVolume);   // moved up a place
            _placeWas = place;
        }

        /// <summary>Every car past the finish is home: the rivals stop there, the player's race is settled.</summary>
        private void CheckHome()
        {
            float finishOdometer = finishAt - path.LineDistance;
            for (int i = 0; i < _racers.Count; i++)
            {
                Racer r = _racers[i];
                if (r.Finished || r.Car == null || r.Odometer < finishOdometer) continue;
                RaceField.Cross(r);   // the second time over a line: its one lap is done
                if (r.IsPlayer) { PlayerHome(); continue; }
                Release(r);
            }
        }

        private void PlayerHome()
        {
            float t = RaceState.TotalTime;
            RaceState.CompleteLap();   // the clock stops; the HUD's own finish shows the results card (a field)
            RaceField.Settle();
            _phase = Phase.Results;
            _closeAt = Time.time + _settings.resultsSeconds;
            if (_seat != null) { _seat.KeepDriverInWreck = false; _seat = null; }
            UseRescue(false);
            int place = Mathf.Max(1, _player.FinishRank);
            bool first = place == 1;
            bool earned = _settings.starForFirst ? first : t <= _settings.targetSeconds;
            bool star = earned && !string.IsNullOrEmpty(starId) && Objectives.AwardStar(starId);
            Sound(first ? _settings.winClip : _settings.loseClip, 1f, _settings.volume);
            string words = first ? string.Format(_settings.winWords, t) : string.Format(_settings.loseWords, StairwayRivalSettings.Ordinal(place), t);
            Toasts.Show(words, first || star ? ToastKind.Got : ToastKind.Tip);
            _needsExit = true;
            Debug.Log($"[StairwayRivals] home {StairwayRivalSettings.Ordinal(place)} of {_racers.Count} in {t:0.00} s{(star ? ", star " + starId : "")}");
        }

        /// <summary>A rival's race is done: nobody at its wheel, braking to a stop where it is.</summary>
        private static void Release(Racer r)
        {
            r.Home = true;
            r.Car.Drive(null);
            r.Car.ForceBrake = true;   // after Drive(null): it stops on the hallway's floor instead of rolling into the wall
            if (r.Driver != null) r.Driver.enabled = false;
        }

        /// <summary>Over, however it ended: nobody is held, the rivals stop where they are, the field is closed.</summary>
        private void End(bool calledOff)
        {
            if (_count != null) { StopCoroutine(_count); _count = null; }
            bool ours = RaceField.Player == _player && _player != null;
            if (calledOff && ours && _phase == Phase.Racing && RaceState.Running) RaceState.Stop();
            foreach (var r in _racers)
            {
                if (r.Car == null) continue;
                if (r.IsPlayer) { if (_phase == Phase.Countdown) r.Car.ForceBrake = false; continue; }
                if (!r.Home) Release(r);
            }
            if (_seat != null) { _seat.KeepDriverInWreck = false; _seat = null; }
            UseRescue(false);
            if (ours) RaceField.Close();
            if (calledOff && (_phase == Phase.Countdown || _phase == Phase.Racing) && !string.IsNullOrEmpty(_settings.abandonWords))
                Toasts.Show(_settings.abandonWords, ToastKind.Tip);
            _phase = Phase.Idle;
            _racers.Clear();
            _player = null;
            _needsExit = true;
        }

        // ---------- after a race ----------

        /// <summary>Idle: a rival left away from its slot goes back to it once the player is well away from both (they never
        /// appear or vanish in front of the player).</summary>
        private void SendHome()
        {
            Vector3 me = Driving.Vehicle != null ? Driving.Vehicle.position : ShoulderCamera.Primary != null ? ShoulderCamera.Primary.transform.position : pole.position;
            float far = _settings.homeDistance * _settings.homeDistance;
            for (int i = 0; i < rivals.Length && i < slots.Length; i++)
            {
                ArcadeCar car = rivals[i];
                if (car == null || slots[i] == null || car.Occupied || car.Parked) continue;
                Vector3 at = car.transform.position;
                if ((at - slots[i].position).sqrMagnitude < 1f) { car.ForceBrake = false; continue; }   // home
                if ((at - me).sqrMagnitude < far || (slots[i].position - me).sqrMagnitude < far) continue;
                car.ResetState();
                car.PlaceAt(slots[i].position, slots[i].rotation);
                car.ForceBrake = false;
            }
        }

        // ---------- helpers ----------

        /// <summary>The rivals pass through <paramref name="car"/> (the player's) and no longer through the one before.</summary>
        private void Ghost(ArcadeCar car)
        {
            if (car == _ghostCar && (car == null || _ghosted.Count > 0)) return;
            foreach (var p in _ghosted)
                if (p != null)
                    foreach (var c in _rivalColliders) if (c != null) Physics.IgnoreCollision(c, p, false);
            _ghosted.Clear();
            _ghostCar = car;
            if (car == null || _settings == null || !_settings.ghostPlayer) return;
            for (int i = 0; i < rivals.Length; i++) if (rivals[i] == car) return;   // he took a rival's car: nothing to pass through
            foreach (var p in car.GetComponentsInChildren<Collider>(true))
            {
                if (p.isTrigger) continue;
                _ghosted.Add(p);
                foreach (var c in _rivalColliders) if (c != null) Physics.IgnoreCollision(c, p, true);
            }
        }

        /// <summary>The spare RaceRescue is switched on for this race only when nothing else is putting cars back.</summary>
        private void UseRescue(bool on)
        {
            if (spareRescue == null) return;
            if (!on) { if (_rescueMine) { spareRescue.enabled = false; _rescueMine = false; } return; }
            foreach (var other in FindObjectsByType<RaceRescue>(FindObjectsSortMode.None))
                if (other != spareRescue && other.isActiveAndEnabled) return;
            spareRescue.enabled = true;
            _rescueMine = true;
        }

        private void Sound(AudioClip clip, float pitch, float volume)
        {
            if (_audio == null) return;
            if (clip == null) clip = _madeChime != null ? _madeChime : (_madeChime = ProceduralClips.Chime());
            _audio.pitch = Mathf.Max(0.05f, pitch);
            _audio.PlayOneShot(clip, volume);
        }
    }
}
