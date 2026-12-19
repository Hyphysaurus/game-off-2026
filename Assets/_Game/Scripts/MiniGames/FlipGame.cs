using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Reversi against the computer (D-0466), at either size, on a low board. The player has black, which begins. Walking away
    /// keeps the game. The rules are <see cref="FlipRun"/>. Numbers, words, sounds: Resources/FlipSettings.
    /// Lander: Shift Jam > Mini Games > Land Reversi (D-0466).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class FlipGame : MonoBehaviour, IInteractable
    {
        private const int Me = 1, Computer = -1;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square; x and z run along the squares, y is up.")] private Transform corner;
        [SerializeField] private float step = 2.2f;
        [SerializeField, Tooltip("One for each square, in the order of FlipRun's cells.")] private MeshRenderer[] discs = new MeshRenderer[0];
        [SerializeField] private Material black, white;
        [SerializeField] private Transform cursor;
        [SerializeField, Tooltip("Shown where the player may go.")] private Transform[] marks = new Transform[0];

        private FlipSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Random _dice = new System.Random();
        private FlipRun _run;
        private Interactor _asked;
        private float[] _flip;
        private float _busy, _high;
        private int _at = 19;
        private bool _told;

        private bool Playable => _s.on && discs.Length == FlipRun.Cells && (!NetSession.InParty || _s.online);

        private void Awake() { _s = FlipSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _flip = new float[discs.Length]; _high = discs.Length > 0 ? discs[0].transform.localPosition.y : 0f; _run = new FlipRun(); Show(); Marks(); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_run.Over) Begin(); else { _busy = 0.4f; Title(); Marks(); } if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            Flip(); if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            _busy -= Time.deltaTime;
            if (_run.Over) { if (_busy <= 0f && !_told) Finish(); else if (_told && k.Confirm) Begin(); return; }
            if (_run.Turn == Computer) { if (_busy <= 0f) Play(_run.Choose(_dice.NextDouble() < _s.careless ? 1 : _s.looksAhead, _dice)); return; }
            int was = _at; _at = Mathf.Clamp(_at % FlipRun.Side + k.Step.x, 0, FlipRun.Side - 1) + Mathf.Clamp(_at / FlipRun.Side + k.Step.y, 0, FlipRun.Side - 1) * FlipRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; }
            if (was != _at) cursor.localPosition = Square(_at, cursor.localPosition.y);
            if (_busy > 0f || !(k.Confirm || (k.Click && on))) return;
            if (_run.Can(_at, Me)) Play(_at); else _voice.Play(_s.refused);
        }

        private Vector3 Square(int cell, float high) => new Vector3(cell % FlipRun.Side * step, high, cell / FlipRun.Side * step);
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z);
            return x < 0 || y < 0 || x >= FlipRun.Side || y >= FlipRun.Side ? -1 : y * FlipRun.Side + x;
        }

        private void Play(int cell)
        {
            int side = _run.Turn; if (!_run.Play(cell)) return; _voice.At(discs[cell].transform).Play(_s.put);
            discs[cell].gameObject.SetActive(true); discs[cell].sharedMaterial = side == Me ? black : white; _flip[cell] = 0f;
            foreach (int t in _run.Turned) _flip[t] = 1f + 0.35f * Mathf.Max(Mathf.Abs(t % FlipRun.Side - cell % FlipRun.Side), Mathf.Abs(t / FlipRun.Side - cell / FlipRun.Side));   // those farther off a little later
            _busy = side == Me ? _s.thinkSeconds + _s.flipSeconds : _s.flipSeconds; _told = false;
            if (_run.Passed != 0 && session.User != null) Toasts.ShowFor(session.User, _run.Passed == Me ? _s.youPass : _s.theyPass);
            Marks(); if (!_run.Over) Title(); else _busy = 1.2f;
        }

        /// <summary>The turned discs rise, roll over and come down in their new colour.</summary>
        private void Flip()
        {
            for (int i = 0; i < _flip.Length; i++)
            {
                if (_flip[i] <= 0f) continue; _flip[i] = Mathf.Max(0f, _flip[i] - Time.deltaTime / _s.flipSeconds); float p = Mathf.Min(1f, _flip[i]); Transform d = discs[i].transform;
                d.localPosition = Square(i, _high + Mathf.Sin(p * Mathf.PI) * step * 0.6f); d.localRotation = Quaternion.Euler(0f, 0f, p * 180f); if (p < 0.5f) discs[i].sharedMaterial = _run.At(i) == Me ? black : white;
            }
        }

        private void Begin() { _run = new FlipRun(); _told = false; _busy = 0.4f; Show(); Marks(); Title(); }
        private void Show() { for (int i = 0; i < discs.Length; i++) { _flip[i] = 0f; discs[i].gameObject.SetActive(_run.At(i) != 0); discs[i].sharedMaterial = _run.At(i) == Me ? black : white; discs[i].transform.localPosition = Square(i, _high); discs[i].transform.localRotation = Quaternion.identity; } }
        private void Marks()
        {
            bool mine = session.Active && _run.Turn == Me; cursor.gameObject.SetActive(mine); cursor.localPosition = Square(_at, cursor.localPosition.y); int n = 0;
            if (mine && _s.showMoves) foreach (int m in _run.Moves(Me)) { if (n >= marks.Length) break; marks[n].gameObject.SetActive(true); marks[n].localPosition = Square(m, marks[n].localPosition.y); n++; }
            for (; n < marks.Length; n++) if (marks[n] != null) marks[n].gameObject.SetActive(false);
        }
        private void Title() => _hud.Show(string.Format(_run.Turn == Me ? _s.yours : _s.theirs, _run.Count(Me), _run.Count(Computer)), _s.keys);

        private void Finish()
        {
            _told = true; int me = _run.Count(Me), they = _run.Count(Computer); bool won = me > they; if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("reversi", me); }
            _voice.End(won, _s.win, _s.lose); _hud.Show(string.Format(won ? _s.won : me < they ? _s.lost : _s.drawn, me, they), _s.againKeys); PlayLog.Tell("reversi: " + me + " to " + they);
        }
        private void Stop() { if (_run != null && _run.Over && !_told) Finish(); _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); foreach (Transform m in marks) if (m != null) m.gameObject.SetActive(false); }
    }
}
