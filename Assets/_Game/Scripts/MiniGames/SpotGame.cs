using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Spot the difference (D-0523), at either size: two trays of toys, choose on the right one what is not as on the left. The rules are
    /// <see cref="SpotRun"/>. Numbers, words, sounds: Resources/SpotSettings. Lander: Shift Jam > Mini Games > Land Spot The Difference
    /// (D-0523).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SpotGame : MonoBehaviour, IInteractable
    {
        /// <summary>So many of every kind lie ready: two on each tray and one swapped in.</summary>
        public const int Copies = SpotRun.Each * 2 + 1;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The near left place of each tray; x to the right, z away.")] private Transform left, right;
        [SerializeField, Tooltip("Copies of the first kind, then of the second, and so on.")] private Transform[] things = new Transform[0];
        [SerializeField, Tooltip("Shown under what is found.")] private Transform[] marks = new Transform[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private float step = 2.2f;

        private SpotSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private int[] _used;
        private SpotRun _run;
        private Interactor _asked;
        private int _at;
        private bool _told;

        private int Kinds => things.Length / Copies;
        private bool Playable => _s.on && _s.rounds.Length > 0 && Kinds * SpotRun.Each >= SpotRun.Places + SpotRun.Each && (!NetSession.InParty || _s.online);

        private void Awake() { _s = SpotSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _used = new int[Mathf.Max(1, Kinds)]; cursor.gameObject.SetActive(false); foreach (Transform m in marks) m.gameObject.SetActive(false); if (Playable) Lay(new SpotRun(_s, Kinds, 7)); }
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
            SpotRun.Event what = _run.Tick(Time.deltaTime); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)), "{0}");
            int was = _at; if (k.Step != Vector2Int.zero) _at = Mathf.Clamp(_at % SpotRun.Across + k.Step.x, 0, SpotRun.Across - 1) + Mathf.Clamp(_at / SpotRun.Across + k.Step.y, 0, SpotRun.Down - 1) * SpotRun.Across; bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } if (was != _at) Point();
            if (what == SpotRun.Event.None && (k.Confirm || (k.Click && on))) what = _run.Choose(_at);
            switch (what)
            {
                case SpotRun.Event.Found: _voice.At(cursor).Good(_s.found); Mark(); Title(); break;
                case SpotRun.Event.Wrong: _voice.At(cursor).Bad(_s.wrong); break;
                case SpotRun.Event.Round: _voice.Good(_s.round); Lay(_run); Title(); break;
                case SpotRun.Event.Won: case SpotRun.Event.Lost: Finish(); break;
            }
        }

        private Vector3 Place(int at) => new Vector3(at % SpotRun.Across * step, 0f, at / SpotRun.Across * step);
        private void Point() { Vector3 p = right.localPosition + Place(_at); p.y = cursor.localPosition.y; cursor.localPosition = p; }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(right.up, right.position + right.up * 0.5f).Raycast(ray, out float far)) return -1; Vector3 p = right.InverseTransformPoint(ray.GetPoint(far)) / step; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z);
            return x < 0 || y < 0 || x >= SpotRun.Across || y >= SpotRun.Down ? -1 : y * SpotRun.Across + x;
        }

        private void Begin() { _run = new SpotRun(_s, Kinds, System.Environment.TickCount); _told = false; _at = 0; cursor.gameObject.SetActive(true); Point(); Lay(_run); Title(); }
        private void Lay(SpotRun run) { Set(run, things, left, right, step, _used); foreach (Transform m in marks) m.gameObject.SetActive(false); }
        /// <summary>Takes the copies that are needed and puts the rest away.</summary>
        public static void Set(SpotRun run, Transform[] things, Transform left, Transform right, float step, int[] used)
        {
            System.Array.Clear(used, 0, used.Length); for (int side = 0; side < 2; side++) for (int i = 0; i < SpotRun.Places; i++) { int k = side == 0 ? run.Left[i] : run.Right[i]; if (k < 0 || used[k] >= Copies) continue; Transform t = things[k * Copies + used[k]++]; t.gameObject.SetActive(true); t.position = (side == 0 ? left : right).TransformPoint(new Vector3(i % SpotRun.Across * step, 0f, i / SpotRun.Across * step)); }
            for (int k = 0; k < used.Length; k++) for (int i = used[k]; i < Copies; i++) things[k * Copies + i].gameObject.SetActive(false);
        }
        private void Mark() { int n = 0; for (int i = 0; i < SpotRun.Places && n < marks.Length; i++) { if (!_run.Found[i]) continue; Vector3 p = right.localPosition + Place(i); p.y = marks[n].localPosition.y; marks[n].localPosition = p; marks[n++].gameObject.SetActive(true); } }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Round + 1, _s.rounds.Length, _run.ToFind), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); bool won = _run.Won; int sec = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("spot", _run.Round * 100 + sec);
            _hud.Show(won ? string.Format(_s.won, _run.Round, sec) : string.Format(_s.lost, _run.Round, _s.rounds.Length), _s.againKeys); PlayLog.Tell("spot the difference: " + _run.Round + " rounds, " + sec + " s left");
        }
        private void Stop() { _hud.Hide(); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); foreach (Transform m in marks) if (m != null) m.gameObject.SetActive(false); }
    }
}
