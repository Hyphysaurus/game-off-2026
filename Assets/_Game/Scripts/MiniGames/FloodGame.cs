using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Colour flood (D-0515), at either size, on a low board. Walking away keeps the board. The rules are <see cref="FloodRun"/>. Boards,
    /// words, sounds: Resources/FloodSettings. Lander: Shift Jam > Mini Games > Land Colour Flood (D-0515).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class FloodGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Row by row from the near left corner.")] private MeshRenderer[] tiles = new MeshRenderer[0];
        [SerializeField, Tooltip("One for each colour; their size is what can be clicked.")] private Transform[] buttons = new Transform[0];
        [SerializeField] private Material[] colours = new Material[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private float step = 1.2f, spread = 0.035f;

        private FloodSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly int[] _shown = new int[FloodRun.Cells];
        private FloodRun _run;
        private Interactor _asked;
        private int _at, _board;
        private float _since = 99f;
        private bool _told;

        private bool Playable => _s.on && _s.spare.Length > 0 && tiles.Length == FloodRun.Cells && buttons.Length == FloodRun.Colours && colours.Length == FloodRun.Colours && (!NetSession.InParty || _s.online);

        private void Awake() { _s = FloodSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); for (int i = 0; i < _shown.Length; i++) _shown[i] = -1; if (Playable) Lay(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { cursor.gameObject.SetActive(true); Point(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); } }
            if (_since < 2f) { _since += Time.deltaTime; Show(false); }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Next(); cursor.gameObject.SetActive(true); Title(); } return; }
            if (k.Alt) { if (_run.Turns > 0) { _run.Again(); _voice.At(cursor).Play(_s.pick); Show(true); Title(); } return; }
            int was = _at; _at = Mathf.Clamp(_at + k.Step.x, 0, buttons.Length - 1); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int c = Pointed(k.Pointer); on = c >= 0; if (on) _at = c; } if (was != _at) Point();
            if (!(k.Confirm || (k.Click && on)) || !_run.Pick(_at)) return; _since = 0f; if (_run.Done || _run.Lost) Finish(); else { _voice.At(cursor).Play(_s.pick); Title(); }
        }

        private void Point() { Transform b = buttons[_at]; cursor.localPosition = new Vector3(b.localPosition.x, cursor.localPosition.y, b.localPosition.z); }
        /// <summary>The colour under the mouse: a button's, or a tile's on the board.</summary>
        private int Pointed(Vector2 pixels)
        {
            Transform on = buttons[0].parent; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(on.up, on.position).Raycast(ray, out float far)) return -1; Vector3 p = on.InverseTransformPoint(ray.GetPoint(far));
            for (int i = 0; i < buttons.Length; i++) { Vector3 d = p - buttons[i].localPosition, half = buttons[i].localScale * 0.5f; if (Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.z) <= half.z) return i; }
            Vector3 t = (p - tiles[0].transform.localPosition) / step; int x = Mathf.RoundToInt(t.x), y = Mathf.RoundToInt(t.z); return x < 0 || y < 0 || x >= FloodRun.Side || y >= FloodRun.Side ? -1 : _run.Is[y * FloodRun.Side + x];
        }

        private void Lay() { _run = new FloodRun(System.Environment.TickCount, _s.spare[_board]); _told = false; _since = 99f; Show(true); }
        /// <summary>The colour runs out from the corner.</summary>
        private void Show(bool atOnce) { for (int i = 0; i < tiles.Length; i++) { if (_shown[i] == _run.Is[i] || (!atOnce && _since < (i % FloodRun.Side + i / FloodRun.Side) * spread)) continue; _shown[i] = _run.Is[i]; tiles[i].sharedMaterial = colours[_run.Is[i]]; } }
        private void Title() => _hud.Show(_run.Lost ? _s.lost : string.Format(_s.title, _board + 1, _s.spare.Length, _run.Most - _run.Turns), !_told ? _s.keys : _run.Done ? _s.nextKeys : _s.againKeys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); bool last = _run.Done && _board + 1 >= _s.spare.Length; if (_run.Done) _voice.Next(last, _s.win, _s.board); else _voice.End(false, _s.win, _s.lose); Title(); PlayLog.Tell("colour flood: board " + (_board + 1) + (_run.Done ? " done in " : " lost in ") + _run.Turns + " turns, plan " + _run.Plan); if (!_run.Done) return; MiniGameScores.Keep("flood", _board + 1); if (!last) return; Objectives.AwardStar(_s.star); Toasts.ShowFor(session.User, string.Format(_s.all, _s.spare.Length));
        }
        private void Next() { if (_run.Done) { _board = (_board + 1) % _s.spare.Length; Lay(); } else { _told = false; _run.Again(); _since = 99f; Show(true); } }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_told && Playable) Next(); }
    }
}
