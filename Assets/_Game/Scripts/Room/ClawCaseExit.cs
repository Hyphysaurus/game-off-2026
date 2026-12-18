using UnityEngine;

namespace ShiftJam
{
    /// <summary>The chute's hole inside the claw machine's case (D-0421): a trigger the toy presses E at to slide out. It only
    /// passes the Interactor's questions on to the case's ClawCaseDoor.</summary>
    public sealed class ClawCaseExit : MonoBehaviour, IInteractable
    {
        [SerializeField] private ClawCaseDoor door;

        public string PromptFor(Interactor who) => door != null ? door.ExitPromptFor(who) : "";
        public void Interact(Interactor who) { if (door != null) door.Leave(who); }
    }
}
