using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0592: words that jump out of a mini game, in the big block letters: at the piece for a run of good moments ("Nice!", "Great!"), over
    /// the whole picture for a win. The letters come one after another, spring, drift up and are gone. MiniGameJuice says them; which words,
    /// how big, how long: Resources/MiniGameJuice. On real time, like the panel, so a slow moment does not hold them up.
    /// </summary>
    internal sealed class MiniGameWords : MonoBehaviour
    {
        private const int Most = 4, Sorting = 41;   // just over the games' panel
        private const float Apart = 0.028f, In = 0.2f, Out = 0.24f;

        private sealed class Word { public RectTransform at; public TextMeshProUGUI text; public float t, wait, seconds; public Vector2 from; public bool on, big; }

        private static MiniGameWords _now;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => _now = null;

        private readonly Word[] _words = new Word[Most]; private int _next; private RectTransform _canvas;

        /// <summary>Says it at a place in the world as <paramref name="eye"/> sees it, or in the upper middle without one.</summary>
        internal static void Pop(string words, Camera eye, Vector3? place, int pixels, float seconds, Color colour, bool big = false, float wait = 0f)
        {
            if (string.IsNullOrEmpty(words) || pixels <= 0 || seconds <= 0f || BlockLetters.Font == null) return;
            if (_now == null) { _now = new GameObject("Mini game words", typeof(RectTransform)).AddComponent<MiniGameWords>(); _now.Build(); }
            _now.Show(words, eye, place, pixels, seconds, colour, big, wait);
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = Sorting; _canvas = (RectTransform)transform;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = BuildUiKit.HudMatch;
        }

        private void Show(string words, Camera eye, Vector3? place, int pixels, float seconds, Color colour, bool big, float wait)
        {
            Word w = _words[_next]; _next = (_next + 1) % Most;
            if (w == null)
            {
                RectTransform rt = BuildUiKit.Rect("Word", transform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(900f, 140f));
                w = new Word { at = rt, text = BlockLetters.Text(rt, pixels, TextAlignmentOptions.Center) }; _words[(_next + Most - 1) % Most] = w;
            }
            Vector2 at = new Vector2(0f, big ? 210f : 150f); Rect r = _canvas.rect;
            if (place.HasValue && eye != null)
            {
                Vector3 on = eye.WorldToScreenPoint(place.Value);
                if (on.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, on, null, out Vector2 there)) at = there + Vector2.up * (20f + 9f * pixels);
            }
            at.x = Mathf.Clamp(at.x, -r.width * 0.5f + 220f, r.width * 0.5f - 220f); at.y = Mathf.Clamp(at.y, -r.height * 0.5f + 160f, r.height * 0.5f - 200f);
            w.text.text = words; w.text.fontSize = BlockLetters.SizeFor(pixels); w.text.color = colour; w.from = at; w.t = 0f; w.wait = wait; w.seconds = seconds; w.on = true; w.big = big;
            w.at.anchoredPosition = at; w.at.localRotation = Quaternion.Euler(0f, 0f, big ? 0f : Random.Range(-7f, 7f)); w.at.gameObject.SetActive(wait <= 0f); if (wait <= 0f) Letters(w);
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            foreach (Word w in _words)
            {
                if (w == null || !w.on) continue;
                if (w.wait > 0f) { w.wait -= dt; if (w.wait > 0f) continue; if (StarGot.TakesScreen) { w.on = false; continue; } w.at.gameObject.SetActive(true); }   // the star's own card says it
                w.t += dt; if (w.t >= w.seconds) { w.on = false; w.at.gameObject.SetActive(false); continue; }
                w.at.anchoredPosition = w.from + Vector2.up * ((w.big ? 16f : 44f) * (w.t / w.seconds));
                Letters(w);
            }
        }

        /// <summary>Every letter has its own spring, a little after the one before it, and goes the same way at the end.</summary>
        private static void Letters(Word w)
        {
            w.text.ForceMeshUpdate(); TMP_TextInfo info = w.text.textInfo; float left = w.seconds - w.t;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i]; if (!c.isVisible) continue;
                float k = (w.t - i * Apart) / In, size = k <= 0f ? 0f : k >= 1f ? 1f : Spring(k), gone = Mathf.Clamp01((left - (info.characterCount - i) * Apart * 0.5f) / Out); size *= Mathf.SmoothStep(0f, 1f, gone);
                float hop = w.big ? Mathf.Sin(Mathf.Max(0f, w.t - i * 0.06f) * 9f) * 5f * Mathf.Clamp01(k) : 0f;
                Vector3[] v = info.meshInfo[c.materialReferenceIndex].vertices; int at = c.vertexIndex; Vector3 mid = (v[at] + v[at + 2]) * 0.5f;
                for (int n = 0; n < 4; n++) v[at + n] = mid + (v[at + n] - mid) * size + Vector3.up * hop;
            }
            w.text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        private static float Spring(float k) { float x = k - 1f; return 1f + 3.2f * x * x * x + 2.2f * x * x; }
    }
}
