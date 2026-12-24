using UnityEngine;

namespace ShiftJam
{
    /// <summary>A toy that falls through this comes down softly, from however high (D-0575: through the hoop onto the pillow). Once per
    /// fall, as the trapdoor's drop does it (Respawn.SoftLandingOnce).</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SoftFall : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void OnTriggerEnter(Collider other) => Catch(other);
        private void OnTriggerStay(Collider other) => Catch(other);

        private static void Catch(Collider other)
        {
            Shifter who = PlayerTouch.Find(other, out FirstPersonBody _);
            if (who == null || who.Size != ShiftSize.Toy || !who.TryGetComponent(out PlayerMotor motor) || motor.Grounded || motor.Velocity.y > -2f) return;
            if (who.TryGetComponent(out Respawn respawn)) respawn.SoftLandingOnce();
        }
    }
}
