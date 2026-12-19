using System.Collections.Generic;
using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A tilting marble maze (D-0433), at either size: E, then tilt the board. The rules are <see cref="MazeRun"/>; this builds
    /// each maze out of one wooden block and shows the marble. Numbers, words, sounds: Resources/MazeSettings.
    /// Lander: Shift Jam > Mini Games > Land Maze (D-0433).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class MazeGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Tilts; its 0 is the middle of the board's top.")] private Transform board;
        [SerializeField, Tooltip("One block, one unit in every direction, its pivot in its middle.")] private Transform block;
        [SerializeField] private Transform hole;
        [SerializeField] private Transform goal;
        [SerializeField] private Transform marble;
        [SerializeField] private Material[] paints = new Material[0];

        private MazeSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly List<Transform> _blocks = new List<Transform>(), _holes = new List<Transform>();
        private MazeRun _run;
        private Interactor _asked;
        private int _maze, _left, _seed;
        private bool _finished;
        private float _wait, _knockAt;
        private Vector3 _size;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = MazeSettings.Load(); _voice = new MiniGameVoice(gameObject, 0.2f);
            _size = marble.localScale;
            block.gameObject.SetActive(false); hole.gameObject.SetActive(false);
            _seed = System.Environment.TickCount & 0xFFFF;
            Build();
        }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin();
            }
            if (!session.Active) { board.localRotation = Quaternion.Slerp(board.localRotation, Quaternion.identity, 1f - Mathf.Exp(-5f * Time.deltaTime)); return; }
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_finished) { if (k.Confirm) Begin(); return; }
            if (_wait > 0f) { _wait -= Time.deltaTime; if (_wait <= 0f) Next(); return; }

            Vector2 was = _run.Marble;
            _run.Tick(Time.deltaTime, k.Stick);
            board.localRotation = Quaternion.Euler(_run.Tilt.y * _s.tilt, 0f, -_run.Tilt.x * _s.tilt);
            Place(_run.Marble - was);
            if (_run.Knock > 3f && Time.time > _knockAt) { _knockAt = Time.time + 0.12f; _voice.Play(_s.knock, Mathf.Clamp01(_run.Knock / 12f)); }
            if (_run.Fell) Fell(); else if (_run.Done) Through();
        }

        private void Begin()
        {
            _finished = false; _maze = 0; _left = _s.marbles; _wait = 0f;
            _seed++; Build(); Title();
        }
        private void Title() => _hud.Show(string.Format(_s.title, _maze + 1, _s.mazes, _left), _s.keys);

        /// <summary>The maze on the board: each row's blocks that touch are one long block.</summary>
        private void Build()
        {
            _run = new MazeRun(_s, _seed);
            int used = 0; float c = _s.cell;
            for (int y = 0; y < MazeRun.Down; y++)
                for (int x = 0; x < MazeRun.Across; x++)
                {
                    if (!_run.Wall(x, y)) continue;
                    int to = x; while (to + 1 < MazeRun.Across && _run.Wall(to + 1, y)) to++;
                    Transform t = From(_blocks, used++, block);
                    Vector2 a = _run.At(new Vector2Int(x, y)), b = _run.At(new Vector2Int(to, y));
                    t.localPosition = new Vector3((a.x + b.x) * 0.5f, c * 0.3f, a.y);
                    t.localScale = new Vector3((to - x + 1) * c, c * 0.6f, c);
                    bool edge = y == 0 || y == MazeRun.Down - 1 || to == 0 || x == MazeRun.Across - 1;
                    if (paints.Length > 0) t.GetComponentInChildren<Renderer>().sharedMaterial = paints[edge ? 0 : 1 + _maze % Mathf.Max(1, paints.Length - 1)];
                    x = to;
                }
            for (int i = used; i < _blocks.Count; i++) _blocks[i].gameObject.SetActive(false);
            for (int i = 0; i < _run.Holes.Count; i++) { Transform t = From(_holes, i, hole); Vector2 at = _run.At(_run.Holes[i]); t.localPosition = new Vector3(at.x, 0.03f, at.y); }
            for (int i = _run.Holes.Count; i < _holes.Count; i++) _holes[i].gameObject.SetActive(false);
            Vector2 g = _run.At(_run.Goal); goal.localPosition = new Vector3(g.x, 0.03f, g.y);
            marble.DOKill(); marble.localScale = _size; Place(Vector2.zero);
        }

        private Transform From(List<Transform> made, int i, Transform copy)
        {
            while (made.Count <= i) made.Add(Instantiate(copy, board));
            made[i].gameObject.SetActive(true);
            return made[i];
        }

        private void Place(Vector2 moved)
        {
            float r = _s.marble * _s.cell;
            marble.localPosition = new Vector3(_run.Marble.x, r, _run.Marble.y);
            if (moved.sqrMagnitude > 1e-8f) marble.localRotation = Quaternion.AngleAxis(moved.magnitude / r * Mathf.Rad2Deg, new Vector3(moved.y, 0f, -moved.x).normalized) * marble.localRotation;
        }

        private void Fell()
        {
            _left--; _voice.At(marble).Bad(_s.fall);
            marble.DOLocalMove(new Vector3(_run.FellAt.x, -_s.cell * 0.2f, _run.FellAt.y), 0.25f).SetEase(Ease.InQuad).SetLink(gameObject);
            marble.DOScale(_size * 0.2f, 0.3f).SetEase(Ease.InQuad).SetLink(gameObject);
            Title();
            if (_left <= 0) { Finish(false); return; }
            _wait = 0.7f;
        }

        private void Through()
        {
            if (_maze + 1 >= _s.mazes) { Finish(true); return; }
            _voice.At(marble).Good(_s.done);
            _wait = 0.8f;
        }

        private void Next()
        {
            if (_run.Fell) { _run.Again(); marble.DOKill(); marble.localScale = _size; Place(Vector2.zero); return; }
            _maze++; _seed++; Build(); Title();
        }

        private void Finish(bool won)
        {
            _finished = true;
            _voice.End(won, _s.win, _s.lose);
            _hud.Show(won ? _s.won : _s.lost, _s.againKeys);
            if (won) Objectives.AwardStar(_s.star);
            PlayLog.Tell("marble maze: " + (won ? "done with " + _left + " marbles left" : "lost in maze " + (_maze + 1)));
        }

        private void Stop()
        {
            _hud.Hide(); _wait = 0f; _finished = false;
            if (_run != null && marble != null) { _run.Again(); marble.DOKill(); marble.localScale = _size; Place(Vector2.zero); }
        }
    }
}
