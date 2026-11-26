using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0246: a flash of colour round the screen's edges that comes up at once and fades away (a monster's bump landing
    /// on this PC's player, in the pixel HUD's pink). It has its own overlay canvas under the HUD (sorting order 15; the
    /// HUDs draw at 20), made the first time it is wanted and kept across scenes; it catches no clicks and switches itself
    /// off when the flash is over. The edge is one small picture made in code at the screen's shape (made again only when
    /// the screen's shape, the depth or the look changes): with the pixel HUD on (Resources/PixelKit) it steps down in
    /// hard bands, as the HUD's frames are drawn; without it, a smooth glow. Unscaled time: a hit-stop or a slow-down
    /// never holds it on the screen. Nothing allocated per frame.
    /// </summary>
    public sealed class EdgeFlash : MonoBehaviour
    {
        private const int SortOrder = 15;   // under the HUDs (20)
        private const int Tall = 90;        // the picture's height in texels; its width follows the screen's shape
        private const int Steps = 3;        // the pixel look's bands

        private static EdgeFlash _flash;

        private RawImage _image;
        private Texture2D _edge;
        private int _w, _h;
        private float _depth = -1f;
        private bool _pixel;
        private Color _colour;
        private float _alpha, _seconds = 1f, _at;

        /// <summary>Flashes shown since the game started (for checks).</summary>
        public static int Shown { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { _flash = null; Shown = 0; }   // the editor may enter Play without reloading scripts

        /// <summary>Flashes <paramref name="colour"/> round the screen's edges, <paramref name="alpha"/> strong at the very
        /// edge, reaching <paramref name="depth"/> of the screen's height in, fading away over <paramref name="seconds"/>.
        /// A new flash starts over from full.</summary>
        public static void Show(Color colour, float alpha, float seconds, float depth)
        {
            if (alpha <= 0f || seconds <= 0f || depth <= 0f || !Application.isPlaying) return;
            if (_flash == null) _flash = Make();
            _flash.Begin(colour, alpha, seconds, depth);
            Shown++;
        }

        private static EdgeFlash Make()
        {
            var go = new GameObject("EdgeFlash (D-0246)", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortOrder;
            var picture = new GameObject("Edge", typeof(RectTransform));
            picture.transform.SetParent(go.transform, false);
            var rect = (RectTransform)picture.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var flash = go.AddComponent<EdgeFlash>();
            flash._image = picture.AddComponent<RawImage>();
            flash._image.raycastTarget = false;
            go.SetActive(false);
            return flash;
        }

        private void Begin(Color colour, float alpha, float seconds, float depth)
        {
            Picture(depth, PixelKit.On);
            _colour = colour; _alpha = Mathf.Clamp01(alpha); _seconds = seconds; _at = Time.unscaledTime;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Tint(1f);
        }

        private void Update()
        {
            float t = (Time.unscaledTime - _at) / Mathf.Max(0.01f, _seconds);
            if (t >= 1f) { gameObject.SetActive(false); return; }
            float left = 1f - t;
            Tint(left * left);   // up at once, then away fast, settling out
        }

        private void Tint(float share)
        {
            Color c = _colour;
            c.a = _alpha * share;
            _image.color = c;
        }

        /// <summary>The edge picture for this screen's shape, <paramref name="depth"/> of its height deep, in the pixel look
        /// or the smooth one: made only when one of those changed.</summary>
        private void Picture(float depth, bool pixel)
        {
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            int h = Tall, w = Mathf.Clamp(Mathf.RoundToInt(Tall * aspect), 16, 1024);
            if (_edge != null && w == _w && h == _h && Mathf.Approximately(depth, _depth) && pixel == _pixel) return;
            if (_edge != null) Destroy(_edge);
            _w = w; _h = h; _depth = depth; _pixel = pixel;
            _edge = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "EdgeFlash (D-0246)",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = pixel ? FilterMode.Point : FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var texels = new Color32[w * h];
            float band = Mathf.Max(1f, depth * h);
            for (int y = 0; y < h; y++)
            {
                float cy = y + 0.5f;
                float dy = Mathf.Max(0f, Mathf.Max(band - cy, cy - (h - band)));
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f;
                    float dx = Mathf.Max(0f, Mathf.Max(band - cx, cx - (w - band)));
                    // 0 inside the clear middle, 1 at the very edge; the middle's corners are round
                    float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / band);
                    float a = pixel ? Mathf.Ceil(t * Steps - 0.001f) / Steps : t * t;
                    texels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            _edge.SetPixels32(texels);
            _edge.Apply(false, true);
            _image.texture = _edge;
        }

        private void OnDestroy()
        {
            if (_edge != null) Destroy(_edge);
            if (_flash == this) _flash = null;
        }
    }
}
