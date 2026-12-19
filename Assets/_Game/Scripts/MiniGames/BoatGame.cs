using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy yacht (D-0525), at either size: once round the pond, between the buoys. The rules are <see cref="BoatRun"/>. Numbers,
    /// words, sounds: Resources/BoatSettings. Lander: Shift Jam > Mini Games > Land Toy Yacht (D-0525).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BoatGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Its pivot on the water line, its z ahead.")] private Transform body;
        [SerializeField, Tooltip("The middle between every two buoys, in order.")] private Transform[] gates = new Transform[0];
        [SerializeField, Tooltip("Hangs over the next two buoys.")] private Transform mark;
        [SerializeField] private BoatRun.Water water = new BoatRun.Water();

        private BoatSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private BoatRun _run;
        private Interactor _asked;
        private Vector2[] _gates;
        private Vector3 _home;
        private Quaternion _homeTurn;
        private float _bumpAt, _roll;
        private bool _finished;

        private bool Playable => _s.on && gates.Length > 0 && water.rows.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BoatSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = body.position; _homeTurn = body.rotation; _gates = new Vector2[gates.Length]; for (int i = 0; i < gates.Length; i++) _gates[i] = new Vector2(gates[i].position.x, gates[i].position.z); mark.gameObject.SetActive(false); Buoys(0, 1); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0) { Frame(_home, _homeTurn.eulerAngles.y, out Vector3 p, out Quaternion q); view.SetPositionAndRotation(p, q); if (session.Begin(who, view, _s.fieldOfView, false)) Begin(); } }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_finished) { if (k.Confirm) Begin(); return; }
            int was = _run.Next; _run.Tick(Time.deltaTime, k.Stick); Pose(); _hud.Seconds(Mathf.FloorToInt(_run.Seconds), "{0}"); if (_run.Bump > 3f && Time.time > _bumpAt) { _bumpAt = Time.time + 0.4f; _voice.At(body).Play(_s.shore, Mathf.Clamp01(_run.Bump / 20f)); }
            if (_run.Next == was) return; _voice.Wet(body).Good(_s.buoy, 1f, 1f + 0.03f * _run.Next); if (_run.Done) Finish(); else { Mark(); Title(); }
        }

        private void Begin() { _finished = false; _roll = 0f; _run = new BoatRun(_s, water, _gates, new Vector2(_home.x, _home.z), _homeTurn.eulerAngles.y); _voice.Play(_s.start); mark.gameObject.SetActive(true); Mark(); Title(); Frame(_home, _homeTurn.eulerAngles.y, out Vector3 p, out Quaternion q); view.SetPositionAndRotation(p, q); }
        /// <summary>Only the next buoys and the ones after them are out.</summary>
        private void Buoys(int from, int many) { for (int i = 0; i < gates.Length; i++) { bool on = i >= from && i < from + many; if (gates[i] != null && gates[i].gameObject.activeSelf != on) gates[i].gameObject.SetActive(on); } }
        private void Mark() { Buoys(_run.Next, 2); Vector3 g = gates[_run.Next].position; mark.position = new Vector3(g.x, mark.position.y, g.z); mark.rotation = gates[_run.Next].rotation; }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Next, gates.Length, Mathf.RoundToInt(_s.starSeconds)), _s.keys);

        private void Frame(Vector3 at, float heading, out Vector3 eye, out Quaternion turn) { Vector3 ahead = Quaternion.Euler(0f, heading, 0f) * Vector3.forward; eye = new Vector3(at.x, _home.y + _s.up, at.z) - ahead * _s.back; turn = Quaternion.LookRotation(new Vector3(at.x, _home.y + 2f, at.z) + ahead * 8f - eye); }
        private void Pose()
        {
            float dt = Time.deltaTime; _roll = Mathf.Lerp(_roll, -_run.Turning / _s.turn * 14f, 1f - Mathf.Exp(-5f * dt)); var at = new Vector3(_run.At.x, _home.y + Mathf.Sin(Time.time * 2.3f) * 0.12f, _run.At.y); float share = _run.Pace.magnitude / _s.speed;
            body.SetPositionAndRotation(at, Quaternion.Euler(-4f * share + Mathf.Sin(Time.time * 3.1f) * 1.5f, _run.Heading, _roll)); Frame(at, _run.Heading, out Vector3 eye, out Quaternion turn); float t = 1f - Mathf.Exp(-4.5f * dt); view.SetPositionAndRotation(Vector3.Lerp(view.position, eye, t), Quaternion.Slerp(view.rotation, turn, t)); Vector3 m = mark.position; m.y = _home.y + 7.5f + Mathf.Sin(Time.time * 3f) * 0.6f; mark.position = m;
        }

        private void Finish()
        {
            _finished = true; mark.gameObject.SetActive(false); bool won = _run.Seconds <= _s.starSeconds; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("yacht", Mathf.Max(0, Mathf.RoundToInt(10000f - _run.Seconds * 100f))); _hud.Show(string.Format(won ? _s.won : _s.slow, _run.Seconds, Mathf.RoundToInt(_s.starSeconds)), _s.againKeys); PlayLog.Tell("toy yacht: " + _run.Seconds.ToString("F1") + " s");
        }
        private void Stop() { _hud.Hide(); _run = null; _finished = false; if (mark != null) mark.gameObject.SetActive(false); if (body != null) { body.SetPositionAndRotation(_home, _homeTurn); Buoys(0, 1); } }
    }
}
