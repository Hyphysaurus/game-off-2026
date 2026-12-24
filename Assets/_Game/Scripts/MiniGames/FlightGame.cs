using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy helicopter downstairs (D-0437): E beside it, at either size, and fly it through the rings against the clock. The
    /// flight is <see cref="FlightRun"/>; this gives it the room and shows it. Numbers, words, sounds: Resources/FlightSettings.
    /// Lander: Shift Jam > Mini Games > Land Flight (D-0437).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class FlightGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Its pivot is its middle, its z the way it flies.")] private Transform body;
        [SerializeField, Tooltip("Turns round its own y.")] private Transform[] blades = new Transform[0];
        [SerializeField, Tooltip("In order; each one's z is the way through.")] private Transform[] rings = new Transform[0];
        [SerializeField] private Material nextRing, laterRing;

        private FlightSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private FlightRun _run;
        private Interactor _asked;
        private AudioSource _engine;
        private MeshRenderer[] _ringLooks;
        private Vector3 _home;
        private Quaternion _homeTurn, _lean = Quaternion.identity;
        private bool _finished;
        private float _bumpAt, _dartAt, _missileAt, _lookAt, _againAt;
        private int _hull; private bool _left;
        private ToyWreck _wreck;
        private Damageable _mark;
        private static readonly Collider[] Near = new Collider[256];

        private bool Playable => _s.on && rings.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = FlightSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f);
            _home = body.position; _homeTurn = body.rotation;
            _ringLooks = new MeshRenderer[rings.Length];
            for (int i = 0; i < rings.Length; i++) { _ringLooks[i] = rings[i].GetComponentInChildren<MeshRenderer>(true); rings[i].gameObject.SetActive(false); }
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        /// <summary>The room, for the flight; the lander's robot flies with it too.</summary>
        public static FlightRun.Look Room(float size, Transform not)
        {
            int mask = Physics.DefaultRaycastLayers; if (Layers.CarGuard >= 0) mask &= ~(1 << Layers.CarGuard);
            return (Vector3 from, Vector3 move, out float free, out Vector3 face) =>
            {
                free = 1f; face = Vector3.up; float far = move.magnitude;
                if (!Physics.SphereCast(from - move / far * 0.1f, size, move / far, out RaycastHit hit, far + 0.15f, mask, QueryTriggerInteraction.Ignore)) return false;
                if (not != null && hit.collider.transform.IsChildOf(not)) return false;   // whoever flies it stands beside it
                free = Mathf.Max(0f, hit.distance - 0.15f) / far; face = hit.normal;
                return true;
            };
        }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    body.SetPositionAndRotation(_home, _homeTurn); Frame(_home, _homeTurn.eulerAngles.y, out Vector3 p, out Quaternion q); view.SetPositionAndRotation(p, q);
                    if (session.Begin(who, view, _s.fieldOfView, false)) Begin();
                }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_againAt > 0f) { if (Time.time >= _againAt) { _againAt = 0f; body.gameObject.SetActive(true); Begin(); } return; }
            if (_finished) { Spin(0.3f); if (k.Confirm) Begin(); return; }
            int was = _run.Next;
            _run.Tick(Time.deltaTime, k.Stick, k.ConfirmHeld);
            Pose(k.Stick); Spin(1f); Sound(0.8f + 0.35f * Mathf.Clamp01(_run.Speed.magnitude / _s.speed));
            _hud.Seconds(Mathf.FloorToInt(_run.Seconds), "{0}");
            if (_run.Bump > 0f && Time.time > _bumpAt) { _bumpAt = Time.time + 0.2f; _voice.At(body).Bad(_s.bump, Mathf.Clamp01(_run.Bump / 25f)); if (_s.hull > 0 && _run.Bump >= _s.hardBump) { _hull--; Title(); if (_hull <= 0) { Crash(); return; } } }
            Guns(k);
            if (_run.Next == was) return;
            _voice.At(body).Good(_s.ring, 1f, 1f + 0.05f * _run.Next);
            Transform gone = rings[was];
            gone.DOScale(gone.localScale * 1.4f, 0.18f).SetLink(gone.gameObject).OnComplete(() => gone.gameObject.SetActive(false));
            if (_run.Done) Finish(); else { Light(); Title(); }
        }

        private void Begin()
        {
            _finished = false; _lean = Quaternion.identity; _hull = _s.hull; _againAt = 0f; _mark = null; if (_wreck == null) _wreck = body.GetComponent<ToyWreck>(); if (_wreck != null) _wreck.Playing(true);
            var at = new Vector3[rings.Length]; var way = new Vector3[rings.Length];
            for (int i = 0; i < rings.Length; i++) { rings[i].DOKill(true); rings[i].localScale = Vector3.one; at[i] = rings[i].position; way[i] = rings[i].forward; }
            _run = new FlightRun(_s, _home, _homeTurn.eulerAngles.y, at, way, Room(_s.size, session.User.transform));
            Light(); Title();
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Next, rings.Length) + (_s.hull > 0 ? string.Format(_s.hullWords, Mathf.Max(0, _hull)) : ""), _s.keys);

        /// <summary>D-0557: too many hard bumps: it flies to pieces, and a new one stands on the pad a moment later.</summary>
        private void Crash()
        {
            Sound(0f); _voice.At(body).Bad(_s.bump, 1f, 0.7f); session.Feel(1.08f, 0.6f, 0.3f);
            ToyPopSettings pop = ToyPopSettings.Load(); if (pop != null) ToyPop.Shatter(body, body.position, _run.Speed * 0.5f + Vector3.up * 5f, _s.size * 2f, pop);
            body.gameObject.SetActive(false); _againAt = Time.time + 1.3f; PlayLog.Tell("helicopter: broke");
        }

        /// <summary>D-0557: the miniguns and the missiles. They fire where the nose points, helped onto what can be hit near there.</summary>
        private void Guns(in MiniGameInput k)
        {
            bool darts = _s.dart != null && k.FireHeld && Time.time >= _dartAt, missile = _s.missile != null && k.Alt && Time.time >= _missileAt; if (!darts && !missile) return;
            Quaternion turn = Quaternion.Euler(0f, _run.Heading, 0f); Vector3 nose = turn * new Vector3(0f, -0.12f, 1f).normalized;
            if (Time.time >= _lookAt) { _lookAt = Time.time + 0.15f; _mark = Target(nose); }
            Vector3 Way(Vector3 from) => _mark != null && !_mark.Dead ? (Middle(_mark) - from).normalized : nose;
            if (darts)
            {
                _dartAt = Time.time + 1f / _s.dartsPerSecond; _left = !_left; Vector3 from = _run.At + turn * new Vector3(_left ? -1.7f : 1.7f, -0.8f, _s.size + 0.6f);
                Projectile.Fire(_s.dart, from, Quaternion.Euler(Random.Range(-_s.spread, _s.spread), Random.Range(-_s.spread, _s.spread), 0f) * Way(from), _s.dartDamage, _s.dartKnock, _s.dartSize, session.User.transform, body, _s.dartSpeed, true);
                _voice.At(body).Play(_s.shoot);
            }
            if (missile)
            {
                _missileAt = Time.time + _s.missileReload; Vector3 from = _run.At + turn * new Vector3(0f, -1.6f, _s.size + 0.6f);
                Projectile.Fire(_s.missile, from, Way(from), 0f, 0f, _s.missileSize, session.User.transform, body, _s.missileSpeed, true);
                _voice.At(body).Play(_s.launch); session.Feel(1.02f, 0.15f, 0.12f);
            }
        }

        private static Vector3 Middle(Damageable d) { var c = d.GetComponentInChildren<Collider>(); return c != null ? c.bounds.center : d.transform.position; }

        /// <summary>What can be hit nearest to the nose's line, in plain sight; never a player.</summary>
        private Damageable Target(Vector3 nose)
        {
            int n = Physics.OverlapSphereNonAlloc(_run.At + nose * (_s.helpReach * 0.5f), _s.helpReach * 0.5f, Near, ~0, QueryTriggerInteraction.Ignore); Damageable best = null; float least = _s.helpAngle;
            for (int i = 0; i < n; i++)
            {
                Damageable d = Damageable.Find(Near[i]); if (d == null || d.Dead || d.transform.IsChildOf(body) || d.GetComponent<PlayerMotor>() != null) continue;
                Vector3 to = Near[i].bounds.center - _run.At; float off = Vector3.Angle(nose, to); if (off >= least) continue;
                if (Physics.Raycast(_run.At, to.normalized, out RaycastHit hit, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Damageable.Find(hit.collider) != d) continue;
                least = off; best = d;
            }
            return best;
        }

        /// <summary>The next ring bright, the one after it faint, the rest not there yet.</summary>
        private void Light()
        {
            for (int i = _run.Next; i < rings.Length; i++)
            {
                rings[i].gameObject.SetActive(i <= _run.Next + 1);
                if (_ringLooks[i] != null) _ringLooks[i].sharedMaterial = i == _run.Next ? nextRing : laterRing;
            }
        }

        private void Pose(Vector2 stick)
        {
            float dt = Time.deltaTime;
            var lean = Quaternion.Euler(Vector3.Dot(_run.Speed, _run.Ahead) / _s.speed * 18f, 0f, -_run.TurnSpeed / _s.turn * 16f);
            _lean = Quaternion.Slerp(_lean, lean, 1f - Mathf.Exp(-6f * dt));
            body.SetPositionAndRotation(_run.At, Quaternion.Euler(0f, _run.Heading, 0f) * _lean);
            Frame(_run.At, _run.Heading, out Vector3 eye, out Quaternion turn);
            float t = 1f - Mathf.Exp(-5f * dt);
            Vector3 p = Vector3.Lerp(view.position, eye, t);
            // never behind a wall
            Vector3 from = _run.At + Vector3.up * 2f, off = p - from;
            if (Physics.SphereCast(from, 0.8f, off.normalized, out RaycastHit hit, off.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(session.User.transform)) p = from + off.normalized * Mathf.Max(2f, hit.distance);
            view.SetPositionAndRotation(p, Quaternion.Slerp(view.rotation, turn, t));
            session.Follow(view.position, view.rotation, _s.fieldOfView);
        }

        private void Frame(Vector3 at, float heading, out Vector3 eye, out Quaternion turn)
        {
            Vector3 f = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
            eye = at - f * _s.behind + Vector3.up * _s.above;
            turn = Quaternion.LookRotation(at + f * 12f + Vector3.up * 2f - eye);
        }

        private void Spin(float how) { foreach (Transform b in blades) if (b != null) b.Rotate(0f, 1500f * how * Time.deltaTime, 0f, Space.Self); }

        private void Sound(float pitch)
        {
            if (_s.engine.clip == null) return;
            if (_engine == null) { _engine = gameObject.AddComponent<AudioSource>(); _engine.playOnAwake = false; _engine.loop = true; _engine.spatialBlend = 0f; _engine.clip = _s.engine.clip; }
            if (pitch <= 0f) { if (_engine.isPlaying) _engine.Stop(); return; }
            _engine.volume = _s.engine.volume; _engine.pitch = pitch;
            if (!_engine.isPlaying) _engine.Play();
        }

        private void Finish()
        {
            _finished = true; Sound(0f);
            _voice.Good(_s.done);
            // the scores keep the highest number: tenths of a second under ten minutes
            MiniGameScores.Keep("flight", Mathf.Max(1, 6000 - Mathf.CeilToInt(_run.Seconds * 10f)));
            if (_run.Seconds <= _s.starSeconds) Objectives.AwardStar(_s.star);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Seconds, ((6000 - MiniGameScores.Best("flight")) * 0.1f).ToString("0.0")) : string.Format(_s.starHint, _run.Seconds, _s.starSeconds);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.title, rings.Length, rings.Length), _s.againKeys);
            PlayLog.Tell("helicopter: " + _run.Seconds.ToString("0.0") + " s, " + _run.Bumps + " bumps");
        }

        private void Stop()
        {
            bool flown = _run != null; _hud.Hide(); Sound(0f); _run = null; _finished = false; _againAt = 0f; _mark = null;
            foreach (Transform r in rings) if (r != null) { r.DOKill(); r.localScale = Vector3.one; r.gameObject.SetActive(false); }
            if (body != null) { body.SetPositionAndRotation(_home, _homeTurn); if (flown) { body.gameObject.SetActive(true); if (_wreck != null) _wreck.Playing(false); } }
        }
    }
}
