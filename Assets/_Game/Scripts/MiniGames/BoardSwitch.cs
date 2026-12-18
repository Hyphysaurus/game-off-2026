using UnityEngine;

namespace ShiftJam
{
    /// <summary>The clock beside the board (D-0422): E changes which game stands on it, at either size.</summary>
    public sealed class BoardSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private BoardTable table;
        private Interactor _asked;

        public string PromptFor(Interactor who) => table != null ? table.SwitchPromptFor(who) : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked == null) return;
            Interactor who = _asked; _asked = null;
            if (PromptFor(who).Length > 0) table.NextGame(who);
        }
    }
}
