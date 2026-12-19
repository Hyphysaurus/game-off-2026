using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Light and mirrors (D-0510), at either size, on a low board. Walking away keeps the board. The rules are <see cref="BeamRun"/>.
    /// Boards, words, sounds: Resources/BeamSettings. Lander: Shift Jam > Mini Games > Land Light And Mirrors (D-0510).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BeamGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the far left square; x runs to the right, z is negative towards the player, y is up.")] private Transform corner;
        [SerializeField] private float step = 1.7f;
        [SerializeField, Tooltip("As many as the fullest board has.")] private Transform[] mirrors = new Transform[0], blocks = new Transform[0];
        [SerializeField, Tooltip("Their first child is shown when the light goes through.")] private Transform[] crystals = new Transform[0];
        [SerializeField, Tooltip("Bars of length one along z.")] private Transform[] rays = new Transform[0];
        [SerializeField] private Transform lamp, cursor;

        private BeamSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly int[] _mirrorAt = new int[BeamRun.Cells];
        private BeamRun _run;
        private Interactor _asked;
        private int _at = BeamRun.Cells / 2, _board;
        private bool _told;

        private bool Playable => _s.on && _s.boards.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BeamSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) Lay(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { cursor.gameObject.SetActive(true); Point(); Title(); } }
            if (!session.Active) return;
            for (int i = 0; i < BeamRun.Cells; i++) if (_run.Mirror(i)) { Transform m = mirrors[_mirrorAt[i]]; m.localRotation = Quaternion.RotateTowards(m.localRotation, Lean(_run.Is(i)), 720f * Time.deltaTime); }
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Next(); cursor.gameObject.SetActive(true); Title(); } return; }
            if (k.Alt) { if (_run.Turns > 0) { _run.Again(); _voice.At(cursor).Play(_s.turn); Shine(); Title(); } return; }
            int was = _at; _at = Mathf.Clamp(_at % BeamRun.Side + k.Step.x, 0, BeamRun.Side - 1) + Mathf.Clamp(_at / BeamRun.Side - k.Step.y, 0, BeamRun.Side - 1) * BeamRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; } if (was != _at) Point();
            if (!(k.Confirm || (k.Click && on))) return; int had = _run.Found; if (!_run.Turn(_at)) return; Shine(); if (_run.Done) Finish(); else { if (_run.Found > had) _voice.At(cursor).Good(_s.lit); else _voice.At(cursor).Play(_s.turn); Title(); }
        }

        /// <summary>A slash runs from near left to far right, so its bar is turned by 45 degrees; the other one the other way.</summary>
        public static Quaternion Lean(char mirror) => Quaternion.Euler(0f, mirror == '1' ? 45f : -45f, 0f);
        private Vector3 Square(int cell) => new Vector3(cell % BeamRun.Side * step, 0f, -(cell / BeamRun.Side) * step);
        private void Point() { Vector3 p = Square(_at); p.y = cursor.localPosition.y; cursor.localPosition = p; }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(-p.z);
            return x < 0 || y < 0 || x >= BeamRun.Side || y >= BeamRun.Side ? -1 : y * BeamRun.Side + x;
        }

        private void Lay() { _run = new BeamRun(_s.boards[_board]); _told = false; Set(_run, step, mirrors, blocks, crystals, lamp, _mirrorAt); Shine(); }
        public static void Set(BeamRun run, float step, Transform[] mirrors, Transform[] blocks, Transform[] crystals, Transform lamp, int[] mirrorAt)
        {
            int m = 0, b = 0, c = 0; for (int i = 0; i < BeamRun.Cells; i++)
            {
                Transform t = run.Mirror(i) ? m < mirrors.Length ? mirrors[m] : null : run.Is(i) == '#' ? b < blocks.Length ? blocks[b++] : null : run.Is(i) == 'o' ? c < crystals.Length ? crystals[c++] : null : null; if (t == null) continue;
                if (run.Mirror(i)) { mirrorAt[i] = m++; t.localRotation = Lean(run.Is(i)); } t.gameObject.SetActive(true); t.localPosition = new Vector3(i % BeamRun.Side * step, 0f, -(i / BeamRun.Side) * step);
            }
            for (; m < mirrors.Length; m++) mirrors[m].gameObject.SetActive(false); for (; b < blocks.Length; b++) blocks[b].gameObject.SetActive(false); for (; c < crystals.Length; c++) crystals[c].gameObject.SetActive(false); lamp.localPosition = new Vector3(-step, 0f, -run.Row * step);
        }
        private void Shine() => Light(_run, step, rays, crystals);
        public static void Light(BeamRun run, float step, Transform[] rays, Transform[] crystals)
        {
            int n = 0; for (int i = 0; i + 1 < run.Path.Count && n < rays.Length; i++) { Vector2 a = run.Path[i] * step, b = run.Path[i + 1] * step; float far = (b - a).magnitude; if (far < 0.01f) continue; Transform r = rays[n++]; r.gameObject.SetActive(true); r.localPosition = new Vector3((a.x + b.x) * 0.5f, r.localPosition.y, -(a.y + b.y) * 0.5f); r.localRotation = Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, a.y - b.y)); Vector3 size = r.localScale; size.z = far + size.x; r.localScale = size; }
            for (; n < rays.Length; n++) rays[n].gameObject.SetActive(false); int c = 0; for (int i = 0; i < BeamRun.Cells && c < crystals.Length; i++) if (run.Is(i) == 'o') crystals[c++].GetChild(0).gameObject.SetActive(run.Lit[i]);
        }
        private void Title() => _hud.Show(string.Format(_s.title, _board + 1, _s.boards.Length, _run.Found, _run.Crystals, _run.Turns), _told ? _s.nextKeys : _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); bool last = _board + 1 >= _s.boards.Length; _voice.Next(last, _s.win, _s.board); MiniGameScores.Keep("mirrors", _board + 1); Title(); PlayLog.Tell("light and mirrors: board " + (_board + 1) + " with " + _run.Turns + " turns"); if (!last) return; Objectives.AwardStar(_s.star); Toasts.ShowFor(session.User, string.Format(_s.all, _s.boards.Length));
        }
        private void Next() { _board = (_board + 1) % _s.boards.Length; Lay(); }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_told && Playable) Next(); }
    }
}
