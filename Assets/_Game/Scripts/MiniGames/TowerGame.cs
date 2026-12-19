using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A ring tower to move from peg to peg (D-0461), for the toy: E at a peg takes its top ring, the toy carries it over its
    /// head, E at another peg puts it down. Nothing is taken over. The rules are <see cref="TowerRun"/>. Numbers, words, sounds:
    /// Resources/TowerSettings. Lander: Shift Jam > Mini Games > Land Ring Tower (D-0461).
    /// </summary>
    public sealed class TowerGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The last one is where the tower belongs.")] private Transform[] pegs = new Transform[0];
        [SerializeField, Tooltip("The smallest first.")] private Transform[] rings = new Transform[0];
        [SerializeField, Tooltip("One ring's height, and how high the first one lies.")] private float thick = 0.6f, floor = 0.3f;

        private TowerSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private TowerRun _run;

        private bool Playable => _s.on && pegs.Length == 3 && rings.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = TowerSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _run = new TowerRun(rings.Length); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        private int Peg(Interactor who)
        {
            int best = -1; float near = _s.reach; for (int i = 0; i < pegs.Length; i++) { Vector3 d = who.transform.position - pegs[i].position; d.y = 0f; if (d.magnitude < near) { near = d.magnitude; best = i; } }
            return best;
        }
        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || who.Shifter.Size != ShiftSize.Toy) return "";
            if (_player == null) return _s.prompt; if (who != _player) return ""; int peg = Peg(who); if (peg < 0) return "";
            return _run.CanTake(peg) ? _s.take : _run.CanPut(peg) ? _s.put : "";
        }
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    if (_player == null) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new TowerRun(rings.Length); Words(); }
                    else
                    {
                        int peg = Peg(who); if (_run.CanTake(peg)) { _run.Take(peg); _voice.Play(_s.lift); } else { _run.Put(peg); _voice.Play(_s.drop); Words(); if (_run.Done) Finish(); }
                    }
                }
            }
            if (_player != null && (_player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > 18f)) Close();
            for (int p = 0; p < 3; p++) for (int n = 0; n < _run.Pegs[p].Count; n++) Go(rings[_run.Pegs[p][n]], pegs[p].position + Vector3.up * (floor + thick * (n + 0.5f)), 22f);
            if (_run.Held >= 0 && _player != null) Go(rings[_run.Held], _player.transform.position + Vector3.up * (1.8f * _player.Shifter.Scale + 0.7f), 40f);
        }
        private static void Go(Transform ring, Vector3 to, float speed) => ring.position = Vector3.MoveTowards(ring.position, to, speed * Time.deltaTime);
        private void Words() => _hud.Show(string.Format(_s.title, _run.Moves), _s.keys);

        private void Finish()
        {
            _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); Toasts.ShowFor(_player, string.Format(_s.done, _run.Moves, _run.Fewest)); PlayLog.Tell("ring tower: " + _run.Moves + " moves"); _player = null; _hud.Hide();
        }
        private void Close() { if (_player != null) _run = new TowerRun(rings.Length); _player = null; _hud.Hide(); }
    }
}
