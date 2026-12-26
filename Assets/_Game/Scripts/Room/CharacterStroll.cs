using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A house character that goes about its business: it walks between a few stops, waits a while at each, and stops
    /// walking whenever a player has its attention (HouseCharacter.Target). Straight lines only: keep the way between
    /// two stops clear. Like the character itself it is scenery: each PC runs its own and nothing is sent.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HouseCharacter), typeof(Rigidbody))]
    public sealed class CharacterStroll : MonoBehaviour
    {
        /// <summary>The controller's bool: true while it walks.</summary>
        public const string WalkingBool = "Walking";
        private static readonly int WalkingHash = Animator.StringToHash(WalkingBool);

        [SerializeField, Tooltip("Where it goes, in order, then round again (world positions, on the ground).")]
        private Vector3[] stops = new Vector3[0];
        [SerializeField, Tooltip("Units a second.")] private float speed = 2f;
        [SerializeField, Tooltip("Seconds it waits at each stop (shortest and longest).")] private Vector2 wait = new Vector2(3f, 7f);

        private HouseCharacter _character;
        private Animator _animator;
        private Rigidbody _body;
        private int _next;
        private float _resume;

        private void Awake()
        {
            _character = GetComponent<HouseCharacter>();
            _animator = GetComponentInChildren<Animator>();
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
        }

        private void Update()
        {
            bool walking = stops.Length > 1 && _character.Target == null && Time.time >= _resume;
            if (walking)
            {
                Vector3 to = stops[_next], way = to - transform.position;
                way.y = 0f;
                if (way.sqrMagnitude > 0.01f)
                {
                    Quaternion want = Quaternion.LookRotation(way);
                    _character.Facing = want;
                    walking = Quaternion.Angle(transform.rotation, want) < 40f; // turns first, then steps
                }
                if (walking) transform.position = Vector3.MoveTowards(transform.position, to, speed * Time.deltaTime);
                if (walking && (transform.position - to).sqrMagnitude < 0.01f)
                {
                    _next = (_next + 1) % stops.Length;
                    _resume = Time.time + Random.Range(wait.x, wait.y);
                }
            }
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.SetBool(WalkingHash, walking);
        }
    }
}
