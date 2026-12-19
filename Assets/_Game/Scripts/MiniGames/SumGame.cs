using Playtest;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The sum run (D-0491), for the toy, on foot: a sum stands on the board, its answer lies on one of four pads. Nothing is taken
    /// over. The rules are <see cref="SumRun"/>. Numbers, words, sounds: Resources/SumSettings. Lander: Shift Jam > Mini Games > Land
    /// Sum Run (D-0491).
    /// </summary>
    public sealed class SumGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField] private TextMeshPro board;
        [SerializeField] private TextMeshPro[] answers = new TextMeshPro[0];
        [SerializeField] private Transform[] pads = new Transform[0];
        [SerializeField, Tooltip("This near to a pad's middle is on it.")] private float reach = 1.9f;

        private SumSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private SumRun _run;
        private Interactor _asked, _player;
        private string _rest;

        private bool Playable => _s.on && pads.Length == SumRun.Pads && answers.Length == SumRun.Pads && (!NetSession.InParty || _s.online);

        private void Awake() { _s = SumSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _rest = board.text; }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new SumRun(_s, System.Environment.TickCount); _run.StandsOn(Under()); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > 24f) { Close(); return; }
            _run.Tick(Time.deltaTime); _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}"); if (_run.Over) { Finish(); return; }
            int on = Under(); if (on < 0) { _run.StandsOn(-1); return; } int what = _run.Step(on); if (what == 0) return; _voice.Play(what > 0 ? _s.right : _s.wrong); if (_run.Over) Finish(); else if (what > 0) Words();
        }

        private int Under() { Vector3 p = _player.transform.position; for (int i = 0; i < pads.Length; i++) { Vector3 d = p - pads[i].position; if (Mathf.Abs(d.y) < 0.6f && new Vector2(d.x, d.z).magnitude < reach) return i; } return -1; }
        private void Words() { board.text = _run.Text; for (int i = 0; i < answers.Length; i++) answers[i].text = _run.Answers[i].ToString(); _hud.Show(string.Format(_s.title, _run.Text), string.Format(_s.keys, _run.Done + 1, _s.sums)); }

        private void Finish()
        {
            bool won = _run.Won; int left = Mathf.Max(0, Mathf.FloorToInt(_run.Left)); _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("sums", _run.Done * 100 + left);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Done, left) : string.Format(_s.late, _run.Done, _s.sums)); PlayLog.Tell("sum run: " + _run.Done + " sums, " + left + " s left"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); if (board != null && _rest != null) { board.text = _rest; foreach (TextMeshPro t in answers) if (t != null) t.text = ""; } }
    }
}
