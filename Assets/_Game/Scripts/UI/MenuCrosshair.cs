using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The menu gun's crosshair (D-0330, his "for our gun menu interface, add an obvious red crosshair that denotes where
    /// our selector is aimed"): a red ring with four ticks and a dot, drawn over the menu exactly where the gun points
    /// (MenuDarts' Aim on the menu's plane, through the menu's own camera). Over a slab it can choose, it grows a little and
    /// brightens; a shot kicks it. Hidden whenever the menu is not shown or no gun is held. Its own overlay canvas; its
    /// picture is drawn once in code (no art file). Made by MenuDarts.
    /// </summary>
    public sealed class MenuCrosshair : MonoBehaviour
    {
        private const float Size = 56f;                                   // reference pixels (1920 x 1080)
        private static readonly Color Red = new Color(1f, 0.16f, 0.2f, 0.95f);
        private static readonly Color RedOver = new Color(1f, 0.32f, 0.3f, 1f);
        private static Sprite _sprite;

        private RectTransform _mark;
        private Image _image;
        private Canvas _canvas;
        private float _grow = 1f;

        public static MenuCrosshair Make(Transform owner)
        {
            var go = new GameObject("Menu Crosshair (D-0330)");
            go.transform.SetParent(owner, false);
            var c = go.AddComponent<MenuCrosshair>();
            c._canvas = go.AddComponent<Canvas>();
            c._canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            c._canvas.sortingOrder = 850;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var mark = new GameObject("Mark", typeof(RectTransform));
            mark.transform.SetParent(go.transform, false);
            c._mark = (RectTransform)mark.transform;
            c._mark.anchorMin = c._mark.anchorMax = Vector2.zero;
            c._mark.pivot = new Vector2(0.5f, 0.5f);
            c._mark.sizeDelta = new Vector2(Size, Size);
            c._image = mark.AddComponent<Image>();
            c._image.sprite = Picture();
            c._image.raycastTarget = false;
            c._image.color = Red;
            c._canvas.enabled = false;
            return c;
        }

        /// <summary>Puts the mark over <paramref name="aim"/> as <paramref name="view"/> sees it; hidden when there is no
        /// view or the aim is behind it.</summary>
        public void Follow(Camera view, Vector3 aim, bool overChoice, float kick)
        {
            bool show = view != null && view.isActiveAndEnabled && !BodyPicker.IsOpen;   // D-0360: no aim over "Who are you?" (choosing, not shooting)
            Vector3 sp = show ? view.WorldToScreenPoint(aim) : Vector3.zero;
            show &= sp.z > 0f;
            if (_canvas.enabled != show) _canvas.enabled = show;
            if (!show) return;
            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            // the overlay canvas is laid out in reference pixels: the screen point divided by the canvas's scale
            _mark.anchoredPosition = new Vector2(sp.x, sp.y) / scale;
            float want = (overChoice ? 1.25f : 1f) + Mathf.Abs(kick) * 2.5f;
            _grow = Mathf.Lerp(_grow, want, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            _mark.localScale = Vector3.one * _grow;
            _image.color = overChoice ? RedOver : Red;
        }

        /// <summary>The crosshair's picture, drawn once: a ring, four ticks pointing in, a centre dot, a thin dark edge so
        /// it reads on light slabs too.</summary>
        private static Sprite Picture()
        {
            if (_sprite != null) return _sprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 0f, edge = 0f;
                    a = Mathf.Max(a, Band(r, 24f, 2.6f));                                   // the ring
                    a = Mathf.Max(a, Band(r, 0f, 3.6f));                                    // the dot
                    bool onAxis = Mathf.Abs(dx) < 1.8f || Mathf.Abs(dy) < 1.8f;
                    if (onAxis && r > 9f && r < 19f) a = Mathf.Max(a, 1f);                   // the ticks, pointing in
                    edge = Mathf.Max(Band(r, 24f, 4.2f), Band(r, 0f, 5.2f));
                    if (onAxis && r > 8f && r < 20f && (Mathf.Abs(dx) < 2.8f || Mathf.Abs(dy) < 2.8f)) edge = Mathf.Max(edge, 1f);
                    Color col = Color.Lerp(new Color(0.1f, 0f, 0.02f, edge * 0.8f), Color.white, a);
                    col.a = Mathf.Max(a, edge * 0.8f);
                    px[y * n + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _sprite;
        }

        /// <summary>1 inside a band of half-width <paramref name="half"/> round <paramref name="at"/>, soft at its edges.</summary>
        private static float Band(float r, float at, float half) => Mathf.Clamp01(half - Mathf.Abs(r - at) + 0.5f);
    }
}
