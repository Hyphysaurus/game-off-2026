using System.Collections.Generic;
using Playtest;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Picture by numbers (D-0507), at either size, on a low board. Walking away keeps the picture. The rules are <see cref="PictRun"/>.
    /// Pictures, words, sounds: Resources/PictSettings. Lander: Shift Jam > Mini Games > Land Picture By Numbers (D-0507).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PictGame : MonoBehaviour, IInteractable
    {
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the far left square; x runs to the right, z is negative towards the player, y is up.")] private Transform corner;
        [SerializeField] private float step = 1.4f;
        [SerializeField, Tooltip("One for each square, row by row from the far one.")] private MeshRenderer[] squares = new MeshRenderer[0];
        [SerializeField] private GameObject[] crosses = new GameObject[0];
        [SerializeField, Tooltip("Eight each.")] private TextMeshPro[] rows = new TextMeshPro[0], columns = new TextMeshPro[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private Color paper = Color.white, ink = new Color(0.16f, 0.18f, 0.24f), open = new Color(0.1f, 0.1f, 0.12f), fits = new Color(0.55f, 0.6f, 0.62f);

        private PictSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private MaterialPropertyBlock _block;
        private PictRun _run;
        private Interactor _asked;
        private int _at, _picture;
        private bool _told;

        private bool Playable => _s.on && _s.pictures.Length > 0 && squares.Length == PictRun.Cells && crosses.Length == PictRun.Cells && rows.Length == PictRun.Side && columns.Length == PictRun.Side && (!NetSession.InParty || _s.online);

        private void Awake() { _s = PictSettings.Load(); _block = new MaterialPropertyBlock(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) Lay(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { cursor.gameObject.SetActive(true); Point(); Title(); if (!Objectives.HasStar(_s.star) && _s.how.Length > 0) { Example(); Toasts.ShowFor(who, _s.how); } } }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Next(); cursor.gameObject.SetActive(true); Title(); } return; }
            int was = _at; _at = Mathf.Clamp(_at % PictRun.Side + k.Step.x, 0, PictRun.Side - 1) + Mathf.Clamp(_at / PictRun.Side - k.Step.y, 0, PictRun.Side - 1) * PictRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; } if (was != _at) Point();
            if (k.Alt) { _run.Set(_at, PictRun.Cell.Crossed); _voice.At(cursor).Play(_s.cross); } else if (k.Confirm || (k.Click && on)) { _run.Set(_at, PictRun.Cell.Painted); _voice.At(cursor).Play(_s.paint); } else return;
            Show(); if (_run.Done) Finish();
        }

        private void Point() => cursor.localPosition = new Vector3(_at % PictRun.Side * step, cursor.localPosition.y, -(_at / PictRun.Side) * step);
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(-p.z);
            return x < 0 || y < 0 || x >= PictRun.Side || y >= PictRun.Side ? -1 : y * PictRun.Side + x;
        }

        /// <summary>D-0554: the first picture's full row painted, if nothing is on the board yet (his note: "not entirely sure how this works here?").</summary>
        private void Example()
        {
            if (_picture != 0 || _told || System.Array.Exists(_run.At, c => c != PictRun.Cell.Empty)) return;
            for (int y = 0; y < PictRun.Side; y++) { List<int> runs = _run.Runs(true, y, false); if (runs.Count != 1 || runs[0] != PictRun.Side) continue; for (int x = 0; x < PictRun.Side; x++) _run.Set(y * PictRun.Side + x, PictRun.Cell.Painted); Show(); return; }
        }

        private void Lay() { _run = new PictRun(_s.pictures[_picture].rows); _told = false; for (int i = 0; i < PictRun.Side; i++) { rows[i].text = Words(_run.Runs(true, i, false), "  "); columns[i].text = Words(_run.Runs(false, i, false), "\n"); } Show(); }
        public static string Words(List<int> runs, string between) => string.Join(between, runs);

        /// <summary>The numbers of a line that fits turn pale; the finished picture gets its own colour.</summary>
        private void Show()
        {
            for (int i = 0; i < squares.Length; i++) { bool painted = _run.At[i] == PictRun.Cell.Painted; _block.SetColor(Tint, painted ? _told ? _s.pictures[_picture].colour : ink : paper); squares[i].SetPropertyBlock(_block); bool x = !_told && _run.At[i] == PictRun.Cell.Crossed; if (crosses[i].activeSelf != x) crosses[i].SetActive(x); }
            for (int i = 0; i < PictRun.Side; i++) { rows[i].color = _run.Fits(true, i) ? fits : open; columns[i].color = _run.Fits(false, i) ? fits : open; }
        }
        private void Title() => _hud.Show(string.Format(_s.title, _picture + 1, _s.pictures.Length), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); Show(); bool last = _picture + 1 >= _s.pictures.Length; _voice.Next(last, _s.win, _s.picture); MiniGameScores.Keep("pictures", _picture + 1); PlayLog.Tell("picture by numbers: " + _s.pictures[_picture].name);
            _hud.Show(string.Format(_s.found, _s.pictures[_picture].name), _s.nextKeys); if (!last) return; Objectives.AwardStar(_s.star); Toasts.ShowFor(session.User, string.Format(_s.all, _s.pictures.Length));
        }
        private void Next() { _picture = (_picture + 1) % _s.pictures.Length; Lay(); }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_told && Playable) Next(); }
    }
}
