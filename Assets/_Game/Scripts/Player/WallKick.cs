using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0350, his "should we add in a double jump or jump off walls like Mario type of mechanic": the wall kick. In the air
    /// beside a wall, Jump kicks the toy off it, away from the wall and up, its flight its own until it lands (the motor's
    /// fling, as a rope's let-go), the jump's arc in the air pose and the jump's sound. Kicks chain between two walls (a
    /// chimney, a gap between furniture); the same wall twice before landing does not (Wall Kick Turn), so no wall is
    /// climbed by kicking it over and over.
    /// A wall is anything solid the capsule brushes whose face is near upright (the CharacterController tells every script
    /// on the player what it touches), remembered for Wall Kick Grace seconds; failing that, a short look round the body at
    /// the press. Not while gliding (Jump is the glider's), on a rope or a line, or with the jump locked; not before Wall
    /// Kick Least Air (a jump straight off the floor into a wall stays a jump). In a Flat Zone the kick keeps to the lane.
    /// The numbers are on the movement settings (Wall kick). Added by PlayerMotor (no prefab change).
    /// </summary>
    public sealed class WallKick : MonoBehaviour
    {
        private const float Upright = 0.35f;   // a face whose normal leans less than this up or down is a wall

        private PlayerMotor _motor;
        private CharacterController _cc;
        private Vector3 _wall;                 // the last wall brushed: its face's normal, flat
        private float _wallAt = float.NegativeInfinity;
        private Vector3 _lastKick;             // the face kicked off last, since the last landing
        private bool _kicked;

        /// <summary>Off a wall just now (D-0590: the legs push).</summary>
        public event System.Action Kicked;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _cc = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            if (_motor == null) return;
            _motor.WallJump = TryKick;
            _motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (_motor == null) return;
            if (_motor.WallJump == (System.Func<bool>)TryKick) _motor.WallJump = null;
            _motor.Landed -= OnLanded;
        }

        private void OnLanded(float speed) => _kicked = false;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider == null || hit.collider.isTrigger) return;
            Vector3 n = hit.normal;
            if (Mathf.Abs(n.y) > Upright) return;
            n.y = 0f;
            if (n.sqrMagnitude < 1e-4f) return;
            _wall = n.normalized;
            _wallAt = Time.time;
        }

        /// <summary>The motor asks on a Jump press in the air. True: kicked.</summary>
        private bool TryKick()
        {
            MovementSettings s = _motor.Settings;
            if (s == null || !s.wallKick || _motor.Grounded || _motor.AirTime < s.wallKickLeastAir) return false;
            Vector3 normal;
            if (Time.time - _wallAt <= s.wallKickGrace) normal = _wall;
            else if (!Look(s, out normal)) return false;
            if (_kicked && Vector3.Angle(normal, _lastKick) < s.wallKickTurn) return false;   // the same wall again

            float scale = _motor.Scale;
            float up = Mathf.Sqrt(2f * _motor.Gravity * Mathf.Max(0.01f, _motor.JumpRise(s.wallKickHeight) * scale));
            Vector3 velocity = normal * (s.wallKickOut * scale) + Vector3.up * up;
            _motor.Kick(velocity, s.wallKickSteer * scale, s.wallKickDrag);
            _kicked = true;
            _lastKick = normal;
            _wallAt = float.NegativeInfinity;   // this brush is spent
            Kicked?.Invoke();
            return true;
        }

        /// <summary>A wall within reach at the press: the capsule swept a little way out, ahead first, then to the
        /// sides and behind.</summary>
        private bool Look(MovementSettings s, out Vector3 normal)
        {
            normal = Vector3.zero;
            if (_cc == null) return false;
            float scale = transform.lossyScale.y;
            float radius = _cc.radius * scale;
            float reach = radius * s.wallKickReach;
            Vector3 centre = transform.TransformPoint(_cc.center);
            float half = Mathf.Max(0f, _cc.height * scale * 0.5f - radius);
            Vector3 top = centre + Vector3.up * half, bottom = centre - Vector3.up * half;
            Vector3 travel = _motor.Velocity; travel.y = 0f;
            Vector3 ahead = travel.sqrMagnitude > 0.01f ? travel.normalized : transform.forward;
            Vector3[] ways = { ahead, Quaternion.Euler(0f, 90f, 0f) * ahead, Quaternion.Euler(0f, -90f, 0f) * ahead, -ahead };
            foreach (Vector3 way in ways)
            {
                if (!Physics.CapsuleCast(top, bottom, radius * 0.9f, way, out RaycastHit hit, reach + radius * 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;
                Vector3 n = hit.normal;
                if (Mathf.Abs(n.y) > Upright) continue;
                n.y = 0f;
                if (n.sqrMagnitude < 1e-4f) continue;
                normal = n.normalized;
                return true;
            }
            return false;
        }
    }
}
