using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A room's arrival (D-0221, "name the room, name the job"): a trigger box the helpers maker places over a room. The
    /// first time this PC's player comes into it on a save slot, the room's card is asked for (its name big and one line
    /// of what to do, words on ObjectiveSet > Arrivals under this Id); ObjectiveHelpers shows it once the way is clear
    /// (no other big card, menu, camera move or Flat Zone). Another player's copy online never asks, and nothing shows
    /// online (as D-0220). On the Ignore Raycast layer, so aim and sight never stop on the box.
    /// Its box is also its room's ZONE box (D-0224, the Sticker Chart): the zone on ObjectiveSet > Zones with the same id.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ArrivalCard : MonoBehaviour
    {
        [SerializeField, Tooltip("Which card: its id on ObjectiveSet > Arrivals.")] private string id = "";

        public string Id => id ?? "";

        /// <summary>The maker's.</summary>
        public void Setup(string cardId) => id = cardId ?? "";

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
        private void Awake() => GetComponent<BoxCollider>().isTrigger = true;
        private void OnEnable() => ZoneBox.Track(this, id, GetComponent<BoxCollider>());   // its room's zone box (D-0224)
        private void OnDisable() => ZoneBox.Untrack(this);

        private const float StaySeconds = 0.25f;   // how often a player inside is looked at again (OnTriggerStay)
        private float _lookAt;

        private void OnTriggerEnter(Collider other) => Look(other);

        /// <summary>Still inside: looked at again now and then, as the card may only be asked for once the player is
        /// truly in this room (D-0297).</summary>
        private void OnTriggerStay(Collider other)
        {
            if (Time.time < _lookAt) return;
            _lookAt = Time.time + StaySeconds;
            Look(other);
        }

        /// <summary>Asks for the card when this PC's player is in this room: the smallest zone box round the middle of
        /// its body is this card's (D-0297). The garden's box wraps the whole plot, the house too (the living room is
        /// on the lawn's level), so being inside the garden's box alone never shows "THE GARDEN" in the house.</summary>
        private void Look(Collider other)
        {
            if (string.IsNullOrEmpty(id) || !Objectives.Live) return;
            Shifter who = PlayerTouch.Find(other, out _);   // on foot, or the first-person body
            if (who == null) return;
            ShiftCharge charge = who.GetComponent<ShiftCharge>();
            if (charge == null || !charge.HasHud) return;   // this PC's own player only
            ChartZone[] zones = Objectives.Set != null ? Objectives.Set.zones : null;
            int row = ZoneBox.ZoneAt(ZoneBox.PointOf(who.transform), gameObject.scene.handle, zones);
            if (row >= 0 && zones[row] != null && zones[row].id != id) return;   // inside a smaller room's box: not here yet
            ObjectiveHelpers.Arrive(id, who);
        }
    }
}
