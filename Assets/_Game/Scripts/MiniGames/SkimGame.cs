using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Stone skipping on the garden pond (D-0544), at either size: hold for the throw, then press whenever the stone touches. The
    /// rules are <see cref="SkimRun"/>. Numbers, words, sounds: Resources/SkimSettings. Lander: Shift Jam > Mini Games > Land Stone
    /// Skipping (D-0544).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SkimGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("On the water's level at the thrower; z out over the water.")] private Transform line;
        [SerializeField] private Transform stone;
        [SerializeField, Tooltip("Lies where the stone comes down next and closes in on it as it falls.")] private Transform mark;
        [SerializeField] private Transform ring;
        [SerializeField] private Transform[] ripples = new Transform[0];
        [SerializeField, Tooltip("Pivot at the bar's left end; it is stretched along x.")] private Transform bar;
        [SerializeField] private GameObject gauge;
        [SerializeField] private float barLong = 6f;
        [SerializeField, Tooltip("The thrower's hand over the water.")] private float hand = 1.4f;

        private SkimSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private SkimRun _run;
        private Interactor _asked;
        private bool _told, _fresh;
        private float[] _age;
        private int _next;

        private bool Playable => _s.on && _s.stones > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = SkimSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _age = new float[ripples.Length]; Home(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            Ripples(); MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_told) { if (k.Confirm) Begin(); return; }
            // the press that began the round does not throw
            bool held = k.ConfirmHeld || k.ClickHeld; if (_fresh && !held) _fresh = false;
            SkimRun.Event what = _run.Tick(Time.deltaTime, held && !_fresh); Show();
            switch (what)
            {
                case SkimRun.Event.Toss: _voice.Play(_s.toss); break;
                case SkimRun.Event.Good: case SkimRun.Event.Clean: _voice.Wet(stone).Good(_s.skip); Ripple(); Title(); break;
                case SkimRun.Event.Gold: _voice.Wet(stone).Good(_s.gold); Ripple(); Title(); break;
                case SkimRun.Event.Sunk: _voice.Wet(stone).Bad(_s.sink); Ripple(); Title(); break;
                case SkimRun.Event.Won: case SkimRun.Event.Lost: Finish(); break;
            }
        }

        private void Show()
        {
            bool flies = _run.Now == SkimRun.State.Flying, ready = _run.Now == SkimRun.State.Ready || _run.Now == SkimRun.State.Winding;
            stone.localPosition = new Vector3(0f, _run.Up, _run.Far); if (flies) stone.Rotate(0f, 900f * Time.deltaTime, 0f, Space.Self);
            ring.gameObject.SetActive(!_run.RingTaken && _run.Now != SkimRun.State.Over); ring.localPosition = new Vector3(0f, 0.12f + Mathf.Sin(Time.time * 2f) * 0.05f, _run.Ring);
            mark.gameObject.SetActive(flies && _run.Touch > 0f); if (flies) { mark.localPosition = new Vector3(0f, 0.08f, _run.Far); float wide = 1f + Mathf.Max(0f, _run.Touch) * 5f; mark.localScale = new Vector3(wide, 1f, wide); }
            gauge.SetActive(ready); Vector3 b = bar.localScale; b.x = Mathf.Max(0.001f, _run.Power * barLong); bar.localScale = b;
        }
        private void Ripple() { if (ripples.Length == 0) return; Transform t = ripples[_next]; _age[_next] = 0.001f; _next = (_next + 1) % ripples.Length; t.localPosition = new Vector3(0f, 0.05f, _run.Far); t.localScale = new Vector3(0.6f, 1f, 0.6f); t.gameObject.SetActive(true); }
        private void Ripples()
        {
            for (int i = 0; i < ripples.Length; i++)
            {
                if (_age[i] <= 0f) continue;
                _age[i] += Time.deltaTime; if (_age[i] > 0.9f) { _age[i] = 0f; ripples[i].gameObject.SetActive(false); continue; }
                float wide = 0.6f + _age[i] * 4.5f; ripples[i].localScale = new Vector3(wide, 1f - _age[i], wide);
            }
        }
        private void Home()
        {
            stone.localPosition = new Vector3(0f, hand, 0f); mark.gameObject.SetActive(false); ring.gameObject.SetActive(false); gauge.SetActive(false);
            for (int i = 0; i < ripples.Length; i++) { ripples[i].gameObject.SetActive(false); if (_age != null) _age[i] = 0f; }
        }
        private void Begin() { Home(); _run = new SkimRun(_s, Random.Range(1, 1 << 30), hand); _told = false; _fresh = true; Show(); Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Skips, _s.skips, _run.Left), _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("skim", _run.Skips);
            _hud.Show(won ? string.Format(_s.won, _run.Skips) : string.Format(_s.lost, _run.Skips, _s.skips), _s.againKeys); PlayLog.Tell("stone skipping: " + _run.Skips + " skips, " + _run.Left + " stones left");
        }
        private void Stop()
        {
            _hud.Hide(); bool was = _run != null; _run = null; _told = false;
            if (was && stone != null && mark != null && ring != null && gauge != null) Home();
        }
    }
}
