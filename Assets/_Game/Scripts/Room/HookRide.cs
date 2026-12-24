using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What the hook holds goes somewhere (D-0575): the trolley on the garage's beam, the basket rope at the balcony, a peg on the washing
    /// line. It waits at the start of its way; when the hook has bitten it sets off with the toy, stops at the end (and may let it go there),
    /// and goes back by itself once nobody hangs on it. Always: it goes round and round and never waits (the balloon at the fair).
    /// </summary>
    [DefaultExecutionOrder(-20)]   // before the hook reads where its hold is this frame
    public sealed class HookRide : MonoBehaviour
    {
        [SerializeField, Tooltip("The place the hook holds, on the carriage.")] private HookSpot spot;
        [SerializeField, Tooltip("What travels.")] private Transform carriage;
        [SerializeField, Tooltip("Its way, in this object's own space; it waits at the first point.")] private Vector3[] way = new Vector3[0];
        [SerializeField, Tooltip("It never waits: the last point leads to the first.")] private bool always;
        [SerializeField, Min(0.5f), Tooltip("Units a second.")] private float speed = 26f;
        [SerializeField, Min(0f), Tooltip("Seconds after the bite it sets off.")] private float after = 0.35f;
        [SerializeField, Min(0.05f), Tooltip("Seconds until it is up to speed.")] private float gathers = 0.8f;
        [SerializeField, Min(0f), Tooltip("It slows down over the last stretch.")] private float brakes = 16f;
        [SerializeField, Tooltip("At the end the hook lets go.")] private bool freesAtEnd;
        [SerializeField, Tooltip("With this push then (the toy's own units a second, along the world): in over a balcony's edge. None: a little hop the way it was going.")] private Vector3 throws;
        [SerializeField, Min(0f)] private float backAfter = 1.5f, backSpeed = 16f;

        [Header("What goes with it")]
        [SerializeField, Tooltip("The other end of its rope (a bucket): moves by as much along Counter Way.")] private Transform counter;
        [SerializeField] private Vector3 counterWay = Vector3.down;
        [SerializeField, Tooltip("These turn as it runs.")] private Transform[] wheels = new Transform[0];
        [SerializeField, Min(0.05f)] private float wheelRadius = 1f;
        [SerializeField, Tooltip("About which of their own directions.")] private Vector3 wheelAxle = Vector3.right;
        [SerializeField, Tooltip("While it runs.")] private AudioClip runs;
        [SerializeField, Range(0f, 1f)] private float loud = 0.4f;

        private float _length, _at, _pace, _heldAt = -1f, _freeAt = -100f;
        private Vector3 _counterHome;
        private AudioSource _sound;

        /// <summary>Its whole way's length, and how far along it is.</summary>
        public float Length => _length;
        public float At => _at;

        private void Awake()
        {
            _length = 0f;
            for (int i = 1; i < way.Length; i++) _length += Vector3.Distance(way[i - 1], way[i]);
            if (always && way.Length > 1) _length += Vector3.Distance(way[way.Length - 1], way[0]);
            if (counter != null) _counterHome = counter.localPosition;
        }

        private void OnEnable() { if (spot != null) spot.Changed += OnSpot; }
        private void OnDisable() { if (spot != null) spot.Changed -= OnSpot; if (_sound != null) _sound.Stop(); }
        private void OnSpot(bool held) { if (held) _heldAt = Time.time; else { _heldAt = -1f; _freeAt = Time.time; } }

        private void Update()
        {
            if (carriage == null || way.Length < 2 || _length <= 0f) return;
            float dt = Time.deltaTime, was = _at;
            if (always)
            {
                _at = Mathf.Repeat(_at + speed * dt, _length);
                carriage.position = transform.TransformPoint(Along(_at));
                return;
            }
            bool on = _heldAt >= 0f;
            if (on && Time.time - _heldAt >= after)
            {
                float left = _length - _at, most = left < brakes ? Mathf.Lerp(speed * 0.18f, speed, left / Mathf.Max(0.01f, brakes)) : speed;
                _pace = Mathf.Min(_pace + speed / gathers * dt, most);
                _at = Mathf.Min(_length, _at + _pace * dt);
                if (_at >= _length - 0.01f && freesAtEnd) spot.Free(throws);
            }
            else if (!on && _at > 0f && Time.time - _freeAt >= backAfter) { _pace = 0f; _at = Mathf.Max(0f, _at - backSpeed * dt); }
            else _pace = 0f;
            float moved = _at - was;
            Hum(Mathf.Abs(moved) / Mathf.Max(1e-4f, dt) / speed);
            if (moved == 0f) return;
            carriage.position = transform.TransformPoint(Along(_at));
            if (counter != null) counter.localPosition = _counterHome + counterWay * _at;
            foreach (Transform w in wheels) if (w != null) w.Rotate(wheelAxle, moved / wheelRadius * Mathf.Rad2Deg, Space.Self);
        }

        private Vector3 Along(float d)
        {
            int n = way.Length;
            for (int i = 0; i < (always ? n : n - 1); i++)
            {
                Vector3 a = way[i], b = way[(i + 1) % n]; float l = Vector3.Distance(a, b);
                if (d <= l || (!always && i == n - 2)) return l > 0f ? Vector3.Lerp(a, b, d / l) : b;
                d -= l;
            }
            return way[0];
        }

        private void Hum(float share)
        {
            if (runs == null) return;
            if (_sound == null)
            {
                if (share < 0.02f) return;
                _sound = carriage.gameObject.AddComponent<AudioSource>(); _sound.clip = runs; _sound.loop = true; _sound.playOnAwake = false; _sound.spatialBlend = 0.9f;
                _sound.dopplerLevel = 0f; _sound.rolloffMode = AudioRolloffMode.Linear; _sound.minDistance = 10f; _sound.maxDistance = 160f; _sound.volume = 0f;
            }
            _sound.volume = Mathf.MoveTowards(_sound.volume, loud * Mathf.Clamp01(share), 2.5f * Time.deltaTime);
            _sound.pitch = 0.75f + 0.4f * Mathf.Clamp01(share);
            if (_sound.volume > 0.005f) { if (!_sound.isPlaying) _sound.Play(); } else if (_sound.isPlaying) _sound.Stop();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f); Gizmos.matrix = transform.localToWorldMatrix;
            for (int i = 1; i < way.Length; i++) Gizmos.DrawLine(way[i - 1], way[i]);
            if (always && way.Length > 1) Gizmos.DrawLine(way[way.Length - 1], way[0]);
        }
    }
}
