using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Marble solitaire (D-0473), at either size. Jumps can be taken back; walking away keeps the board as it is. The rules are
    /// <see cref="PegRun"/>. Numbers, words, sounds: Resources/PegSettings. Lander: Shift Jam > Mini Games > Land Marble Solitaire
    /// (D-0473).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PegGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Where the near left corner of the 7 x 7 square is; x and z run along the holes, y is up.")] private Transform corner;
        [SerializeField] private float step = 1.7f;
        [SerializeField, Tooltip("32.")] private Transform[] marbles = new Transform[0];
        [SerializeField] private Transform cursor;

        private PegSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private PegRun _run;
        private Interactor _asked;
        private int[] _on;   // which marble lies at each cell, -1 none
        private int _at = PegRun.Middle - 2, _held = -1, _flies = -1, _from, _gone = -1;
        private float _way, _high;
        private bool _told;

        private bool Playable => _s.on && marbles.Length == 32 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = PegSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _high = marbles.Length > 0 ? marbles[0].localPosition.y : 0f; _on = new int[PegRun.Cells]; if (marbles.Length == 32) Lay(); cursor.gameObject.SetActive(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_told) Lay(); Title(); cursor.gameObject.SetActive(true); if (_run.Jumps == 0 && !Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            if (_flies >= 0) { Fly(); return; } if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (k.Alt) { TakeBack(); return; }
            if (_told) { if (k.Confirm) { Lay(); Title(); } return; }
            int pointed = k.HasPointer && (k.PointerMoved || k.Click) ? Pointed(k.Pointer) : -1;
            if (_held >= 0)
            {
                int way = k.Step.x != 0 ? k.Step.x : k.Step.y * PegRun.Side; if (k.Click && pointed >= 0) { if (pointed == _held) way = 0; else foreach (int w in PegRun.Ways) if (_held + w * 2 == pointed) way = w; }
                if (way != 0) { if (_run.Can(_held, way)) Jump(way); else _voice.Play(_s.refused); } else if (k.Confirm || k.Click) { _held = -1; Place(_at, 0f); _voice.At(cursor).Play(_s.lift); Title(); }
                return;
            }
            Step(k.Step); if (pointed >= 0) _at = pointed; cursor.localPosition = Square(_at, cursor.localPosition.y); if (!k.Confirm && !(k.Click && pointed >= 0)) return;
            bool can = false; foreach (int w in PegRun.Ways) can |= _run.Can(_at, w); if (!can) { _voice.Play(_s.refused); return; } _held = _at; Place(_at, step * 0.7f); _voice.At(cursor).Play(_s.lift); Title();
        }

        /// <summary>One hole on; over a missing corner it stays where it is.</summary>
        private void Step(Vector2Int by) { int x = _at % PegRun.Side + by.x, y = _at / PegRun.Side + by.y; if (x < 0 || y < 0 || x >= PegRun.Side || y >= PegRun.Side) return; if (PegRun.Hole(y * PegRun.Side + x)) _at = y * PegRun.Side + x; else if (PegRun.Hole(y * PegRun.Side + _at % PegRun.Side)) _at = y * PegRun.Side + _at % PegRun.Side; }
        private Vector3 Square(int cell, float high) => new Vector3(cell % PegRun.Side * step, high, cell / PegRun.Side * step);
        private void Place(int cell, float up) { if (_on[cell] >= 0) marbles[_on[cell]].localPosition = Square(cell, _high + up); }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z); return x < 0 || y < 0 || x >= PegRun.Side || y >= PegRun.Side || !PegRun.Hole(y * PegRun.Side + x) ? -1 : y * PegRun.Side + x;
        }

        private void Jump(int way) { int from = _held, over = from + way, to = over + way; if (!_run.Go(from, way)) return; _held = -1; _flies = _on[from]; _from = from; _at = to; _way = 0f; _gone = _on[over]; _on[to] = _on[from]; _on[from] = _on[over] = -1; }
        private void Fly()
        {
            _way = Mathf.Min(1f, _way + Time.deltaTime / _s.jumpSeconds); marbles[_flies].localPosition = Vector3.Lerp(Square(_from, _high), Square(_at, _high), _way) + Vector3.up * (step * (0.7f * (1f - _way) + Mathf.Sin(_way * Mathf.PI) * 0.6f)); if (_way < 1f) return;
            if (_gone >= 0) marbles[_gone].gameObject.SetActive(false); _flies = _gone = -1; _voice.Play(_s.jump); cursor.localPosition = Square(_at, cursor.localPosition.y); Title();
            if (_run.Left <= _s.starLeft) Objectives.AwardStar(_s.star); if (_run.Over) Finish();
        }
        private void TakeBack()
        {
            if (_held >= 0) { _held = -1; Place(_at, 0f); Title(); return; } if (!_run.Back(out PegRun.Jump j)) { _voice.Play(_s.refused); return; }
            _told = false; _on[j.From] = _on[j.To]; _on[j.To] = -1; for (int i = 0; i < marbles.Length; i++) if (!marbles[i].gameObject.activeSelf) { _on[j.Over] = i; marbles[i].gameObject.SetActive(true); break; }
            Place(j.From, 0f); Place(j.Over, 0f); _at = j.From; cursor.localPosition = Square(_at, cursor.localPosition.y); _voice.At(cursor).Play(_s.lift); Title();
        }

        private void Lay() { _run = new PegRun(); _told = false; _held = _flies = _gone = -1; for (int i = 0, n = 0; i < _on.Length; i++) { _on[i] = _run.Full(i) ? n++ : -1; if (_on[i] >= 0) { marbles[_on[i]].gameObject.SetActive(true); Place(i, 0f); } } }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Left), _held >= 0 ? _s.heldKeys : _s.keys);
        private void Finish()
        {
            _told = true; bool good = _run.Left <= _s.starLeft; MiniGameScores.Keep("solitaire", 33 - _run.Left); _voice.End(good, _s.win, _s.lose);
            _hud.Show(Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Left, 33 - MiniGameScores.Best("solitaire")) : string.Format(_s.starHint, _run.Left, _s.starLeft), _s.againKeys); PlayLog.Tell("marble solitaire: " + _run.Left + " left");
        }
        private void Stop()
        {
            _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_run == null || marbles.Length == 0 || marbles[0] == null) return;
            if (_held >= 0) { Place(_held, 0f); _held = -1; } if (_flies >= 0) { _way = 1f; Fly(); _hud.Hide(); }
        }
    }
}
