using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The bell duel (D-0521), at either size: hit the bell when the lamp turns green, before the rival does. The rules are
    /// <see cref="BellRun"/>. Rivals, words, sounds: Resources/BellSettings. Lander: Shift Jam > Mini Games > Land Bell Duel (D-0521).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BellGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Pivots under their feet, both looking at the bell. One rival is shown at a time.")] private Transform mine;
        [SerializeField] private Transform[] rivals = new Transform[0];
        [SerializeField, Tooltip("It swings when it is hit.")] private Transform bell;
        [SerializeField] private MeshRenderer lamp;
        [SerializeField, Tooltip("Off, red, blue, green.")] private Material[] lights = new Material[0];

        private BellSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private BellRun _run;
        private Interactor _asked;
        private Vector3 _mineHome, _rivalHome;
        private float _ring = 9f;
        private int _shown = -1;
        private bool _told;

        private bool Playable => _s.on && _s.rivals.Length > 0 && rivals.Length > 0 && lights.Length == 4 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BellSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _mineHome = mine.localPosition; if (rivals.Length > 0) _rivalHome = rivals[0].localPosition; lamp.sharedMaterial = lights[0]; Rival(0); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            if (_ring < 3f) { _ring += Time.deltaTime; bell.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_ring * 18f) * 22f * Mathf.Exp(-_ring * 2.2f)); Lunge(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm && _ring > 0.7f) Begin(); return; }
            BellRun.Event what = _run.Tick(Time.unscaledDeltaTime, k.Confirm || k.Click); Material light = lights[(int)_run.Shows]; if (lamp.sharedMaterial != light) lamp.sharedMaterial = light;
            switch (what)
            {
                case BellRun.Event.Ready: _voice.Play(_s.ready); Rival(_run.Beaten); Title(); break;
                case BellRun.Event.Trick: _voice.Play(_s.trick); break;
                case BellRun.Event.First: Ring(true, _s.bell); Say(string.Format(_s.first, Ms(_run.Took), Ms(_s.rivals[_run.Beaten - 1]))); break;
                case BellRun.Event.Late: Ring(false, _s.beaten); Say(string.Format(_s.late, Ms(_run.Rival))); break;
                case BellRun.Event.Early: Ring(false, _s.beaten); Say(_s.early); break;
                case BellRun.Event.Won: case BellRun.Event.Lost: Finish(); break;
            }
        }

        private static int Ms(float seconds) => Mathf.RoundToInt(seconds * 1000f);
        private void Begin() { _run = new BellRun(_s, System.Environment.TickCount); _told = false; _ring = 9f; bell.localRotation = Quaternion.identity; Home(); Rival(0); Title(); }
        private void Rival(int n) { n = Mathf.Min(n, rivals.Length - 1); if (_shown == n) return; _shown = n; for (int i = 0; i < rivals.Length; i++) rivals[i].gameObject.SetActive(i == n); }
        private void Ring(bool good, CourseSounds.Cue cue) { _voice.At(bell).Judge(good, cue, cue); _ring = 0f; }
        private void Home() { mine.localPosition = _mineHome; foreach (Transform r in rivals) r.localPosition = _rivalHome; }
        /// <summary>Whoever was first jumps to the bell and back.</summary>
        private void Lunge() { if (_run == null || _run.Last == 0) { Home(); return; } float go = Mathf.Clamp01(1f - Mathf.Abs(_ring - 0.12f) / (_ring < 0.12f ? 0.12f : 0.5f)); bool me = _run.Last > 0; Vector3 home = me ? _mineHome : _rivalHome, to = home * 0.45f; to.y = home.y + 0.9f; (me ? mine : rivals[_shown]).localPosition = Vector3.Lerp(home, to, go); }
        private void Title() => _hud.Show(string.Format(_s.title, Mathf.Min(_run.Beaten + 1, _s.rivals.Length), _s.rivals.Length, _run.Lives), _s.keys);
        private void Say(string line) => _hud.Show(line, _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Won; _voice.End(won, _s.win, _s.lose); _ring = 0f; lamp.sharedMaterial = lights[0]; if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("bell", 1000 - Ms(_run.Best)); }
            _hud.Show(won ? string.Format(_s.won, _run.Beaten, Ms(_run.Best)) : string.Format(_s.lost, _run.Beaten, _s.rivals.Length), _s.againKeys); PlayLog.Tell("bell duel: " + _run.Beaten + " beaten, best " + Ms(_run.Best) + " ms");
        }
        private void Stop() { _hud.Hide(); _run = null; _told = false; _ring = 9f; if (lamp == null || bell == null || mine == null) return; lamp.sharedMaterial = lights[0]; bell.localRotation = Quaternion.identity; Home(); }
    }
}
