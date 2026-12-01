using UnityEngine;

namespace ShiftJam
{
    /// <summary>A paper map that can be collected once per save slot using the normal player interaction.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HouseMapPickup : MonoBehaviour, IInteractable
    {
        private const string DefaultPrompt = "Take the house map";

        [SerializeField, Tooltip("Text shown next to the regular Interact binding.")]
        private string prompt = DefaultPrompt;
        [SerializeField, Tooltip("D-0361: the card's title when the map is taken (as the paper plane's).")] private string gotTitle = "Got the house map!";
        [SerializeField, TextArea, Tooltip("D-0361: the card's line: where the map shows, how to see the whole house.")] private string gotLine = "It rides in the top corner while you play. <b>Esc</b> unfolds the whole house.";
        [SerializeField, Tooltip("Child containing the paper and its print. The pickup root stays active to listen for slot changes.")]
        private GameObject display;

        private BoxCollider _trigger;

        private void Awake() => _trigger = GetComponent<BoxCollider>();

        private void OnEnable()
        {
            SaveGame.Changed += RefreshAvailability;
            RefreshAvailability();
        }

        private void OnDisable() => SaveGame.Changed -= RefreshAvailability;

        /// <summary>Offers the normal pickup prompt only when the current game can collect the map.</summary>
        public string PromptFor(Interactor who) => CanCollect(who) ? prompt : null;

        /// <summary>Collects the map for the active slot and refreshes the physical pickup immediately.</summary>
        public void Interact(Interactor who)
        {
            if (!CanCollect(who)) return;
            HouseMapState.Collect();
            // D-0361, his "House Map needs its own card like the paper plane has it": the same Got card, on the taker's screen
            if (who.TryGetComponent(out ShiftCharge charge)) charge.ShowHint(gotLine, ToastKind.Got, gotTitle);
            else Toasts.ShowFor(who, gotLine, ToastKind.Got, gotTitle);
            RefreshAvailability();
        }

        private bool CanCollect(Interactor who) => who != null && isActiveAndEnabled
            && HouseMapState.ActiveGameplay && !HouseMapState.Owned;

        private void RefreshAvailability()
        {
            bool available = !HouseMapState.Owned;
            if (_trigger != null) _trigger.enabled = available;
            if (display != null && display != gameObject && display.activeSelf != available)
                display.SetActive(available);
        }
    }
}
