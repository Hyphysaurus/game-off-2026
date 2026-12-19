using Playtest;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The mine field (D-0502), at either size, on a low board. Walking away keeps the game. The rules are <see cref="MineRun"/>.
    /// Numbers, words, sounds: Resources/MineSettings. Lander: Shift Jam > Mini Games > Land Mine Field (D-0502).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class MineGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square; x and z run along the squares, y is up.")] private Transform corner;
        [SerializeField] private float step = 1.5f;
        [SerializeField, Tooltip("One for each square, row by row: the lid; its first child is the flag.")] private Transform[] lids = new Transform[0];
        [SerializeField] private TextMeshPro[] numbers = new TextMeshPro[0];
        [SerializeField, Tooltip("Laid on the mines when one went off.")] private Transform[] mines = new Transform[0];
        [SerializeField] private Transform cursor;

        private MineSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private MineRun _run;
        private Interactor _asked;
        private float _high;
        private int _at = MineRun.Cells / 2 + MineRun.Side / 2;
        private float _time;
        private bool _told;

        private bool Playable => _s.on && lids.Length == MineRun.Cells && numbers.Length == MineRun.Cells && mines.Length >= _s.mines && (!NetSession.InParty || _s.online);

        private void Awake() { _s = MineSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _high = cursor.localPosition.y; cursor.gameObject.SetActive(false); if (Playable) Fresh(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_run == null || _run.Over) Fresh(); cursor.gameObject.SetActive(true); cursor.localPosition = Square(_at); Title(); } }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Fresh(); cursor.gameObject.SetActive(true); cursor.localPosition = Square(_at); Title(); } return; }
            if (_run.Left < MineRun.Cells - _run.Mines) _time += Time.deltaTime; _hud.Seconds(Mathf.FloorToInt(_time), "{0}");
            int was = _at; _at = Mathf.Clamp(_at % MineRun.Side + k.Step.x, 0, MineRun.Side - 1) + Mathf.Clamp(_at / MineRun.Side + k.Step.y, 0, MineRun.Side - 1) * MineRun.Side;
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int cell = Pointed(k.Pointer); on = cell >= 0; if (on) _at = cell; } if (was != _at) cursor.localPosition = Square(_at);
            if (k.Alt) { if (_run.Mark(_at)) { _voice.At(cursor).Play(_s.flag); Show(); Title(); } }
            else if ((k.Confirm || (k.Click && on)) && _run.Dig(_at)) { Show(); if (_run.Over) Finish(); else { _voice.At(cursor).Play(_s.open); cursor.localPosition = Square(_at); } }
        }

        /// <summary>The cursor lies on the lid, and under the number where the square is open.</summary>
        private Vector3 Square(int cell) => new Vector3(cell % MineRun.Side * step, _run.Open[cell] ? 0.01f : _high, cell / MineRun.Side * step);
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1;
            Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z);
            return x < 0 || y < 0 || x >= MineRun.Side || y >= MineRun.Side ? -1 : y * MineRun.Side + x;
        }

        private void Fresh() { _run = new MineRun(_s.mines, System.Environment.TickCount); _time = 0f; _told = false; Show(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Mines, _run.Flags), _s.keys);

        private void Show()
        {
            int m = 0; for (int i = 0; i < lids.Length; i++)
            {
                bool mine = _run.Blown && _run.Mine(i), shut = !_run.Open[i] && !mine; if (lids[i].gameObject.activeSelf != shut) lids[i].gameObject.SetActive(shut); GameObject flag = lids[i].GetChild(0).gameObject; if (flag.activeSelf != _run.Flag[i]) flag.SetActive(_run.Flag[i]);
                int n = _run.Open[i] && !_run.Mine(i) ? _run.Number(i) : 0; if (numbers[i].gameObject.activeSelf != n > 0) numbers[i].gameObject.SetActive(n > 0); if (n > 0) { numbers[i].text = n.ToString(); numbers[i].color = _s.colours.Length > 0 ? _s.colours[Mathf.Min(n, _s.colours.Length) - 1] : Color.black; }
                if (mine && m < mines.Length) { mines[m].gameObject.SetActive(true); Vector3 p = lids[i].localPosition; p.y = mines[m].localPosition.y; mines[m++].localPosition = p; }
            }
            for (; m < mines.Length; m++) if (mines[m].gameObject.activeSelf) mines[m].gameObject.SetActive(false);
        }

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); int time = Mathf.CeilToInt(_time); _voice.End(_run.Won, _s.win, _s.boom); if (_run.Won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("mines", Mathf.Max(1, 999 - time)); }
            _hud.Show(_run.Won ? string.Format(_s.won, time) : string.Format(_s.lost, _run.Left), _s.againKeys); PlayLog.Tell("mine field: " + (_run.Won ? "clear in " + time + " s" : _run.Left + " squares left"));
        }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); _told = false; }
    }
}
