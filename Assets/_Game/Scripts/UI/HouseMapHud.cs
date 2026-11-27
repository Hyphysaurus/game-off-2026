using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lives on the HUD, outside both hidden roots, so a newly collected map can appear immediately.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(900)]
    public sealed class HouseMapHud : MonoBehaviour
    {
        [SerializeField] private GameObject map, frame;
        [SerializeField] private PlayerInput playerControls;
        private bool owned;

        /// <summary>The map maker supplies the calibrated image, separate pixel frame, and local player controls.</summary>
        public void Bind(GameObject mapRoot, GameObject frameRoot, PlayerInput controls)
        {
            map = mapRoot; frame = frameRoot; playerControls = controls;
        }

        private void OnEnable() { SaveGame.Changed += ReadOwnership; ReadOwnership(); SetVisible(false); }
        private void OnDisable() { SaveGame.Changed -= ReadOwnership; SetVisible(false); }
        private void ReadOwnership() => owned = HouseMapState.Owned;
        private void LateUpdate() => SetVisible(owned && HouseMapState.ActiveGameplay && playerControls != null && playerControls.isActiveAndEnabled);

        private void SetVisible(bool visible)
        {
            if (map != null && map.activeSelf != visible) map.SetActive(visible);
            if (frame != null && frame.activeSelf != visible) frame.SetActive(visible);
        }
    }
}
