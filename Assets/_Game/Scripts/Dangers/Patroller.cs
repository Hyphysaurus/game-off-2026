using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569: a thing on its way: a toy car on its round, a stone that rolls down the rocks. It follows its points at one
    /// speed, knocks aside whoever it is a danger to, and stops for a life-size foot.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Patroller : Danger
    {
        public enum End { GoesRound, TurnsBack, StartsOver }

        [Header("Its way, in its parent's own space")]
        [SerializeField] private Vector3[] way = new Vector3[0];
        [SerializeField, Tooltip("Goes Round: the last point leads to the first. Starts Over: it is back at the first at once, like the next stone.")] private End end = End.GoesRound;
        [SerializeField, Min(0f), Tooltip("Units a second.")] private float speed = 9f;
        [SerializeField, Min(0f), Tooltip("Seconds it waits at the end of its way.")] private float wait;
        [SerializeField, Range(0f, 1f), Tooltip("Where on its way it begins.")] private float phase;
        [SerializeField, Min(0f), Tooltip("It rolls, and this is its radius. 0 = it drives, its front ahead.")] private float rolls;
        [SerializeField, Tooltip("It stops for life size and sounds its horn.")] private bool stops = true;
        [SerializeField] private AudioClip[] horn = new AudioClip[0];
        [SerializeField, Min(0f), Tooltip("How far ahead of its middle it looks for life size, and how wide: a toy car 9 and 6, a real van more (D-0583).")] private float looksAhead = 9f, looksWide = 6f;
        [SerializeField, Tooltip("What turns as it drives, and how big they are (D-0583).")] private Transform[] wheels = new Transform[0];
        [SerializeField, Min(0.01f)] private float wheelRadius = 1f;

        private float[] _at; private float _all, _gone, _rest, _look; private int _sign = 1; private bool _held; private Vector3 _heading = Vector3.forward;
        private static readonly Collider[] Near = new Collider[12];

        private void Awake()
        {
            Rigidbody rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; int n = way.Length; if (n < 2) { enabled = false; return; }
            int legs = end == End.GoesRound ? n : n - 1; _at = new float[legs + 1]; for (int i = 0; i < legs; i++) _at[i + 1] = _at[i] + Vector3.Distance(way[i], way[(i + 1) % n]);
            _all = Mathf.Max(0.01f, _at[legs]); _gone = _all * phase; Place(0f);
        }

        private void Update()
        {
            if (Unseen()) return; float dt = Time.deltaTime;
            if (_rest > 0f) { _rest -= dt; return; }
            if (stops && Time.time >= _look) { _look = Time.time + 0.15f; bool was = _held; _held = Foot(); if (_held && !was) Sound(horn); }
            if (_held) return;
            float step = speed * dt; _gone += step * _sign;
            if (_gone >= _all || _gone < 0f)
            {
                _rest = wait;
                if (end == End.TurnsBack) { _sign = -_sign; _gone = Mathf.Clamp(_gone, 0f, _all); } else _gone = Mathf.Repeat(_gone, _all);
            }
            Place(step);
        }

        private void Place(float step)
        {
            int i = 0; while (i < _at.Length - 2 && _gone > _at[i + 1]) i++;
            Vector3 a = way[i], b = way[(i + 1) % way.Length]; float leg = Mathf.Max(0.0001f, _at[i + 1] - _at[i]); Transform on = transform.parent;
            Vector3 p = Vector3.Lerp(a, b, (_gone - _at[i]) / leg), d = (b - a) * _sign; if (on != null) { p = on.TransformPoint(p); d = on.TransformDirection(d); }
            transform.position = p; if (d.sqrMagnitude < 0.0001f) return; _heading = d.normalized;
            if (rolls > 0f) transform.Rotate(Vector3.Cross(Vector3.up, _heading), step / rolls * Mathf.Rad2Deg, Space.World);
            else foreach (Transform w in wheels) if (w != null) w.Rotate(transform.right, step / wheelRadius * Mathf.Rad2Deg, Space.World);
            if (rolls <= 0f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_heading), step <= 0f ? 1f : Mathf.Clamp01(Time.deltaTime * 9f));
        }

        private bool Foot()
        {
            // the one who plays, straight away: a van's look takes in more things than the list below can hold (D-0583)
            Vector3 there = transform.position + _heading * looksAhead; Shifter own = Own;
            if (own != null && own.Size == ShiftSize.Kid && own.TryGetComponent(out CharacterController me) && (me.bounds.ClosestPoint(there) - there).sqrMagnitude < looksWide * looksWide) return true;
            int n = Physics.OverlapSphereNonAlloc(there, looksWide, Near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Near[i] is CharacterController c && c.TryGetComponent(out Shifter s) && s.Size == ShiftSize.Kid) return true;
            return false;
        }

        private void OnTriggerEnter(Collider other) => Hit(other);
        private void OnTriggerStay(Collider other) => Hit(other);
        private void Hit(Collider other)
        {
            if (!Ready || _rest > 0f || _held) return; Shifter s = Victim(other); if (s == null) return;
            Vector3 aside = FeetOf(s) - transform.position; aside.y = 0f; Strike(s, _heading * 1.2f + aside.normalized);
        }
    }
}
