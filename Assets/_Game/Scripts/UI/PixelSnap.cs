using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// Keeps a PixelKit frame (a 9-sliced Point-filtered Image) drawn at whole screen pixels (26 Nov): the HUD canvases
    /// scale with the screen's height, so at 1180 high a 4-pixel frame came out 4 pixels on one side and 5 on another and
    /// the cards looked lopsided. Each frame pixel is drawn as the nearest whole number of screen pixels to the canvas's
    /// scale (PixelKit.SnapMultiplier); the panel's own size still follows the canvas. Set again only when the canvas's
    /// scale changes. PixelKit adds it to every frame it makes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class PixelSnap : MonoBehaviour
    {
        private Image _img;
        private float _scale = -1f;

        /// <summary>Puts a snap on <paramref name="img"/> (once) and snaps it now.</summary>
        public static void On(Image img)
        {
            if (img == null) return;
            var snap = img.GetComponent<PixelSnap>();
            if (snap == null) snap = img.gameObject.AddComponent<PixelSnap>();
            snap._img = img;
            snap._scale = -1f;
            snap.Snap();
        }

        private void OnEnable() { _scale = -1f; Snap(); }

        private void LateUpdate() => Snap();

        private void Snap()
        {
            if (_img == null) _img = GetComponent<Image>();
            Canvas canvas = _img != null ? _img.canvas : null;
            // No canvas yet (made before it is parented): 1, as before; snapped once it has one.
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 0f;
            if (scale == _scale) return;
            _scale = scale;
            float m = PixelKit.SnapMultiplier(scale);
            if (_img.pixelsPerUnitMultiplier != m) _img.pixelsPerUnitMultiplier = m;
        }
    }
}
