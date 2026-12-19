using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Sixteen plates with lights in the floor (D-0457), for the toy: stand on one, E presses it and switches it and the plates
    /// next to it; put every light out. Nothing is taken over. The rules are <see cref="LightsRun"/>. Numbers, words, sounds:
    /// Resources/LightsSettings. Lander: Shift Jam > Mini Games > Land Floor Lights (D-0457).
    /// </summary>
    public sealed class LightsGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Row by row.")] private Transform[] plates = new Transform[0];
        [SerializeField, Tooltip("What shines on each, in the same order.")] private GameObject[] lights = new GameObject[0];
        [SerializeField] private float side = 3f;

        private LightsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private LightsRun _run;
        private float[] _press;
        private Vector3[] _home;
        private int _board;
        private float _pause;

        private bool Playable => _s.on && plates.Length == LightsRun.Count && lights.Length == LightsRun.Count && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = LightsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _press = new float[plates.Length]; _home = new Vector3[plates.Length];
            for (int i = 0; i < plates.Length; i++) _home[i] = plates[i].localPosition; Show();
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || who.Shifter.Size != ShiftSize.Toy) return "";
            return _run == null ? _s.prompt : who == _player && _pause <= 0f && Under(who) >= 0 ? _s.press : "";
        }
        public void Interact(Interactor who) => _asked = who;
        private int Under(Interactor who) { Vector3 p = transform.InverseTransformPoint(who.transform.position); return SinkGame.Cell(p.x, p.z, LightsRun.Across, side); }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { if (_run == null) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); Board(0); } else Press(Under(who)); }
            }
            for (int i = 0; i < plates.Length; i++) if (_press[i] > 0f) { _press[i] = Mathf.Max(0f, _press[i] - Time.deltaTime * 5f); plates[i].localPosition = _home[i] + Vector3.down * (0.12f * Mathf.Sin(_press[i] * Mathf.PI)); }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > side * LightsRun.Across * 1.4f) { Close(); return; }
            if (_pause <= 0f || (_pause -= Time.deltaTime) > 0f) return;
            if (!_run.Cleared) { _run.Again(); Show(); Words(); } else if (_board + 1 < _s.boards.Length) Board(_board + 1); else Close();
        }

        private void Board(int n) { _board = n; _pause = 0f; _run = new LightsRun(_s.boards[n], _s.spare, System.Environment.TickCount); Show(); Words(); }
        private void Show() { for (int i = 0; i < lights.Length; i++) { bool lit = _run == null ? (i + i / LightsRun.Across) % 2 == 0 : _run.On(i); if (lights[i].activeSelf != lit) lights[i].SetActive(lit); } }
        private void Words() => _hud.Show(string.Format(_s.title, _board + 1, _s.boards.Length, _run.Number, _run.Left), _s.keys);

        private void Press(int i)
        {
            _run.Press(i); _press[i] = 1f; _voice.Play(_s.click); Show(); Words();
            if (_run.Lost) { _pause = _s.pause; _voice.Play(_s.lost); Toasts.ShowFor(_player, _s.again); return; }
            if (!_run.Cleared) return;
            bool last = _board + 1 >= _s.boards.Length; _pause = _s.pause; _voice.Play(_s.done); MiniGameScores.Keep("lights", _board + 1); if (last) Objectives.AwardStar(_s.star);
            Toasts.ShowFor(_player, last ? string.Format(_s.all, _s.boards.Length) : _s.cleared); PlayLog.Tell("floor lights: board " + (_board + 1) + " done");
        }
        private void Close() { _run = null; _player = null; _pause = 0f; _hud.Hide(); if (lights.Length > 0 && lights[0] != null) Show(); }
    }
}
