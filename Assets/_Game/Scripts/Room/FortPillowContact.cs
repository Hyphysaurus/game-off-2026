using UnityEngine;

namespace ShiftJam
{
    /// <summary>Reads the controller's actual floor contacts; it never moves the controller or changes collisions.</summary>
    [DisallowMultipleComponent]
    internal sealed class FortPillowContact : MonoBehaviour
    {
        private const float UpwardNormal = 0.6f;
        private const float HeightTie = 0.0001f;

        private FortPillowLanding _fort;
        private PlayerMotor _motor;
        private FirstPersonBody _firstPerson;
        private Collider _support;
        private int _contactFrame = -1;
        private float _contactHeight;
        private float _contactNormal;
        private float _firstPersonSpeed;

        /// <summary>Bind to this scene's fort and whichever motor actually drives this capsule.</summary>
        internal void Bind(FortPillowLanding fort, PlayerMotor motor, FirstPersonBody firstPerson)
        {
            _fort = fort;
            _motor = motor;
            _firstPerson = firstPerson;
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            if (_motor != null)
            {
                _motor.Landed -= OnLanded;
                _motor.Warped -= OnWarped;
            }
            ClearContact();
        }

        private void Subscribe()
        {
            if (_motor == null || !isActiveAndEnabled) return;
            _motor.Landed += OnLanded;
            _motor.Warped += OnWarped;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_fort == null || !_fort.isActiveAndEnabled || gameObject.scene != _fort.gameObject.scene ||
                hit.normal.y < UpwardNormal || hit.moveDirection.y >= 0f) return;

            if (_motor != null)
            {
                if (!_motor.isActiveAndEnabled || _motor.Grounded || _motor.Velocity.y >= 0f) return;
            }
            else
            {
                if (_firstPerson == null || !_firstPerson.isActiveAndEnabled || _firstPerson.Riding || _firstPerson.Grounded)
                    return;
                _firstPersonSpeed = -_firstPerson.Velocity.y / Mathf.Max(Mathf.Epsilon, _firstPerson.Scale);
                if (_firstPersonSpeed < FortPillowLanding.MinimumImpactSpeed) return;
            }

            // Retain the best upward contact even when it is NOT a fort pillow, so touching a pillow's edge while
            // actually landing on a chair, floor, or rug doesn't automatically count as a pillow landing.
            if (_contactFrame == Time.frameCount && hit.point.y <= _contactHeight + HeightTie &&
                (hit.point.y < _contactHeight - HeightTie || hit.normal.y <= _contactNormal)) return;
            _support = hit.collider;
            _contactHeight = hit.point.y;
            _contactNormal = hit.normal.y;
            _contactFrame = Time.frameCount;
        }

        private void OnWarped(Vector3 position, Quaternion rotation) => ClearContact();

        private void OnLanded(float speed)
        {
            if (_fort != null && _contactFrame == Time.frameCount) _fort.Land(_support, speed);
            ClearContact();
        }

        private void LateUpdate()
        {
            // Independent first person has no Landed event. Its body confirms grounded after Move in Update;
            // the speed taken in the callback is from before the body zeroes it.
            if (_firstPerson != null && _firstPerson.isActiveAndEnabled && !_firstPerson.Riding && _firstPerson.Grounded)
                OnLanded(_firstPersonSpeed);
            else
                ClearContact();
        }

        private void ClearContact()
        {
            _support = null;
            _contactFrame = -1;
        }
    }
}
