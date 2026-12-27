using UnityEngine;

namespace ShiftJam
{
    /// <summary>The jetpack on its stand in the Device Lab (D-0627): Interact puts it on, Interact again hangs it back. Life size reads why it cannot.</summary>
    public sealed class JetpackStand : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Hidden while the player has it on.")] private GameObject display;
        private Jetpack _pack;

        internal void Fit(GameObject shown) => display = shown;

        public string PromptFor(Interactor who)
        {
            if (who == null || !who.TryGetComponent(out Jetpack pack) || pack.Settings == null) return null;
            return who.Shifter != null && who.Shifter.Size == ShiftSize.Kid ? pack.Settings.tooBig : pack.Worn ? pack.Settings.takeOff : pack.Settings.putOn;
        }

        public void Interact(Interactor who)
        {
            if (who == null || !who.TryGetComponent(out Jetpack pack) || who.Shifter != null && who.Shifter.Size == ShiftSize.Kid) return;
            _pack = pack; pack.Wear(!pack.Worn);
        }

        private void Update() { bool there = _pack == null || !_pack.Worn; if (display != null && display.activeSelf != there) display.SetActive(there); }
    }
}
