using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A net under a floor (D-0282): a player whose body comes into any of this object's trigger boxes goes back to its
    /// checkpoint at once (Respawn.Reset, one reset at a time). The house maker hangs one under every upper room's
    /// overhang (Shift Jam > House > Land Under-Floor Nets), so falling through a gap in an upper floor (the hallway's
    /// hop) is a fall, never a way out into the garden: a glide used to carry the toy out under the house since the yard
    /// has ground there. Only local players: a network copy of someone else has its Respawn switched off (NetPlayer).
    /// </summary>
    public sealed class PitReset : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other) => Catch(other);
        private void OnTriggerStay(Collider other) => Catch(other);

        private static void Catch(Collider other)
        {
            if (other.isTrigger) return;
            Respawn respawn = other.GetComponentInParent<Respawn>();
            if (respawn == null || !respawn.isActiveAndEnabled || respawn.Busy) return;
            respawn.Reset();
        }
    }
}
