using System.Text;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The odd ball (D-0495), at either size: one of nine weighs more or less than the rest; two weighings, then point at it. The rules
    /// are <see cref="WeighRun"/>. Numbers, words, sounds: Resources/WeighSettings. Lander: Shift Jam > Mini Games > Land Odd Ball
    /// (D-0495).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class WeighGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField] private Transform[] balls = new Transform[0];
        [SerializeField, Tooltip("It turns about its middle; the pans hang from its ends.")] private Transform beam;
        [SerializeField] private Transform left, right;
        [SerializeField, Tooltip("Over the ball that is chosen.")] private Transform pointer;
        [SerializeField] private float tips = 11f, apart = 1.15f;
        [SerializeField, Tooltip("A ball's middle over the dish it lies in.")] private float rests = 0.52f;

        private WeighSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly StringBuilder _seen = new StringBuilder();
        private WeighRun _run;
        private Interactor _asked;
        private Vector3[] _row;
        private Vector3 _leftHome, _rightHome;
        private float _angle, _wanted;
        private int _ball;
        private bool _told;

        private bool Playable => _s.on && balls.Length == WeighRun.Balls && (!NetSession.InParty || _s.online);

        private void Awake() { _s = WeighSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(pointer); _row = new Vector3[balls.Length]; for (int i = 0; i < balls.Length; i++) _row[i] = balls[i].localPosition; _leftHome = left.localPosition; _rightHome = right.localPosition; pointer.gameObject.SetActive(false); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            if (_run == null) return;
            Show(); if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Tick(Time.deltaTime)) { if (_run.Over) { Finish(); return; } _seen.Clear(); _wanted = 0f; Title(); } if (_run.Now == WeighRun.Phase.Tell) return;
            if (k.Step.x != 0) _ball = (_ball + k.Step.x + balls.Length) % balls.Length;
            if (_run.Now == WeighRun.Phase.Weigh)
            {
                if (k.Confirm && _run.Move(_ball)) { _wanted = 0f; _voice.At(balls[_ball]).Play(_s.put); }
                else if (k.Alt && _run.CanWeigh) { string l = Names(-1), r = Names(1); int down = _run.Weigh(); _wanted = -down * tips; _seen.AppendFormat(down < 0 ? _s.leftDown : down > 0 ? _s.rightDown : _s.level, l, r); _voice.At(beam).Play(_s.weigh); Title(); }
            }
            else if (k.Confirm) { _run.Point(_ball); _voice.At(balls[_ball]).Judge(_run.Right, _s.good, _s.bad); _hud.Show(string.Format(_run.Right ? _s.right : _s.wrong, _run.Odd + 1), ""); }
        }

        private string Names(int side) { var b = new StringBuilder(); for (int i = 0; i < _run.Where.Length; i++) if (_run.Where[i] == side) b.Append(i + 1); return b.ToString(); }

        private void Begin() { _run = new WeighRun(_s, System.Environment.TickCount); _told = false; _ball = 0; _seen.Clear(); _wanted = 0f; Title(); }
        private void Title() => _hud.Show(string.Format(_run.Heavy ? _s.heavier : _s.lighter, _run.Found + 1, _s.sets, _seen), _run.Now == WeighRun.Phase.Point ? _s.pointKeys : _s.weighKeys);

        /// <summary>The beam, the pans under its ends, and every ball on its way to where it belongs.</summary>
        private void Show()
        {
            float dt = Time.deltaTime; _angle = Mathf.Lerp(_angle, _wanted, 1f - Mathf.Exp(-5f * dt)); beam.localRotation = Quaternion.Euler(0f, 0f, _angle); float drop = Mathf.Sin(_angle * Mathf.Deg2Rad); left.localPosition = _leftHome + Vector3.up * (_leftHome.x * drop); right.localPosition = _rightHome + Vector3.up * (_rightHome.x * drop);
            int l = 0, r = 0; bool tells = _run.Now == WeighRun.Phase.Tell; for (int i = 0; i < balls.Length; i++)
            {
                int w = _run.Where[i]; Vector3 to = _row[i]; if (w != 0) { int n = w < 0 ? l++ : r++; to = (w < 0 ? left : right).localPosition + new Vector3((n % 2 - 0.5f) * apart, rests, (n / 2 - 0.5f) * apart); } if (tells && i == _run.Odd) to += Vector3.up * 1.6f;
                balls[i].localPosition = Vector3.Lerp(balls[i].localPosition, to, 1f - Mathf.Exp(-12f * dt));
            }
            bool points = session.Active && !_told && !tells; if (pointer.gameObject.activeSelf != points) pointer.gameObject.SetActive(points); if (points) pointer.localPosition = balls[_ball].localPosition + Vector3.up * 1.15f;
        }

        private void Finish()
        {
            _told = true; bool won = _run.Now == WeighRun.Phase.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("weigh", _run.Found);
            _hud.Show(won ? string.Format(_s.won, _run.Found) : string.Format(_s.lost, _run.Found, _s.sets), _s.againKeys); PlayLog.Tell("odd ball: " + _run.Found + " found");
        }
        /// <summary>Everything back in its place.</summary>
        private void Stop()
        {
            _hud.Hide(); _told = false; _run = null; _angle = _wanted = 0f; if (_row == null) return; if (pointer != null) pointer.gameObject.SetActive(false); if (beam != null) beam.localRotation = Quaternion.identity; if (left != null) left.localPosition = _leftHome; if (right != null) right.localPosition = _rightHome; for (int i = 0; i < balls.Length; i++) if (balls[i] != null) balls[i].localPosition = _row[i];
        }
    }
}
