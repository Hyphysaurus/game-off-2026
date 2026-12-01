using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0293, the coin counter: a small chip in the top right corner, a gold coin and "12 / 40" (the coins collected on
    /// this save slot / all the coins in the scene). It pops each time a coin is collected. In the pixel look (PixelKit >
    /// Pixel On) it is a pixel panel with the gold "reward" frame; otherwise a cream sticker with a dark outline like the
    /// objectives card. Made by itself when the game starts and kept across scene loads (no scene or prefab holds it).
    /// Hidden in a scene with no coins, online, on the title, in the menus, the key sheet and the Sticker Chart, during the
    /// end card, the credits, a gold star's celebration, a race and Build Mode. CollectibleSettings > Hud Always unticked:
    /// it only slides in for a few seconds after a coin.
    /// </summary>
    public sealed class CollectibleHud : MonoBehaviour
    {
        private const int Sorting = 34;                  // under the objectives card (35) and the toasts (60)
        private const string FontPath = "HUD/Fredoka SDF";   // the objectives card's font, for the plain look
        private const float PixPad = 14f, PixIcon = 32f, PixGap = 10f;
        private const float Pad = 14f, Icon = 34f, Gap = 10f, High = 54f, Outline = 4f, Round = 16f, Letters = 28f;
        private const float PopSeconds = 0.3f, PopGrow = 0.25f, FadeSpeed = 8f;
        private static readonly Color Ink = new Color32(0x1f, 0x1b, 0x2e, 0xff);      // the objectives card's outline
        private static readonly Color Card = new Color32(0xff, 0xf7, 0xe0, 0xff);     // and its cream

        private static CollectibleHud _instance;
        private static Sprite _coin;

        private CanvasGroup _group;
        private RectTransform _chip, _textRt;
        private TextMeshProUGUI _text;
        private bool _pixel;
        private int _shownGot = -1, _shownTotal = -1, _shownPurse = -1, _shownState = -1;
        private string _shownFormat;
        private float _popAt = -10f, _showUntil = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() => Get();

        /// <summary>The counter, made on the first call (kept across scene loads). Batch runs make none.</summary>
        public static CollectibleHud Get()
        {
            if (_instance != null) return _instance;
            if (Application.isBatchMode || !Application.isPlaying) return null;
            var go = new GameObject("CollectibleHud");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CollectibleHud>();
            return _instance;
        }

        private void Awake()
        {
            Build();
            Collectible.Picked += OnPicked;
        }

        private void OnDestroy() => Collectible.Picked -= OnPicked;

        private void OnPicked()
        {
            _popAt = Time.unscaledTime;
            _showUntil = Time.unscaledTime + CollectibleSettings.Load().hudShowSeconds;
        }

        /// <summary>The counter may be on the screen now: coins here, in play, offline, nothing in front of its corner.</summary>
        private static bool CanShow() =>
            Collectible.Count > 0 && !NetSession.InParty
            && !(TitleMenu.IsOpen || PauseMenu.IsOpen || KeyHelp.IsOpen || StickerChart.IsOpen)
            && !GameFlow.ShowingCard && !CreditsRoll.Blocking && !StarGot.Playing && !RaceState.Running
            && GameMode.Current != GameMode.Mode.Build;

        private void Update()
        {
            CollectibleSettings s = CollectibleSettings.Load();
            float now = Time.unscaledTime;
            bool show = CanShow() && (s.hudAlways || now < _showUntil);
            float target = show ? 1f : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime * FadeSpeed);
            if (_group.alpha <= 0f) return;

            // D-0341: toy coins {0}/{1}, the purse {2}, life-size gems {3}/{4}; the kind this size cannot take is dimmed ({5}, {6})
            int got = Collectible.CoinsGot, total = Collectible.CoinsTotal, purse = CoinWallet.Amount;
            int gems = Collectible.GemsGot, gemTotal = Collectible.GemsTotal;
            bool kid = Collectible.PlayerSizeShare >= 0.5f;
            int state = got * 31 + gems * 7 + (kid ? 1 : 0) + gemTotal * 131;
            if (got != _shownGot || total != _shownTotal || purse != _shownPurse || state != _shownState || s.counterFormat != _shownFormat)
            {
                _shownGot = got; _shownTotal = total; _shownPurse = purse; _shownState = state; _shownFormat = s.counterFormat;
                string words = s.counterFormat.Replace("{2}", purse.ToString()).Replace("{3}", gems.ToString()).Replace("{4}", gemTotal.ToString())
                    .Replace("{5}", kid ? "<alpha=#66>" : "<alpha=#FF>").Replace("{6}", kid ? "<alpha=#FF>" : "<alpha=#66>");
                _text.text = Objectives.Format(words, got, total);
                Layout();
            }

            // The pop: a quick swell that settles back, the words gold for a moment.
            float k = (now - _popAt) / PopSeconds;
            float grow = k >= 0f && k < 1f ? PopGrow * (1f - k) * (1f - k) : 0f;
            _chip.localScale = Vector3.one * (1f + grow);
            Color calm = _pixel ? PixelKit.Cream : Ink;
            _text.color = k >= 0f && k < 1f ? Color.Lerp(PixelKit.Gold, calm, k) : calm;
        }

        // ---------- building ----------

        private void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _group = PixelKit.MakeCanvas(canvasGo, Sorting);
            _group.alpha = 0f;
            _pixel = PixelKit.On;
            Vector2 topRight = new Vector2(1f, 1f), left = new Vector2(0f, 0.5f);

            if (_pixel)
            {
                _chip = BuildUiKit.Rect("Coins", canvasGo.transform, topRight, topRight, topRight, new Vector2(-PixelKit.Edge, -PixelKit.Edge), new Vector2(160f, PixelKit.Glyph + PixPad * 2f));
                PixelKit.Panel(_chip, PixelKit.Frame.Reward);
                var icon = BuildUiKit.Rect("Coin", _chip, left, left, left, new Vector2(PixPad, 0f), new Vector2(PixIcon, PixIcon)).gameObject.AddComponent<Image>();
                icon.sprite = CoinSprite; icon.preserveAspect = true; icon.raycastTarget = false;
                _textRt = BuildUiKit.Rect("Count", _chip, left, left, left, new Vector2(PixPad + PixIcon + PixGap, 0f), new Vector2(100f, PixelKit.Glyph));
                _text = PixelKit.Text(_textRt, PixelKit.Body, PixelKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            }
            else
            {
                Vector2 middle = new Vector2(0.5f, 0.5f);
                _chip = BuildUiKit.Rect("Coins", canvasGo.transform, topRight, topRight, topRight, new Vector2(-24f, -24f), new Vector2(160f, High));
                HudShapes.RoundedImage(BuildUiKit.Rect("Outline", _chip, Vector2.zero, Vector2.one, middle, Vector2.zero, Vector2.zero), Ink, Round);
                HudShapes.RoundedImage(BuildUiKit.Rect("Fill", _chip, Vector2.zero, Vector2.one, middle, Vector2.zero, new Vector2(-Outline * 2f, -Outline * 2f)), Card, Round - Outline);
                var icon = BuildUiKit.Rect("Coin", _chip, left, left, left, new Vector2(Pad, 0f), new Vector2(Icon, Icon)).gameObject.AddComponent<Image>();
                icon.sprite = CoinSprite; icon.preserveAspect = true; icon.raycastTarget = false;
                _textRt = BuildUiKit.Rect("Count", _chip, left, left, left, new Vector2(Pad + Icon + Gap, 0f), new Vector2(100f, High - Outline * 2f));
                _text = _textRt.gameObject.AddComponent<TextMeshProUGUI>();
                var font = Resources.Load<TMP_FontAsset>(FontPath);
                if (font != null) _text.font = font;
                _text.fontSize = Letters;
                _text.fontStyle = FontStyles.Bold;
                _text.color = Ink;
                _text.alignment = TextAlignmentOptions.MidlineLeft;
                _text.textWrappingMode = TextWrappingModes.NoWrap;
                _text.raycastTarget = false;
            }
        }

        /// <summary>The chip as wide as its words: the padding, the coin, the gap, the words, the padding.</summary>
        private void Layout()
        {
            float wide = Mathf.Ceil(PixelKit.Wide(_text, _text.text));
            _textRt.sizeDelta = new Vector2(wide, _textRt.sizeDelta.y);
            float chip = _pixel ? PixPad + PixIcon + PixGap + wide + PixPad : Pad + Icon + Gap + wide + Pad + 4f;
            _chip.sizeDelta = new Vector2(chip, _chip.sizeDelta.y);
        }

        /// <summary>A 16-pixel gold coin drawn once in code (no texture asset): a dark outline, a deeper gold rim, a light
        /// glint at its top left and a slot down its middle. Drawn sharp (point filtering), like the pixel icons.</summary>
        public static Sprite CoinSprite
        {
            get
            {
                if (_coin != null) return _coin;
                const int n = 16;
                Color32 clear = new Color32(0, 0, 0, 0), ink = PixelKit.Ink, rim = new Color32(0xC8, 0x8A, 0x1E, 0xFF);
                Color32 face = PixelKit.Gold, glint = new Color32(0xFF, 0xF2, 0xA8, 0xFF);
                var px = new Color32[n * n];
                float mid = (n - 1) * 0.5f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Mathf.Sqrt((x - mid) * (x - mid) + (y - mid) * (y - mid));
                        Color32 c = clear;
                        if (d <= 7.5f) c = ink;
                        if (d <= 6.5f) c = rim;
                        if (d <= 5.3f) c = face;
                        if (d <= 5.3f && d >= 3.6f && x < mid && y > mid) c = glint;        // the glint, top left
                        if ((x == 7 || x == 8) && y >= 5 && y <= 10) c = rim;               // the slot down the middle
                        px[y * n + x] = c;
                    }
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "CollectibleHud Coin", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _coin = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
                _coin.name = tex.name; _coin.hideFlags = HideFlags.DontSave;
                return _coin;
            }
        }
    }
}
