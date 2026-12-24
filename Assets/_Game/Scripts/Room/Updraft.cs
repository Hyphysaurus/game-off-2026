using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ShiftJam
{
    /// <summary>
    /// A column of wind: while the player is inside this trigger, the motor's velocity eases toward the column's
    /// direction (this object's +Y) at wind speed. A broken fan on its back makes one; a toy rides it up, a kid
    /// steps over it. Speeds are for kid size and scale with the player, like everything else. In first person the
    /// body rides it the same way.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Updraft : MonoBehaviour, ISizeGated
    {
        [SerializeField, Tooltip("Speed the wind carries you along the column, m/s at kid size. Must beat gravity (25) to lift.")] private float windSpeed = 14f;
        [SerializeField, Tooltip("How fast your velocity bends into the wind, m/s per second at kid size.")] private float windAcceleration = 60f;
        [SerializeField] private bool anySize;
        [SerializeField, Tooltip("The size the wind can carry, unless Any Size is on.")] private ShiftSize requiredSize = ShiftSize.Toy;
        public bool AnySize => anySize;
        public ShiftSize RequiredSize => requiredSize;
        [SerializeField, Tooltip("Optional: the fan's blades, spun for the look.")] private Transform blades;
        [SerializeField] private float spinSpeed = 900f;
        [SerializeField, Tooltip("Fires when a carried player enters the column.")] private UnityEvent onEnter;

        private readonly List<PlayerMotor> _inside = new List<PlayerMotor>();
        private readonly List<FirstPersonBody> _bodies = new List<FirstPersonBody>();
        private BoxCollider _box;

        private void Awake() { _box = GetComponent<BoxCollider>(); _box.isTrigger = true; }

        private bool Carries(Shifter shifter) => anySize || shifter == null || shifter.Size == requiredSize;
        private bool Carries(PlayerMotor motor) => anySize || Carries(motor.GetComponent<Shifter>());
        private bool Carries(FirstPersonBody body) => anySize || Carries(body.Owner != null ? body.Owner.GetComponentInParent<Shifter>() : null);

        /// <summary>Still in the column? A body that is put somewhere else (a checkpoint, a warp) has its collider off for that moment, and Unity then never says
        /// that it left: the wind went with it through the whole house (D-0567).</summary>
        private bool Reaches(Vector3 feet, float scale)
        {
            Vector3 middle = feet + Vector3.up * (0.9f * scale);
            return (_box.ClosestPoint(middle) - middle).sqrMagnitude <= 1.44f * scale * scale;
        }

        private void OnTriggerEnter(Collider other)
        {
            var body = other.GetComponentInParent<FirstPersonBody>();
            if (body != null)
            {
                if (_bodies.Contains(body)) return;
                _bodies.Add(body);
                if (Carries(body)) onEnter?.Invoke();
                return;
            }
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null || _inside.Contains(motor)) return;
            _inside.Add(motor);
            if (Carries(motor)) onEnter?.Invoke();
        }

        private void OnTriggerExit(Collider other)
        {
            var body = other.GetComponentInParent<FirstPersonBody>();
            if (body != null) { _bodies.Remove(body); return; }
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor != null) _inside.Remove(motor);
        }

        private void Update()
        {
            if (blades != null) blades.Rotate(transform.up, spinSpeed * Time.deltaTime, Space.World);
            for (int i = _inside.Count - 1; i >= 0; i--)
            {
                var motor = _inside[i];
                if (motor == null || !motor.isActiveAndEnabled || !Reaches(motor.transform.position, motor.Scale)) { _inside.RemoveAt(i); continue; }
                if (!Carries(motor)) continue;
                motor.Blow(transform.up * (windSpeed * motor.Scale), windAcceleration * motor.Scale);
            }
            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                var body = _bodies[i];
                if (body == null || !body.isActiveAndEnabled || !Reaches(body.transform.position, body.Scale)) { _bodies.RemoveAt(i); continue; }
                if (!Carries(body)) continue;
                // the body has no wind of its own: bend its velocity toward the column's, as the motor's Blow does
                Vector3 v = body.Velocity;
                Vector3 next = Vector3.MoveTowards(v, transform.up * (windSpeed * body.Scale), windAcceleration * body.Scale * Time.deltaTime);
                body.AddVelocity(next - v);
            }
        }
    }
}
