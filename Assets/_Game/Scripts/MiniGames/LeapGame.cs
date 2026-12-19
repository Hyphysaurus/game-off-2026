using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Balloon bounce (D-0530), for the toy: on the trampoline every bounce goes higher; steer into the balloons. The rules are
    /// <see cref="LeapRun"/>. Numbers, words, sounds: Resources/LeapSettings. Lander: Shift Jam > Mini Games > Land Balloon Bounce
    /// (D-0530).
    /// </summary>
    public sealed class LeapGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The mat's middle, on it.")] private Transform mat;
        [SerializeField, Tooltip("The trampoline's looks; they give a little under the toy.")] private Transform looks;
        [SerializeField] private Transform[] balloons = new Transform[0];
        [SerializeField] private Transform spike;

        private LeapSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private LeapRun _run;
        private Interactor _asked, _player;
        private PlayerMotor _motor;
        private Respawn _respawn;
        private Vector3 _home;
        private float _dip, _next;

        private bool Playable => _s.on && _s.balloons > 0 && balloons.Length == LeapRun.Out && (!NetSession.InParty || _s.online);

        private void Awake() { _s = LeapSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = looks.localPosition; Hang(new LeapRun(_s, 2), true); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; _motor = motor; who.TryGetComponent(out _respawn); MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new LeapRun(_s, System.Environment.TickCount); Back(); Hang(_run, true); Title(); } }
            _dip = Mathf.MoveTowards(_dip, 0f, 1.6f * Time.deltaTime); looks.localPosition = _home + Vector3.down * _dip; if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = mat.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > 25f || p.y > 30f || p.y < -12f) { Close(); return; }
            if (_motor.Grounded && Time.time > _next)
            {
                _next = Time.time + 0.12f; if (new Vector2(p.x, p.z).magnitude > LeapRun.Round + 0.5f || p.y < -0.6f) { _run.Low(); Back(); }
                else { if (_respawn != null) _respawn.SoftLandingOnce(); float high = _run.Bounce(); _motor.Launch(high); _dip = 0.28f; _voice.Play(_s.bounce, 1f, 0.8f + high * 0.04f); }
            }
            LeapRun.Event what = _run.Tick(Time.deltaTime, p); Hang(_run, false); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)), "{0}");
            switch (what)
            {
                case LeapRun.Event.Pop: _voice.At(balloons[_run.Last]).Good(_s.pop, 1f, 1f + 0.02f * _run.Popped); balloons[_run.Last].localScale = Vector3.zero; Title(); break;
                case LeapRun.Event.Spike: _voice.Bad(_s.spike); _motor.Knock((p - _run.Spike).normalized * 5f); break;
                case LeapRun.Event.Won: case LeapRun.Event.Lost: Finish(); break;
            }
        }

        private void Back() { _motor.Warp(mat.TransformPoint(Vector3.up * 0.3f), mat.rotation); _next = Time.time + 0.05f; }
        /// <summary>A popped balloon grows again where it hangs now.</summary>
        private void Hang(LeapRun r, bool atOnce)
        {
            for (int i = 0; i < balloons.Length; i++) { balloons[i].localPosition = r.At[i] + Vector3.up * (Mathf.Sin(Time.time * 1.7f + i * 2f) * 0.12f); balloons[i].localScale = atOnce ? Vector3.one : Vector3.MoveTowards(balloons[i].localScale, Vector3.one, 4f * Time.deltaTime); }
            spike.localPosition = r.Spike; spike.Rotate(0f, 120f * Time.deltaTime, 70f * Time.deltaTime, Space.Self);
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Popped, _s.balloons), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("bounce", _run.Popped * 100 + left); Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Popped, left) : string.Format(_s.lost, _run.Popped, _s.balloons)); PlayLog.Tell("balloon bounce: " + _run.Popped + " balloons, " + left + " s left"); Close();
        }
        private void Close() { if (_run != null && _respawn != null) _respawn.SoftLandingOnce(); _run = null; _player = null; _motor = null; _respawn = null; _hud.Hide(); }
    }
}
