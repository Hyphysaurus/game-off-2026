using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0265: the trigger at the top end of the Stairway Run's tunnel. A player (on foot or driving) passing through it
    /// toward the hallway marks the run up done for the save slot (StairwaySettings > Climbed Key), which unlocks the top
    /// car (<see cref="StairwayCarLock"/>). Going the other way (down into the tunnel from the hallway) does not count.
    /// A car counts only when it is the one this PC's player drives (D-0335: the rivals drive through here too).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class StairwayClimbed : MonoBehaviour
    {
        [SerializeField, Tooltip("The way out of the tunnel (world). Only a move along it counts.")] private Vector3 outward = Vector3.right;

        private void OnTriggerEnter(Collider other) => Check(other);
        private void OnTriggerStay(Collider other) => Check(other);

        private void Check(Collider other)
        {
            var s = StairwaySettings.Load();
            if (NetSession.Online || SaveGame.Seen(SaveGame.Slot, s.climbedKey)) return;
            Vector3 v; Component who;
            var car = BoostableTouch.Find(other, out Rigidbody body);
            // the player's own car only (D-0335: a rival of the Stairway Run coming out first is not the player's climb)
            if (car != null && body != null && car.Driven) { if (!RaceTouch.IsDriven(other)) return; v = body.linearVelocity; who = body; }
            else
            {
                var shifter = PlayerTouch.Find(other, out _);
                if (shifter == null) return;
                var cc = shifter.GetComponent<CharacterController>();
                v = cc != null ? cc.velocity : Vector3.zero; who = shifter;
            }
            if (Vector3.Dot(new Vector3(v.x, 0f, v.z), outward.normalized) < 0.5f) return;   // standing, or heading back down
            SaveGame.MarkSeen(SaveGame.Slot, s.climbedKey);
            if (!string.IsNullOrEmpty(s.climbedLine)) Toasts.ShowFor(who, s.climbedLine, ToastKind.Got);
        }
    }
}
