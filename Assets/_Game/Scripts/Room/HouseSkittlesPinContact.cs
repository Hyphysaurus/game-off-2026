using UnityEngine;

namespace ShiftJam
{
    /// <summary>Relays contact on the pin's rigidbody, including contacts from its child hull.</summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class HouseSkittlesPinContact : MonoBehaviour
    {
        private HouseSkittlesRack _rack;
        private Rigidbody _pin;

        internal void Initialize(HouseSkittlesRack rack, Rigidbody pin)
        {
            _rack = rack;
            _pin = pin;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_rack != null) _rack.ReportPinContact(_pin, collision);
        }
    }
}
