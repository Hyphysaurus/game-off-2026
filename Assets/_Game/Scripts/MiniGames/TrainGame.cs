using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy train downstairs (D-0426): E by the engine, at either size, drives it for a timed run. Stop at the yellow mark:
    /// the block aboard goes off, the next comes on, the mark moves to the other station. Too fast in a bend it tips over. The
    /// rules are <see cref="TrainRun"/>; this shows them. Numbers, words, sounds: Resources/TrainSettings.
    /// Lander: Shift Jam > Mini Games > Land Train (D-0426).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TrainGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField, Tooltip("Where the track starts; its back is the way the train goes.")] private Transform rails;
        [SerializeField] private RailOval track;
        [SerializeField, Tooltip("How far round the track the two stops are.")] private float firstStop, secondStop;
        [SerializeField, Tooltip("The engine, then the wagons.")] private Transform[] cars = new Transform[0];
        [SerializeField, Tooltip("From one car's middle to the next.")] private float spacing = 8.4f;
        [SerializeField, Tooltip("The block that rides along.")] private Transform cargo;
        [SerializeField, Tooltip("Where the block rides, on the first wagon.")] private Vector3 cargoSeat = new Vector3(0f, 3.8f, 0f);
        [SerializeField, Tooltip("Where blocks wait, at the first and the second station.")] private Transform firstPlatform, secondPlatform;
        [SerializeField, Tooltip("The yellow stop mark.")] private Transform mark;
        [SerializeField] private Transform view;

        private TrainSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TrainRun _run;
        private Interactor _asked;
        private AudioSource _roll;
        private Collider[] _solid;
        private bool _finished;
        private float _tip;

        private bool Playable => _s.on && cars.Length > 1 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = TrainSettings.Load();
            _voice = new MiniGameVoice(gameObject, 0f);
            var solid = new System.Collections.Generic.List<Collider>();
            foreach (Transform c in cars) solid.AddRange(c.GetComponentsInChildren<Collider>());
            _solid = solid.ToArray();
            Park();
        }

        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { Frame(firstStop, out Vector3 p, out Quaternion q); view.SetPositionAndRotation(p, q); if (session.Begin(who, view, _s.fieldOfView, false)) NewRun(); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_finished) { if (k.Confirm) NewRun(); return; }
            _run.Tick(Time.deltaTime, k.Stick.y);
            _hud.Seconds(Mathf.CeilToInt(_run.Left), "{0}");
            Pose(_run.S);
            Look();
            Rolling(_run.Speed);
            if (_run.Over) Finish();
        }

        private void NewRun()
        {
            _finished = false;
            _run = new TrainRun(_s, track, firstStop, secondStop);
            _run.Loaded += OnLoaded; _run.WentOver += OnOver;
            foreach (Collider c in _solid) c.enabled = false;   // the driver's body stands beside it; the running train pushes nothing
            Park();
            Seat();
            MoveMark();
            _voice.Play(_s.whistle);
            Title();
        }

        private void Title() => _hud.Show(string.Format(_s.title, _run.Delivered), _s.keys);

        private void OnLoaded()
        {
            _voice.At(cargo).Good(_s.load); _voice.Play(_s.whistle, 0.7f);
            if (_run.Delivered >= _s.starDeliveries) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
            Transform platform = _run.Next == 0 ? secondPlatform : firstPlatform;   // the one it stands at now
            // off onto the platform, and the next one on
            cargo.DOKill();
            cargo.SetParent(rails, true);
            DOTween.Sequence().SetTarget(cargo).SetLink(cargo.gameObject)
                .Append(cargo.DOJump(platform.position, 3f, 1, 0.3f)).AppendInterval(0.1f)
                .AppendCallback(() => cargo.SetParent(cars[1], true)).Append(cargo.DOLocalJump(cargoSeat, 3f, 1, 0.3f));
            MoveMark();
            Title();
        }

        private void OnOver() { _voice.Bad(_s.crash); if (session.User != null) Toasts.ShowFor(session.User, _s.tipped, ToastKind.Warning); }

        private void Seat() { cargo.DOKill(); cargo.gameObject.SetActive(true); cargo.SetParent(cars[1], false); cargo.localPosition = cargoSeat; cargo.localRotation = Quaternion.identity; }

        private void MoveMark()
        {
            track.At(_run.Mark(_run.Next), out Vector3 at, out Vector3 ahead, out _);
            mark.gameObject.SetActive(true);
            mark.SetPositionAndRotation(rails.TransformPoint(at), rails.rotation * Quaternion.LookRotation(ahead));
        }

        /// <summary>Puts every car on the rails, the engine's middle at s.</summary>
        public void Pose(float s)
        {
            _tip = Mathf.MoveTowards(_tip, _run != null && _run.Tipped ? 78f : _run != null ? _run.Lean * 12f : 0f, (Application.isPlaying ? Time.deltaTime : 1f) * 240f);
            for (int i = 0; i < cars.Length; i++)
            {
                track.At(s - i * spacing, out Vector3 at, out Vector3 ahead, out _);
                // it leans to the outside of the bend, which is always the right
                cars[i].SetPositionAndRotation(rails.TransformPoint(at), rails.rotation * Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, 0f, -_tip * (i == 0 ? 1f : 0.8f)));
            }
        }

        private void Frame(float s, out Vector3 eye, out Quaternion turn)
        {
            track.At(s, out Vector3 at, out Vector3 ahead, out _);
            Vector3 p = rails.TransformPoint(at), f = rails.TransformDirection(ahead);
            eye = p - f * _s.behind + Vector3.up * _s.above;
            turn = Quaternion.LookRotation(p + f * 10f + Vector3.up * 2f - eye);
        }

        private void Look()
        {
            Frame(_run.S, out Vector3 eye, out Quaternion turn);
            float t = 1f - Mathf.Exp(-5f * Time.deltaTime);
            view.SetPositionAndRotation(Vector3.Lerp(view.position, eye, t), Quaternion.Slerp(view.rotation, turn, t));
            session.Follow(view.position, view.rotation, _s.fieldOfView);
        }

        private void Rolling(float speed)
        {
            if (_s.rolling.clip == null) return;
            if (_roll == null) { _roll = gameObject.AddComponent<AudioSource>(); _roll.playOnAwake = false; _roll.loop = true; _roll.spatialBlend = 0f; _roll.clip = _s.rolling.clip; }
            float how = Mathf.Clamp01(speed / _s.topSpeed);
            _roll.volume = _s.rolling.volume * Mathf.Sqrt(how); _roll.pitch = 0.7f + how * 0.7f;
            if (how > 0.01f && !_roll.isPlaying) _roll.Play(); else if (how <= 0.01f && _roll.isPlaying) _roll.Stop();
        }

        private void Finish()
        {
            _finished = true; Rolling(0f);
            _voice.Good(_s.done);
            MiniGameScores.Keep("train", _run.Delivered);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Delivered, MiniGameScores.Best("train")) : string.Format(_s.starHint, _run.Delivered, _s.starDeliveries);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.againTitle, _run.Delivered), _s.againKeys);
            PlayLog.Tell("train: a run of " + _run.Delivered + ", tipped " + _run.Tips);
        }

        private void Park() { _tip = 0f; if (cars.Length > 1) { Pose(firstStop); Seat(); } if (!session.Active) mark.gameObject.SetActive(false); }

        private void Stop()
        {
            _hud.Hide();
            if (_s == null || cars.Length < 2 || cars[0] == null) return;
            Rolling(0f);
            _run = null;
            Park();
            foreach (Collider c in _solid) if (c != null) c.enabled = true;
        }
    }
}
