using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Throwing balls at a stack of cans (D-0464), at either size: aim, hold for strength, let go. The rules are
    /// <see cref="TinsRun"/>; the falling cans here are only for the eye. Numbers, words, sounds: Resources/TinsSettings.
    /// Lander: Shift Jam > Mini Games > Land Can Throw (D-0464).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TinsGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The table top under the middle of the stack; balls fly along its +z.")] private Transform stack;
        [SerializeField, Tooltip("In the order of TinsRun.Spots.")] private Transform[] cans = new Transform[0];
        [SerializeField] private Transform[] balls = new Transform[0];
        [SerializeField] private Transform mark;
        [SerializeField, Tooltip("Its y is the strength.")] private Transform gauge;
        [SerializeField] private float gaugeTall = 6f;

        private TinsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked;
        private TinsRun _run;
        private Vector3[] _home, _rest, _speed;
        private Quaternion[] _turn;
        private float[] _falls;

        private bool Playable => _s.on && cans.Length == _s.lowest * (_s.lowest + 1) / 2 && balls.Length >= _s.balls && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = TinsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); int n = cans.Length; _home = new Vector3[n]; _turn = new Quaternion[n]; _speed = new Vector3[n]; _falls = new float[n]; _rest = new Vector3[balls.Length];
            for (int i = 0; i < n; i++) { _home[i] = cans[i].position; _turn[i] = cans[i].rotation; }
            for (int i = 0; i < balls.Length; i++) _rest[i] = balls[i].position; Aiming(false);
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
            Fall(); if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Over) { if (k.Confirm) Begin(); return; }
            int what = _run.Tick(Time.deltaTime, k.Stick, k.ConfirmHeld);
            if (what == 1) { _voice.Play(_s.thrown); Title(); } else if (what == 2) Landed();
            Show();
        }
        private void Begin() { Tidy(); _run = new TinsRun(_s, System.Environment.TickCount); Title(); Show(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Standing, _s.balls - _run.Thrown), _run.Over ? _s.againKeys : _s.keys);

        private void Landed()
        {
            foreach (int i in _run.Fell) { float side = stack.InverseTransformPoint(cans[i].position).x - _run.Target.x; _falls[i] = 0.01f; _speed[i] = stack.TransformDirection(new Vector3(side * 3f + Random.Range(-1f, 1f), Random.Range(3f, 7f), Random.Range(7f, 13f))); }
            if (_run.Fell.Count > 0) _voice.At(cans[_run.Fell[0]]).Good(_s.hit); else _voice.Bad(_s.missed); Title(); if (!_run.Over) return;
            int left = _s.balls - _run.Thrown; if (_run.Won) Objectives.AwardStar(_s.star); _voice.End(_run.Won, _s.win, _s.lose); MiniGameScores.Keep("cans", cans.Length - _run.Standing + left);
            PlayLog.Tell("can throw: " + _run.Standing + " cans left, " + left + " balls left"); if (session.User != null) Toasts.ShowFor(session.User, _run.Won ? string.Format(_s.won, left) : string.Format(_s.lost, _run.Standing));
        }

        private void Show()
        {
            Aiming(!_run.Flying && !_run.Over); mark.position = stack.TransformPoint(new Vector3(_run.Aim.x, _run.Aim.y, -_s.can.x * 0.5f - 0.3f)); Vector3 g = gauge.localScale; g.y = Mathf.Max(0.01f, _run.Strength) * gaugeTall; gauge.localScale = g;
            if (_run.Thrown == 0) return; Transform ball = balls[_run.Thrown - 1]; float way = _run.Way;
            Vector3 from = view.position + view.forward * 4f - view.up * 1.8f, to = stack.TransformPoint(new Vector3(_run.Target.x, Mathf.Max(_s.ball, _run.Target.y), -_s.can.x * 0.5f));
            ball.position = Vector3.Lerp(from, to, way) + Vector3.up * (Mathf.Sin(way * Mathf.PI) * 1.5f); if (way >= 1f) ball.gameObject.SetActive(false);
        }
        private void Aiming(bool yes) { if (mark.gameObject.activeSelf != yes) mark.gameObject.SetActive(yes); if (gauge.parent.gameObject.activeSelf != yes) gauge.parent.gameObject.SetActive(yes); }

        /// <summary>The cans that were brought down fly off and are put away.</summary>
        private void Fall()
        {
            for (int i = 0; i < cans.Length; i++)
            {
                if (_falls[i] <= 0f) continue; float dt = Time.deltaTime; _falls[i] += dt; _speed[i] += Vector3.down * (25f * dt); cans[i].position += _speed[i] * dt; cans[i].Rotate(stack.right, 420f * dt, Space.World);
                if (_falls[i] > 1.2f) { _falls[i] = 0f; cans[i].gameObject.SetActive(false); }
            }
        }
        private void Tidy()
        {
            for (int i = 0; i < cans.Length; i++) if (cans[i] != null) { _falls[i] = 0f; cans[i].SetPositionAndRotation(_home[i], _turn[i]); cans[i].gameObject.SetActive(true); }
            for (int i = 0; i < balls.Length; i++) if (balls[i] != null) { balls[i].position = _rest[i]; balls[i].gameObject.SetActive(true); }
        }
        private void Stop() { _hud.Hide(); if (_run == null) return; _run = null; Tidy(); if (mark != null && gauge != null) Aiming(false); }
    }
}
