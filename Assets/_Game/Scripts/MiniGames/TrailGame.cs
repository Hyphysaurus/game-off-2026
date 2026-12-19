using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The memory path (D-0482), for the toy, on foot: a path over the tiles is shown, then walked from memory. Nothing is taken over.
    /// The rules are <see cref="TrailRun"/>. Numbers, words, sounds: Resources/TrailSettings. Lander: Shift Jam > Mini Games >
    /// Land Memory Path (D-0482).
    /// </summary>
    public sealed class TrailGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The lower left corner of the tiles.")] private Transform corner;
        [SerializeField] private float side = 2.6f;
        [SerializeField, Tooltip("In the order of TrailRun's tiles.")] private MeshRenderer[] tiles = new MeshRenderer[0];
        [SerializeField] private Material plain, shown, right, wrong;

        private TrailSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TrailRun _run;
        private Interactor _asked, _player;

        private bool Playable => _s.on && tiles.Length == TrailRun.Tiles && (!NetSession.InParty || _s.online);

        private void Awake() { _s = TrailSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Show(); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { CancelInvoke(); _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new TrailRun(_s, System.Environment.TickCount); Show(); Words(); }
            }
            if (_run == null || _run.Over) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = corner.InverseTransformPoint(_player.transform.position); var at = new Vector2(p.x / side, p.z / side); if ((at - new Vector2(TrailRun.W, TrailRun.H) * 0.5f).magnitude > 10f) { Close(); return; }
            int round = _run.Round; TrailRun.Event what = _run.Tick(Time.deltaTime, at, p.y < 0.35f); if (what == TrailRun.Event.None) return;
            switch (what)
            {
                case TrailRun.Event.Step: _voice.Play(_s.step); break;
                case TrailRun.Event.Wrong: _voice.Play(_s.wrong); break;
                case TrailRun.Event.Across: _voice.Play(_s.across); Toasts.ShowFor(_player, _s.turn); break;
                case TrailRun.Event.Won: case TrailRun.Event.Lost: Finish(); return;
            }
            Show(); Words();
        }

        private void Show()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                Material m = plain; if (_run != null) { int at = _run.Path.IndexOf(i); if (i == _run.WrongTile) m = wrong; else if (at >= 0 && (_run.Now == TrailRun.Phase.Look || _run.Now == TrailRun.Phase.Lost)) m = at == 0 ? right : shown; else if (at >= 0 && (at <= _run.Along || _run.Now == TrailRun.Phase.Won)) m = right; }
                if (tiles[i] != null && tiles[i].sharedMaterial != m) tiles[i].sharedMaterial = m;
            }
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Round + 1, _s.shown.Length, _run.Lives), _run.Now == TrailRun.Phase.Look ? _s.look : _run.Now == TrailRun.Phase.Off ? _s.off : _s.go);

        private void Finish()
        {
            bool won = _run.Now == TrailRun.Phase.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("memorypath", _run.Round * 10 + _run.Lives); Show();
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Round, _run.Lives) : string.Format(_s.lost, _run.Round + 1, _s.shown.Length)); PlayLog.Tell("memory path: " + _run.Round + " paths, " + _run.Lives + " lives left"); _player = null; _hud.Hide(); _run = null; Invoke(nameof(Show), 2.5f);
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); Show(); }
    }
}
