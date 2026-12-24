using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569: a thing that swings to and fro over the way (a paint can on its rope, a swing in the wind) or goes round (a
    /// lawn sprinkler's jet). Its trigger colliders hit; it carries on along its own way.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Swinger : Danger
    {
        [Header("How it swings")]
        [SerializeField, Tooltip("What turns; its own middle is the hook.")] private Transform arm;
        [SerializeField, Tooltip("The part whose movement throws them.")] private Transform tip;
        [SerializeField] private Vector3 axis = Vector3.forward;
        [SerializeField, Range(0f, 90f), Tooltip("To each side.")] private float degrees = 36f;
        [SerializeField, Min(0.2f), Tooltip("Seconds there and back, or a whole turn.")] private float seconds = 3.2f;
        [SerializeField, Range(0f, 1f)] private float phase;
        [SerializeField, Tooltip("It goes round and round.")] private bool round;
        [SerializeField, Tooltip("As it comes through the middle.")] private AudioClip[] whoosh = new AudioClip[0];

        private Quaternion _rest; private Vector3 _was, _speed; private float _last;

        private void Awake() { Rigidbody rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; if (arm != null) _rest = arm.localRotation; if (tip != null) _was = tip.position; }

        private void Update()
        {
            if (arm == null || Unseen()) return;
            float t = Time.time / seconds + phase, turn = round ? Mathf.Repeat(t, 1f) * 360f : Mathf.Sin(t * Mathf.PI * 2f) * degrees;
            arm.localRotation = _rest * Quaternion.AngleAxis(turn, axis);
            if (!round && Mathf.Sign(turn) != Mathf.Sign(_last)) Sound(whoosh, 0.5f); _last = turn;
            if (tip != null && Time.deltaTime > 0f) { _speed = (tip.position - _was) / Time.deltaTime; _was = tip.position; }
        }

        private void OnTriggerEnter(Collider other) => Hit(other);
        private void OnTriggerStay(Collider other) => Hit(other);
        private void Hit(Collider other) { if (!Ready) return; Shifter s = Victim(other); if (s != null) Strike(s, _speed); }
    }
}
