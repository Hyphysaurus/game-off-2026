using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// Where the grappling hook would hold (D-0572; his Goblin Adventure marks its hook points): in the air, with the hook in the bag, a
    /// pixel mark stands on the spot, an arrow up where the toy would be hauled onto its feet, a hook where it would swing, with the key
    /// under it. Added to the player by Grapple; only for the player played on this PC.
    /// </summary>
    internal sealed class GrappleHud : MonoBehaviour
    {
        private const int Sorting = 36;
        private const float Pixel = 4f;
        private static readonly string[] Up =
        {
            "oooo.....oooo",
            "oggo.....oggo",
            "ogoo..o..oogo",
            "ooo..owo..ooo",
            "....owwwo....",
            "...owwwwwo...",
            "...ooowooo...",
            ".....owo.....",
            ".....owo.....",
            "ooo..owo..ooo",
            "ogoo.ooo.oogo",
            "oggo.....oggo",
            "oooo.....oooo",
        };
        private static readonly string[] Swing =
        {
            "oooo.....oooo",
            "occo.....occo",
            "ocoo.ooo.ooco",
            "ooo..owo..ooo",
            ".....owo.....",
            ".....owo.....",
            ".oo..owo..oo.",
            ".owo.owo.owo.",
            ".owwoowoowwo.",
            "ooowwwwwwwooo",
            "ocooowwwoooco",
            "occo.ooo.occo",
            "oooo.....oooo",
        };
        private static readonly string[] Round =
        {
            ".....ggggggg.....",
            "...gg.......gg...",
            "..g...........g..",
            ".g.............g.",
            ".g.............g.",
            "g...............g",
            "g...............g",
            "g...............g",
            "g...............g",
            "g...............g",
            "g...............g",
            "g...............g",
            ".g.............g.",
            ".g.............g.",
            "..g...........g..",
            "...gg.......gg...",
            ".....ggggggg.....",
        };
        private static Sprite _up, _swing, _round;

        private Grapple _hook; private ShiftCharge _charge;
        private GameObject _canvas; private RectTransform _rt, _mark; private Image _picture, _ring; private PixelKit.KeyRow _row;
        private float _pop; private bool _was; private Vector3 _at; private bool _stood;

        private void Awake() { _hook = GetComponent<Grapple>(); }
        private void OnDisable() { if (_canvas != null) _canvas.SetActive(false); }

        private void LateUpdate()
        {
            if (_charge == null) TryGetComponent(out _charge);
            Grapple.Hold hold = default;
            bool show = _charge != null && _charge.HasHud && _hook != null && _hook.Ready && _hook.Sees(out hold) && !KeyHelp.IsOpen && !DebugConsole.IsOpen && !StickerChart.IsOpen && !GameFlow.ShowingCard;
            Camera eye = show ? Camera.main : null;
            Vector3 v = eye != null ? eye.WorldToViewportPoint(hold.Tip) : default;
            if (!show || eye == null || v.z <= eye.nearClipPlane) { if (_canvas != null && _canvas.activeSelf) _canvas.SetActive(false); _was = false; return; }
            if (_canvas == null) Build();
            _canvas.SetActive(true);
            if (!_was || hold.stands != _stood || (hold.Tip - _at).sqrMagnitude > 16f) _pop = Time.unscaledTime;
            _was = true; _stood = hold.stands; _at = hold.Tip;
            _picture.sprite = hold.stands ? _up != null ? _up : _up = Picture(Up) : _swing != null ? _swing : _swing = Picture(Swing);
            _row.Prompt(Grapple.KeyName + "  " + _hook.Settings.hudWords);
            _row.Root.anchoredPosition = new Vector2(-Mathf.Round(_row.Width * 0.5f), 0f);
            Vector2 size = _rt.rect.size;
            _mark.anchoredPosition = new Vector2(Mathf.Round(Mathf.Clamp(v.x * size.x, 60f, size.x - 60f)), Mathf.Round(Mathf.Clamp(v.y * size.y, 90f, size.y - 60f)));
            float t = (Time.unscaledTime - _pop) / 0.14f, swell = t < 1f ? 1.5f - 0.5f * t : 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 9f);
            _picture.rectTransform.localScale = new Vector3(swell, swell, 1f);
            _ring.enabled = hold.spot != null;   // a place made for the hook wears a gold ring round its mark (D-0575)
            if (_ring.enabled) { float r = (t < 1f ? 1.9f - 0.9f * t : 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f)); _ring.rectTransform.localScale = new Vector3(r, r, 1f); }
        }

        private void Build()
        {
            _canvas = new GameObject("Grappling hook mark (D-0572)", typeof(RectTransform));
            _canvas.transform.SetParent(transform, false);
            PixelKit.MakeCanvas(_canvas, Sorting);
            _rt = (RectTransform)_canvas.transform;
            var mid = new Vector2(0.5f, 0.5f);
            _mark = BuildUiKit.Rect("Mark", _rt, Vector2.zero, Vector2.zero, mid, Vector2.zero, new Vector2(10f, 10f));
            _ring = BuildUiKit.Rect("Ring", _mark, mid, mid, mid, Vector2.zero, new Vector2(Round[0].Length, Round.Length) * (Pixel * 1.35f)).gameObject.AddComponent<Image>();
            _ring.sprite = _round != null ? _round : _round = Picture(Round); _ring.raycastTarget = false;
            _picture = BuildUiKit.Rect("Picture", _mark, mid, mid, mid, Vector2.zero, new Vector2(Up[0].Length, Up.Length) * Pixel).gameObject.AddComponent<Image>();
            _picture.raycastTarget = false;
            RectTransform under = BuildUiKit.Rect("Key", _mark, mid, mid, mid, new Vector2(0f, -52f), new Vector2(10f, 32f));
            _row = new PixelKit.KeyRow(under, "Row", PixelKit.Body, PixelKit.Cream);
        }

        private static Sprite Picture(string[] rows)
        {
            int w = rows[0].Length, h = rows.Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                char c = rows[y][x];
                px[(h - 1 - y) * w + x] = c == 'o' ? (Color32)PixelKit.Ink : c == 'g' ? (Color32)PixelKit.Gold : c == 'c' ? (Color32)PixelKit.Cyan : c == 'w' ? (Color32)PixelKit.Cream : new Color32(255, 255, 255, 0);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Hook mark", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px); tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
