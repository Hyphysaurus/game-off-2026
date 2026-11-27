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
