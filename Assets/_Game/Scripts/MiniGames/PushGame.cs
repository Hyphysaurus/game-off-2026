using System.Linq;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Box pushing (D-0460), for the toy: stand beside a box, E pushes it one square away from you; every box on a mark. Nothing is
    /// taken over. The rules are <see cref="PushRun"/>. Boards, words, sounds: Resources/PushSettings.
    /// Lander: Shift Jam > Mini Games > Land Box Pushing (D-0460).
    /// </summary>
    public sealed class PushGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("As many as the fullest board has; each stands on its pivot.")] private Transform[] boxes = new Transform[0];
        [SerializeField] private Transform[] marks = new Transform[0];
        [SerializeField] private float side = 3f;

        private static readonly Vector2Int[] Ways = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        private PushSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private PushRun _run;
        private int _board;
        private bool _next, _told;

        private bool Playable => _s.on && boxes.Length > 0 && _s.boards.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = PushSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Lay(); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        private Vector3 Mid(int i, float y) => new Vector3((i % _run.Across + 0.5f - _run.Across * 0.5f) * side, y, (i / _run.Across + 0.5f - _run.Deep * 0.5f) * side);
        private Vector3 At(Interactor who) => transform.InverseTransformPoint(who.transform.position);
        /// <summary>The square the toy stands on, or -1 beside the board.</summary>
        private int Square(Vector3 p) { int x = Mathf.FloorToInt(p.x / side + _run.Across * 0.5f), y = Mathf.FloorToInt(p.z / side + _run.Deep * 0.5f); return x < 0 || y < 0 || x >= _run.Across || y >= _run.Deep ? -1 : y * _run.Across + x; }

        /// <summary>The nearest box that can be pushed from where the toy stands.</summary>
        private int Nearest(Interactor who, out int to)
        {
            Vector3 p = At(who); int from = Square(p), best = -1; to = -1; float near = float.MaxValue; if (p.y > 0.8f || from < 0) return -1;
            foreach (Vector2Int w in Ways)
            {
                int box = _run.Pushable(from, w.x, w.y, out int t); if (box < 0) continue; Vector3 d = Mid(_run.Boxes[box], 0f) - p; d.y = 0f;
                if (d.sqrMagnitude < near) { near = d.sqrMagnitude; best = box; to = t; }
            }
            return best;
        }
        private bool Outside(Interactor who) { int i = Square(At(who)); return i < 0 || i == _run.Door; }

        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || who.Shifter.Size != ShiftSize.Toy) return "";
            if (_player == null) return _s.prompt; if (who != _player || _next) return "";
            return Nearest(who, out _) >= 0 ? _s.push : _run.Pushes > 0 && Outside(who) ? _s.again : "";
        }
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    if (_player == null) { CancelInvoke(); _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); if (_run.Done) Lay(); Words(); }
                    else { int box = Nearest(who, out int to); if (box >= 0) Push(box, to); else { Lay(); _voice.Play(_s.shove); Words(); } }
                }
            }
            for (int i = 0; i < _run.Boxes.Count && i < boxes.Length; i++) boxes[i].localPosition = Vector3.MoveTowards(boxes[i].localPosition, Mid(_run.Boxes[i], 0f), side / _s.slide * Time.deltaTime);
            if (_player == null) return;
            if (_player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || At(_player).magnitude > side * _run.Across * 1.3f) { Close(); return; }
            if (_next) NextBoard();
        }

        private void Push(int box, int to)
        {
            bool was = _run.Mark[_run.Boxes[box]]; _run.Push(box, to); _voice.At(boxes[box]).Play(_s.shove); if (_run.Mark[to] && !was) _voice.At(boxes[box]).Good(_s.mark); Words();
            if (!_run.Done) return;
            _voice.End(true, _s.win, _s.win); MiniGameScores.Keep("boxes", _board + 1); PlayLog.Tell("box pushing: board " + (_board + 1) + " done, " + _run.Pushes + " pushes"); bool last = _board + 1 >= _s.boards.Length;
            Toasts.ShowFor(_player, last ? string.Format(_s.all, _s.boards.Length) : _s.cleared); if (last) { Objectives.AwardStar(_s.star); _board = 0; Close(); Invoke(nameof(Lay), 3f); } else { _board++; _next = true; _told = false; }
        }

        /// <summary>The next boxes come only when nobody stands where one of them belongs.</summary>
        private void NextBoard()
        {
            int here = Square(At(_player)); if (new PushRun(_s.boards[_board]).Boxes.Contains(here)) { if (!_told) { _told = true; Toasts.ShowFor(_player, _s.aside); } return; }
            _next = false; Lay(); Words();
        }

        private void Lay()
        {
            if (_board >= _s.boards.Length || _player == null && _next) _board = Mathf.Min(_board, _s.boards.Length - 1);
            _run = new PushRun(_s.boards[_board]); int[] m = Enumerable.Range(0, _run.Mark.Length).Where(i => _run.Mark[i]).ToArray();
            for (int i = 0; i < boxes.Length; i++) { bool on = i < _run.Boxes.Count; if (boxes[i].gameObject.activeSelf != on) boxes[i].gameObject.SetActive(on); if (on) boxes[i].localPosition = Mid(_run.Boxes[i], 0f); }
            for (int i = 0; i < marks.Length; i++) { bool on = i < m.Length; if (marks[i].gameObject.activeSelf != on) marks[i].gameObject.SetActive(on); if (on) marks[i].localPosition = Mid(m[i], marks[i].localPosition.y); }
        }
        private void Words() => _hud.Show(string.Format(_s.title, _board + 1, _s.boards.Length, _run.On, _run.Boxes.Count, _run.Pushes), _s.keys);
        private void Close() { if (_next) { _next = false; if (boxes.Length > 0 && boxes[0] != null) Lay(); } _player = null; _hud.Hide(); }
    }
}
