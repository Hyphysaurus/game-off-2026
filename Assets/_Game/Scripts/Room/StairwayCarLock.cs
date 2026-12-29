using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0265: the car parked at the top of the Stairway Run. Until this save slot has done the run up once
    /// (StairwaySettings > Climbed Key, marked by <see cref="StairwayClimbed"/>) its seat is switched off, so E shows
    /// "Not yet" here and says why instead of getting in. Online (a party is a sandbox) it is always open.
    /// </summary>
    public sealed class StairwayCarLock : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("The car's seat, switched off while locked. Found on this object if empty.")] private CarSeat seat;

        public bool Locked => !NetSession.Online && !(LockCode.Says ?? SaveGame.Seen(SaveGame.Slot, StairwaySettings.Load().climbedKey));

        private void Awake() { if (seat == null) seat = GetComponent<CarSeat>(); }

        private void Update()
        {
            // read every frame: the slot can change (Continue, New Game) and the run can be done while this car waits
            bool locked = Locked;
            if (seat != null && seat.enabled == locked && !seat.Occupied) seat.enabled = !locked;
        }

        public string PromptFor(Interactor who) => Locked ? StairwaySettings.Load().lockedPrompt : null;

        public void Interact(Interactor who)
        {
            if (!Locked) return;
            var line = StairwaySettings.Load().lockedLine;
            if (!string.IsNullOrEmpty(line)) Toasts.ShowFor(who, line, ToastKind.Refused);
        }
    }
}
