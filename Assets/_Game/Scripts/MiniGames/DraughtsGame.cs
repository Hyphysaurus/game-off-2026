using System.Collections.Generic;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Checkers against the computer (D-0501), at either size, on a low board. The player has red, which begins. Walking away keeps the
    /// game. The rules are <see cref="DraughtsRun"/>. Numbers, words, sounds: Resources/DraughtsSettings. Lander: Shift Jam > Mini
    /// Games > Land Checkers (D-0501).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class DraughtsGame : MonoBehaviour, IInteractable
    {
        private const int Me = 1;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square; x and z run along the squares, y is up.")] private Transform corner;
        [SerializeField] private float step = 1.7f;
        [SerializeField, Tooltip("Twelve each; their first child is the crown.")] private Transform[] red = new Transform[0], white = new Transform[0];
        [SerializeField] private Transform cursor;
        [SerializeField, Tooltip("Shown on the pieces that may go, or where the chosen one may go.")] private Transform[] marks = new Transform[0];
        [SerializeField] private float onPiece = 0.5f, onBoard = 0.08f;

        private DraughtsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Random _dice = new System.Random();
        private readonly List<int> _path = new List<int>();
        private readonly Transform[] _on = new Transform[DraughtsRun.Cells];
        private DraughtsRun _run;
        private DraughtsRun.Move _going;
        private Transform _goes;
        private Interactor _asked;
        private float _way, _busy;
        private int _at = 20;
        private bool _told;

        private bool Playable => _s.on && red.Length == 12 && white.Length == 12 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = DraughtsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _run = new DraughtsRun(); if (Playable) Lay(); Marks(); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { _path.Clear(); if (_run.Over) Begin(); else { _busy = 0.4f; Title(); Marks(); } if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            if (_going != null) Go(); if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_going != null) return; _busy -= Time.deltaTime;
            if (_run.Over) { if (_busy <= 0f && !_told) Finish(); else if (_told && k.Confirm) Begin(); return; }
            if (_run.Turn != Me) { if (_busy <= 0f) Play(_run.Choose(_dice.NextDouble() < _s.careless ? 1 : _s.looksAhead, _dice)); return; }
            int was = _at; _at = Mathf.Clamp(_at % DraughtsRun.Side + k.Step.x, 0, DraughtsRun.Side - 1) + Mathf.Clamp(_at / DraughtsRun.Side + k.Step.y, 0, DraughtsRun.Side - 1) * DraughtsRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; } if (was != _at) cursor.localPosition = Square(_at, cursor.localPosition.y);
            if (_busy <= 0f && (k.Confirm || (k.Click && on))) Choose(_at);
        }

        private Vector3 Square(int cell, float high) => new Vector3(cell % DraughtsRun.Side * step, high, cell / DraughtsRun.Side * step);
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z);
            return x < 0 || y < 0 || x >= DraughtsRun.Side || y >= DraughtsRun.Side ? -1 : y * DraughtsRun.Side + x;
        }

        /// <summary>First the piece, then square by square where it goes; another piece may be chosen until it has gone anywhere.</summary>
        private void Choose(int cell)
        {
            if (_path.Count > 0)
            {
                _path.Add(cell); bool may = false; foreach (DraughtsRun.Move m in _run.Moves) { if (!Begins(m)) continue; may = true; if (m.Path.Length == _path.Count) { Play(m); return; } } if (may) { _voice.Play(_s.move); Marks(); return; } _path.RemoveAt(_path.Count - 1);
            }
            if (_path.Count <= 1) foreach (DraughtsRun.Move m in _run.Moves) if (m.Path[0] == cell) { _path.Clear(); _path.Add(cell); _voice.Play(_s.move); Marks(); return; }
            _voice.Play(_s.refused);
        }
        private bool Begins(DraughtsRun.Move m) { if (m.Path.Length < _path.Count) return false; for (int i = 0; i < _path.Count; i++) if (m.Path[i] != _path[i]) return false; return true; }

        private void Play(DraughtsRun.Move m) { _path.Clear(); _going = m; _goes = _on[m.Path[0]]; _way = 0f; Marks(); }

        /// <summary>The piece slides, or hops over those it takes; then the rules hear of it.</summary>
        private void Go()
        {
            int leg = Mathf.FloorToInt(_way); _way += Time.deltaTime / _s.stepSeconds; int now = Mathf.FloorToInt(_way), last = _going.Path.Length - 1; bool jumps = _going.Taken.Length > 0;
            for (; leg < now && leg < last; leg++) { if (jumps) { Transform gone = _on[_going.Taken[leg]]; if (gone != null) gone.gameObject.SetActive(false); _on[_going.Taken[leg]] = null; } _voice.Play(jumps ? _s.take : _s.move); }
            if (now < last) { float p = _way - now; Vector3 a = Square(_going.Path[now], 0f), b = Square(_going.Path[now + 1], 0f); _goes.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, p)) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * step * (jumps ? 0.75f : 0.12f)); return; }
            int from = _going.Path[0], to = _going.Path[last]; _on[from] = null; _on[to] = _goes; _goes.localPosition = Square(to, 0f); bool mine = _run.Turn == Me; _run.Play(_going); _going = null; _goes.GetChild(0).gameObject.SetActive(Mathf.Abs(_run.At(to)) == 2); _told = false; _busy = _run.Over ? 0.8f : mine ? _s.thinkSeconds : 0.1f; Marks(); if (session.Active && !_run.Over) Title();
        }

        private void Begin() { _run = new DraughtsRun(); _told = false; _busy = 0.4f; _path.Clear(); Lay(); Marks(); Title(); }
        /// <summary>Every piece where the rules say.</summary>
        private void Lay()
        {
            int r = 0, w = 0; for (int i = 0; i < _on.Length; i++) { int p = _run.At(i); _on[i] = null; if (p == 0) continue; Transform t = p > 0 ? red[r++] : white[w++]; _on[i] = t; t.gameObject.SetActive(true); t.localPosition = Square(i, 0f); t.GetChild(0).gameObject.SetActive(Mathf.Abs(p) == 2); }
            for (; r < red.Length; r++) red[r].gameObject.SetActive(false); for (; w < white.Length; w++) white[w].gameObject.SetActive(false);
        }
        private void Marks()
        {
            bool mine = session.Active && _run.Turn == Me && _going == null && !_run.Over; cursor.gameObject.SetActive(mine); cursor.localPosition = Square(_at, cursor.localPosition.y); int n = 0;
            if (mine) foreach (DraughtsRun.Move m in _run.Moves)
            {
                int cell; if (_path.Count == 0) cell = m.Path[0]; else if (Begins(m) && m.Path.Length > _path.Count) cell = m.Path[_path.Count]; else continue;
                Vector3 at = Square(cell, _path.Count == 0 ? onPiece : onBoard); bool twice = false; for (int i = 0; i < n; i++) twice |= (marks[i].localPosition - at).sqrMagnitude < 0.01f; if (twice || n >= marks.Length) continue; marks[n].gameObject.SetActive(true); marks[n++].localPosition = at;
            }
            for (; n < marks.Length; n++) if (marks[n] != null) marks[n].gameObject.SetActive(false);
        }
        private void Title() => _hud.Show(string.Format(_run.Turn == Me ? _s.yours : _s.theirs, _run.Count(Me), _run.Count(-Me)), _s.keys);

        private void Finish()
        {
            _told = true; int me = _run.Count(Me), they = _run.Count(-Me), who = _run.Winner; if (who == Me) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("checkers", me); }
            _voice.Play(who == Me ? _s.win : _s.lose); _hud.Show(string.Format(who == Me ? _s.won : who == 0 ? _s.drawn : _s.lost, me, they), _s.againKeys); PlayLog.Tell("checkers: " + (who == Me ? "won" : who == 0 ? "drawn" : "lost") + ", " + me + " to " + they);
        }
        private void Stop()
        {
            if (_going != null) { _way = 99f; Go(); } if (_run != null && _run.Over && !_told) Finish(); _path.Clear(); _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); foreach (Transform m in marks) if (m != null) m.gameObject.SetActive(false);
        }
    }
}
