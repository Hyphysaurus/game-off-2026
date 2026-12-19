using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Ring toss (D-0535), at either size: aim, hold for the distance, let go. The rules are <see cref="RingsRun"/>. Numbers, words,
    /// sounds: Resources/RingsSettings. Lander: Shift Jam > Mini Games > Land Ring Toss (D-0535).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class RingsGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The thrower's spot on the floor; z towards the pegs.")] private Transform spot;
        [SerializeField] private Transform[] rings = new Transform[0];
        [SerializeField, Tooltip("Turns with the aim; lies along z from the spot.")] private Transform aim;
        [SerializeField, Tooltip("Pivot at the bar's left end; it is stretched along x.")] private Transform bar;
        [SerializeField] private float barLong = 6f;

        private RingsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private RingsRun _run;
        private Interactor _asked;
        private bool _told, _fresh;

        private bool Playable => _s.on && _s.rings > 0 && _s.row.Length > 0 && rings.Length >= _s.rings && (!NetSession.InParty || _s.online);

        private void Awake() { _s = RingsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Home(); }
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
            if (k.HasPointer && k.PointerMoved) { Ray ray = session.View.ScreenPointToRay(k.Pointer); if (new Plane(spot.up, spot.position).Raycast(ray, out float far)) { Vector3 p = spot.InverseTransformPoint(ray.GetPoint(far)); if (p.z > 2f) _run.Aim(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg); } }
            // the press that began the round does not throw
            bool held = k.ConfirmHeld || k.ClickHeld; if (_fresh && !held) _fresh = false; int ring = _run.Thrown; RingsRun.Event what = _run.Tick(Time.deltaTime, held && !_fresh, k.Stick.x); Show(ring);
            switch (what)
            {
                case RingsRun.Event.Toss: _voice.Play(_s.toss); break;
                case RingsRun.Event.Ringed: _voice.At(aim).Good(_s.ringed); Title(0); break;
                case RingsRun.Event.Missed: _voice.Bad(_s.miss); Title(0); break;
                case RingsRun.Event.Won: case RingsRun.Event.Lost: Finish(); break;
            }
        }

        private void Show(int ring)
        {
            if (ring < rings.Length) { rings[ring].localPosition = _run.At; rings[ring].localRotation = _run.Now == RingsRun.State.Flying ? Quaternion.Euler(Mathf.Sin(Time.time * 14f) * 9f, 0f, Mathf.Cos(Time.time * 14f) * 9f) : Quaternion.identity; } bool aims = _run.Now == RingsRun.State.Aiming || _run.Now == RingsRun.State.Winding; if (aim.gameObject.activeSelf != aims) aim.gameObject.SetActive(aims); aim.localRotation = Quaternion.Euler(0f, _run.Yaw, 0f); Vector3 b = bar.localScale; b.x = Mathf.Max(0.001f, _run.Power * barLong); bar.localScale = b;
        }
        private void Home() { for (int i = 0; i < rings.Length; i++) { bool on = i < _s.rings; rings[i].gameObject.SetActive(on); rings[i].localPosition = new Vector3(-2.4f, RingsRun.Thick * (0.5f + i), 0.4f); rings[i].localRotation = Quaternion.identity; } aim.gameObject.SetActive(false); bar.localScale = new Vector3(0.001f, bar.localScale.y, bar.localScale.z); }
        private void Begin() { Home(); _run = new RingsRun(_s); _told = false; _fresh = true; Title(1); }
        /// <param name="now">1 when the next ring is in the hand, 0 while one is still falling.</param>
        private void Title(int now) => _hud.Show(string.Format(_s.title, _run.Points, _s.points, _run.Left - 1 + now), _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("rings", _run.Points * 10 + _run.Left); _hud.Show(won ? string.Format(_s.won, _run.Points) : string.Format(_s.lost, _run.Points, _s.points), _s.againKeys); PlayLog.Tell("ring toss: " + _run.Points + " points, " + _run.Left + " rings left");
        }
        private void Stop() { _hud.Hide(); bool was = _run != null; _run = null; _told = false; if (!was || aim == null || bar == null) return; foreach (Transform t in rings) if (t == null) return; Home(); }
    }
}
