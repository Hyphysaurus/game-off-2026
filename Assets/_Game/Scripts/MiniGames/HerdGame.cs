using System.Linq;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The chicken yard (D-0458), for the toy: E starts the clock; the chickens run from the toy, drive them all through the gate
    /// of the pen. Nothing is taken over. The rules are <see cref="HerdRun"/>. Numbers, words, sounds: Resources/HerdSettings.
    /// Lander: Shift Jam > Mini Games > Land Chicken Yard (D-0458).
    /// </summary>
    public sealed class HerdGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Each faces along its +z and stands on its pivot.")] private Transform[] birds = new Transform[0];

        private static readonly int Vert = Animator.StringToHash("Vert"), State = Animator.StringToHash("State");
        private HerdSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private HerdRun _run;
        private Animator[] _moves;
        private Vector2[] _start;
        private bool[] _scared;

        private bool Playable => _s.on && birds.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = HerdSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _moves = birds.Select(b => b.GetComponentInChildren<Animator>()).ToArray(); _scared = new bool[birds.Length];
            _start = birds.Select(b => new Vector2(b.localPosition.x, b.localPosition.z)).ToArray(); _run = new HerdRun(_s, _start, System.Environment.TickCount);
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _player == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                // whoever is in the pen already starts outside again
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new HerdRun(_s, _run.Birds.Select((b, i) => b.Home ? _start[i] : b.At).ToArray(), System.Environment.TickCount); Words(); }
            }
            if (_player != null && (_player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy)) Close();
            Vector2? toy = null;
            if (_player != null) { Vector3 p = transform.InverseTransformPoint(_player.transform.position); toy = new Vector2(p.x, p.z); if (toy.Value.magnitude > _s.half * 2.4f) { Close(); toy = null; } }
            int came = _run.Tick(Time.deltaTime, toy); Show();
            if (_player == null) return;
            if (came > 0) { _voice.Play(_s.home); Words(); }
            float left = _s.seconds - _run.Time; _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(left)), "{0}");
            if (_run.All) Finish(true, left); else if (left <= 0f) Finish(false, 0f);
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Homes, birds.Length), _s.keys);

        private void Show()
        {
            for (int i = 0; i < birds.Length; i++)
            {
                HerdRun.Bird b = _run.Birds[i]; birds[i].localPosition = new Vector3(b.At.x, birds[i].localPosition.y, b.At.y); float speed = b.Going.magnitude;
                if (speed > 0.15f) birds[i].localRotation = Quaternion.RotateTowards(birds[i].localRotation, Quaternion.LookRotation(new Vector3(b.Going.x, 0f, b.Going.y)), Time.deltaTime * 540f);
                if (_moves[i] != null) { _moves[i].SetFloat(Vert, Mathf.Clamp01(speed / _s.walk), 0.1f, Time.deltaTime); _moves[i].SetFloat(State, Mathf.InverseLerp(_s.walk, _s.run * 0.7f, speed), 0.1f, Time.deltaTime); }
                if (b.Scared && !_scared[i]) _voice.Play(_s.scared); _scared[i] = b.Scared;
            }
        }

        private void Finish(bool won, float left)
        {
            _voice.Play(won ? _s.win : _s.lose); MiniGameScores.Keep("herd", won ? birds.Length * 100 + Mathf.FloorToInt(left) : _run.Homes * 100);
            if (won) Objectives.AwardStar(_s.star);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, Mathf.FloorToInt(left)) : string.Format(_s.late, _run.Homes, birds.Length));
            PlayLog.Tell("chicken yard: " + _run.Homes + " of " + birds.Length + (won ? ", " + Mathf.FloorToInt(left) + " s left" : "")); Close();
        }
        private void Close() { _player = null; _hud.Hide(); }
    }
}
