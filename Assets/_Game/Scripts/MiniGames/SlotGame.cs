using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Slot cars (D-0468), at either size: one button. Hold it to drive, let go before a bend, or the car flies off and is put
    /// back after a moment. The rules are <see cref="SlotRun"/>. Numbers, words, sounds: Resources/SlotSettings.
    /// Lander: Shift Jam > Mini Games > Land Slot Race (D-0468).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SlotGame : MonoBehaviour, IInteractable
    {
        private const float Count = 3f;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The track's middle on top of the road; x and z run as the settings' points do.")] private Transform track;
        [SerializeField, Tooltip("The player's, then the other one; they drive along their +z.")] private Transform[] cars = new Transform[0];
        [SerializeField, Tooltip("Is the player on the lane at the left of the line?")] private bool left;

        private SlotSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly Vector3[] _flew = new Vector3[2];
        private SlotLane[] _lanes;
        private SlotRun _run;
        private Interactor _asked;
        private float _count;
        private int _second, _lap;
        private bool _lead, _ready;

        private bool Playable => _s.on && cars.Length == 2 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = SlotSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); float side = left ? _s.lane : -_s.lane; _lanes = new[] { new SlotLane(_s, side), new SlotLane(_s, -side) };
            _run = new SlotRun(_s, _lanes[0], _lanes[1]); Show();
        }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin();
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_run.First >= 0) { if (k.Confirm) Begin(); return; }
            if (_count > 0f)
            {
                _count -= Time.deltaTime; int second = Mathf.CeilToInt(_count); if (second == _second) return; _second = second;
                if (second > 0) { _voice.Play(_s.count); _hud.Seconds(second, "{0}"); } else { _voice.Play(_s.go); _lap = -1; Title(); }
                return;
            }
            if (!k.ConfirmHeld) _ready = true;
            _run.Tick(Time.deltaTime, k.ConfirmHeld && (_ready || _run.Time > 0.5f));   // the press that began the game is no head start
            if (_run.Fell >= 0) { _flew[_run.Fell] = Flat(_run.Fell, out Vector3 ahead) + ahead * 3.5f; if (_run.Fell == 0) { _voice.At(cars[0]).Bad(_s.flewOff); if (session.User != null) Toasts.ShowFor(session.User, _s.off); } }
            Title(); _hud.Seconds(Mathf.FloorToInt(_run.Time), "{0}"); Show(); if (_run.First >= 0) Finish();
        }

        private void Begin() { _run = new SlotRun(_s, _lanes[0], _lanes[1]); _count = Count; _second = Mathf.CeilToInt(Count); _ready = false; _lap = -1; _hud.Show(_s.ready, _s.keys); _hud.Seconds(_second, "{0}"); _voice.Play(_s.count); Show(); }
        private void Title()
        {
            int lap = Mathf.Min(_s.laps, (int)_run.Laps(0) + 1); bool lead = _run.Laps(0) >= _run.Laps(1); if (lap == _lap && lead == _lead) return; if (_lap > 0 && lap > _lap) _voice.At(cars[0]).Good(_s.lap); _lap = lap; _lead = lead;
            _hud.Show(string.Format(_s.title, lap, _s.laps, lead ? _s.ahead : _s.behind), _s.keys);
        }

        private Vector3 Flat(int i, out Vector3 ahead) { Vector2 p = _lanes[i].At(_run.Cars[i].Way, out Vector2 a); ahead = track.TransformDirection(new Vector3(a.x, 0f, a.y)); return track.TransformPoint(new Vector3(p.x, 0f, p.y)); }
        private void Show()
        {
            for (int i = 0; i < cars.Length; i++)
            {
                SlotRun.Car c = _run.Cars[i]; Vector3 at = Flat(i, out Vector3 ahead); Quaternion turn = Quaternion.LookRotation(ahead, track.up);
                if (c.Off > 0f) { float t = 1f - c.Off / _s.offFor, fly = Mathf.Clamp01(t * 2.5f); at = Vector3.Lerp(at, _flew[i], fly) + track.up * (Mathf.Sin(fly * Mathf.PI) * 2f); turn *= Quaternion.Euler(0f, fly * 400f, fly < 1f ? fly * 360f : 0f); }
                else turn *= Quaternion.Euler(0f, Mathf.Sin(Time.time * 30f) * c.Slip * 9f, 0f);   // it wags its tail before it goes
                cars[i].SetPositionAndRotation(at, turn);
            }
        }

        private void Finish()
        {
            bool won = _run.First == 0; float time = _run.Time; if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("slots", Mathf.Max(1, 1000 - Mathf.RoundToInt(time * 10f))); }
            _voice.End(won, _s.win, _s.lose); _hud.Show(won ? string.Format(_s.won, time.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)) : _s.lost, _s.againKeys); PlayLog.Tell("slot race: " + (won ? "won" : "lost") + ", " + time.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s, flew off " + _run.Cars[0].Falls);
        }
        private void Stop() { _hud.Hide(); if (_lanes == null) return; _run = new SlotRun(_s, _lanes[0], _lanes[1]); if (cars.Length == 2 && cars[0] != null && cars[1] != null) Show(); }
    }
}
