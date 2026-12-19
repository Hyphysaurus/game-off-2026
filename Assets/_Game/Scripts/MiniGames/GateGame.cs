using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The hallway run (D-0474), for the toy, on foot: through the gates in their order and back to the pad, against the clock.
    /// Nothing is taken over; the gates stand there only during a run. The rules are <see cref="GateRun"/>. Numbers, words, sounds:
    /// Resources/GateSettings. Lander: Shift Jam > Mini Games > Land Hallway Run (D-0474).
    /// </summary>
    public sealed class GateGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("In their order; the last is at the pad.")] private Transform[] gates = new Transform[0];
        [SerializeField, Tooltip("The shortest way round, measured by the lander.")] private float length = 100f;
        [SerializeField, Tooltip("Over the next gate.")] private Transform pointer;
        [SerializeField] private Material next, later;

        private GateSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private GateRun _run;
        private Interactor _asked, _player;
        private Vector3[] _at;
        private float _far;

        private bool Playable => _s.on && gates.Length > 1 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = GateSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _at = new Vector3[gates.Length];
            for (int i = 0; i < gates.Length; i++) { _at[i] = gates[i].position; _far = Mathf.Max(_far, (_at[i] - transform.position).magnitude + 40f); } Show();
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new GateRun(_s, _at, length); _voice.Play(_s.start); Words(); Show(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > _far) { Close(); return; }
            bool through = _run.Tick(Time.deltaTime, _player.transform.position); _hud.Seconds(Mathf.FloorToInt(_run.Time), "{0}");
            if (_run.Over) { Finish(); return; }
            if (through) { _voice.Play(_s.through); Words(); Show(); }
            pointer.position = _at[_run.Next] + Vector3.up * (6.2f + Mathf.Sin(Time.time * 4f) * 0.3f);
        }

        private void Words() => _hud.Show(string.Format(_s.title, _run.Next + 1, gates.Length), string.Format(_s.keys, _run.Star));
        /// <summary>The gates still to come, the next one gold.</summary>
        private void Show()
        {
            for (int i = 0; i < gates.Length; i++)
            {
                if (gates[i] == null) continue; bool on = _run != null && i >= _run.Next; if (gates[i].gameObject.activeSelf != on) gates[i].gameObject.SetActive(on); if (!on) continue;
                Material want = i == _run.Next ? next : later; foreach (Renderer r in gates[i].GetComponentsInChildren<Renderer>()) if (r.sharedMaterial != want) r.sharedMaterial = want;
            }
            if (pointer != null && pointer.gameObject.activeSelf != (_run != null)) pointer.gameObject.SetActive(_run != null);
        }

        private void Finish()
        {
            int time = Mathf.CeilToInt(_run.Time); bool done = _run.Done, good = _run.InTime; _voice.Play(good ? _s.win : _s.lose); if (good) Objectives.AwardStar(_s.star);
            if (done) MiniGameScores.Keep("hallway", 999 - time);   // the board keeps the highest
            Toasts.ShowFor(_player, !done ? string.Format(_s.gaveUp, _run.Next + 1, gates.Length) : Objectives.HasStar(_s.star) ? string.Format(_s.done, time, 999 - MiniGameScores.Best("hallway")) : string.Format(_s.starHint, time, _run.Star));
            PlayLog.Tell("hallway run: " + (done ? time + " s" : "gave up at gate " + (_run.Next + 1))); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); Show(); }
    }
}
