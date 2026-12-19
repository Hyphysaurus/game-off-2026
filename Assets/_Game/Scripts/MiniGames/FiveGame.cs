using Playtest;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Five dice (D-0511), at either size, on a low table. Walking away keeps the sheet. The rules are <see cref="FiveRun"/>. Numbers,
    /// words, sounds: Resources/FiveSettings. Lander: Shift Jam > Mini Games > Land Five Dice (D-0511).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class FiveGame : MonoBehaviour, IInteractable
    {
        private const int Across = FiveRun.Dice + 1, Down = 1 + FiveRun.Rows / 2, RollAt = FiveRun.Dice;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("What can be chosen: the five dice, the roll button, the eight rows. The size of each is its scale.")] private Transform[] spots = new Transform[0];
        [SerializeField, Tooltip("Their faces look as PigGame.Faces says.")] private Transform[] dice = new Transform[0];
        [SerializeField, Tooltip("Shown under a die that is kept.")] private GameObject[] kept = new GameObject[0];
        [SerializeField] private TextMeshPro[] rows = new TextMeshPro[0];
        [SerializeField] private TextMeshPro roll;
        [SerializeField] private Transform cursor;
        [SerializeField] private Color ink = new Color(0.1f, 0.1f, 0.12f);

        private FiveSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly Quaternion[] _from = new Quaternion[FiveRun.Dice], _to = new Quaternion[FiveRun.Dice];
        private FiveRun _run;
        private Interactor _asked;
        private Vector2Int _at;
        private float _rolls = 1f;
        private bool _told;

        private bool Playable => _s.on && spots.Length == Across + FiveRun.Rows && dice.Length == FiveRun.Dice && kept.Length == FiveRun.Dice && rows.Length == FiveRun.Rows && _s.rows.Length == FiveRun.Rows && _s.fixedPoints.Length == 4 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = FiveSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) { _run = new FiveRun(_s.fixedPoints, System.Environment.TickCount); Turn(true); Show(); } }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_run.Over) Begin(); cursor.gameObject.SetActive(true); Point(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); } }
            if (_rolls < 1f) { _rolls = Mathf.Min(1f, _rolls + Time.deltaTime / _s.rollSeconds); for (int i = 0; i < dice.Length; i++) dice[i].localRotation = Quaternion.SlerpUnclamped(_to[i], _from[i], (1f - _rolls) * (1f - _rolls)); if (_rolls >= 1f) Show(); }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) { Begin(); cursor.gameObject.SetActive(true); Point(); Title(); } return; }
            int was = Spot(_at); if (k.Step != Vector2Int.zero) { _at.x = Mathf.Clamp(_at.x + k.Step.x * (_at.y > 0 ? Across / 2 : 1), 0, Across - 1); _at.y = Mathf.Clamp(_at.y - k.Step.y, 0, Down - 1); }
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int spot = Pointed(k.Pointer); on = spot >= 0; if (on) _at = spot < Across ? new Vector2Int(spot, 0) : new Vector2Int((spot - Across) % 2 * (Across / 2) + 1, 1 + (spot - Across) / 2); } if (was != Spot(_at)) Point();
            if (_rolls < 1f || !(k.Confirm || (k.Click && on))) return; int at = Spot(_at);
            if (at < RollAt) { if (_run.Keep(at)) { _voice.At(cursor).Play(_s.keep); Show(); } else _voice.Play(_s.refused); }
            else if (at == RollAt) { if (_run.Roll()) { _voice.Play(_s.dice); Turn(false); Show(); Title(); } else _voice.Play(_s.refused); }
            else if (_run.Write(at - Across)) { if (_run.Over) { Show(); Finish(); } else { _voice.At(cursor).Play(_s.write); Turn(false); Show(); Title(); _at = Vector2Int.zero; Point(); } } else _voice.Play(_s.refused);
        }

        /// <summary>The dice and the button lie in the first row, the sheet below in two columns.</summary>
        private static int Spot(Vector2Int at) => at.y == 0 ? at.x : Across + (at.y - 1) * 2 + (at.x >= Across / 2 ? 1 : 0);
        private void Point() { Transform t = spots[Spot(_at)]; cursor.localPosition = new Vector3(t.localPosition.x, cursor.localPosition.y, t.localPosition.z); cursor.localScale = new Vector3(t.localScale.x, cursor.localScale.y, t.localScale.z); Show(); }
        private int Pointed(Vector2 pixels)
        {
            Transform on = cursor.parent; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(on.up, on.position).Raycast(ray, out float far)) return -1; Vector3 p = on.InverseTransformPoint(ray.GetPoint(far));
            for (int i = 0; i < spots.Length; i++) { Vector3 d = p - spots[i].localPosition, half = spots[i].localScale * 0.5f; if (Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.z) <= half.z) return i; } return -1;
        }

        public static Quaternion Up(int face) => Quaternion.FromToRotation(PigGame.Faces[face - 1], Vector3.up);
        private void Begin() { _run = new FiveRun(_s.fixedPoints, System.Environment.TickCount); _told = false; _at = Vector2Int.zero; _voice.Play(_s.dice); Turn(false); Show(); Title(); }
        /// <summary>Every die that is not kept turns to its new face.</summary>
        private void Turn(bool atOnce) { _rolls = atOnce ? 1f : 0f; for (int i = 0; i < dice.Length; i++) { Quaternion to = Up(_run.Face[i]); bool stays = _run.Kept[i]; _to[i] = stays ? dice[i].localRotation : to; _from[i] = stays ? _to[i] : Quaternion.AngleAxis(170f, new Vector3(1f, 0.3f * i, 0.6f).normalized) * to; if (atOnce) dice[i].localRotation = to; } }

        private void Show()
        {
            for (int i = 0; i < kept.Length; i++) if (kept[i].activeSelf != _run.Kept[i]) kept[i].SetActive(_run.Kept[i]); roll.text = _s.roll; roll.alpha = _run.CanRoll ? 1f : 0.35f;
            for (int i = 0; i < rows.Length; i++) { bool done = _run.Wrote[i] >= 0; rows[i].text = Line(_s.rows[i], done ? _run.Wrote[i] : _rolls < 1f ? -1 : _run.Worth(i)); rows[i].color = ink; rows[i].alpha = done || (cursor.gameObject.activeSelf && Spot(_at) == Across + i) ? 1f : 0.6f; rows[i].fontStyle = done ? FontStyles.Bold : FontStyles.Normal; }
        }
        public static string Line(string name, int points) => name + "<pos=78%>" + (points < 0 ? "" : points.ToString());
        private void Title() => _hud.Show(string.Format(_s.title, _run.Points, _run.Left), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); int n = _run.Points; bool won = n >= _s.starPoints; if (won) Objectives.AwardStar(_s.star); _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("fivedice", n); _hud.Show(string.Format(won ? _s.won : _s.lost, n, _s.starPoints), _s.againKeys); PlayLog.Tell("five dice: " + n + " points");
        }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); _told = false; }
    }
}
