using UnityEngine;

namespace ShiftJam
{
    /// <summary>Adapts the stunt's dedicated panel trigger to the game's ordinary Interact prompt.</summary>
    [DisallowMultipleComponent]
    public sealed class StuntLaunchPlaySpot : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("The stunt controller. If unset, the parent hierarchy is searched.")]
        private StuntLaunch stunt;

        private void Awake() { if (stunt == null) stunt = GetComponentInParent<StuntLaunch>(); }

        /// <summary>Shows the appropriate action for the kid nearby.</summary>
        public string PromptFor(Interactor who) => stunt != null ? stunt.PromptFor(who) : "";

        /// <summary>Passes the player's Interact press to the controller.</summary>
        public void Interact(Interactor who) { if (stunt != null) stunt.RequestAim(who); }
    }
}
