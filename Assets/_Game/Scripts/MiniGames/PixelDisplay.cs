using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>Shows a <see cref="PixelScreen"/> twice from one texture (D-0424): on the computer's glass in the room and as the
    /// readable close-up on the screen.</summary>
    internal sealed class PixelDisplay
    {
        private const float Wide = 640f, High = 480f;
        private readonly Texture2D _texture;
        private readonly GameObject _world, _close;
        private readonly RectTransform _viewport, _panel;

        public PixelDisplay(Transform glass, Transform owner, int order)
        {
            _texture = new Texture2D(PixelScreen.Width, PixelScreen.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Family computer picture" };
            _world = Canvas(glass, "Arcade CRT", RenderMode.WorldSpace, 1);
            ((RectTransform)_world.transform).sizeDelta = new Vector2(Wide, High);
            Picture(Panel(_world.transform, Wide, High));

            _close = Canvas(owner, "Arcade close-up", RenderMode.ScreenSpaceOverlay, order);
            var scaler = _close.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _viewport = Panel(_close.transform, 0f, 0f);
            Colour(_viewport, new Color32(4, 12, 18, 208));
            _panel = Panel(_viewport, Wide, High);
            Colour(Panel(_panel, Wide + 16f, High + 16f), new Color32(33, 91, 88, 255));
            Picture(Panel(_panel, Wide, High));
            Show(false);
        }

        public void Viewport(Rect area)
        {
            _viewport.anchorMin = area.min; _viewport.anchorMax = area.max;
            _viewport.offsetMin = _viewport.offsetMax = Vector2.zero;
            _panel.localScale = Vector3.one * Mathf.Min(1.3f, area.width * 960f / (Wide + 48f), area.height * 720f / (High + 48f));
        }

        public void Draw(PixelScreen screen) { _texture.SetPixels32(screen.Dots); _texture.Apply(false); }
        public void Show(bool on) { if (_world != null) _world.SetActive(on); if (_close != null) _close.SetActive(on); }
        public void Destroy() { if (_world != null) Object.Destroy(_world); if (_close != null) Object.Destroy(_close); if (_texture != null) Object.Destroy(_texture); }

        private static GameObject Canvas(Transform parent, string name, RenderMode mode, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = mode; c.sortingOrder = order;
            return go;
        }

        private static RectTransform Panel(Transform parent, float w, float h)
        {
            var go = new GameObject("Panel", typeof(RectTransform)) { layer = parent.gameObject.layer };
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private static void Colour(RectTransform r, Color32 c) { var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; }
        private void Picture(RectTransform r) { var i = r.gameObject.AddComponent<RawImage>(); i.texture = _texture; i.raycastTarget = false; }
    }
}
