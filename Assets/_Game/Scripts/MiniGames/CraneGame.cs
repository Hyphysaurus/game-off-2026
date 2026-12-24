using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy crane (D-0537), at either size: put the crates on the stands, two on each. The rules are <see cref="CraneRun"/>. Numbers,
    /// words, sounds: Resources/CraneSettings. Lander: Shift Jam > Mini Games > Land Crane (D-0537).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class CraneGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("On the base, in the middle; x to the right, y up.")] private Transform board;
        [SerializeField] private Transform trolley;
        [SerializeField, Tooltip("Turns with the rope; its pivot is at the beam.")] private Transform lean;
        [SerializeField, Tooltip("Pivot at the beam, one long along -y.")] private Transform rope;
        [SerializeField] private Transform hook, crate;
        [SerializeField, Tooltip("Two for each stand, the lower one first.")] private Transform[] placed = new Transform[0];

        private CraneSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private CraneRun _run;
        private Interactor _asked;
        private bool _told;

        private bool Playable => _s.on && placed.Length == CraneRun.All && (!NetSession.InParty || _s.online);

        private void Awake() { _s = CraneSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Show(new CraneRun(_s)); }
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
            // small steps: the swing stays the same at any frame rate
            float left = Mathf.Min(Time.deltaTime, 0.1f); bool let = k.Confirm; CraneRun.Event what = CraneRun.Event.None; while (left > 0f && what == CraneRun.Event.None) { float dt = Mathf.Min(left, 0.01f); left -= dt; what = _run.Tick(dt, k.Stick, let); let = false; }
            Show(_run); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)), "{0}");
            switch (what)
            {
                case CraneRun.Event.Hooked: _voice.At(crate).Play(_s.hook); Title(); break;
                case CraneRun.Event.Bumped: _voice.At(crate).Play(_s.hook); break;
                case CraneRun.Event.Placed: _voice.At(crate).Good(_s.placed); Title(); break;
                case CraneRun.Event.Broken: _voice.At(crate).Bad(_s.broken); Title(); break;
                case CraneRun.Event.Won: case CraneRun.Event.Lost: Finish(); break;
            }
        }

        private void Show(CraneRun r)
        {
            trolley.localPosition = new Vector3(r.X, CraneRun.Beam, 0f); lean.localRotation = Quaternion.Euler(0f, 0f, r.Lean * Mathf.Rad2Deg); rope.localScale = new Vector3(1f, Mathf.Max(0.1f, r.Rope - CraneRun.Half), 1f); hook.localPosition = new Vector3(0f, -(r.Rope - CraneRun.Half), 0f); bool on = r.Holds || r.Falls; if (crate.gameObject.activeSelf != on) crate.gameObject.SetActive(on); crate.localPosition = r.Crate; if (r.Holds) crate.localRotation = lean.localRotation; else crate.localRotation = Quaternion.RotateTowards(crate.localRotation, Quaternion.identity, 120f * Time.deltaTime);
            for (int i = 0; i < placed.Length; i++) { bool there = r.On[i / CraneRun.OnEach] > i % CraneRun.OnEach; if (placed[i].gameObject.activeSelf != there) placed[i].gameObject.SetActive(there); }
        }
        private void Begin() { _run = new CraneRun(_s); _told = false; Show(_run); Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Done, CraneRun.All), _run.Holds ? _s.keys : _s.fetch + "  " + _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("crane", _run.Done * 100 + left); _hud.Show(won ? string.Format(_s.won, left) : string.Format(_s.lost, _run.Done, CraneRun.All), _s.againKeys); PlayLog.Tell("crane: " + _run.Done + " crates, " + left + " s left");
        }
        private void Stop() { _hud.Hide(); if (_run != null && !_told) PlayLog.Tell("crane: left after " + _run.Done + " crates"); _run = null; _told = false; }
    }
}
