using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The parking jam (D-0447), at either size: drive the toy cars out of the way until the lit one gets out of the gap. The
    /// boards go on from the last one solved on this save. The rules are <see cref="JamRun"/>; boards, numbers, words, sounds:
    /// Resources/JamSettings. Lander: Shift Jam > Mini Games > Land Parking Jam (D-0447).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class JamGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the board's surface; the far row is at its +z.")] private Transform middle;
        [SerializeField, Tooltip("The car that has to get out. Every car's nose is at its +z.")] private Transform first;
        [SerializeField, Tooltip("Two places long.")] private Transform[] shorts = new Transform[0];
        [SerializeField, Tooltip("Three places long.")] private Transform[] longs = new Transform[0];
        [SerializeField, Tooltip("The chosen place, one unit wide.")] private Transform mark;
        [SerializeField, Tooltip("Lies under the car that has to get out, one unit wide.")] private Transform lit;

        private JamSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private JamRun _run;
        private Transform[] _bodies = new Transform[0];
        private Interactor _asked;
        private Vector2Int _at;
        private int _board, _held = -1;
        private float _out;   // seconds since the car got out
        private Plane _plane;

        private bool Playable => _s.on && _s.boards.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = JamSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _plane = new Plane(Vector3.up, middle.position); mark.gameObject.SetActive(false); }
        private void Start() { if (_s.boards.Length > 0) Board(Mathf.Min(MiniGameScores.Best("jam"), _s.boards.Length - 1)); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { _held = -1; _at = new Vector2Int(_run.Cars[0].X, _run.Cars[0].Y); Words(); Place(1000f); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Won)
            {
                _out += Time.deltaTime; Place(Time.deltaTime);
                if (_out > _s.outSeconds + 0.5f) { Board((_board + 1) % _s.boards.Length); Words(); Place(1000f); }
                return;
            }
            if (k.Alt) { _run.Reset(); _held = -1; _voice.Play(_s.take); Words(); }
            else if (k.HasPointer && (k.PointerMoved || k.Click)) Point(k);
            if (_run.Won) { Solved(); return; }
            if (k.Step != Vector2Int.zero) Step(new Vector2Int(k.Step.x, -k.Step.y));
            if (k.Confirm) Take(_held >= 0 ? -1 : _run.At(_at.x, _at.y));
            if (_run.Won) { Solved(); return; }
            Place(Time.deltaTime);
        }

        private void Point(MiniGameInput k)
        {
            Ray ray = session.View.ScreenPointToRay(k.Pointer); if (!_plane.Raycast(ray, out float far)) return;
            Vector3 p = middle.InverseTransformPoint(ray.GetPoint(far)) / _s.cell; var at = new Vector2Int(Mathf.FloorToInt(p.x + JamRun.Size * 0.5f), Mathf.FloorToInt(JamRun.Size * 0.5f - p.z));
            if (at.x < 0 || at.y < 0 || at.x >= JamRun.Size || at.y >= JamRun.Size) return;
            if (!k.Click) { if (_held < 0) _at = at; return; }
            int there = _run.At(at.x, at.y);
            if (there >= 0) { _at = at; Take(there == _held ? -1 : there); return; }
            if (_held >= 0) Drive(_run.Toward(_held, at.x, at.y));
        }

        private void Step(Vector2Int by)
        {
            if (_held < 0) { _at.x = Mathf.Clamp(_at.x + by.x, 0, JamRun.Size - 1); _at.y = Mathf.Clamp(_at.y + by.y, 0, JamRun.Size - 1); return; }
            int along = _run.Cars[_held].Across ? by.x : by.y; if (along != 0) Drive(along);
        }

        private void Drive(int by)
        {
            if (by == 0) return;
            int went = _run.Drive(_held, by); _voice.Play(went != 0 ? _s.move : _s.stuck);
            _at = new Vector2Int(_run.Cars[_held].X, _run.Cars[_held].Y); Words();
        }

        private void Take(int car) { if (car == _held) return; _held = car; _voice.Play(_s.take); Words(); }

        private void Solved()
        {
            _out = 0f; _held = -1; _voice.Good(_s.done);
            MiniGameScores.Keep("jam", _board + 1);
            int solved = Mathf.Max(_board + 1, MiniGameScores.Best("jam")); bool had = Objectives.HasStar(_s.star);
            if (solved >= _s.starBoards) Objectives.AwardStar(_s.star);
            string words = string.Format(_s.solved, _run.Moves, _s.boards[_board].best);
            if (_board == _s.boards.Length - 1) words += "\n" + _s.all; else if (!had && solved < _s.starBoards) words += "\n" + string.Format(_s.starHint, solved, _s.starBoards);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            PlayLog.Tell("parking jam: board " + (_board + 1) + " in " + _run.Moves + " moves");
        }

        private void Words() => _hud.Show(string.Format(_s.title, _board + 1, _s.boards.Length, _run.Moves, _s.boards[_board].best), _held >= 0 ? _s.held : _s.pick);

        private void Board(int board)
        {
            _board = board; _run = new JamRun(_s.boards[board].cells); _held = -1; _out = 0f; _at = new Vector2Int(_run.Cars[0].X, _run.Cars[0].Y);
            _bodies = new Transform[_run.Cars.Count]; int few = 0, many = 0;
            foreach (Transform t in shorts) t.gameObject.SetActive(false); foreach (Transform t in longs) t.gameObject.SetActive(false);
            for (int i = 0; i < _bodies.Length; i++)
            {
                _bodies[i] = i == 0 ? first : _run.Cars[i].Long == 2 ? shorts[few++ % shorts.Length] : longs[many++ % longs.Length];
                _bodies[i].gameObject.SetActive(true); _bodies[i].localRotation = Quaternion.Euler(0f, _run.Cars[i].Across ? 90f : 0f, 0f);
            }
            Place(1000f);
        }

        private Vector3 Spot(float x, float y) => new Vector3((x - JamRun.Size * 0.5f) * _s.cell, 0f, (JamRun.Size * 0.5f - y) * _s.cell);

        private void Place(float dt)
        {
            for (int i = 0; i < _bodies.Length; i++)
            {
                JamRun.Car c = _run.Cars[i]; Vector3 to = Spot(c.X + (c.Across ? c.Long * 0.5f : 0.5f), c.Y + (c.Across ? 0.5f : c.Long * 0.5f));
                if (i == 0 && _run.Won) to += Vector3.right * (_s.cell * 4f * Mathf.Clamp01(_out / _s.outSeconds));
                if (i == _held) to += Vector3.up * 0.35f;
                _bodies[i].localPosition = Vector3.MoveTowards(_bodies[i].localPosition, to, _s.drive * _s.cell * dt);
            }
            lit.localPosition = new Vector3(first.localPosition.x, lit.localPosition.y, first.localPosition.z);
            bool seen = session.Active && !_run.Won; if (mark.gameObject.activeSelf != seen) mark.gameObject.SetActive(seen); if (!seen) return;
            int over = _held >= 0 ? _held : _run.At(_at.x, _at.y);
            Vector2 size = over < 0 ? Vector2.one : _run.Cars[over].Across ? new Vector2(_run.Cars[over].Long, 1f) : new Vector2(1f, _run.Cars[over].Long);
            Vector3 at = over < 0 ? Spot(_at.x + 0.5f, _at.y + 0.5f) : _bodies[over].localPosition;
            mark.localPosition = new Vector3(at.x, mark.localPosition.y, at.z); mark.localScale = new Vector3(size.x * _s.cell, mark.localScale.y, size.y * _s.cell);
        }

        /// <summary>The cars stay as they were left.</summary>
        private void Stop() { _hud.Hide(); _held = -1; if (mark != null) mark.gameObject.SetActive(false); if (_run != null && _run.Won && _out > 0f) Board((_board + 1) % _s.boards.Length); }
    }
}
