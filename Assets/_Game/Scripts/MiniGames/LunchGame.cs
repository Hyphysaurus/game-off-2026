using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The sandwich stand (D-0513), at either size: stack what the example shows, from the bottom up; later ones are covered after a
    /// moment. The rules are <see cref="LunchRun"/>. Numbers, words, sounds: Resources/LunchSettings. Lander: Shift Jam > Mini Games >
    /// Land Sandwich Stand (D-0513).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class LunchGame : MonoBehaviour, IInteractable
    {
        public const int Most = 8;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("What can be taken, in the order of the kinds, 0 is bread.")] private Transform[] bins = new Transform[0];
        [SerializeField, Tooltip("Eight places from the bottom up, each with one child for every kind.")] private Transform[] example = new Transform[0], mine = new Transform[0];
        [SerializeField, Tooltip("Over the example.")] private GameObject cover;
        [SerializeField] private Transform cursor;
        [SerializeField, Tooltip("How far apart the pieces lie.")] private float thick = 0.42f;
        [SerializeField] private Vector2 binHalf = new Vector2(1.2f, 1.2f);

        private LunchSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private LunchRun _run;
        private Interactor _asked;
        private int _at;
        private float _fall;
        private bool _told;

        private bool Playable => _s.on && bins.Length == LunchRun.Kinds && example.Length == Most && mine.Length == Most && Mathf.Max(_s.fillings.x, _s.fillings.y) + 2 <= Most && (!NetSession.InParty || _s.online);

        private void Awake() { _s = LunchSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); cover.SetActive(false); Clear(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            LunchRun.Event what = _run.Tick(Time.deltaTime); if (cover.activeSelf != _run.Covered) cover.SetActive(_run.Covered); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Left)), "{0}");
            int top = _run.Stacked - 1; if (top >= 0 && _fall < 1f) { _fall = Mathf.Min(1f, _fall + Time.deltaTime / 0.16f); mine[top].localPosition = Vector3.up * (top * thick + (1f - _fall * _fall) * 1.6f); }
            int was = _at; _at = Mathf.Clamp(_at + k.Step.x, 0, bins.Length - 1); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int bin = Pointed(k.Pointer); on = bin >= 0; if (on) _at = bin; } if (was != _at) Point();
            if (what == LunchRun.Event.None && (k.Confirm || (k.Click && on))) what = _run.Take(_at);
            switch (what)
            {
                case LunchRun.Event.Piece: _voice.At(cursor).Play(_s.piece); _fall = 0f; Show(); break;
                case LunchRun.Event.Wrong: _voice.At(cursor).Bad(_s.wrong); break;
                case LunchRun.Event.Order: _voice.Good(_s.order); Show(); Title(); break;
                case LunchRun.Event.Won: case LunchRun.Event.Lost: Finish(); break;
            }
        }

        private void Point() => cursor.localPosition = new Vector3(bins[_at].localPosition.x, cursor.localPosition.y, bins[_at].localPosition.z);
        private int Pointed(Vector2 pixels)
        {
            Transform on = bins[0].parent; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(on.up, bins[0].position).Raycast(ray, out float far)) return -1; Vector3 p = on.InverseTransformPoint(ray.GetPoint(far));
            for (int i = 0; i < bins.Length; i++) { Vector3 d = p - bins[i].localPosition; if (Mathf.Abs(d.x) <= binHalf.x && Mathf.Abs(d.z) <= binHalf.y) return i; } return -1;
        }

        private void Begin() { _run = new LunchRun(_s, System.Environment.TickCount); _told = false; _at = 0; _fall = 1f; cursor.gameObject.SetActive(true); Point(); Show(); Title(); }
        private void Show() { for (int i = 0; i < Most; i++) { Pose(example[i], i, i < _run.Order.Count ? _run.Order[i] : -1, thick); Pose(mine[i], i, i < _run.Stacked ? _run.Order[i] : -1, thick); } }
        /// <summary>The piece at this height shows the child of its kind, or nothing.</summary>
        public static void Pose(Transform place, int at, int kind, float thick) { place.localPosition = Vector3.up * (at * thick); for (int k = 0; k < place.childCount; k++) { GameObject g = place.GetChild(k).gameObject; if (g.activeSelf != (k == kind)) g.SetActive(k == kind); } }
        private void Clear() { for (int i = 0; i < example.Length; i++) if (example[i] != null) Pose(example[i], i, -1, thick); for (int i = 0; i < mine.Length; i++) if (mine[i] != null) Pose(mine[i], i, -1, thick); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Done, _s.orders), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); cover.SetActive(false); bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Left)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("sandwiches", _run.Done * 100 + left);
            _hud.Show(won ? string.Format(_s.won, _run.Done, left) : string.Format(_s.lost, _run.Done, _s.orders), _s.againKeys); PlayLog.Tell("sandwich stand: " + _run.Done + " orders, " + left + " s left");
        }
        private void Stop() { _hud.Hide(); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); if (cover != null) cover.SetActive(false); Clear(); }
    }
}
