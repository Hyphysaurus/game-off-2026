using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Nine men's morris against the computer (D-0540), at either size; a game waits while you are away. The rules are
    /// <see cref="MillRun"/>. Numbers, words, sounds: Resources/MillSettings. Lander: Shift Jam > Mini Games > Land Nine Mens Morris
    /// (D-0540).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class MillGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The board's middle, on it; x to the right, z away.")] private Transform board;
        [SerializeField, Tooltip("Nine each; their pivot is at the bottom.")] private Transform[] white = new Transform[0], black = new Transform[0];
        [SerializeField] private Transform cursor;
        [SerializeField, Tooltip("Stands under the chosen stone.")] private Transform chosen;
        [SerializeField] private float apart = 1.5f, beside = 6.1f;

        private MillSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Random _dice = new System.Random();
        /// <summary>Which stone lies on each point: side * 100 + number, or -1.</summary>
        private readonly int[] _on = new int[MillRun.Points];
        private readonly int[] _placed = new int[3], _gone = new int[3];
        private Vector3[] _to;
        private MillRun _run;
        private Interactor _asked;
        private int _at, _from, _target;
        private float _think;
        private bool _told;

        private bool Playable => _s.on && white.Length == MillRun.Stones && black.Length == MillRun.Stones && (!NetSession.InParty || _s.online);

        private void Awake() { _s = MillSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); chosen.gameObject.SetActive(false); if (Playable) Lay(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run != null && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_told) Lay(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); } }
            if (_run == null) return; bool rests = true; for (int i = 0; i < _to.Length; i++) { Transform t = Stone(i); if (t.localPosition == _to[i]) continue; rests = false; t.localPosition = Vector3.MoveTowards(t.localPosition, _to[i], _s.stoneSpeed * Time.deltaTime); }
            if (!session.Active) return; MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Lay(); Title(); } return; }
            bool mine = _run.Turn == 1; if (cursor.gameObject.activeSelf != mine) { cursor.gameObject.SetActive(mine); Title(); } if (!rests) return;
            if (!mine) { if ((_think -= Time.deltaTime) <= 0f) { MillRun.Move m = _run.Computer(_s.ahead, _s.careless, _dice); Do(m); } return; }
            bool on = true; if (k.Step != Vector2Int.zero) Step(k.Step); if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } cursor.localPosition = Spot(_at, cursor.localPosition.y); if (k.Confirm || (k.Click && on)) Choose();
        }

        private Transform Stone(int i) => i < MillRun.Stones ? white[i] : black[i - MillRun.Stones];
        private Vector3 Spot(int point, float y) => new Vector3(MillRun.Where[point].x * apart, y, MillRun.Where[point].y * apart);
        private int Pointed(Vector2 pixels) { Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(board.up, board.position).Raycast(ray, out float far)) return -1; Vector3 l = board.InverseTransformPoint(ray.GetPoint(far)); int best = -1; float near = apart * 0.5f; for (int i = 0; i < MillRun.Points; i++) { float d = (Spot(i, 0f) - l).magnitude; if (d < near) { near = d; best = i; } } return best; }
        /// <summary>To the nearest point that way.</summary>
        private void Step(Vector2Int way) { Vector2 to = ((Vector2)way).normalized; float best = float.MaxValue; int next = _at; for (int i = 0; i < MillRun.Points; i++) { Vector2 d = MillRun.Where[i] - MillRun.Where[_at]; float along = Vector2.Dot(d, to), side = Mathf.Abs(Vector2.Dot(d, new Vector2(to.y, -to.x))); if (along < 0.1f || side > along * 2.2f) continue; float cost = along + side * 1.5f; if (cost < best) { best = cost; next = i; } } _at = next; }

        private void Choose()
        {
            // a row was made: which black stone goes?
            if (_target >= 0) { if (!_run.CanTake(_at)) { _voice.Play(_s.refused); return; } var m = new MillRun.Move { From = _from, To = _target, Take = _at }; Do(m); return; }
            if (_run.Hand(1) == 0 && _run.At(_at) == 1) { _from = _at; chosen.gameObject.SetActive(true); chosen.localPosition = Spot(_at, chosen.localPosition.y); _voice.Play(_s.put, 0.6f); Title(); return; }
            if (!_run.CanStep(_from, _at)) { _voice.Play(_s.refused); return; } if (!_run.Makes(_from, _at)) { Do(new MillRun.Move { From = _from, To = _at, Take = -1 }); return; }
            // show the stone there already; the move is played once the black one is chosen
            _target = _at; _to[Next(1, _from)] = Spot(_at, 0f); _voice.Good(_s.mill); chosen.gameObject.SetActive(false); Title();
        }
        /// <summary>The stone that goes: from a point, or the next one from beside the board.</summary>
        private int Next(int side, int from) => from >= 0 ? _on[from] : (side - 1) * MillRun.Stones + _placed[side];

        private void Do(MillRun.Move m)
        {
            int side = _run.Turn; if (!_run.Play(m)) { _voice.Play(_s.refused); return; } int stone = Next(side, m.From); if (m.From >= 0) _on[m.From] = -1; else _placed[side]++; _on[m.To] = stone; _to[stone] = Spot(m.To, 0f); _voice.Play(m.Take >= 0 ? _s.taken : _s.put); if (m.Take >= 0) { int gone = _on[m.Take]; _on[m.Take] = -1; int other = 3 - side; _to[gone] = Beside(other, _gone[other]++, true); }
            _from = _target = -1; chosen.gameObject.SetActive(false); _think = _s.thinks; if (_run.Result != 0) Finish(); else Title();
        }
        /// <summary>Stones wait on their own side, near end first; taken ones lie at the other side.</summary>
        private Vector3 Beside(int side, int n, bool taken) { float x = (side == 1) == !taken ? -beside : beside; return new Vector3(x + (taken ? Mathf.Sign(x) * 1.1f : 0f), 0f, (n - 4) * 1.12f); }

        private void Lay() { _run = new MillRun(_s.drawAfter); _told = false; _from = _target = -1; _at = 1; _think = _s.thinks; _to = new Vector3[MillRun.Stones * 2]; for (int i = 0; i < _on.Length; i++) _on[i] = -1; for (int side = 1; side <= 2; side++) { _placed[side] = _gone[side] = 0; for (int i = 0; i < MillRun.Stones; i++) { int n = (side - 1) * MillRun.Stones + i; _to[n] = Beside(side, i, false); Stone(n).localPosition = _to[n]; } } chosen.gameObject.SetActive(false); }
        private void Title()
        {
            string what = _told ? "" : _run.Turn == 2 ? _s.waits : _target >= 0 ? _s.take : _run.Hand(1) > 0 ? string.Format(_s.place, _run.Hand(1)) : _from < 0 ? _s.from : _run.Flies(1) ? _s.fly : _s.to; if (_told) what = _run.Result == 1 ? _s.won : _run.Result == 2 ? _s.lost : _s.drawn; _hud.Show(string.Format(_s.title, _run.Left(1), _run.Left(2)) + what, _told ? _s.againKeys : _s.keys);
        }
        private void Finish() { _told = true; cursor.gameObject.SetActive(false); bool won = _run.Result == 1; if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("morris", _run.Left(1)); } _voice.End(won, _s.win, _s.lose); Title(); PlayLog.Tell("nine men's morris: " + (won ? "won" : _run.Result == 2 ? "lost" : "a draw") + ", " + _run.Left(1) + " to " + _run.Left(2)); }
        /// <summary>The game stays as it is; a row that still waits for its stone to be taken is put back.</summary>
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (chosen != null) chosen.gameObject.SetActive(false); if (_run == null || _to == null) return; if (_target >= 0) { int stone = Next(1, _from); _to[stone] = _from >= 0 ? Spot(_from, 0f) : Beside(1, _placed[1], false); } _from = _target = -1; for (int i = 0; i < _to.Length; i++) { Transform t = Stone(i); if (t != null) t.localPosition = _to[i]; } }
    }
}
