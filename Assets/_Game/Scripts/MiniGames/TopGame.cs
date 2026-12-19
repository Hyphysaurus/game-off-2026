using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Spinning tops (D-0443), at either size: push the computer's top off the tray before it pushes yours. The rules are
    /// <see cref="TopRun"/>. Numbers, words, sounds: Resources/TopSettings.
    /// Lander: Shift Jam > Mini Games > Land Tops (D-0443).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TopGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The player's, then the computer's; the pivot is the tip.")] private Transform[] tops = new Transform[0];
        [SerializeField, Tooltip("The middle of the tray's surface.")] private Transform middle;

        private TopSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TopRun _run;
        private Interactor _asked;
        private Vector3[] _home; private Quaternion[] _homeTurn;
        private readonly float[] _turned = new float[2], _fallen = new float[2];
        private bool _told;
        private float _knockAt;

        private bool Playable => _s.on && tops.Length == 2 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = TopSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f);
            _home = new Vector3[tops.Length]; _homeTurn = new Quaternion[tops.Length];
            for (int i = 0; i < tops.Length; i++) { _home[i] = tops[i].position; _homeTurn[i] = tops[i].rotation; }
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
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Over) { Pose(); if (k.Confirm) Begin(); return; }
            _run.Tick(Time.deltaTime, k.Stick, k.Confirm);
            if (_run.Dashed) _voice.Play(_s.dashed);
            if (_run.Knock > 2f && Time.time > _knockAt) { _knockAt = Time.time + 0.08f; _voice.Play(_s.knock, Mathf.Clamp01(_run.Knock / 25f)); }
            if (_run.RoundTo >= 0) { _voice.Play(_run.RoundTo == 0 ? _s.mine : _s.its); Title(); }
            Pose();
            if (_run.Over && !_told) Finish();
        }

        private void Begin() { _run = new TopRun(_s, System.Environment.TickCount); _told = false; _fallen[0] = _fallen[1] = 0f; Title(); Pose(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Won(0), _run.Won(1)), _s.keys);

        private void Pose()
        {
            for (int i = 0; i < 2; i++)
            {
                TopRun.Top t = _run.Tops[i];
                _fallen[i] = t.Out ? Mathf.MoveTowards(_fallen[i], 1f, Time.deltaTime * 3f) : 0f;
                _turned[i] = Mathf.Repeat(_turned[i] + (t.Out ? 300f : 500f + 900f * Mathf.Clamp01(t.Spin)) * Time.deltaTime, 360f);
                // it leans into its way, and wobbles more the less it spins
                float weak = 1f - Mathf.Clamp01(t.Spin), wobble = Time.time * 9f + i * 2f;
                Vector3 way = new Vector3(t.Speed.x, 0f, t.Speed.y), lean = way * 0.6f + new Vector3(Mathf.Cos(wobble), 0f, Mathf.Sin(wobble)) * (2f + 20f * weak * weak);
                if (t.Out && way.sqrMagnitude > 0.01f) lean = Vector3.Lerp(lean, way.normalized * 80f, _fallen[i]);
                Quaternion tilt = Quaternion.AngleAxis(Mathf.Min(80f, lean.magnitude), Vector3.Cross(Vector3.up, lean).normalized);
                tops[i].SetPositionAndRotation(middle.position + new Vector3(t.At.x, 0f, t.At.y) + Vector3.up * (t.Out ? (_s.size * 0.8f - 0.9f) * _fallen[i] : 0f), tilt * Quaternion.Euler(0f, _turned[i], 0f));
            }
        }

        private void Finish()
        {
            _told = true; bool won = _run.Won(0) >= _s.rounds;
            if (won) Objectives.AwardStar(_s.star);
            _voice.Play(won ? _s.win : _s.lose);
            _hud.Show(string.Format(won ? _s.won : _s.lost, _run.Won(0), _run.Won(1)), _s.againKeys);
            PlayLog.Tell("spinning tops: " + _run.Won(0) + " to " + _run.Won(1));
        }

        private void Stop()
        {
            _hud.Hide(); _run = null;
            if (_home != null) for (int i = 0; i < tops.Length; i++) if (tops[i] != null) tops[i].SetPositionAndRotation(_home[i], _homeTurn[i]);
        }
    }
}
