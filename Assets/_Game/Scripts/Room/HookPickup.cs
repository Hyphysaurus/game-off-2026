using UnityEngine;

namespace ShiftJam
{
    /// <summary>A grappling hook lying about (D-0572): Interact takes it, once per save slot; every one of them is gone then.</summary>
    public sealed class HookPickup : MonoBehaviour, IInteractable
    {
        private const float LookSeconds = 1f;
        [SerializeField, Tooltip("Hidden while the player has the hook.")] private GameObject display;
        private Grapple _player;
        private float _nextLook;

        private void Start() => PickupCue.Attach(this, display != null ? display.transform : transform);

        public string PromptFor(Interactor who)
        {
            if (who == null || !who.TryGetComponent(out Grapple hook) || hook.Settings == null) return null;
            return hook.Owned ? null : hook.Settings.prompt;
        }

        public void Interact(Interactor who)
        {
            if (who == null || !who.TryGetComponent(out Grapple hook) || hook.Owned) return;
            hook.Give();
            _player = hook;
            Show();
        }

        private void Update()
        {
            if (_player == null && Time.unscaledTime >= _nextLook) { _nextLook = Time.unscaledTime + LookSeconds; _player = FindFirstObjectByType<Grapple>(); }
            Show();
        }

        private void Show()
        {
            bool show = _player == null || !_player.Owned;
            if (display != null && display.activeSelf != show) display.SetActive(show);
        }
    }
}
