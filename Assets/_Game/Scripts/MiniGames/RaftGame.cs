using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Raft race on the garden pond (D-0545), at either size: paddle left and right in turn. The rules are <see cref="RaftRun"/>.
    /// Numbers, words, sounds: Resources/RaftSettings. Lander: Shift Jam > Mini Games > Land Raft Race (D-0545).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class RaftGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField, Tooltip("Follows the raft.")] private Transform view;
        [SerializeField, Tooltip("The start of the player's lane on the water; z down the lane.")] private Transform lane;
        [SerializeField] private Transform raft;
        [SerializeField, Tooltip("The player's paddles: left, right.")] private Transform[] paddles = new Transform[0];
        [SerializeField] private Transform[] others = new Transform[0];
        [SerializeField, Tooltip("The camera from the raft, along the lane.")] private Vector3 behind = new Vector3(0f, 6f, -10f);

        private RaftSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private RaftRun _run;
        private Interactor _asked;
        private bool _told;
        private int _was;
        private readonly float[] _swing = new float[2];

        private bool Playable => _s.on && others.Length >= _s.others.Length && (!NetSession.InParty || _s.online);

        private void Awake() { _s = RaftSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0) { Home(); if (session.Begin(who, view, _s.fieldOfView, true)) Begin(); } }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_told) { if (k.Confirm) Begin(); return; }
            int side = k.Stick.x < -0.5f ? -1 : k.Stick.x > 0.5f ? 1 : 0, press = side != _was ? side : 0; _was = side;
            RaftRun.Event what = _run.Tick(Time.deltaTime, press); Show();
            switch (what)
            {
                case RaftRun.Event.Go: _voice.Play(_s.go); break;
                case RaftRun.Event.Left: _swing[0] = 1f; _voice.Wet(paddles[0]).Play(_s.paddle); break;
                case RaftRun.Event.Right: _swing[1] = 1f; _voice.Wet(paddles[1]).Play(_s.paddle); break;
                case RaftRun.Event.Splash: _voice.Wet(raft).Bad(_s.slap); break;
                case RaftRun.Event.Won: case RaftRun.Event.Lost: Finish(what == RaftRun.Event.Won); return;
            }
            Title();
        }

        private void Show()
        {
            float bob = Mathf.Sin(Time.time * 1.7f) * 0.06f; raft.localPosition = new Vector3(_run.At.x, bob, _run.At.y); raft.localRotation = Quaternion.Euler(0f, _run.Heading, Mathf.Sin(Time.time * 1.3f) * 1.5f);
            for (int i = 0; i < others.Length && i < _run.Others.Length; i++) { Vector3 p = others[i].localPosition; others[i].localPosition = new Vector3(p.x, Mathf.Sin(Time.time * 1.6f + i + 1f) * 0.06f, _run.Others[i]); }
            for (int i = 0; i < paddles.Length && i < 2; i++) { _swing[i] = Mathf.MoveTowards(_swing[i], 0f, Time.deltaTime * 3f); paddles[i].localRotation = Quaternion.Euler(Mathf.Sin(_swing[i] * Mathf.PI * 2f) * 35f, 0f, 0f); }
            view.position = Vector3.Lerp(view.position, lane.TransformPoint(new Vector3(_run.At.x * 0.5f, 0f, _run.At.y) + behind), 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
        private void Home()
        {
            raft.localPosition = Vector3.zero; raft.localRotation = Quaternion.identity; view.position = lane.TransformPoint(behind);
            foreach (Transform o in others) { Vector3 p = o.localPosition; o.localPosition = new Vector3(p.x, 0f, 0f); }
            foreach (Transform p in paddles) p.localRotation = Quaternion.identity;
        }
        private void Begin() { Home(); _run = new RaftRun(_s, Random.Range(1, 1 << 30)); _told = false; _was = 0; _swing[0] = _swing[1] = 0f; Title(); }
        private void Title() => _hud.Show(_run.Seconds < 0f ? _s.ready : string.Format(_s.title, Mathf.Max(0f, _s.far - _run.At.y), _run.Place), _s.keys);

        private void Finish(bool won)
        {
            _told = true; _voice.End(won, _s.win, _s.lose); if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("raft", Mathf.Max(0, 1000 - Mathf.RoundToInt(_run.Seconds * 10f))); }
            _hud.Show(won ? string.Format(_s.won, _run.Seconds) : string.Format(_s.lost, _run.Place), _s.againKeys); PlayLog.Tell($"raft race: place {_run.Place}, {_run.Seconds:F1} s");
        }
        private void Stop()
        {
            _hud.Hide(); bool was = _run != null; _run = null; _told = false; if (!was || raft == null || lane == null || view == null) return;
            foreach (Transform o in others) if (o == null) return;
            foreach (Transform p in paddles) if (p == null) return;
            Home();
        }
    }
}
