using UnityEngine;

namespace ShiftJam
{
    /// <summary>Owns the loose pieces and their reset poses, independently of player interaction.</summary>
    [DisallowMultipleComponent]
    public sealed class HouseSkittlesRack : MonoBehaviour
    {
        private const float EscapeMargin = 5f;
        private const float EscapeBelow = 4f;
        private const float LinearStillSquared = 0.81f;
        private const float AngularStillSquared = 0.16f;

        [SerializeField, Tooltip("Wooden ball on the start mark.")] private Rigidbody ball;
        [SerializeField, Tooltip("The upright pins in their starting positions.")] private Rigidbody[] pins;
        [SerializeField, Tooltip("The mat's half width and half length, in station-local house units.")] private Vector2 halfMat;
        [SerializeField, Tooltip("Radius of the physical sphere in world units; used to match launch spin to speed.")] private float radius;
        [SerializeField, Tooltip("Center of the front pin at floor level, for the aim preview.")] private Transform headMark;

        private struct RestPose
        {
            private readonly Vector3 _position;
            private readonly Quaternion _rotation;

            public RestPose(Rigidbody body)
            {
                _position = body.transform.localPosition;
                _rotation = body.transform.localRotation;
            }

            public void Restore(Rigidbody body, Transform station)
            {
                if (body == null) return;
                Freeze(body);
                body.position = station.TransformPoint(_position);
                body.rotation = station.rotation * _rotation;
                body.transform.SetLocalPositionAndRotation(_position, _rotation);
                body.gameObject.SetActive(true);
            }
        }

        private RestPose _ballRest;
        private RestPose[] _pinRests;
        private HouseSkittlesImpactAudio _impactAudio;

        public bool Ready => _pinRests != null;
        public int PinCount => pins.Length;
        public Vector3 BallPosition => ball.position;
        public Vector3 HeadPosition => headMark.position;

        private void Awake()
        {
            if (ball == null || headMark == null || radius <= 0f || pins == null || pins.Length == 0) return;
            foreach (Rigidbody pin in pins) if (pin == null) return;
            _ballRest = new RestPose(ball);
            _pinRests = new RestPose[pins.Length];
            _impactAudio = new HouseSkittlesImpactAudio(headMark.gameObject);
            for (int i = 0; i < pins.Length; i++)
            {
                _pinRests[i] = new RestPose(pins[i]);
                pins[i].gameObject.AddComponent<HouseSkittlesPinContact>().Initialize(this, pins[i]);
            }
            ResetPieces();
        }

        private void OnDisable() => _impactAudio?.Reset();
        private void OnDestroy() => _impactAudio?.Dispose();

        internal void ReportPinContact(Rigidbody pin, Collision collision)
        {
            if (!isActiveAndEnabled || !_impactAudio.IsRolling) return;
            Rigidbody other = collision.rigidbody;
            if (other == null) return;
            bool hitBall = other == ball;
            if (!hitBall && System.Array.IndexOf(pins, other) < 0) return;

            // Divide by the lighter body mass so the threshold is in house units/sec, not authored mass units.
            float impactSpeed = collision.impulse.magnitude / Mathf.Min(pin.mass, other.mass);
            _impactAudio.PlayContact(hitBall, impactSpeed);
        }

        /// <summary>Returns the ball and every pin to their stored poses and clears their motion.</summary>
        public void ResetPieces()
        {
            if (!Ready) return;
            _impactAudio.Reset();
            _ballRest.Restore(ball, transform);
            for (int i = 0; i < pins.Length; i++) _pinRests[i].Restore(pins[i], transform);
        }

        /// <summary>Releases the rack and rolls the ball with matching angular speed.</summary>
        public void Launch(Vector3 direction, float speed)
        {
            // Snap the restored poses into the physics scene before changing them back to dynamic bodies.
            Physics.SyncTransforms();
            foreach (Rigidbody pin in pins)
            {
                pin.isKinematic = false;
                pin.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }
            ball.isKinematic = false;
            ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            float spin = speed / radius;
            ball.maxAngularVelocity = Mathf.Max(ball.maxAngularVelocity, spin);
            ball.linearVelocity = direction * speed;
            ball.angularVelocity = Vector3.Cross(transform.up, direction) * spin;
            _impactAudio.BeginRoll();
        }

        /// <summary>Removes pieces that escaped the station and tests whether the rest have settled.</summary>
        public bool Settled()
        {
            bool still = CheckPiece(ball);
            foreach (Rigidbody pin in pins) still &= CheckPiece(pin);
            return still;
        }

        /// <summary>Freezes the final layout and returns the number tipped over or out of play.</summary>
        public int Finish(float fallenAngle)
        {
            _impactAudio.EndRoll();
            Freeze(ball);
            int fallen = 0;
            float uprightDot = Mathf.Cos(fallenAngle * Mathf.Deg2Rad);
            foreach (Rigidbody pin in pins)
            {
                if (pin == null || !pin.gameObject.activeSelf || Vector3.Dot(pin.rotation * Vector3.up, transform.up) <= uprightDot)
                    fallen++;
                Freeze(pin);
            }
            return fallen;
        }

        private bool CheckPiece(Rigidbody body)
        {
            if (body == null || !body.gameObject.activeSelf) return true;
            Vector3 local = transform.InverseTransformPoint(body.position);
            if (Mathf.Abs(local.x) > halfMat.x + EscapeMargin || Mathf.Abs(local.z) > halfMat.y + EscapeMargin || local.y < -EscapeBelow)
            {
                Freeze(body);
                body.gameObject.SetActive(false);
                return true;
            }
            return body.IsSleeping() || (body.linearVelocity.sqrMagnitude < LinearStillSquared && body.angularVelocity.sqrMagnitude < AngularStillSquared);
        }

        private static void Freeze(Rigidbody body)
        {
            if (body == null || body.isKinematic) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
        }
    }
}
