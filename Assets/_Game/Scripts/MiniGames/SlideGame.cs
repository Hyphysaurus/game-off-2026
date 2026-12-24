using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A poster cut in nine, one piece taken out, to be slid together (D-0465), at either size. Left half done it stays as it is.
    /// The rules are <see cref="SlideRun"/>. Numbers, words, sounds: Resources/SlideSettings.
    /// Lander: Shift Jam > Mini Games > Land Sliding Picture (D-0465).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SlideGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Nine, row by row from the top left; the last one is the gap.")] private Transform[] pieces = new Transform[0];

        private SlideSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly SlideRun _run = new SlideRun();
        private Interactor _asked;
        private Vector3[] _places;
        private float _pace;

        private bool Playable => _s.on && pieces.Length == SlideRun.Gap + 1 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = SlideSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _places = new Vector3[pieces.Length]; for (int i = 0; i < pieces.Length; i++) _places[i] = pieces[i].localPosition;
            _pace = pieces.Length > SlideRun.Side ? (_places[SlideRun.Side] - _places[0]).magnitude : 1f;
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { if (_run.Done) Mix(); else Title(); }
            }
            for (int i = 0; i < pieces.Length && i < _run.At.Length; i++) { Transform p = pieces[_run.At[i]]; if (p.localPosition != _places[i]) p.localPosition = Vector3.MoveTowards(p.localPosition, _places[i], _s.slides * _pace * Time.deltaTime); }
            if (!session.Active) return; MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Done) { if (k.Confirm) Mix(); return; }
            if (k.Step == Vector2Int.zero || !_run.Slide(k.Step)) return; _voice.Play(_s.slide); if (_run.Done) Won(); Title();
        }
        private void Mix() { _run.Mix(_s.mix, System.Environment.TickCount); pieces[SlideRun.Gap].gameObject.SetActive(false); Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Moves), _run.Done ? _s.againKeys : _s.keys);
        private void Won()
        {
            pieces[SlideRun.Gap].localPosition = _places[SlideRun.Gap]; pieces[SlideRun.Gap].gameObject.SetActive(true); _voice.At(pieces[SlideRun.Gap]).End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); PlayLog.Tell("sliding picture: " + _run.Moves + " moves");
            if (session.User != null) Toasts.ShowFor(session.User, string.Format(_s.won, _run.Moves));
        }
        private void Stop() => _hud.Hide();
    }
}
