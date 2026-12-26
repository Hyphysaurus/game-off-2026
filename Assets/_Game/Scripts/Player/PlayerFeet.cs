using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Says when the player's body stands on its feet, for <see cref="FootPlant"/> (D-0614). Not in the air, on a line, on the plane, in the
    /// water, in a seat, in first person or during a move with a clip of its own. Added by the Shifter; this PC's player only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerFeet : MonoBehaviour, IFooted
    {
        private const float Upright = 0.985f;   // about 10 degrees: a body still leaning out of a swing or a bank is not standing yet

        private PlayerMotor _motor; private PlayerBody _body; private PlayerAnimation _moves; private Swimmer _swims; private RopeBody _rope; private Animator _animator;

        private void Start()
        {
            _motor = GetComponent<PlayerMotor>();
            if (_motor == null || GetComponent<PlayerInput>() == null || (TryGetComponent(out WeaponHolder holder) && holder.IsPuppet)) { enabled = false; return; }
            TryGetComponent(out _body); TryGetComponent(out _moves); TryGetComponent(out _swims);
            _animator = _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
            FootPlant.On(_animator, this);
        }

        public bool OnItsFeet
        {
            get
            {
                if (!isActiveAndEnabled || !_motor.enabled || (!_motor.Grounded && _motor.AirTime > _motor.Settings.groundedGrace)) return false;
                if (_motor.Pull.HasValue || _motor.Glide != null || (_swims != null && _swims.Swimming)) return false;
                if (_moves != null && (_moves.Riding || (_moves.On != 0 && _moves.On != PlayerAnimation.Fidget))) return false;
                if (_rope == null) TryGetComponent(out _rope);   // put on by the first rope
                return (_rope == null || !_rope.PosingRide) && _animator.transform.up.y > Upright;
            }
        }

        public float Pace => _motor.PlanarVelocity.magnitude / Size;
        public float Size => Mathf.Max(1e-4f, _motor != null ? _motor.Scale : transform.lossyScale.y);
        public Transform Root => transform;
    }
}
