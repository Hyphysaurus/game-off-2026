using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The cup shuffle (D-0441), at either size: a ball goes under one of three paper cups, they change places, find it. The
    /// rules are <see cref="CupRun"/>. Numbers, words, sounds: Resources/CupSettings.
    /// Lander: Shift Jam > Mini Games > Land Cups (D-0441).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class CupGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("In their places, left to right.")] private Transform[] cups = new Transform[0];
        [SerializeField] private Transform ball;
        [SerializeField] private Transform mark;

        private CupSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private CupRun _run;
        private CupRun.Phase _was;
        private Interactor _asked;
        private Vector3[] _home;
        private Vector3 _ballHome;
        private int _at = 1;

        private bool Playable => _s.on && cups.Length == CupRun.Cups && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = CupSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(mark);
            _home = new Vector3[cups.Length]; for (int i = 0; i < cups.Length; i++) _home[i] = cups[i].localPosition;
            _ballHome = ball.localPosition; Tidy();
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin();
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Now == CupRun.Phase.Over) { if (k.Confirm) Begin(); return; }

            if (_run.Tick(Time.deltaTime)) _voice.Play(_s.slide, 1f, 1f + 0.04f * (_run.Right + _run.Wrong));
            if (_run.Now == CupRun.Phase.Pick)
            {
                _at = Mathf.Clamp(_at + k.Step.x, 0, CupRun.Cups - 1);
                if (k.HasPointer && (k.PointerMoved || k.Click)) _at = Pointed(k.Pointer);
                if ((k.Confirm || k.Click) && _run.Pick(_at))
                {
                    _voice.At(cups[_at]).Judge(_run.WasRight, _s.right, _s.wrong);
                    if (_run.Right >= _s.starRounds) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
                }
            }
            if (_run.Now != _was) { _was = _run.Now; Phase(); }
            Show();
        }

        private void Begin() { _run = new CupRun(_s, System.Environment.TickCount); _was = _run.Now; Phase(); Show(); }

        private void Phase()
        {
            mark.gameObject.SetActive(_run.Now == CupRun.Phase.Pick);
            if (_run.Now == CupRun.Phase.Over) { Finish(); return; }
            if (_run.Now == CupRun.Phase.Show || _run.Now == CupRun.Phase.Reveal) _voice.Play(_s.raise);
            _hud.Show(string.Format(_s.title, _run.Right, _run.Wrong, _s.wrongs), _run.Now == CupRun.Phase.Pick ? _s.pick : _s.watch);
        }

        private int Pointed(Vector2 pixels)
        {
            int best = _at; float near = float.MaxValue;
            for (int i = 0; i < cups.Length; i++)
            {
                float d = Mathf.Abs(session.View.WorldToScreenPoint(cups[0].parent.TransformPoint(_home[i])).x - pixels.x);
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        private void Show()
        {
            for (int i = 0; i < cups.Length; i++)
            {
                Vector2 p = _run.Spot(i);
                cups[i].localPosition = Vector3.LerpUnclamped(_home[0], _home[2], p.x * 0.5f) + Vector3.back * (p.y * _s.around) + Vector3.up * (_run.Lift(i) * _s.lift);
            }
            // under its cup the ball is not drawn at all: nothing to peek at
            bool seen = _run.Lift(_run.Ball) > 0.02f;
            if (ball.gameObject.activeSelf != seen) ball.gameObject.SetActive(seen);
            Vector2 b = _run.Spot(_run.Ball);
            ball.localPosition = new Vector3(Mathf.LerpUnclamped(_home[0].x, _home[2].x, b.x * 0.5f), _ballHome.y, _home[0].z);
            mark.localPosition = new Vector3(_home[_at].x, mark.localPosition.y, _home[_at].z);
        }

        private void Finish()
        {
            _voice.Good(_s.done);
            MiniGameScores.Keep("cups", _run.Right);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Right, MiniGameScores.Best("cups")) : string.Format(_s.starHint, _run.Right, _s.starRounds);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.title, _run.Right, _run.Wrong, _s.wrongs), _s.againKeys);
            PlayLog.Tell("cups: " + _run.Right + " right");
        }

        private void Tidy()
        {
            for (int i = 0; i < cups.Length; i++) if (cups[i] != null) cups[i].localPosition = _home[i];
            if (ball != null) { ball.localPosition = _ballHome; ball.gameObject.SetActive(true); }
            if (mark != null) mark.gameObject.SetActive(false);
        }
        private void Stop() { if (_run != null && _run.Right > 0) MiniGameScores.Keep("cups", _run.Right); _hud.Hide(); _run = null; Tidy(); }
    }
}
