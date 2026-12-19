using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Bridges (D-0516), at either size, on a low board against the board itself. Walking away keeps the board. The rules are
    /// <see cref="HexRun"/>. Words, sounds, how well it plays: Resources/HexSettings. Lander: Shift Jam > Mini Games > Land Bridges
    /// (D-0516).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class HexGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The board's middle, level with the cells.")] private Transform middle;
        [SerializeField] private MeshRenderer[] cells = new MeshRenderer[0];
        [SerializeField] private Material empty, red, blue;
        [SerializeField] private Transform cursor;
        [SerializeField] private float wide = 1.7f;

        private HexSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private System.Random _dice;
        private HexRun _run;
        private Interactor _asked;
        private int _at = HexRun.Cells / 2, _last = -1;
        private float _think, _since;
        private bool _told;

        private bool Playable => _s.on && cells.Length == HexRun.Cells && (!NetSession.InParty || _s.online);

        private void Awake() { _s = HexSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _dice = new System.Random(System.Environment.TickCount); cursor.gameObject.SetActive(false); if (Playable) Fresh(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { cursor.gameObject.SetActive(true); Point(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); } }
            if (_last >= 0 && _since < 0.25f) { _since += Time.deltaTime; Vector3 p = cells[_last].transform.localPosition; p.y = Mathf.Lerp(0.9f, 0f, Mathf.Clamp01(_since / 0.2f)); cells[_last].transform.localPosition = p; }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Fresh(); cursor.gameObject.SetActive(true); Title(); } return; }
            int was = _at; if (k.Step != Vector2Int.zero) _at = Mathf.Clamp(_at % HexRun.Side + k.Step.x, 0, HexRun.Side - 1) + Mathf.Clamp(_at / HexRun.Side + k.Step.y, 0, HexRun.Side - 1) * HexRun.Side; bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int c = Pointed(k.Pointer); on = c >= 0; if (on) _at = c; } if (was != _at) Point();
            if (_run.Turn == 2) { if ((_think -= Time.deltaTime) <= 0f) Put(_run.Think(_s.mistakes, _dice)); return; }
            if (!(k.Confirm || (k.Click && on))) return; if (_run.Is[_at] != 0) _voice.Play(_s.refused); else Put(_at);
        }

        private void Put(int cell) { if (!_run.Put(cell)) return; if (_last >= 0) Level(_last); _last = cell; _since = 0f; _think = _s.answerSeconds; cells[cell].sharedMaterial = _run.Is[cell] == 1 ? red : blue; if (_run.Winner != 0) Finish(); else { _voice.At(cells[cell].transform).Play(_s.put); Title(); } }
        private void Level(int cell) { Vector3 p = cells[cell].transform.localPosition; p.y = 0f; cells[cell].transform.localPosition = p; }
        private void Point() { Vector3 p = HexRun.At(_at, wide); p.y = cursor.localPosition.y; cursor.localPosition = p; }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(middle.up, middle.position).Raycast(ray, out float far)) return -1; Vector3 p = middle.InverseTransformPoint(ray.GetPoint(far)); p.y = 0f;
            int best = -1; float near = wide * 0.58f; for (int i = 0; i < HexRun.Cells; i++) { float d = (HexRun.At(i, wide) - p).magnitude; if (d < near) { near = d; best = i; } } return best;
        }

        private void Fresh() { _run = new HexRun(); _told = false; for (int i = 0; i < cells.Length; i++) { cells[i].sharedMaterial = empty; Level(i); } _last = -1; }
        private void Title() => _hud.Show(_run.Winner == 1 ? _s.won : _run.Winner == 2 ? _s.lost : _run.Turn == 1 ? _s.yours : _s.theirs, _told ? _s.againKeys : _s.keys);
        private void Finish() { _told = true; cursor.gameObject.SetActive(false); bool won = _run.Winner == 1; _voice.End(won, _s.win, _s.lose); if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("bridges", 100 - _run.Stones); } Title(); PlayLog.Tell("bridges: " + (won ? "won" : "lost") + " after " + _run.Stones + " stones"); }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_told && Playable) Fresh(); }
    }
}
