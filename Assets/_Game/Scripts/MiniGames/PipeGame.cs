using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Water the flowers (D-0505), at either size, on a low board: pipes to turn until the water from the tap is everywhere. Walking
    /// away keeps the puzzle. The rules are <see cref="PipeRun"/>. Numbers, words, sounds: Resources/PipeSettings. Lander: Shift Jam >
    /// Mini Games > Land Water The Flowers (D-0505).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PipeGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square; x and z run along the squares, y is up.")] private Transform corner;
        [SerializeField] private float step = 2f;
        [SerializeField, Tooltip("One for each square, row by row. Children: the middle, the four arms (up, right, down, left), the flower.")] private Transform[] pieces = new Transform[0];
        [SerializeField] private Material dry, wet;
        [SerializeField] private Transform cursor;

        private PipeSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private MeshRenderer[,] _pipes;
        private float[] _angle;
        private PipeRun _run;
        private Interactor _asked;
        private int _at = PipeRun.Tap;
        private bool _told;

        private bool Playable => _s.on && pieces.Length == PipeRun.Cells && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = PipeSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (!Playable) return;
            _pipes = new MeshRenderer[pieces.Length, 5]; _angle = new float[pieces.Length]; for (int i = 0; i < pieces.Length; i++) for (int k = 0; k < 5; k++) _pipes[i, k] = pieces[i].GetChild(k).GetComponent<MeshRenderer>(); Fresh();
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_run.Won) Fresh(); cursor.gameObject.SetActive(true); Point(); Title(); } }
            if (!session.Active) return;
            for (int i = 0; i < pieces.Length; i++) { float to = _run.Turned[i] * 90f; if (_angle[i] == to) continue; _angle[i] = Mathf.Repeat(Mathf.MoveTowardsAngle(_angle[i], to, _s.turnSpeed * Time.deltaTime), 360f); if (Mathf.Abs(Mathf.DeltaAngle(_angle[i], to)) < 0.5f) _angle[i] = to; pieces[i].localRotation = Quaternion.Euler(0f, _angle[i], 0f); }
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Fresh(); cursor.gameObject.SetActive(true); Title(); } return; }
            int was = _at; _at = Mathf.Clamp(_at % PipeRun.Side + k.Step.x, 0, PipeRun.Side - 1) + Mathf.Clamp(_at / PipeRun.Side + k.Step.y, 0, PipeRun.Side - 1) * PipeRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; } if (was != _at) Point();
            int by = k.Alt ? -1 : k.Confirm || (k.Click && on) ? 1 : 0; if (by == 0) return; int had = _run.Watered; _run.Turn(_at, by); Show(); if (_run.Won) Finish(); else { if (_run.Watered > had) _voice.At(cursor).Good(_s.flower); else _voice.At(cursor).Play(_s.turn); Title(); }
        }

        private void Point() => cursor.localPosition = new Vector3(_at % PipeRun.Side * step, cursor.localPosition.y, _at / PipeRun.Side * step);
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z);
            return x < 0 || y < 0 || x >= PipeRun.Side || y >= PipeRun.Side ? -1 : y * PipeRun.Side + x;
        }

        private void Fresh()
        {
            _run = new PipeRun(System.Environment.TickCount); _told = false;
            for (int i = 0; i < pieces.Length; i++) { for (int w = 0; w < 4; w++) _pipes[i, w + 1].gameObject.SetActive((_run.Shape[i] >> w & 1) != 0); pieces[i].GetChild(5).gameObject.SetActive(_run.Flower(i)); _angle[i] = _run.Turned[i] * 90f; pieces[i].localRotation = Quaternion.Euler(0f, _angle[i], 0f); }
            Show();
        }
        /// <summary>Blue where the water is; a flower with water stands up.</summary>
        private void Show() { for (int i = 0; i < pieces.Length; i++) { Material m = _run.Wet[i] ? wet : dry; for (int k = 0; k < 5; k++) if (_pipes[i, k].sharedMaterial != m) _pipes[i, k].sharedMaterial = m; pieces[i].GetChild(5).localScale = Vector3.one * (_run.Wet[i] ? 1f : 0.55f); } }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Watered, _run.Flowers, _run.Turns), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); MiniGameScores.Keep("pipes", Mathf.Max(1, 999 - _run.Turns)); _hud.Show(string.Format(_s.won, _run.Turns), _s.againKeys); PlayLog.Tell("water the flowers: done with " + _run.Turns + " turns");
        }
        private void Stop()
        {
            _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); _told = false; if (_run == null || _angle == null) return;
            for (int i = 0; i < pieces.Length; i++) if (pieces[i] != null) { _angle[i] = _run.Turned[i] * 90f; pieces[i].localRotation = Quaternion.Euler(0f, _angle[i], 0f); }
        }
    }
}
