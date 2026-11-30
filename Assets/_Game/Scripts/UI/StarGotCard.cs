using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0263: the big pixel card of a gold star (his "you got a star!"): the big word (SHINY!) drawn in one of his title
    /// gradients, the star's title under it and the count under that, on a pixel panel framed in the palette's rim colour.
    /// The pixel font is a bitmap font, so TextMesh Pro cannot outline it or shade it in four colours: the word is drawn in
    /// layers instead, as his title is painted: a ring of copies in the dark outline (one font pixel out), a ring in the
    /// rim colour (half a font pixel out), and on top four copies, each seen only through its own band of the letters'
    /// height (RectMask2D), in the fill's four colours from top to bottom: hard bands, like his pixel titles.
    /// Built in code on its own overlay canvas, under the toasts. StarGot makes it, times it and removes it.
    /// </summary>
    public sealed class StarGotCard : MonoBehaviour
    {
        private const int Sorting = 58;          // over the HUDs (35..45), under the toasts (60) and the key help (60)
        private const float Pad = 16f;           // room inside the panel round the words (canvas pixels at 1080 high)
        private const float LineGap = 12f;
        private const int TitleSize = PixelKit.Huge, CountSize = PixelKit.Big;

        private static readonly Vector2[] Ring =
        {
            new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f),
            new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f),
        };

        private CanvasGroup _group;
        private RectTransform _card, _word;
        private float _pop = 0.3f, _fit = 1f;

        /// <summary>A new card (hidden until <see cref="Tick"/> pops it) under <paramref name="parent"/>. Needs the pixel kit
        /// (PixelKit.On); null without it.</summary>
        public static StarGotCard Make(Transform parent, StarGotSettings.Palette palette, string word, string title, string count, int wordSize, float rise, float popSeconds)
        {
            if (!PixelKit.On) return null;
            var host = new GameObject("Star Got Card (D-0263)");
            host.transform.SetParent(parent, false);
            var card = host.AddComponent<StarGotCard>();
            card._group = PixelKit.MakeCanvas(host, Sorting);
            card._pop = Mathf.Max(0.05f, popSeconds);
            card.Build(palette, word ?? "", title ?? "", count ?? "", Mathf.Max(8, wordSize), rise);
            card.Tick(0f);
            return card;
        }

        private void Build(StarGotSettings.Palette p, string word, string title, string count, int wordSize, float rise)
        {
            float px = Mathf.Max(1f, Mathf.Round(wordSize / 8f));   // one pixel of the pixel font at this size
            float rim = Mathf.Max(1f, Mathf.Round(px * 0.5f));

            _card = Rect("Card", transform, Vector2.zero);
            _card.anchoredPosition = new Vector2(0f, Mathf.Round(rise));
            // The panel's inside: the palette's outline tinted toward its darkest fill, so the dark outline round the word
            // still reads against it.
            Color inside = Color.Lerp(p.outline, p.Fill(3), 0.4f); inside.a = 0.94f;
            PixelKit.Panel(_card, p.rim, inside);

            // Measured with a plain copy first: the widths size the panel, the ink's top and bottom place the bands.
            TextMeshProUGUI probe = Words(_card, word, wordSize, Color.white, Vector2.zero, true);
            float wordWide = PixelKit.Wide(probe, word);
            float wordHigh = Mathf.Ceil(wordSize * 1.25f);
            probe.rectTransform.sizeDelta = new Vector2(wordWide + px * 4f, wordHigh);
            probe.ForceMeshUpdate();
            Ink(probe, out float inkTop, out float inkBottom, wordSize);
            probe.gameObject.SetActive(false);
            Destroy(probe.gameObject);

            TextMeshProUGUI measure = Words(_card, title + count, TitleSize, Color.white, Vector2.zero, true);
            float titleWide = title.Length > 0 ? PixelKit.Wide(measure, title) : 0f;
            measure.fontSize = CountSize;
            float countWide = count.Length > 0 ? PixelKit.Wide(measure, count) : 0f;
            measure.gameObject.SetActive(false);
            Destroy(measure.gameObject);

            float wide = Mathf.Ceil(Mathf.Max(wordWide + px * 4f, titleWide, countWide) + Pad * 2f);
            float high = Pad * 2f + wordHigh + (title.Length > 0 ? LineGap + TitleSize * 1.25f : 0f) + (count.Length > 0 ? LineGap + CountSize * 1.25f : 0f);
            high = Mathf.Ceil(high);
            _card.sizeDelta = new Vector2(wide, high);
            // A fixed caption never chases a rotating model or disappears behind it.
            Canvas.ForceUpdateCanvases();
            var canvasRect = (RectTransform)transform;
            float canvasWidth = Mathf.Max(1f, canvasRect.rect.width);
            float canvasHeight = Mathf.Max(1f, canvasRect.rect.height);
            _fit = Mathf.Min(1f, (canvasWidth - Pad * 2f) / wide, (canvasHeight - Pad * 2f) / high);
            _fit = Mathf.Max(0.01f, _fit);
            float limit = Mathf.Max(0f, (canvasHeight - high * _fit) * 0.5f - Pad);
            _card.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Clamp(rise, -limit, limit)));

            // The word: the outline ring, the rim ring, then the four bands.
            float y = high * 0.5f - Pad - wordHigh * 0.5f;
            _word = Rect("Word", _card, new Vector2(wordWide + px * 4f, wordHigh));
            _word.anchoredPosition = new Vector2(0f, Mathf.Round(y));
            foreach (Vector2 d in Ring) Words(_word, word, wordSize, p.outline, d * px, false);
            Words(_word, word, wordSize, p.outline, new Vector2(0f, -px * 2f), false);   // a deeper drop under it, as his title's
            foreach (Vector2 d in Ring) Words(_word, word, wordSize, p.rim, d * rim, false);
            Bands(p, word, wordSize, inkTop, inkBottom, px);

            // The title (cream, with a dark drop) and the count (the rim colour).
            float at = high * 0.5f - Pad - wordHigh;
            if (title.Length > 0)
            {
                at -= LineGap + TitleSize * 0.625f;
                var line = Rect("Title", _card, new Vector2(titleWide + 8f, TitleSize * 1.25f));
                line.anchoredPosition = new Vector2(0f, Mathf.Round(at));
                Words(line, title, TitleSize, p.outline, new Vector2(0f, -4f), false);
                Words(line, title, TitleSize, p.Fill(0), Vector2.zero, false);
                at -= TitleSize * 0.625f;
            }
            if (count.Length > 0)
            {
                at -= LineGap + CountSize * 0.625f;
                var line = Rect("Count", _card, new Vector2(countWide + 8f, CountSize * 1.25f));
                line.anchoredPosition = new Vector2(0f, Mathf.Round(at));
                Words(line, count, CountSize, p.outline, new Vector2(0f, -3f), false);
                Words(line, count, CountSize, p.rim, Vector2.zero, false);
            }
        }

        /// <summary>The four fill bands: each a copy of the word seen through a strip of its own height (RectMask2D), the
        /// strips' edges on whole font pixels so the bands are crisp. The top strip reaches up and the bottom one down past
        /// the letters, so nothing of the fill is cut.</summary>
        private void Bands(StarGotSettings.Palette p, string word, int size, float top, float bottom, float px)
        {
            float tall = Mathf.Max(px, top - bottom);
            var edges = new List<float> { top + size * 4f };
            for (int i = 1; i < 4; i++) edges.Add(top - Mathf.Round(tall * i / 4f / px) * px);
            edges.Add(bottom - size * 4f);
            Vector2 whole = _word.sizeDelta;
            for (int i = 0; i < 4; i++)
            {
                float hi = edges[i], lo = edges[i + 1];
                if (hi - lo < 0.5f) continue;
                float mid = (hi + lo) * 0.5f;
                var strip = Rect("Band " + i, _word, new Vector2(whole.x + size * 2f, hi - lo));
                strip.anchoredPosition = new Vector2(0f, mid);
                strip.gameObject.AddComponent<RectMask2D>();
                TextMeshProUGUI t = Words(strip, word, size, p.Fill(i), Vector2.zero, false);
                t.rectTransform.sizeDelta = whole;
                t.rectTransform.anchoredPosition = new Vector2(0f, -mid);   // back where the word is: only the strip moved
            }
        }

        /// <summary>The top and bottom of the letters' ink, in the text's own space (from the glyphs' own measures).</summary>
        private static void Ink(TMP_Text t, out float top, out float bottom, int size)
        {
            top = float.MinValue; bottom = float.MaxValue;
            TMP_TextInfo info = t.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (!c.isVisible) continue;
                top = Mathf.Max(top, c.topLeft.y);
                bottom = Mathf.Min(bottom, c.bottomLeft.y);
            }
            if (top <= bottom) { top = size * 0.5f; bottom = -size * 0.5f; }   // nothing drawn: the line's own middle
        }

        private static TextMeshProUGUI Words(RectTransform parent, string words, int size, Color colour, Vector2 offset, bool stretch)
        {
            var rt = Rect("Words", parent, stretch ? Vector2.zero : parent.sizeDelta);
            rt.anchoredPosition = offset;
            TextMeshProUGUI t = PixelKit.Text(rt, size, colour, true, TextAlignmentOptions.Center);
            t.text = words;
            return t;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>The pop, <paramref name="seconds"/> after it starts (below 0: hidden): a gentle fade and settle without rotation. Once settled it sits still at whole pixels (a pixel font blurs while it moves).</summary>
        public void Tick(float seconds)
        {
            if (_card == null) return;
            if (seconds < 0f) { _card.localScale = Vector3.zero; return; }
            float k = Mathf.Clamp01(seconds / _pop);
            float s = Mathf.Lerp(0.96f, 1f, Ease(k)) * _fit;
            _group.alpha = Ease(k);
            _card.localScale = new Vector3(s, s, 1f);
            _card.localRotation = Quaternion.identity;
        }

        /// <summary>The way out, <paramref name="share"/> 0..1: fades without moving the words.</summary>
        public void Out(float share)
        {
            share = Mathf.Clamp01(share);
            if (_group != null) _group.alpha = 1f - share;
            if (_card != null) _card.localScale = new Vector3(_fit, _fit, 1f);
        }

        private static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
    }
}
