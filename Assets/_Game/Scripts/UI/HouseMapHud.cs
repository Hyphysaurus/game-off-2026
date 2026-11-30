using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lives on the HUD, outside both hidden roots, so a newly collected map can appear immediately.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(900)]
    public sealed class HouseMapHud : MonoBehaviour
    {
        [SerializeField] private GameObject map, frame;
        [SerializeField] private PlayerInput playerControls;
        private const string TabPath = "MapTab";
        private const float UnfoldSeconds = 0.24f;
        private const float FoldedHeight = 0.12f;
        private bool owned, unfolding;
        private Transform tab;
        private Vector3 tabRestScale;
        private float unfoldStart;

        /// <summary>The map maker supplies the calibrated image, separate pixel frame, and local player controls.</summary>
        public void Bind(GameObject mapRoot, GameObject frameRoot, PlayerInput controls)
        {
            map = mapRoot; frame = frameRoot; playerControls = controls;
        }

        private void OnEnable()
        {
            SaveGame.Changed += ReadOwnership;
            HouseMapState.Collected += OnCollected;
            ReadOwnership();
            SetVisible(false);
        }

        private void OnDisable()
        {
            SaveGame.Changed -= ReadOwnership;
            HouseMapState.Collected -= OnCollected;
            FinishUnfold();
            SetVisible(false);
        }

        private void ReadOwnership() => owned = HouseMapState.Owned;

        private void OnCollected()
        {
            if (playerControls == null || !playerControls.isActiveAndEnabled) return;
            var paperSounds = GlideSettings.Load();
            if (paperSounds != null) UiAudio.Play(paperSounds.fold);
            tab = frame != null ? frame.transform.Find(TabPath) : null;
            if (tab == null) return;
            tabRestScale = tab.localScale;
            unfoldStart = Time.time;
            unfolding = true;
        }

        private void LateUpdate()
        {
            bool visible = owned && HouseMapState.ActiveGameplay && playerControls != null && playerControls.isActiveAndEnabled;
            SetVisible(visible);
            if (!unfolding) return;
            float progress = (Time.time - unfoldStart) / UnfoldSeconds;
            if (!visible || tab == null || progress >= 1f) { FinishUnfold(); return; }
            float height = Mathf.Lerp(FoldedHeight, 1f, Mathf.SmoothStep(0f, 1f, progress));
            tab.localScale = new Vector3(tabRestScale.x, tabRestScale.y * height, tabRestScale.z);
        }

        private void FinishUnfold()
        {
            if (unfolding && tab != null) tab.localScale = tabRestScale;
            unfolding = false;
        }

        private void SetVisible(bool visible)
        {
            if (map != null && map.activeSelf != visible) map.SetActive(visible);
            if (frame != null && frame.activeSelf != visible) frame.SetActive(visible);
        }
    }
}
