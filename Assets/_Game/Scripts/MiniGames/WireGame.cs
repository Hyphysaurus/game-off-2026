using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The steady hand wire (D-0509), at either size: bring the ring along a bent wire without touching it. The wire and the ring are made
    /// when the level starts, from the bends in the settings. The rules are <see cref="WireRun"/>. Shape, numbers, words, sounds:
    /// Resources/WireSettings. Lander: Shift Jam > Mini Games > Land Steady Hand (D-0509).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class WireGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Where the bends are counted from: x to the right, y up.")] private MeshFilter wire;
        [SerializeField, Tooltip("Turned so that its hole follows the wire.")] private Transform ring;
        [SerializeField] private MeshFilter ringShape;
        [SerializeField, Tooltip("Shown for a moment at a touch.")] private GameObject spark;

        private WireSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private WireRun _run;
        private Interactor _asked;
        private bool _told, _holds;

        private bool Playable => _s.on && _s.bends.Length > 3 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = WireSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); spark.SetActive(false); if (_s.bends.Length < 4) return; wire.sharedMesh = WireRun.WireMesh(_s); ringShape.sharedMesh = WireRun.RingMesh(_s.free + 0.16f); _run = new WireRun(_s); Show(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() { _hud.Destroy(); if (wire != null && wire.sharedMesh != null) Destroy(wire.sharedMesh); if (ringShape != null && ringShape.sharedMesh != null) Destroy(ringShape.sharedMesh); }

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            Vector2 go = k.Stick * _s.stickSpeed; if (go.sqrMagnitude > 0.01f) _holds = false;
            else if (k.HasPointer && Pointed(k.Pointer, out Vector2 to)) { Vector2 d = to - _run.At; if (!_holds && !_run.Held && k.PointerMoved && d.magnitude < 0.6f) _holds = true; if (_holds && Time.deltaTime > 0f) go = Vector2.ClampMagnitude(d / Time.deltaTime, _s.mouseSpeed); }
            WireRun.Event what = _run.Tick(Time.deltaTime, go); Show(); _hud.Seconds(Mathf.FloorToInt(_run.Time), "{0}");
            if (what == WireRun.Event.Touch) { _holds = false; _voice.At(ring).Bad(_s.touch); Title(); } else if (what != WireRun.Event.None) Finish();
        }

        private bool Pointed(Vector2 pixels, out Vector2 at) { Ray ray = session.View.ScreenPointToRay(pixels); at = Vector2.zero; if (!new Plane(wire.transform.forward, wire.transform.position).Raycast(ray, out float far)) return false; at = wire.transform.InverseTransformPoint(ray.GetPoint(far)); return true; }
        private void Begin() { _run = new WireRun(_s); _told = _holds = false; _voice.Play(_s.start); Title(); Show(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Touches, _s.touches), _s.keys);
        private void Show() { Pose(ring, _run); bool lit = _run.Held; if (spark.activeSelf != lit) spark.SetActive(lit); }
        public static void Pose(Transform ring, WireRun run) { Vector2 a = run.Along; ring.localPosition = run.At; ring.localRotation = Quaternion.LookRotation(new Vector3(a.x, a.y, 0f), Vector3.forward); }

        private void Finish()
        {
            _told = true; bool won = _run.Won; int time = Mathf.CeilToInt(_run.Time), left = Mathf.CeilToInt((1f - _run.Done) * 100f); _voice.End(won, _s.win, _s.lose); spark.SetActive(false); if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("wire", Mathf.Max(1, 999 - time - _run.Touches * 10)); }
            _hud.Show(won ? string.Format(_s.won, time, _run.Touches) : string.Format(_s.lost, _run.Touches, left), _s.againKeys); PlayLog.Tell("steady hand: " + (won ? "through in " + time + " s, " + _run.Touches + " touches" : "stopped " + left + " % before the end"));
        }
        private void Stop() { _hud.Hide(); _holds = false; _told = false; if (_run == null || ring == null || spark == null) return; _run = new WireRun(_s); Show(); }
    }
}
