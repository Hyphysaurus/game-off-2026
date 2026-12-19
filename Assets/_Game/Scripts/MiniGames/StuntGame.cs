using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The car jump (D-0527), at either size: wind the car up, let go, land it level behind the row of cars. The rules are
    /// <see cref="StuntRun"/>. Numbers, words, sounds: Resources/StuntSettings. Lander: Shift Jam > Mini Games > Land Car Jump (D-0527).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class StuntGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Its children are placed from the ramp's edge on the ground; x is the way it drives.")] private Transform track;
        [SerializeField, Tooltip("Pivot under the wheels, its nose along x.")] private Transform car;
        [SerializeField, Tooltip("The row to jump over, the first one by the ramp.")] private Transform[] row = new Transform[0];
        [SerializeField, Tooltip("Where it lands; its pivot is the near edge, on the ground.")] private Transform deck;
        [SerializeField, Tooltip("Pivot at the bar's left end; it is stretched along x.")] private Transform bar;
        [SerializeField, Tooltip("Where the bar stood at the last jump.")] private Transform last;
        [SerializeField] private float barLong = 8f;

        private StuntSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private StuntRun _run;
        private Interactor _asked;
        private int _shown = -1, _shownTitle;
        private bool _told, _fresh, _titled;

        private bool Playable { get { if (!_s.on || _s.cars.Length == 0 || (NetSession.InParty && !_s.online)) return false; foreach (int n in _s.cars) if (n < 1 || n > row.Length) return false; return true; } }

        private void Awake() { _s = StuntSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Show(new StuntRun(_s, 1)); }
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
            // the press that began the round does not wind it up
            if (_fresh && !k.ConfirmHeld) _fresh = false; StuntRun.Event what = _run.Tick(Time.deltaTime, k.ConfirmHeld && !_fresh, k.Stick.x); Show(_run);
            switch (what)
            {
                case StuntRun.Event.Go: _voice.Play(_s.go); break;
                case StuntRun.Event.Landed: _voice.At(car).Good(_s.land); break;
                case StuntRun.Event.Short: Crashed(_s.shortOf); break;
                case StuntRun.Event.Past: Crashed(_s.past); break;
                case StuntRun.Event.Nose: Crashed(_s.nose); break;
                case StuntRun.Event.Won: case StuntRun.Event.Lost: Finish(); return;
            }
            if (_run.Now == StuntRun.State.Ready) Title();
        }
        private void Crashed(string why) { _voice.At(car).Bad(_s.crash); _hud.Show(why, _s.keys); _titled = false; }

        private void Begin() { _run = new StuntRun(_s, System.Environment.TickCount); _told = _titled = false; _fresh = true; _shown = -1; Show(_run); Title(); }
        private void Title() { if (_titled && _shownTitle == _run.Jump) return; _titled = true; _shownTitle = _run.Jump; _hud.Show(string.Format(_s.title, _run.Cars, _run.Crashes, _s.crashes), _s.keys); }

        private void Show(StuntRun r)
        {
            if (_shown != r.Cars) { _shown = r.Cars; for (int i = 0; i < row.Length; i++) row[i].gameObject.SetActive(i < r.Cars); deck.localPosition = new Vector3(r.Gap, deck.localPosition.y, deck.localPosition.z); }
            car.localPosition = new Vector3(r.At.x, r.At.y, car.localPosition.z); car.localRotation = Quaternion.Euler(0f, 0f, r.Pitch); Vector3 b = bar.localScale; b.x = Mathf.Max(0.001f, r.Power * barLong); bar.localScale = b; bool on = r.Last >= 0f; if (last.gameObject.activeSelf != on) last.gameObject.SetActive(on); if (on) { Vector3 p = last.localPosition; p.x = bar.localPosition.x + r.Last * barLong; last.localPosition = p; }
        }

        private void Finish()
        {
            _told = true; bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("carjump", _run.Jump); _hud.Show(won ? string.Format(_s.won, _run.Cars) : string.Format(_s.lost, _run.Jump, _s.cars.Length), _s.againKeys); PlayLog.Tell("car jump: " + _run.Jump + " jumps, " + _run.Crashes + " crashes");
        }
        private void Stop() { _hud.Hide(); bool was = _run != null; _run = null; _told = false; if (was && car != null && bar != null && last != null && deck != null) { _shown = -1; foreach (Transform t in row) if (t == null) return; Show(new StuntRun(_s, 1)); } }
    }
}
