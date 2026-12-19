using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A pinball table (D-0470), at either size. The table's shape is <see cref="PinTable"/>, the rules and the ball
    /// <see cref="PinRun"/>. Numbers, words, sounds: Resources/PinSettings. Lander: Shift Jam > Mini Games > Land Pinball (D-0470).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PinGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the table's near edge; x across, z up the table.")] private Transform table;
        [SerializeField] private Transform ball;
        [SerializeField, Tooltip("Left, right: the pivot is at their end, they lie along their +x.")] private Transform[] flippers = new Transform[0];
        [SerializeField, Tooltip("In PinTable's order.")] private Transform[] bumpers = new Transform[0], targets = new Transform[0];

        private PinSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private PinRun _run;
        private Interactor _asked;
        private float[] _blink;
        private Vector3[] _big;
        private float _high;
        private int _points = -1, _left;
        private bool _waiting, _wasLeft, _wasRight, _ready;

        private bool Playable => _s.on && flippers.Length == 2 && bumpers.Length == PinTable.Bumpers.Length && targets.Length == PinTable.Targets.Length && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = PinSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _blink = new float[bumpers.Length]; _big = new Vector3[bumpers.Length]; for (int i = 0; i < bumpers.Length; i++) _big[i] = bumpers[i].localScale; _high = ball.localPosition.y;
            _run = new PinRun(_s, 1); if (Playable) Show();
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin();
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_run.Over) { if (k.Confirm) Begin(); return; }
            if (!k.ConfirmHeld) _ready = true; bool both = k.ConfirmHeld && _ready && !_run.Waiting, left = both || k.Stick.x < -0.4f, right = both || k.Stick.x > 0.4f;
            if ((left && !_wasLeft) || (right && !_wasRight)) _voice.Play(_s.flip); _wasLeft = left; _wasRight = right;
            bool shoot = k.Confirm && _run.Waiting; if (shoot) _ready = false;   // the press that shoots does not lift the flippers
            PinRun.Heard what = _run.Tick(Time.deltaTime, left, right, shoot);
            if ((what & PinRun.Heard.Shot) != 0) _voice.Play(_s.shoot);
            if ((what & PinRun.Heard.Bump) != 0) { _voice.At(ball).Play(_s.bump); if (_run.Bumped >= 0) _blink[_run.Bumped] = 1f; }
            if ((what & PinRun.Heard.All) != 0) _voice.Good(_s.done, 0.7f); else if ((what & PinRun.Heard.Target) != 0) _voice.At(ball).Play(_s.hit);
            if ((what & PinRun.Heard.Drained) != 0) _voice.Bad(_s.drain);
            if (_run.Points >= _s.starPoints && _points < _s.starPoints) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
            Title(); Show(); if (_run.Over) Finish();
        }

        private void Begin() { _run = new PinRun(_s, System.Environment.TickCount); _points = -1; _ready = false; Title(); Show(); }
        private void Title()
        {
            if (_points == _run.Points && _left == _run.Left && _waiting == _run.Waiting) return; _points = _run.Points; _left = _run.Left; _waiting = _run.Waiting;
            _hud.Show(string.Format(_s.title, _points, _left), _waiting ? _s.launch : _s.keys);
        }

        private void Show()
        {
            Vector2 p = _run.Ball; Vector3 was = ball.localPosition, now = new Vector3(p.x, _high, p.y), move = now - was; ball.localPosition = now; if (move.sqrMagnitude < 4f) ball.Rotate(table.TransformDirection(new Vector3(move.z, 0f, -move.x)), move.magnitude / PinTable.Ball * Mathf.Rad2Deg, Space.World);
            for (int i = 0; i < 2; i++) flippers[i].localRotation = Quaternion.Euler(0f, i == 0 ? -_run.Angle[i] * Mathf.Rad2Deg : 180f + _run.Angle[i] * Mathf.Rad2Deg, 0f);
            for (int i = 0; i < bumpers.Length; i++) { _blink[i] = Mathf.Max(0f, _blink[i] - Time.deltaTime * 6f); bumpers[i].localScale = _big[i] * (1f + 0.18f * _blink[i]); }
            for (int i = 0; i < targets.Length; i++) if (targets[i].gameObject.activeSelf == _run.Down[i]) targets[i].gameObject.SetActive(!_run.Down[i]);
        }

        private void Finish()
        {
            MiniGameScores.Keep("pinball", _run.Points); _voice.Good(_s.done);
            _hud.Show(Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Points, MiniGameScores.Best("pinball")) : string.Format(_s.starHint, _run.Points, _s.starPoints), _s.againKeys); PlayLog.Tell("pinball: " + _run.Points);
        }
        private void Stop() { _hud.Hide(); if (_run == null) return; if (_run.Points > 0) MiniGameScores.Keep("pinball", _run.Points); _run = new PinRun(_s, 1); if (ball != null && Playable) Show(); }
    }
}
