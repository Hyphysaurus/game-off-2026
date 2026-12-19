using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Bowling (D-0506), at either size: choose a place on the line, bowl when the arrow points right, bend the ball a little while it
    /// rolls. The rules are <see cref="BowlRun"/>. Numbers, words, sounds: Resources/BowlSettings. Lander: Shift Jam > Mini Games > Land
    /// Bowling (D-0506).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BowlGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("On the line in the middle of the lane; z runs to the pins. The pieces below are its children.")] private Transform lane;
        [SerializeField] private Transform ball, arrow;
        [SerializeField, Tooltip("Ten, standing on their pivots.")] private Transform[] pins = new Transform[0];

        private BowlSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private BowlRun _run;
        private Interactor _asked;
        private Vector2 _ballWas;
        private bool _ready, _told;

        private bool Playable => _s.on && pins.Length == BowlRun.Pins && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BowlSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); arrow.gameObject.SetActive(false); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            bool bowl = _ready && (k.Confirm || k.Click); if (!k.ConfirmHeld) _ready = true;   // the press that began the game does not bowl
            BowlRun.Event what = _run.Tick(Time.deltaTime, k.Stick.x, bowl); Show(); if (what == BowlRun.Event.None) return;
            if ((what & BowlRun.Event.Threw) != 0) _voice.At(ball).Play(_s.roll); if ((what & BowlRun.Event.Hit) != 0) _voice.At(ball).Good(_s.hit); if ((what & BowlRun.Event.Ready) == 0) return;
            bool strike = (what & BowlRun.Event.Strike) != 0; if (strike || (what & BowlRun.Event.Spare) != 0) { _voice.Good(_s.good); Toasts.ShowFor(session.User, strike ? _s.strike : _s.spare); } if (_run.Over) Finish(); else Title();
        }

        private void Begin() { _run = new BowlRun(_s); _told = _ready = false; _ballWas = Vector2.zero; Title(); Show(); }
        private void Title() => _hud.Show(string.Format(_s.title, Mathf.Min(_run.Frame + 1, _s.frames), _s.frames, _run.Standing, _run.Points), _s.keys);

        private void Show()
        {
            Vector2 b = _run.BallAt; ball.localPosition = new Vector3(b.x, _run.Gutter && _run.Rolls ? BowlRun.Ball * 0.6f : BowlRun.Ball, b.y); Vector2 d = b - _ballWas; _ballWas = b; if (_run.Rolls && d.sqrMagnitude < 4f) ball.localRotation = Quaternion.AngleAxis(d.magnitude / BowlRun.Ball * Mathf.Rad2Deg, new Vector3(d.y, 0f, -d.x)) * ball.localRotation;
            bool shown = b.y <= BowlRun.Long; if (ball.gameObject.activeSelf != shown) ball.gameObject.SetActive(shown); if (arrow.gameObject.activeSelf == _run.Rolls) arrow.gameObject.SetActive(!_run.Rolls); arrow.localPosition = new Vector3(_run.Line, arrow.localPosition.y, 0f); arrow.localRotation = Quaternion.Euler(0f, _run.Aim, 0f);
            for (int i = 0; i < pins.Length; i++) { if (pins[i].gameObject.activeSelf == _run.Gone[i]) pins[i].gameObject.SetActive(!_run.Gone[i]); Pose(pins[i], _run, i); }
        }
        public static void Pose(Transform pin, BowlRun run, int i)
        {
            float p = run.Down[i] < 0f ? 0f : Mathf.Clamp01(run.Down[i] / 0.3f); pin.localPosition = new Vector3(run.At[i].x, p * BowlRun.Pin, run.At[i].y); pin.localRotation = p > 0f ? Quaternion.AngleAxis(p * p * 90f, new Vector3(run.Falls[i].y, 0f, -run.Falls[i].x)) : Quaternion.identity;
        }

        private void Finish()
        {
            _told = true; arrow.gameObject.SetActive(false); int n = _run.Points; bool won = n >= _s.starPoints; if (won) Objectives.AwardStar(_s.star); _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("bowling", n); _hud.Show(string.Format(won ? _s.won : _s.lost, n, _s.starPoints), _s.againKeys); PlayLog.Tell("bowling: " + n + " points");
        }
        private void Stop()
        {
            _hud.Hide(); if (_run == null) return; _run = new BowlRun(_s); _told = false; if (ball != null && arrow != null) { Show(); arrow.gameObject.SetActive(false); } _run = null;
        }
    }
}
