using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Sea battle against the computer (D-0469), at either size: one shot each in turn; the ships lie somewhere else every game.
    /// Walking away keeps the game. The rules are <see cref="SeaRun"/>. Numbers, words, sounds: Resources/SeaSettings.
    /// Lander: Shift Jam > Mini Games > Land Sea Battle (D-0469).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SeaGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square of the player's sea, then of the computer's.")] private Transform[] corners = new Transform[0];
        [SerializeField] private float step = 1.8f;
        [SerializeField, Tooltip("The player's ships, then the computer's; their middle is their pivot, their bow along +z.")] private Transform[] ships = new Transform[0];
        [SerializeField, Tooltip("A peg for each square of the player's sea, then of the computer's.")] private MeshRenderer[] pegs = new MeshRenderer[0];
        [SerializeField] private Material hit, water;
        [SerializeField] private Transform cursor, shell;

        private SeaSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Random _dice = new System.Random();
        private readonly SeaRun[] _seas = new SeaRun[2];   // the player's, the computer's
        private Interactor _asked;
        private bool _mine = true, _told, _flying;
        private int _at = 27, _to;
        private float _busy;

        private bool Playable => _s.on && corners.Length == 2 && ships.Length == _s.ships.Length * 2 && pegs.Length == SeaRun.Cells * 2 && (!NetSession.InParty || _s.online);
        private bool Over => _seas[0].Afloat == 0 || _seas[1].Afloat == 0;

        private void Awake() { _s = SeaSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); if (Playable) New(); cursor.gameObject.SetActive(false); shell.gameObject.SetActive(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_seas[0] == null || Over) New(); _busy = 0.4f; Title(); }
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            _busy -= Time.deltaTime;
            if (_flying) { Fly(); return; }
            if (Over) { if (!_told) { if (_busy <= 0f) Finish(); } else if (k.Confirm) { New(); Title(); } return; }
            if (!_mine) { if (_busy <= 0f) Shoot(_seas[0].Aim(_dice, _s.careless)); return; }
            _at = Mathf.Clamp(_at % SeaRun.Side + k.Step.x, 0, SeaRun.Side - 1) + Mathf.Clamp(_at / SeaRun.Side + k.Step.y, 0, SeaRun.Side - 1) * SeaRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; }
            if (!cursor.gameObject.activeSelf) cursor.gameObject.SetActive(true); cursor.position = Square(1, _at);
            if (_busy > 0f || !(k.Confirm || (k.Click && on))) return; if (_seas[1].Shot[_at]) _voice.Play(_s.refused); else Shoot(_at);
        }

        private Vector3 Square(int sea, int cell) => corners[sea].TransformPoint(new Vector3(cell % SeaRun.Side * step, 0f, cell / SeaRun.Side * step));
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corners[1].up, corners[1].position).Raycast(ray, out float far)) return -1;
            Vector3 p = corners[1].InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z); return x < 0 || y < 0 || x >= SeaRun.Side || y >= SeaRun.Side ? -1 : y * SeaRun.Side + x;
        }

        private void Shoot(int cell) { _to = cell; _flying = true; _busy = _s.shotSeconds; _voice.Play(_s.shot); cursor.gameObject.SetActive(false); shell.gameObject.SetActive(true); Fly(); }
        private void Fly()
        {
            int sea = _mine ? 1 : 0; float way = Mathf.Clamp01(1f - _busy / _s.shotSeconds); Vector3 from = Square(1 - sea, SeaRun.Side / 2) + corners[0].up * 0.5f;
            shell.position = Vector3.Lerp(from, Square(sea, _to), way) + corners[0].up * (Mathf.Sin(way * Mathf.PI) * 6f); if (_busy > 0f) return;
            _flying = false; shell.gameObject.SetActive(false); int what = _seas[sea].Shoot(_to); Peg(sea, _to); CourseSounds.Cue cue = what == 2 ? _s.sinks : _s.hit; if (what == 0) _voice.Wet(shell).Play(_s.water); else if (sea == 1) _voice.At(shell).Good(cue); else _voice.At(shell).Bad(cue);
            if (what == 2) { Ships(); if (session.User != null) Toasts.ShowFor(session.User, sea == 1 ? _s.sunk : _s.lostOne); }
            _mine = !_mine; _busy = Over ? 1f : _mine ? 0.15f : _s.thinkSeconds; if (!Over) Title();
        }

        private void New()
        {
            bool second = _seas[1] != null && _seas[1].Afloat == 0; for (int i = 0; i < 2; i++) _seas[i] = new SeaRun(_s.ships, _dice); _mine = !second; _told = _flying = false; _busy = 0.5f;   // whoever won lets the other begin
            for (int i = 0; i < pegs.Length; i++) pegs[i].gameObject.SetActive(false); Ships();
        }
        private void Peg(int sea, int cell) { MeshRenderer p = pegs[sea * SeaRun.Cells + cell]; p.sharedMaterial = _seas[sea].Hit(cell) ? hit : water; p.gameObject.SetActive(true); }
        /// <summary>The player's own ships are always seen, the others once they are sunk, or when all is over.</summary>
        private void Ships()
        {
            for (int i = 0; i < ships.Length; i++)
            {
                int sea = i / _s.ships.Length; SeaRun.Ship s = _seas[sea].Ships[i % _s.ships.Length]; bool seen = sea == 0 || s.Sunk || _seas[0].Afloat == 0; ships[i].gameObject.SetActive(seen); if (!seen) continue;
                ships[i].SetPositionAndRotation((Square(sea, s.First) + Square(sea, s.Cell(s.Length - 1))) * 0.5f - corners[sea].up * (s.Sunk ? 0.35f : 0f), corners[sea].rotation * Quaternion.Euler(0f, s.Up ? 0f : 90f, s.Sunk ? 24f : 0f));
            }
        }
        private void Title() => _hud.Show(string.Format(_mine ? _s.yours : _s.theirs, _seas[1].Afloat, _seas[0].Afloat), _s.keys);

        private void Finish()
        {
            _told = true; bool won = _seas[1].Afloat == 0; int left = _seas[0].Afloat; Ships(); if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("sea", left); }
            _voice.End(won, _s.win, _s.lose); _hud.Show(won ? string.Format(_s.won, left) : _s.lost, _s.againKeys); PlayLog.Tell("sea battle: " + (won ? "won, " + left + " ships left" : "lost, " + _seas[1].Afloat + " of theirs left"));
        }
        private void Stop()
        {
            _hud.Hide(); if (_seas[0] == null) return; if (_flying) { _flying = false; shell.gameObject.SetActive(false); }   // the shot in the air is taken again
            if (Over && !_told) Finish(); _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false);
        }
    }
}
