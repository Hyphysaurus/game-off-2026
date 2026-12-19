using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Ring sorting (D-0519), at either size, on a low board. Walking away keeps the board. The rules are <see cref="PourRun"/>. Boards,
    /// words, sounds: Resources/PourSettings. Lander: Shift Jam > Mini Games > Land Ring Sorting (D-0519).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PourGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Side by side along x; only as many as the board needs are shown.")] private Transform[] pegs = new Transform[0];
        [SerializeField, Tooltip("Four of each colour, in the order of the colours; beside the pegs in the tree, not on them.")] private Transform[] rings = new Transform[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private float apart = 2.1f, ringHigh = 0.5f, firstRing = 0.35f, lift = 2.9f;

        private PourSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly Vector3[] _to = new Vector3[PourRun.MostColours * PourRun.Holds];
        private readonly int[] _used = new int[PourRun.MostColours];
        private PourRun _run;
        private Interactor _asked;
        private int _at, _held = -1, _board;
        private bool _told;

        private bool Playable => _s.on && _s.boards.Length > 0 && pegs.Length == PourRun.MostPegs && rings.Length == _to.Length && (!NetSession.InParty || _s.online);

        private void Awake() { _s = PourSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) Lay(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { cursor.gameObject.SetActive(true); Point(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); } }
            if (!session.Active) return;
            Glide(); MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Next(); cursor.gameObject.SetActive(true); Point(); Title(); } return; }
            if (k.Alt) { if (_run.Moves > 0 || _held >= 0) { _run.Again(); _held = -1; _voice.At(cursor).Play(_s.take); Place(); Title(); } return; }
            int was = _at; _at = Mathf.Clamp(_at + k.Step.x, 0, _run.Pegs - 1); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } if (was != _at) Point(); if (!(k.Confirm || (k.Click && on))) return;
            if (_held < 0) { if (_run.On[_at].Count == 0 || _run.Full(_at)) { _voice.Play(_s.refused); return; } _held = _at; _voice.At(cursor).Play(_s.take); Place(); return; }
            int from = _held; _held = -1; if (from == _at) _voice.At(cursor).Play(_s.take); else if (_run.Move(from, _at) > 0) { if (_run.Done) Finish(); else { _voice.At(cursor).Play(_s.put); Title(); } } else { _voice.Play(_s.refused); if (_run.On[_at].Count > 0 && !_run.Full(_at)) _held = _at; } Place();
        }

        private void Point() => cursor.localPosition = new Vector3(pegs[_at].localPosition.x, cursor.localPosition.y, cursor.localPosition.z);
        private int Pointed(Vector2 pixels)
        {
            Transform on = pegs[0].parent; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(-on.forward, pegs[0].position).Raycast(ray, out float far)) return -1; Vector3 p = on.InverseTransformPoint(ray.GetPoint(far)); if (p.y < -1.5f || p.y > lift + 1f) return -1;
            for (int i = 0; i < _run.Pegs; i++) if (Mathf.Abs(p.x - pegs[i].localPosition.x) <= apart * 0.5f) return i; return -1;
        }

        private void Lay() { _run = new PourRun(Mathf.Clamp(_s.boards[_board], 2, PourRun.MostColours), System.Environment.TickCount); _told = false; _held = -1; _at = 0; for (int i = 0; i < pegs.Length; i++) { pegs[i].gameObject.SetActive(i < _run.Pegs); pegs[i].localPosition = new Vector3((i - (_run.Pegs - 1) * 0.5f) * apart, pegs[i].localPosition.y, pegs[i].localPosition.z); } Place(); for (int i = 0; i < rings.Length; i++) rings[i].localPosition = _to[i]; }
        /// <summary>Which ring belongs where; a held one hangs over its peg.</summary>
        private void Place()
        {
            System.Array.Clear(_used, 0, _used.Length); int top = _held >= 0 ? _run.Top(_held) : 0;
            for (int p = 0; p < _run.Pegs; p++) for (int i = 0; i < _run.On[p].Count; i++) { int c = _run.On[p][i], r = c * PourRun.Holds + _used[c]++; bool up = p == _held && i >= _run.On[p].Count - top; rings[r].gameObject.SetActive(true); _to[r] = new Vector3(pegs[p].localPosition.x, pegs[p].localPosition.y + (up ? lift + (i - (_run.On[p].Count - top)) * ringHigh : firstRing + i * ringHigh), pegs[p].localPosition.z); }
            for (int c = 0; c < _used.Length; c++) for (int i = _used[c]; i < PourRun.Holds; i++) rings[c * PourRun.Holds + i].gameObject.SetActive(false);
        }
        /// <summary>Up, across, down: a ring never goes through a peg.</summary>
        private void Glide()
        {
            float go = 22f * Time.deltaTime; for (int i = 0; i < rings.Length; i++) { Vector3 at = rings[i].localPosition, to = _to[i]; if (at == to) continue; if (Mathf.Abs(at.x - to.x) > 0.01f) { float high = pegs[0].localPosition.y + lift; if (at.y < high - 0.01f) at.y = Mathf.MoveTowards(at.y, high, go); else at.x = Mathf.MoveTowards(at.x, to.x, go); } else at = Vector3.MoveTowards(at, to, go); rings[i].localPosition = at; }
        }
        private void Title() => _hud.Show(!_told && _run.Stuck ? _s.stuck : string.Format(_s.title, _board + 1, _s.boards.Length, _run.Moves), _told ? _s.nextKeys : _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); bool last = _board + 1 >= _s.boards.Length; _voice.Next(last, _s.win, _s.board); MiniGameScores.Keep("rings", _board + 1); Title(); PlayLog.Tell("ring sorting: board " + (_board + 1) + " in " + _run.Moves + " moves"); if (!last) return; Objectives.AwardStar(_s.star); Toasts.ShowFor(session.User, string.Format(_s.all, _s.boards.Length));
        }
        private void Next() { _board = (_board + 1) % _s.boards.Length; Lay(); }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (!Playable || _run == null) return; if (_told) { if (rings[0] != null) Next(); } else if (_held >= 0 && rings[0] != null) { _held = -1; Place(); for (int i = 0; i < rings.Length; i++) rings[i].localPosition = _to[i]; } }
    }
}
