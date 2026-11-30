using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A thing that shuttles to and fro and carries whoever stands on it (D-0310: the moving book in the Bedside Book Run).
    /// It eases between its start (where it was placed) and Travel away from there, Seconds each way, pausing Rest at
    /// each end. A body standing on its top (a CharacterController whose feet are within Catch of the top, inside its
    /// width) is moved with it by the same step each frame, so it rides instead of sliding off; a body only touching its
    /// side is left alone. Pauses with the game (scaled time). Off: switch the script off and it stays where it is.
    /// </summary>
    public sealed class RidingPlatform : MonoBehaviour
    {
        [SerializeField, Tooltip("How far it goes from where it was placed (world units, in the world's directions).")] private Vector3 travel = new Vector3(8f, 0f, 0f);
        [SerializeField, Min(0.1f), Tooltip("Seconds for one way.")] private float seconds = 2.4f;
        [SerializeField, Min(0f), Tooltip("Seconds it waits at each end.")] private float rest = 0.5f;
        [SerializeField, Min(0.01f), Tooltip("How far over its top a body's feet may be and still ride (world units).")] private float catchHeight = 0.25f;
        [SerializeField, Tooltip("The collider whose top is ridden. This object's if empty.")] private Collider top;

        private static readonly Collider[] Hits = new Collider[8];
        private Vector3 _start;
        private float _clock;

        private void Awake()
        {
            _start = transform.position;
            if (top == null) top = GetComponent<Collider>();
        }

        private void FixedUpdate()
        {
            float leg = seconds + rest;
            _clock += Time.fixedDeltaTime;
            float t = Mathf.Repeat(_clock, leg * 2f);
            float k = t < leg ? Mathf.Clamp01(t / seconds) : 1f - Mathf.Clamp01((t - leg) / seconds);
            k = k * k * (3f - 2f * k);   // ease in and out
            Vector3 next = _start + travel * k;
            Vector3 step = next - transform.position;
            if (step.sqrMagnitude < 1e-10f) return;
            Carry(step);
            transform.position = next;
        }

        /// <summary>Moves every body standing on the top by <paramref name="step"/>.</summary>
        private void Carry(Vector3 step)
        {
            if (top == null) return;
            Bounds b = top.bounds;
            var probe = new Vector3(b.extents.x, catchHeight * 0.5f + 0.05f, b.extents.z);
            int n = Physics.OverlapBoxNonAlloc(new Vector3(b.center.x, b.max.y + catchHeight * 0.5f, b.center.z), probe, Hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Hits[i] is not CharacterController cc || !cc.enabled) continue;
                float feet = cc.bounds.min.y;
                if (feet < b.max.y - 0.1f || feet > b.max.y + catchHeight) continue;   // beside it, or in the air over it
                cc.Move(step);
            }
        }
    }
}
