using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0587: a turtle that takes toys across the lake on its shell. It swims a round with stops. At a stop it waits: it sets out as soon as a toy
    /// stands on it for a moment, and it comes over by itself when a toy stands nearer to the other stop. Whoever stands on the shell is moved
    /// with it, turns included, as <see cref="RidingPlatform"/> does.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class TurtleFerry : MonoBehaviour
    {
        [SerializeField, Tooltip("The round, in the world; smoothed. Its last point leads back to the first.")] private Vector3[] way = new Vector3[0];
        [SerializeField, Tooltip("Which of those points are stops.")] private int[] stops = { 0 };
        [SerializeField, Min(0.5f), Tooltip("Units a second.")] private float speed = 9f;
        [SerializeField, Min(0.5f)] private float gathers = 5f;
        [SerializeField, Min(0f), Tooltip("Seconds a toy stands on it before it sets out.")] private float setsOut = 0.9f;
        [SerializeField, Tooltip("What is stood on.")] private Collider shell;
        [SerializeField, Tooltip("Bobs and rolls; its Animator has the states Swim and Idle.")] private Transform look;
        [SerializeField] private Animator animator;
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private AudioClip[] goes = new AudioClip[0], paddles = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float loud = 0.5f;

        private static readonly Collider[] Hits = new Collider[12];
        private readonly List<Vector3> _line = new List<Vector3>(); private readonly List<float> _far = new List<float>(); private float[] _halts = new float[0];
        private float _at, _pace, _stood, _length, _paddle, _asked; private int _next; private bool _swims, _ridden, _stay; private Vector3 _lookAt; private AudioSource _sound; private Shifter _own; private float _looks;

        /// <summary>The stop it lies at; -1 on its way.</summary>
        public int Lies { get; private set; }
        public bool Ridden => _ridden;

        private void Awake()
        {
            int n = way.Length; if (n < 3) { enabled = false; return; }
            const int cut = 14; float far = 0f; _halts = new float[stops.Length];
            for (int i = 0; i < n; i++) for (int k = 0; k < cut; k++)
            {
                Vector3 p = Curve(way[(i + n - 1) % n], way[i], way[(i + 1) % n], way[(i + 2) % n], k / (float)cut); if (_line.Count > 0) far += Vector3.Distance(_line[_line.Count - 1], p);
                if (k == 0) for (int s = 0; s < stops.Length; s++) if (stops[s] == i) _halts[s] = far;
                _line.Add(p); _far.Add(far);
            }
            _length = far + Vector3.Distance(_line[_line.Count - 1], _line[0]); _at = _halts.Length > 0 ? _halts[0] : 0f; Lies = 0; _next = 0;
            if (look != null) _lookAt = look.localPosition; Vector3 ahead = On(_at + 1f) - On(_at); ahead.y = 0f; transform.SetPositionAndRotation(On(_at), Quaternion.LookRotation(ahead));
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        private Vector3 On(float at)
        {
            at = Mathf.Repeat(at, _length); int i = _far.BinarySearch(at); if (i < 0) i = ~i - 1; i = Mathf.Clamp(i, 0, _line.Count - 1); int j = (i + 1) % _line.Count;
            float to = j == 0 ? _length : _far[j]; return Vector3.Lerp(_line[i], _line[j], Mathf.InverseLerp(_far[i], to, at));
        }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; int riders = Riders();
            _ridden = riders > 0; if (!_ridden) _stay = false; _stood = _ridden && !_stay ? _stood + dt : 0f;   // whoever it brought gets off first, then on again to go back
            if (Lies >= 0) { if (_stood > setsOut || Called()) { _next = (Lies + 1) % Mathf.Max(1, _halts.Length); Lies = -1; Say(goes, 1f); Playtest.PlayLog.Tell($"turtle: sets out for stop {_next}" + (_ridden ? ", ridden" : ", called")); } }
            else
            {
                float left = Mathf.Repeat(_halts[_next] - _at, _length); if (left < 0.05f || left > _length - 0.5f) { _at = _halts[_next]; Lies = _next; _pace = 0f; _stood = 0f; _stay = _ridden; Playtest.PlayLog.Tell("turtle: at stop " + Lies); }
                else { float most = Mathf.Min(speed, Mathf.Sqrt(2f * gathers * 0.8f * left) + 0.4f); _pace = Mathf.MoveTowards(_pace, most, (most > _pace ? gathers : 40f) * dt); _at = Mathf.Repeat(_at + Mathf.Min(_pace * dt, left), _length); }
            }
            Vector3 was = transform.position, to = On(_at), ahead = On(_at + 2.5f) - On(_at - 0.5f); ahead.y = 0f; Quaternion turn = transform.rotation;
            Quaternion next = ahead.sqrMagnitude > 0.01f && Lies < 0 ? Quaternion.RotateTowards(turn, Quaternion.LookRotation(ahead), 70f * dt) : turn;
            float bob = Mathf.Sin(Time.time * 1.6f) * 0.06f - (_ridden ? 0.1f : 0f); to.y += bob;
            if ((to - was).sqrMagnitude > 1e-9f || next != turn)
            {
                Quaternion by = next * Quaternion.Inverse(turn); float yaw = Mathf.DeltaAngle(turn.eulerAngles.y, next.eulerAngles.y);
                transform.SetPositionAndRotation(to, next);
                if (riders > 0) Physics.SyncTransforms();
                for (int i = 0; i < riders; i++) if (Hits[i] is CharacterController cc && cc.enabled) { Vector3 p = cc.transform.position; cc.Move(to + by * (p - was) - p); cc.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * cc.transform.rotation; }
            }
            Looks(dt);
        }

        private int Riders()
        {
            if (shell == null) return 0; Bounds b = shell.bounds; int n = Physics.OverlapBoxNonAlloc(new Vector3(b.center.x, b.max.y + 0.2f, b.center.z), new Vector3(b.extents.x, 0.35f, b.extents.z), Hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), on = 0;
            for (int i = 0; i < n; i++) { if (Hits[i] is not CharacterController cc || !cc.enabled || cc.bounds.min.y < b.max.y - 1.1f || !cc.TryGetComponent(out PlayerMotor m) || !m.Grounded || cc.TryGetComponent(out Swimmer s) && s.Swimming) continue; Hits[on++] = Hits[i]; }
            return on;
        }

        /// <summary>A toy stands by another stop, and not by this one.</summary>
        private bool Called()
        {
            if (Time.time < _asked || _halts.Length < 2) return false; _asked = Time.time + 1f;
            if (_own == null && Time.time >= _looks) { _looks = Time.time + 2f; GameObject p = GameObject.Find("Player"); if (p != null) p.TryGetComponent(out _own); }
            if (_own == null || _own.Size != ShiftSize.Toy) return false; Vector3 at = _own.transform.position; float here = Vector3.Distance(at, On(_halts[Lies]));
            for (int i = 0; i < _halts.Length; i++) if (i != Lies && Vector3.Distance(at, On(_halts[i])) < Mathf.Min(48f, here * 0.6f)) return true;
            return false;
        }

        private void Looks(float dt)
        {
            bool swims = Lies < 0; if (swims != _swims && animator != null) { _swims = swims; animator.CrossFadeInFixedTime(swims ? "Swim" : "Idle", 0.3f); }
            if (look != null) look.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 1.2f, 0f, Mathf.Sin(Time.time * 0.9f) * 1.6f);
            if (!swims || _pace < 2f || Time.time < _paddle) return; _paddle = Time.time + 0.95f;
            MiniGameBursts.Play(splash, transform.position - transform.forward * 3.4f, 0.8f); if (_ridden) Say(paddles, 0.45f);
        }

        private void Say(AudioClip[] any, float share)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_sound == null) { _sound = gameObject.AddComponent<AudioSource>(); _sound.playOnAwake = false; _sound.spatialBlend = 0.9f; _sound.rolloffMode = AudioRolloffMode.Linear; _sound.minDistance = 8f; _sound.maxDistance = 70f; Earshot.Fit(_sound); }
            _sound.pitch = Random.Range(0.93f, 1.07f); _sound.PlayOneShot(c, loud * share);
        }

        private void OnDrawGizmosSelected() { Gizmos.color = Color.green; int n = way.Length; if (n < 3) return; Vector3 was = way[0]; for (int i = 0; i < n; i++) for (int k = 1; k <= 8; k++) { Vector3 p = Curve(way[(i + n - 1) % n], way[i], way[(i + 1) % n], way[(i + 2) % n], k / 8f); Gizmos.DrawLine(was, p); was = p; } }
    }
}
