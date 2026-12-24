using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Shuffleboard against the computer (D-0475), at either size: aim, hold for strength, let go. Four discs each, in turn. The rules
    /// are <see cref="ShuffleRun"/>. Numbers, words, sounds: Resources/ShuffleSettings. Lander: Shift Jam > Mini Games > Land
    /// Shuffleboard (D-0475).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class ShuffleGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Where discs are slid from, on top of the lane; its +z runs along it.")] private Transform lane;
        [SerializeField, Tooltip("Yours and the computer's in turn; where they stand is where they wait.")] private Transform[] discs = new Transform[0];
        [SerializeField, Tooltip("Along its +z.")] private Transform arrow;
        [SerializeField, Tooltip("Its y is the strength.")] private Transform gauge;
        [SerializeField] private float gaugeTall = 5f;

        private ShuffleSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private ShuffleRun _run;
        private Interactor _asked;
        private Vector3[] _home;
        private bool _told, _yours, _ready;

        private bool Playable => _s.on && discs.Length == _s.each * 2 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = ShuffleSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = new Vector3[discs.Length]; for (int i = 0; i < discs.Length; i++) _home[i] = discs[i].localPosition; Aiming(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { Begin(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, string.Format(_s.how, _s.ringPoints[0], _s.ringPoints[1], _s.ringPoints[2])); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_told) { if (k.Confirm) Begin(); return; }
            if (!k.ConfirmHeld) _ready = true;   // the press that began the game does not slide a disc
            ShuffleRun.Event what = _run.Tick(Time.deltaTime, k.Stick.x, k.ConfirmHeld && _ready); Show();
            if ((what & ShuffleRun.Event.Slid) != 0) _voice.At(discs[Mathf.Clamp(_run.Thrown - 1, 0, discs.Length - 1)]).Play(_s.slid); if ((what & ShuffleRun.Event.Knock) != 0) _voice.Play(_s.knock);
            if (what != ShuffleRun.Event.None || _yours != _run.Yours) Title(); if (_run.Over) Finish();
        }

        private void Begin() { _run = new ShuffleRun(_s, System.Environment.TickCount); _told = _ready = false; for (int i = 0; i < discs.Length; i++) { discs[i].gameObject.SetActive(true); discs[i].localPosition = _home[i]; } Title(); Show(); }
        private void Title() { _yours = _run.Yours; _hud.Show(string.Format(_s.title, _run.Points(0), _run.Points(1), _s.each - (_run.Thrown + 1) / 2), _run.Over ? _s.againKeys : _run.Thrown % 2 == (_run.Moving ? 1 : 0) ? _s.keys : _s.waitKeys); }

        private void Show()
        {
            for (int i = 0; i < _run.Thrown; i++) { if (discs[i].gameObject.activeSelf != _run.On[i]) discs[i].gameObject.SetActive(_run.On[i]); discs[i].localPosition = new Vector3(_run.At[i].x, 0f, _run.At[i].y); }
            if (!_run.Moving && _run.Thrown < discs.Length) discs[_run.Thrown].localPosition = Vector3.zero;   // the next one is put on the line
            Aiming(_run.Yours); if (!_run.Yours) return; arrow.localRotation = Quaternion.Euler(0f, _run.Aim, 0f); Vector3 g = gauge.localScale; g.y = Mathf.Max(0.01f, _run.Strength) * gaugeTall; gauge.localScale = g;
        }
        private void Aiming(bool yes) { if (arrow.gameObject.activeSelf != yes) arrow.gameObject.SetActive(yes); if (gauge.parent.gameObject.activeSelf != yes) gauge.parent.gameObject.SetActive(yes); }

        private void Finish()
        {
            _told = true; int you = _run.Points(0), it = _run.Points(1); bool won = you > it; if (won && you >= _s.starPoints) Objectives.AwardStar(_s.star); _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("shuffleboard", you); Aiming(false); Title();
            if (session.User != null) Toasts.ShowFor(session.User, string.Format(won ? (Objectives.HasStar(_s.star) ? _s.won : _s.starHint) : you == it ? _s.drawn : _s.lost, you, it, _s.starPoints)); PlayLog.Tell("shuffleboard: " + you + " to " + it);
        }
        private void Stop()
        {
            _hud.Hide(); if (_run == null) return; _run = null; _told = false; if (arrow != null && gauge != null) Aiming(false);
            for (int i = 0; i < discs.Length; i++) if (discs[i] != null) { discs[i].gameObject.SetActive(true); discs[i].localPosition = _home[i]; }
        }
    }
}
