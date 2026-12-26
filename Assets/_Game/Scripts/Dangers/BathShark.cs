using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0587: the wind-up bath shark that goes round the island. A boat, the turtle and the lily pads are safe from it. Whoever swims for some seconds
    /// it notices: its fin comes over, circles, turns its nose, and it snaps, straight ahead. Then its spring has run down and it lies there until it is wound again.
    /// Under water, deeper than its belly, it does not find anyone. It keeps to deep water by looking ahead, so it needs no path of its own to hunt.
    /// </summary>
    public sealed class BathShark : Danger
    {
        [Header("The shark: its nose along +Z, the water's face at its own middle")]
        [SerializeField, Tooltip("Tips and dips as it swims.")] private Transform look;
        [SerializeField, Tooltip("The key on its back; turns about its own Z.")] private Transform key;
        [SerializeField, Tooltip("Where it goes round when nobody swims, in the world.")] private Vector3[] round = new Vector3[0];
        [Header("How it swims, units a second")]
        [SerializeField, Min(0.1f)] private float cruises = 4.6f, hunts = 8.4f, snaps = 17f;
        [SerializeField, Min(5f), Tooltip("Degrees a second.")] private float turns = 85f;
        [SerializeField, Min(0.5f), Tooltip("Only where the water is deeper than this.")] private float needs = 3.4f;
        [Header("What it notices")]
        [SerializeField, Min(0f), Tooltip("Seconds somebody may swim before it comes.")] private float waits = 5f;
        [SerializeField, Min(1f)] private float sees = 95f;
        [SerializeField, Min(0.1f), Tooltip("It gets a toy this near its nose.")] private float reach = 2.6f;
        [SerializeField, Min(0.1f)] private float nose = 3.2f;
        [SerializeField, Min(0f), Tooltip("Seconds it lies there with its spring run down.")] private float spent = 6.5f;
        [Header("What is seen and heard")]
        [SerializeField] private ParticleSystem splash;
        [SerializeField, Min(0f)] private float splashSize = 2.4f;
        [SerializeField, Tooltip("It has noticed somebody; it snaps; its spring ticks as it is wound.")] private AudioClip[] notices = new AudioClip[0], snap = new AudioClip[0], ticks = new AudioClip[0];

        public enum Step { Round, Comes, Circles, Aims, Snaps, Spent }
        public Step Now { get; private set; }
        private float _since, _speed, _side = 1f, _wake, _tick, _lost, _dip; private int _next; private Swimmer _prey; private Shifter _who; private Vector3 _lookAt; private float _surface; private Vector3 _ahead;

        private void Awake() { _surface = transform.position.y; if (look != null) _lookAt = look.localPosition; _speed = cruises; }
        protected override float Carries => 130f;

        private void Go(Step s) { Now = s; _since = Time.time; }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; float t = Time.time - _since;
            if (_who != Own) { _who = Own; _prey = null; } if (_prey == null && _who != null) _who.TryGetComponent(out _prey);
            bool swims = _prey != null && _prey.Swimming && Fits(_who); Vector3 at = transform.position, to = swims ? _who.transform.position - at : Vector3.zero; to.y = 0f; float far = swims ? to.magnitude : 1e6f;

            Vector3 goal = at + transform.forward * 10f; float want = cruises;
            switch (Now)
            {
                case Step.Round:
                    if (round.Length > 0) { goal = round[_next]; Vector3 left = goal - at; left.y = 0f; if (left.magnitude < 9f) _next = (_next + 1) % round.Length; }
                    if (swims && _prey.Since > waits && far < sees && !_prey.Under) { Go(Step.Comes); _lost = 0f; Sound(notices); Say(); Playtest.PlayLog.Tell("shark: has noticed the swimmer"); }
                    break;
                case Step.Comes:
                    want = hunts; if (Gone(swims, dt)) break; goal = _who.transform.position;
                    if (far < 13f) { _side = Vector3.Cross(transform.forward, to).y > 0f ? -1f : 1f; Go(Step.Circles); }
                    break;
                case Step.Circles:
                    want = hunts; if (Gone(swims, dt)) break;
                    Vector3 out_ = Quaternion.Euler(0f, 55f * _side, 0f) * (-to.normalized * 10f); goal = _who.transform.position + out_;
                    if (t > 2.1f && far < 16f) Go(Step.Aims);
                    break;
                case Step.Aims:   // it stops circling and turns its nose: now is the time to dive or to get out
                    want = 2.4f; if (Gone(swims, dt)) break; goal = _who.transform.position; if (Time.time >= _tick) { _tick = Time.time + 0.16f; Sound(ticks, 0.6f); }
                    if (t > 0.45f && Vector3.Angle(transform.forward, to) < 8f || t > 1.8f) { _ahead = transform.forward; Go(Step.Snaps); Sound(snap); Wet(1.2f); }
                    break;
                case Step.Snaps:
                    want = snaps; if (t < 0.22f && swims) _ahead = Vector3.RotateTowards(_ahead, to.normalized, 3f * dt, 0f); goal = at + _ahead * 20f;
                    if (swims && Mathf.Abs(_who.transform.position.y + 1f - _surface) < 2.4f && (at + transform.forward * nose - _who.transform.position - Vector3.up * (at.y - _who.transform.position.y)).magnitude < reach && Strike(_who, transform.forward)) { Wet(1.4f); Go(Step.Spent); break; }
                    if (t > 0.95f) Go(Step.Spent);
                    break;
                case Step.Spent:
                    want = 0.7f; if (Time.time >= _tick && t > spent * 0.45f) { _tick = Time.time + 0.24f; Sound(ticks, 0.5f); }
                    if (t > spent) { Go(Step.Round); if (round.Length > 0) _next = Nearest(at); }
                    break;
            }
            Steer(goal - at, want, dt); Look(dt, t);
        }

        /// <summary>Out of the water, or under it for a while: it loses them.</summary>
        private bool Gone(bool swims, float dt) { _lost = swims && !_prey.Under ? 0f : _lost + dt; if (_lost > (swims ? 1.4f : 0.25f)) { Go(Step.Round); _next = Nearest(transform.position); return true; } return !swims; }

        private int Nearest(Vector3 at) { int best = 0; for (int i = 1; i < round.Length; i++) if ((round[i] - at).sqrMagnitude < (round[best] - at).sqrMagnitude) best = i; return best; }

        private static readonly float[] Tries = { 0f, 24f, -24f, 50f, -50f, 80f, -80f, 120f, -120f, 170f };
        private void Steer(Vector3 way, float want, float dt)
        {
            way.y = 0f; if (way.sqrMagnitude < 0.01f) way = transform.forward; way.Normalize(); Vector3 at = transform.position, go = Vector3.zero;
            float far = Mathf.Max(6.5f, _speed * 0.8f);
            foreach (float a in Tries) { Vector3 d = Quaternion.Euler(0f, a, 0f) * way; if (Deep(at + d * far) && Deep(at + d * (far * 0.5f))) { go = d; break; } }
            if (go == Vector3.zero) { go = round.Length > 0 ? Vector3.ProjectOnPlane(round[Nearest(at)] - at, Vector3.up).normalized : -transform.forward; }
            float rate = turns * (Now == Step.Snaps ? 0.5f : Now == Step.Aims ? 1.9f : 1f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(go), rate * dt);
            _speed = Mathf.MoveTowards(_speed, want, (want > _speed ? 22f : 9f) * dt);
            Vector3 step = transform.forward * (_speed * dt); if (Deep(at + transform.forward * nose + step)) at += step; else _speed = Mathf.Min(_speed, 1.5f);
            at.y = _surface; transform.position = at;
        }

        private bool Deep(Vector3 p) => SwimWater.Depth(p) >= needs;

        private void Look(float dt, float t)
        {
            if (look == null) return;
            // only its fin and the key show; it comes up to snap, and sinks a little when its spring has run down
            float high = Now == Step.Snaps ? 1.15f : Now == Step.Aims ? 0.35f : Now == Step.Spent ? -0.25f : 0f; _dip = Mathf.Lerp(_dip, high, 1f - Mathf.Exp(-7f * dt));
            float beat = Time.time * Mathf.Lerp(2f, 11f, _speed / snaps);
            look.localPosition = _lookAt + Vector3.up * (_dip + Mathf.Sin(Time.time * 1.7f) * 0.08f);
            look.localRotation = Quaternion.Euler(Now == Step.Snaps ? -13f : 0f, Mathf.Sin(beat) * 6f, Now == Step.Spent ? Mathf.Sin(Time.time * 1.3f) * 9f : 0f);
            if (key != null) key.Rotate(0f, 0f, (Now == Step.Spent ? -210f * Mathf.Clamp01((t - spent * 0.4f) * 2f) : 70f * _speed / cruises) * dt, Space.Self);
            if (Now != Step.Spent && _speed > 3f && Time.time >= _wake) { _wake = Time.time + 0.5f / Mathf.Max(0.5f, _speed / cruises); if (!Unseen(150f)) MiniGameBursts.Play(splash, transform.position + transform.forward * 0.6f, splashSize * 0.22f * _speed / cruises); }
        }

        private void Wet(float share) => MiniGameBursts.Play(splash, transform.position + transform.forward * nose, splashSize * share);

        private void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, 0.4f, 0.3f); for (int i = 0; i < round.Length; i++) Gizmos.DrawLine(round[i], round[(i + 1) % round.Length]); }
    }
}
