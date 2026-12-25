using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spring shoes lying about (D-0582): Interact takes them, once per save slot. Life size reads why it cannot wear them.</summary>
    public sealed class SpringPickup : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Hidden while the player has them.")] private GameObject display;
        private SpringShoes _player; private float _nextLook;

        private void Start() => PickupCue.Attach(this, display != null ? display.transform : transform);

        public string PromptFor(Interactor who)
        {
            if (who == null || !who.TryGetComponent(out SpringShoes shoes) || shoes.Settings == null || shoes.Owned) return null;
            return who.Shifter != null && who.Shifter.Size == ShiftSize.Kid ? shoes.Settings.tooBig : shoes.Settings.prompt;
        }

        public void Interact(Interactor who)
        {
            if (who == null || !who.TryGetComponent(out SpringShoes shoes) || shoes.Owned || who.Shifter != null && who.Shifter.Size == ShiftSize.Kid) return;
            shoes.Give(); _player = shoes; Show();
        }

        private void Update() { if (_player == null && Time.unscaledTime >= _nextLook) { _nextLook = Time.unscaledTime + 1f; _player = FindFirstObjectByType<SpringShoes>(); } Show(); }
        private void Show() { bool show = _player == null || !_player.Owned; if (display != null && display.activeSelf != show) display.SetActive(show); }
    }
}
