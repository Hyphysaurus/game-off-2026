using System.Collections.Generic;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Mancala with marbles against the computer (D-0476), at either size. The rules are <see cref="KalahRun"/>. Numbers, words,
    /// sounds: Resources/KalahSettings. Lander: Shift Jam > Mini Games > Land Mancala (D-0476).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class KalahGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("In the order of KalahRun: yours, your store, the computer's, its store.")] private Transform[] holes = new Transform[0];
        [SerializeField] private Transform[] marbles = new Transform[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private float marble = 0.75f;

        private KalahSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly List<(int from, int to)> _moves = new List<(int, int)>();
        private readonly List<int>[] _in = new List<int>[KalahRun.Holes];
        private readonly System.Random _dice = new System.Random();
        private Vector3[] _to;
        private KalahRun _run;
        private Interactor _asked;
        private int _at, _next;
        private float _wait, _think;
        private bool _told;

        private bool Playable => _s.on && holes.Length == KalahRun.Holes && marbles.Length == _s.each * 12 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = KalahSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _to = new Vector3[marbles.Length]; for (int i = 0; i < _in.Length; i++) _in[i] = new List<int>(); if (marbles.Length == _s.each * 12) Lay(); cursor.gameObject.SetActive(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_told) Lay(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            if (_run == null) return; bool rests = true;
            for (int i = 0; i < marbles.Length; i++) if (marbles[i].position != _to[i]) { rests = false; marbles[i].position = Vector3.MoveTowards(marbles[i].position, _to[i], _s.marbleSpeed * Time.deltaTime); }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_next < _moves.Count) { if ((_wait -= Time.deltaTime) <= 0f) { _wait = _s.dropSeconds; Drop(); } return; }
            if (!rests) return; if (_told) { if (k.Confirm) { Lay(); Title(); } return; } if (_run.Over) { Finish(); return; }
            bool mine = _run.Turn == 0; if (cursor.gameObject.activeSelf != mine) { cursor.gameObject.SetActive(mine); Title(); }
            if (!mine) { if ((_think -= Time.deltaTime) <= 0f) Play(_run.Computer(_s.careless, _dice)); return; }
            int was = _at; _at = Mathf.Clamp(_at + k.Step.x, 0, 5); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int hole = Pointed(k.Pointer); on = hole >= 0; if (on) _at = hole; }
            if (_at != was) Title(); cursor.position = holes[_at].position; if (k.Confirm || (k.Click && on)) Play(_at);
        }

        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(holes[0].up, holes[0].position).Raycast(ray, out float far)) return -1; Vector3 p = ray.GetPoint(far); int best = -1; float near = 1.5f; for (int i = 0; i < 6; i++) { float d = (holes[i].position - p).magnitude; if (d < near) { near = d; best = i; } } return best;
        }

        private void Play(int hole)
        {
            int side = _run.Turn; _moves.Clear(); _next = 0; _wait = 0f; if (!_run.Play(hole, _moves)) { _moves.Clear(); _voice.Play(_s.refused); return; }
            cursor.gameObject.SetActive(false); _think = _s.thinks; if (!_run.Over && _run.Turn == side) _voice.Good(_s.extra); Title();
        }
        private void Drop() { var (from, to) = _moves[_next++]; List<int> f = _in[from]; int m = f[0]; f.RemoveAt(0); _in[to].Add(m); _to[m] = Seat(to, _in[to].Count - 1); _voice.Play(_s.drop); Title(); }

        /// <summary>Where the n-th marble of a hole lies: rings of seven, one on the other; three times as long in a store.</summary>
        private Vector3 Seat(int hole, int n)
        {
            bool store = hole % 7 == 6; int layer = n / (store ? 15 : 7), i = n % (store ? 15 : 7); Vector3 p; float m = marble * 1.02f;
            if (store) p = new Vector3((i % 3 - 1) * m, 0f, (i / 3 - 2) * m); else { float a = i * Mathf.PI / 3f; p = i == 6 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * m; }
            return holes[hole].TransformPoint(p + Vector3.up * (marble * (0.5f + layer * 0.85f)));
        }

        private void Lay()
        {
            _run = new KalahRun(_s.each); _told = false; _moves.Clear(); _next = 0; _at = 2; _think = _s.thinks; int n = 0;
            for (int h = 0; h < _in.Length; h++) { _in[h].Clear(); for (int i = 0; i < _run.In[h]; i++) { _in[h].Add(n); _to[n] = marbles[n].position = Seat(h, i); n++; } }
        }
        private void Title() { bool mine = !_run.Over && _run.Turn == 0; _hud.Show(string.Format(_s.title, _in[6].Count, _in[13].Count) + (mine && _next >= _moves.Count ? string.Format(_s.hole, _in[_at].Count) : ""), _told ? _s.againKeys : mine ? _s.keys : _s.waitKeys); }

        private void Finish()
        {
            _told = true; int you = _run.In[6], it = _run.In[13]; bool won = you > it; if (won) Objectives.AwardStar(_s.star); _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("mancala", you); Title();
            if (session.User != null) Toasts.ShowFor(session.User, string.Format(won ? _s.won : you == it ? _s.drawn : _s.lost, you, it)); PlayLog.Tell("mancala: " + you + " to " + it);
        }
        /// <summary>Walking away keeps the game as it is; marbles in the air are put down.</summary>
        private void Stop()
        {
            _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_run == null || marbles.Length == 0 || marbles[0] == null) return;
            while (_next < _moves.Count) { var (from, to) = _moves[_next++]; int m = _in[from][0]; _in[from].RemoveAt(0); _in[to].Add(m); _to[m] = Seat(to, _in[to].Count - 1); }
            for (int i = 0; i < marbles.Length; i++) if (marbles[i] != null) marbles[i].position = _to[i];
        }
    }
}
