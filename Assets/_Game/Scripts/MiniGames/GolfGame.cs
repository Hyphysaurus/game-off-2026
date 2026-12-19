using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Floor golf (D-0444), at either size: putt the ball across the room's own floor from flag to flag; furniture and toys are
    /// in the way. The rules are <see cref="GolfRun"/>. Numbers, words, sounds: Resources/GolfSettings.
    /// Lander: Shift Jam > Mini Games > Land Golf (D-0444).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class GolfGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Its pivot is its middle.")] private Transform ball;
        [SerializeField, Tooltip("The tee, then every hole, at the height of the ball's middle.")] private Transform[] places = new Transform[0];
        [SerializeField, Tooltip("One for each hole.")] private int[] pars = new int[0];
        [SerializeField, Tooltip("Lies before the ball; its z is the way, stretched by the strength.")] private Transform arrow;
        [SerializeField, Tooltip("Rings the hole being played.")] private Transform mark;

        private GolfSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private GolfRun _run;
        private Interactor _asked;
        private float _aim, _strength;
        private bool _pulling, _finished;

        private bool Playable => _s.on && places.Length > 1 && pars.Length == places.Length - 1 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = GolfSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Tidy(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        /// <summary>Is there floor under the ball? It must not roll down the stairs.</summary>
        public static bool Floor(Vector3 at) => Physics.Raycast(at, Vector3.down, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    _aim = Towards(places[0].position, places[1].position); Frame(places[0].position, out Vector3 p, out Quaternion q); view.SetPositionAndRotation(p, q);
                    if (session.Begin(who, view, _s.fieldOfView, false)) Begin();
                }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_finished) { if (k.Confirm) Begin(); return; }

            if (_run.Moving) Roll();
            else
            {
                _aim += k.Stick.x * _s.turn * (_pulling ? 0.35f : 1f) * Time.deltaTime;
                if (k.Confirm) { _pulling = true; _strength = 0f; }
                if (_pulling)
                {
                    if (k.ConfirmHeld) _strength = Mathf.Min(1f, _strength + Time.deltaTime / _s.strengthSeconds);
                    else { _pulling = false; _run.Hit(Quaternion.Euler(0f, _aim, 0f) * Vector3.forward, _strength); _voice.At(ball).Play(_s.hit, 0.4f + 0.6f * _strength); Title(); }
                }
            }
            if (_finished) return;
            arrow.gameObject.SetActive(!_run.Moving);
            arrow.SetPositionAndRotation(_run.At + Vector3.down * (_s.size * 0.7f), Quaternion.Euler(0f, _aim, 0f));
            arrow.localScale = new Vector3(1f, 1f, _pulling ? 0.4f + 1.6f * _strength : 0.4f);
            Follow();
        }

        private void Roll()
        {
            Vector3 was = _run.At; GolfRun.Event what = _run.Tick(Time.deltaTime); Vector3 way = _run.At - was;
            if (what == GolfRun.Event.None && way.sqrMagnitude > 1e-8f) ball.rotation = Quaternion.AngleAxis(way.magnitude / _s.size * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, way).normalized) * ball.rotation;
            ball.position = _run.At;
            if (_run.Wall > 3f) _voice.Play(_s.wall, Mathf.Clamp01(_run.Wall / 50f));
            if (what == GolfRun.Event.None) return;
            _voice.At(ball).Judge(what == GolfRun.Event.Holed, _s.hole, _s.lost);
            string words = what == GolfRun.Event.Lost ? _s.offFloor : what == GolfRun.Event.GaveUp ? string.Format(_s.gaveUp, _run.Last) : string.Format(_s.inHole, _run.Last, pars[_run.Hole - 2]);
            if (session.User != null && !_run.Done) Toasts.ShowFor(session.User, words);
            if (_run.Done) { Finish(); return; }
            if (what != GolfRun.Event.Lost) { _aim = Towards(_run.At, _run.Goal); MoveMark(); }
            Title();
        }

        private void Begin()
        {
            var at = new Vector3[places.Length]; for (int i = 0; i < at.Length; i++) at[i] = places[i].position;
            _run = new GolfRun(_s, at, pars, FlightGame.Room(_s.size, session.User.transform), Floor);
            _finished = _pulling = false; _aim = Towards(at[0], at[1]); ball.position = at[0];
            MoveMark(); Title();
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Hole, _run.Holes, _run.Par, _run.Strokes), _s.keys);
        private void MoveMark() { mark.gameObject.SetActive(true); mark.position = _run.Goal + Vector3.down * (_s.size + 0.1f); Flags(_run.Hole); }
        /// <summary>The flags of the holes already played are put away: the ball starts where they stood.</summary>
        private void Flags(int from) { for (int i = 1; i < places.Length; i++) if (places[i] != null) places[i].gameObject.SetActive(i >= from); }
        private static float Towards(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        private void Follow()
        {
            Frame(_run.At, out Vector3 eye, out Quaternion turn); float t = 1f - Mathf.Exp(-6f * Time.deltaTime);
            view.SetPositionAndRotation(Vector3.Lerp(view.position, eye, t), Quaternion.Slerp(view.rotation, turn, t));
            session.Follow(view.position, view.rotation, _s.fieldOfView);
        }

        /// <summary>Behind the ball, nearer when something stands there.</summary>
        private void Frame(Vector3 at, out Vector3 eye, out Quaternion turn)
        {
            Vector3 f = Quaternion.Euler(0f, _aim, 0f) * Vector3.forward, from = at + Vector3.up * 2f, off = -f * _s.behind + Vector3.up * _s.above;
            if (Physics.SphereCast(from, 0.8f, off.normalized, out RaycastHit hit, off.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !(session.User != null && hit.collider.transform.IsChildOf(session.User.transform))) off = off.normalized * Mathf.Max(4f, hit.distance);
            eye = from + off; turn = Quaternion.LookRotation(at + f * 8f - eye);
        }

        private void Finish()
        {
            _finished = true; _voice.Good(_s.done); arrow.gameObject.SetActive(false); mark.gameObject.SetActive(false);
            int par = _run.ParOfAll;
            MiniGameScores.Keep("golf", Mathf.Max(1, 1000 - _run.Total));   // the scores keep the highest number
            if (_run.Total <= par) Objectives.AwardStar(_s.star);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Total, par, 1000 - MiniGameScores.Best("golf")) : string.Format(_s.starHint, _run.Total, par);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.againTitle, _run.Total, par), _s.againKeys);
            PlayLog.Tell("floor golf: " + _run.Total + " strokes, par " + par);
        }

        private void Tidy()
        {
            Flags(1);
            if (arrow != null) arrow.gameObject.SetActive(false); if (mark != null) mark.gameObject.SetActive(false);
            if (ball != null && places.Length > 0 && places[0] != null) ball.position = places[0].position;
        }
        private void Stop() { _hud.Hide(); _run = null; _finished = _pulling = false; Tidy(); }
    }
}
