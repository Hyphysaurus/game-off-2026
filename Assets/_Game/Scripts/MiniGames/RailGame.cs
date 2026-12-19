using System.Collections.Generic;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The rail puzzle (D-0472), at either size: turn the pieces until the train gets to the station; three boards against the clock.
    /// The rules are <see cref="RailRun"/>. Numbers, words, sounds: Resources/RailSettings.
    /// Lander: Shift Jam > Mini Games > Land Rail Puzzle (D-0472).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class RailGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square; x and z run along the squares, y is up.")] private Transform corner;
        [SerializeField] private float step = 3f;
        [SerializeField, Tooltip("In the order of RailRun's cells.")] private MeshFilter[] pieces = new MeshFilter[0];
        [SerializeField] private Mesh straight, bend;
        [SerializeField, Tooltip("Rails that are not joined to the train, and those that are.")] private Material plain, joined;
        [SerializeField, Tooltip("It drives along its +z, its wheels at its pivot.")] private Transform train;
        [SerializeField] private Transform station, cursor;

        private RailSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly List<Vector3> _road = new List<Vector3>();
        private MeshRenderer[] _looks;
        private Material[] _gold, _grey;
        private float[] _angle;
        private RailRun _run;
        private Interactor _asked;
        private int _board, _at = 12;
        private float _left, _drive;
        private bool _over;

        private bool Playable => _s.on && pieces.Length == RailRun.Cells && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = RailSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _looks = new MeshRenderer[pieces.Length]; _angle = new float[pieces.Length]; for (int i = 0; i < pieces.Length; i++) _looks[i] = pieces[i].GetComponent<MeshRenderer>();
            if (pieces.Length > 0) { Material sleepers = _looks[0].sharedMaterials[1]; _grey = new[] { plain, sleepers }; _gold = new[] { joined, sleepers }; } Lay(0, 1); cursor.gameObject.SetActive(false);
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { Begin(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            for (int i = 0; i < pieces.Length; i++) { float to = _run.Turn[i] * 90f; if (Mathf.Abs(Mathf.DeltaAngle(_angle[i], to)) < 0.1f) continue; _angle[i] = Mathf.MoveTowardsAngle(_angle[i], to, 600f * Time.deltaTime); pieces[i].transform.localRotation = Quaternion.Euler(0f, _angle[i], 0f); }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_over) { if (k.Confirm) Begin(); return; }
            if (_run.Done) { Drive(); return; }
            _left -= Time.deltaTime; _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_left)), "{0}"); if (_left <= 0f) { Finish(false); return; }
            _at = Mathf.Clamp(_at % RailRun.Side + k.Step.x, 0, RailRun.Side - 1) + Mathf.Clamp(_at / RailRun.Side + k.Step.y, 0, RailRun.Side - 1) * RailRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; }
            cursor.localPosition = Square(_at % RailRun.Side, _at / RailRun.Side, cursor.localPosition.y); if (!(k.Confirm || (k.Click && on))) return;
            _run.TurnOne(_at); _voice.At(cursor).Play(_s.turn); Paint(); if (_run.Done) Depart();
        }

        private Vector3 Square(float x, float y, float high) => new Vector3(x * step, high, y * step);
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z); return x < 0 || y < 0 || x >= RailRun.Side || y >= RailRun.Side ? -1 : y * RailRun.Side + x;
        }

        private void Begin() { _left = _s.seconds; _over = false; Lay(0, System.Environment.TickCount); cursor.gameObject.SetActive(true); Title(); }
        private void Title() { _hud.Show(string.Format(_s.title, _board + 1, _s.lengths.Length), _s.keys); _hud.Seconds(Mathf.CeilToInt(_left), "{0}"); }
        private void Lay(int board, int seed)
        {
            _board = board; _run = new RailRun(_s.lengths[board], seed); for (int i = 0; i < pieces.Length; i++) { pieces[i].sharedMesh = _run.Bend[i] ? bend : straight; _angle[i] = _run.Turn[i] * 90f; pieces[i].transform.localRotation = Quaternion.Euler(0f, _angle[i], 0f); }
            train.localPosition = Square(-1.1f, _run.From, train.localPosition.y); train.localRotation = Quaternion.Euler(0f, 90f, 0f); station.localPosition = Square(RailRun.Side + 0.15f, _run.To, station.localPosition.y); Paint();
        }
        private void Paint() { for (int i = 0; i < _looks.Length; i++) { Material[] want = _run.Joined.Contains(i) ? _gold : _grey; if (_looks[i].sharedMaterial != want[0]) _looks[i].sharedMaterials = want; } }

        /// <summary>The rails are joined: the train drives them, then comes the next board.</summary>
        private void Depart()
        {
            _voice.Play(_s.joined); cursor.gameObject.SetActive(false); _road.Clear(); float high = train.localPosition.y; _road.Add(Square(-1.1f, _run.From, high)); _road.Add(Square(-0.5f, _run.From, high)); int side = 3; _drive = 0f;
            foreach (int cell in _run.Joined)
            {
                Vector3 mid = Square(cell % RailRun.Side, cell / RailRun.Side, high); int leaves = _run.Leaves(cell, side); Vector3 a = mid + Edge(side), b = mid + Edge(leaves);
                if (_run.Bend[cell]) for (int i = 1; i <= 5; i++) { float t = i / 6f; _road.Add(Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, b, t), t)); } _road.Add(b); side = (leaves + 2) % 4;
            }
        }
        private Vector3 Edge(int side) => new Vector3(side == 1 ? 0.5f : side == 3 ? -0.5f : 0f, 0f, side == 0 ? 0.5f : side == 2 ? -0.5f : 0f) * step;

        private void Drive()
        {
            _drive += _s.trainSpeed * Time.deltaTime; float rest = _drive;
            for (int i = 1; i < _road.Count; i++)
            {
                Vector3 way = _road[i] - _road[i - 1]; float far = way.magnitude; if (rest > far) { rest -= far; continue; }
                train.localPosition = _road[i - 1] + way * (rest / Mathf.Max(0.001f, far)); train.localRotation = Quaternion.Slerp(train.localRotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-18f * Time.deltaTime)); return;
            }
            if (_board + 1 >= _s.lengths.Length) { Finish(true); return; }
            _left += _s.more; Lay(_board + 1, System.Environment.TickCount); cursor.gameObject.SetActive(true); Title();
        }

        private void Finish(bool won)
        {
            _over = true; cursor.gameObject.SetActive(false); int left = Mathf.Max(0, Mathf.FloorToInt(_left)); if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("rails", left); }
            _voice.End(won, _s.win, _s.lose); _hud.Show(won ? string.Format(_s.won, left) : string.Format(_s.late, _board + 1, _s.lengths.Length), _s.againKeys); PlayLog.Tell("rail puzzle: " + (won ? "done, " + left + " s left" : "out of time on board " + (_board + 1)));
        }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); }
    }
}
