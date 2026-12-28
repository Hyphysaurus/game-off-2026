using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The frame around the game: a start card that goes away on the first press (the title menu hides it: it shows only
    /// in a scene with no title), an end card with his title drawing over it that the last Goal
    /// raises, and its two choices: R (pad A) to play again, P (pad Y) to go to the Workshop sandbox
    /// (D-0086). Lives on the HUD; the cards are plain objects it shows and hides.
    /// The end card also counts the gold stars (D-0220): a star and "n of 10 gold stars" (ObjectiveSet's End Card Format)
    /// under its title, the choices moved down to make room. Made in code the first time the card comes up; no line when
    /// the set has no stars or the format is empty.
    /// The credits (30 Nov, CreditsRoll) roll over the card Credits After seconds after it comes up, once, and leave it
    /// standing again; while they roll R and P do nothing.
    /// THE PIXEL END CARD (D-0298, PixelKit > Pixel On): the scene's Title and Sub lines are hidden and the card is made in
    /// code the first time it comes up, in the HUD's pixel look: the title in big bold pixel letters with an ink shadow
    /// (shrunk to fit a narrow screen, never wrapped), the gold star line under it, and the two choices as a key prompt
    /// footer (glyphs, gold dash) under that. Each sits at its own height from Resources/UiPolish, under his title drawing,
    /// so nothing overlaps at any screen shape. The title pops in, the stars count up one tick at a time (the badge jumps
    /// on each), then the choices fade in. The words are UiPolish's (End Title, End Choices). Without the pixel look the
    /// old card is kept, with UiPolish's title on one line (shrunk to fit).
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] private GameObject startCard;
        [SerializeField, Tooltip("On: the last Goal ends the game (fade, end card, credits). Off: the Goal still counts and gives its star, and play goes on (D-0636).")] private bool goalEndsGame;
        [SerializeField] private GameObject endCard;
        [SerializeField, Tooltip("Found on the HUD if empty.")] private ScreenFade fade;
        [SerializeField] private float endFade = 1.2f;
        [Header("Gold stars on the end card (D-0220)")]
        [SerializeField, Tooltip("Where the star count sits on the end card: up from the card's middle (the title is at 60, "
                               + "the choices at -60 before they move).")] private float starsY = -30f;
        [SerializeField, Tooltip("The star count's letter size.")] private float starsSize = 48f;
        [SerializeField, Tooltip("How far the choices (the card's Sub line) move down to make room for the star count.")]
        private float choicesDrop = 60f;
        [Header("Credits (30 Nov)")]
        [SerializeField, Min(0f), Tooltip("Seconds after the end card comes up before the credits roll over it (once; any of their keys closes them). 0: no credits at the end.")]
        private float creditsAfter = 5f;

        private bool _ended, _started;
        private TMP_Text _stars;
        private RectTransform _starsIcon;
        // The pixel end card (D-0298): its parts, and where its count and its pops are.
        private RectTransform _pxRoot, _pxTitle, _pxStarLine, _pxStarBadge, _pxChoices;
        private TextMeshProUGUI _pxTitleText, _pxTitleShadow, _pxStarText;
        private CanvasGroup _pxChoicesGroup;
        private PixelKit.KeyRow _pxRow;
        private float _pxShownAt, _pxNextTick, _pxBumpAt = -100f, _pxCountDoneAt = -1f;
        private int _pxCount, _pxTarget, _pxTotal;
        private string _pxFormat = "";
        private bool _pxStarsOn;

        private void Awake()
        {
            if (fade == null) fade = ScreenFade.Find();
            // His drawing over the end card's words (D-0099); it pops in when the card comes up.
            if (endCard != null && endCard.transform.Find("TitleArt") == null)
                TitleArt.Place(endCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(900f, 340f));
            // Unity runs Awake even on a switched-off component. A switched-off flow (the Workshop's) must not raise a
            // start card that only its own Update can take down.
            if (!enabled) return;
            // Back through a door from another room (D-0091), or online (the party is under way: a door took everyone here,
            // or a friend is joining, D-0134): no "press any key".
            if (HouseCarry.Arriving || NetSession.InParty) { _started = true; if (startCard != null) startCard.SetActive(false); if (endCard != null) endCard.SetActive(false); return; }
            if (startCard != null) startCard.SetActive(true);
            if (endCard != null) endCard.SetActive(false);
        }

        private void Update()
        {
            if (!_started && AnyPress())
            {
                _started = true;
                if (startCard != null) startCard.SetActive(false);
            }
            // The choices count only once the card is up: A is also jump, and R also reloads, on the way into the goal.
            if (_ended && endCard != null && endCard.activeInHierarchy && !CreditsRoll.Blocking)
            {
                var k = Keyboard.current; var g = Gamepad.current;
                if ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame)) Restart();
                else if ((k != null && k.pKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) Playroom();
            }
            if (_pxRoot != null && endCard != null && endCard.activeInHierarchy) AnimatePixelCard();
        }

        private static bool AnyPress()
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            return (k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame) || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame));
        }

        /// <summary>The last Goal calls this: fade to black, show the end card.</summary>
        public void End()
        {
            // Online the house is a sandbox (D-0125): no ending. Its card's R and P would load a scene on one PC only and
            // take that player out of the party's world (D-0134).
            if (!goalEndsGame || _ended || NetSession.InParty) return;
            _ended = true;
            if (fade != null) fade.Cover(endFade, ShowEndCard);
            else ShowEndCard();
        }

        private static GameFlow activeFlow;
        /// <summary>True from the end trigger onward or while the pre-game start card is visible.</summary>
        public static bool ShowingCard => activeFlow != null && (activeFlow._ended ||
            (activeFlow.startCard != null && activeFlow.startCard.activeInHierarchy));

        private void OnEnable() { activeFlow = this; Objectives.Changed += OnObjectives; }
        private void OnDisable() { if (activeFlow == this) activeFlow = null; Objectives.Changed -= OnObjectives; }

        /// <summary>A star earned with the card already up (the sill's own star lands with the Goal): count again.</summary>
        private void OnObjectives()
        {
            if (endCard == null || !endCard.activeInHierarchy) return;
            if (_pxRoot != null) { _pxTarget = Mathf.Max(_pxTarget, Objectives.StarCount); _pxCountDoneAt = -1f; return; }   // it counts on up to it
            if (_stars != null) CountStars();
        }

        private void ShowEndCard()
        {
            if (endCard == null) return;
            endCard.SetActive(true);
            if (PixelKit.On) ShowPixelCard();
            else { OldTitle(); CountStars(); }
            if (creditsAfter > 0f) StartCoroutine(RollCredits());
        }

        /// <summary>The old card's title (no pixel look): UiPolish's words on one line, shrunk to fit, so the star line
        /// under it is never overlapped by a second line.</summary>
        private void OldTitle()
        {
            UiPolishSettings s = UiPolishSettings.Load();
            var title = endCard.transform.Find("Title") != null ? endCard.transform.Find("Title").GetComponent<TMP_Text>() : null;
            if (title != null)
            {
                if (!string.IsNullOrEmpty(s.endTitle)) title.text = s.endTitle;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.enableAutoSizing = true;
                title.fontSizeMax = Mathf.Max(title.fontSizeMax, title.fontSize);
                title.fontSizeMin = 18f;
            }
            var sub = endCard.transform.Find("Sub") != null ? endCard.transform.Find("Sub").GetComponent<TMP_Text>() : null;
            if (sub != null && !string.IsNullOrEmpty(s.endChoices)) sub.text = s.endChoices;
        }

        // ------------------------------------------------------------------ the pixel end card (D-0298)

        /// <summary>Makes the pixel card the first time (the scene's Title and Sub hidden), then starts its show: the title
        /// pops, the stars count from 0, the choices wait.</summary>
        private void ShowPixelCard()
        {
            UiPolishSettings s = UiPolishSettings.Load();
            if (_pxRoot == null) BuildPixelCard(s);
            _pxTitleText.text = _pxTitleShadow.text = s.endTitle ?? "";
            float wide = PixelKit.Wide(_pxTitleText, _pxTitleText.text);
            _pxTitle.sizeDelta = new Vector2(wide + 8f, s.endTitleSize * 1.4f);
            _pxChoices.gameObject.SetActive(true);   // first: the row's new words are made awake, so they can be measured
            _pxRow.Prompt(s.endChoices ?? "");
            bool anyChoices = _pxRow.Width > 0f;
            _pxChoices.gameObject.SetActive(anyChoices);
            if (anyChoices)
            {
                _pxChoices.sizeDelta = new Vector2(Mathf.Round(_pxRow.Width + 40f), PixelKit.Glyph + 24f);
                _pxRow.Root.anchoredPosition = new Vector2(-Mathf.Round(_pxRow.Width * 0.5f), 0f);
            }
            ObjectiveSet set = Objectives.Set;
            _pxTotal = Objectives.StarTotal;
            _pxFormat = set != null ? set.endCardFormat ?? "" : "";
            _pxStarsOn = _pxTotal > 0 && _pxFormat.Length > 0;
            _pxStarLine.gameObject.SetActive(_pxStarsOn);
            _pxCount = 0;
            _pxTarget = Objectives.StarCount;
            _pxShownAt = Time.unscaledTime;
            _pxNextTick = _pxShownAt + s.starsDelay;
            _pxCountDoneAt = _pxStarsOn ? -1f : _pxShownAt;
            _pxChoicesGroup.alpha = 0f;
            WriteStars();
            AnimatePixelCard();
        }

        private void BuildPixelCard(UiPolishSettings s)
        {
            foreach (string old in new[] { "Title", "Sub" })
            {
                Transform t = endCard.transform.Find(old);
                if (t != null) t.gameObject.SetActive(false);
            }
            var middle = new Vector2(0.5f, 0.5f);
            _pxRoot = BuildUiKit.Rect("PixelEnd", endCard.transform, Vector2.zero, Vector2.one, middle, Vector2.zero, Vector2.zero);

            // The title: bold pixel letters over an ink copy of themselves a few pixels down and right.
            int size = Mathf.Max(8, s.endTitleSize);
            _pxTitle = BuildUiKit.Rect("Title", _pxRoot, middle, middle, middle, new Vector2(0f, s.endTitleY), new Vector2(100f, size * 1.4f));
            int step = Mathf.Max(2, size / 8);   // one of the pixel font's own pixels (it is drawn 8 high)
            var shadow = BuildUiKit.Rect("Shadow", _pxTitle, Vector2.zero, Vector2.one, middle, new Vector2(step, -step), Vector2.zero);
            _pxTitleShadow = PixelKit.Text(shadow, size, PixelKit.Ink, true, TextAlignmentOptions.Center);
            var face = BuildUiKit.Rect("Face", _pxTitle, Vector2.zero, Vector2.one, middle, Vector2.zero, Vector2.zero);
            _pxTitleText = PixelKit.Text(face, size, PixelKit.Cream, true, TextAlignmentOptions.Center);

            // The star line: the gold star badge, then "6 of 10 gold stars" in capitals.
            _pxStarLine = BuildUiKit.Rect("Stars", _pxRoot, middle, middle, middle, new Vector2(0f, s.endStarsY), new Vector2(100f, 40f));
            _pxStarBadge = BuildUiKit.Rect("Star", _pxStarLine, middle, middle, middle, Vector2.zero, new Vector2(32f, 32f));
            Image star = PixelKit.Icon(_pxStarBadge, IconSet.Star, 2);
            if (!star.enabled) { star.enabled = true; star.sprite = ObjectiveHud.StarSprite; star.color = PixelKit.Gold; _pxStarBadge.sizeDelta = new Vector2(36f, 36f); }
            var words = BuildUiKit.Rect("Words", _pxStarLine, middle, middle, middle, Vector2.zero, new Vector2(100f, 40f));
            _pxStarText = PixelKit.Text(words, PixelKit.Big, PixelKit.Gold, true, TextAlignmentOptions.Center, true);

            // The choices: the key prompt footer's panel and row.
            _pxChoices = BuildUiKit.Rect("Choices", _pxRoot, middle, middle, middle, new Vector2(0f, s.endChoicesY), new Vector2(100f, PixelKit.Glyph + 24f));
            PixelKit.Panel(_pxChoices, PixelKit.Frame.Footer);
            _pxChoicesGroup = _pxChoices.gameObject.AddComponent<CanvasGroup>();
            _pxChoicesGroup.blocksRaycasts = false; _pxChoicesGroup.interactable = false;
            _pxRow = new PixelKit.KeyRow(_pxChoices, "Keys", PixelKit.Body, PixelKit.Cream);
        }

        /// <summary>The star line's words for the count shown now, the badge and the words centred together.</summary>
        private void WriteStars()
        {
            if (!_pxStarsOn) return;
            _pxStarText.text = Objectives.Format(_pxFormat, _pxCount, _pxTotal);
            float wide = PixelKit.Wide(_pxStarText, _pxStarText.text), badge = _pxStarBadge.sizeDelta.x, gap = 12f;
            float all = badge + gap + wide;
            var rt = _pxStarText.rectTransform;
            rt.sizeDelta = new Vector2(wide + 4f, 40f);
            rt.anchoredPosition = new Vector2(Mathf.Round(-all * 0.5f + badge + gap + wide * 0.5f), 0f);
            _pxStarBadge.anchoredPosition = new Vector2(Mathf.Round(-all * 0.5f + badge * 0.5f), 0f);
        }

        /// <summary>Each frame while the pixel card is up: the title's pop (and its fit to the screen's width), the count's
        /// next tick, the badge's jump, the choices' fade. Real time: the card does not care whether the game is held.</summary>
        private void AnimatePixelCard()
        {
            UiPolishSettings s = UiPolishSettings.Load();
            float now = Time.unscaledTime;

            // The title: shrunk to fit a narrow screen, and swelled while it pops in (an overshoot that settles).
            float room = ((RectTransform)endCard.transform).rect.width - PixelKit.Edge * 4f;
            float fit = _pxTitle.sizeDelta.x > room && room > 0f ? room / _pxTitle.sizeDelta.x : 1f;
            float t = Mathf.Clamp01((now - _pxShownAt) / s.endPopSeconds);
            float pop = t >= 1f ? 1f : 1f + s.endPopSwell * Mathf.Cos(t * Mathf.PI * 1.5f) * (1f - t);
            float alpha = Mathf.Clamp01(t * 3f);
            _pxTitle.localScale = new Vector3(fit * pop, fit * pop, 1f);
            _pxTitleText.alpha = alpha; _pxTitleShadow.alpha = alpha;

            // The count: one tick at a time up to the stars earned; each tick jumps the badge.
            if (_pxStarsOn && _pxCount < _pxTarget && now >= _pxNextTick)
            {
                _pxCount++;
                _pxNextTick = now + s.starsStep;
                _pxBumpAt = now;
                WriteStars();
                UiAudio.Play(_pxCount >= _pxTarget ? (_pxTarget >= _pxTotal ? UiAudio.Kind.Win : UiAudio.Kind.Confirm) : UiAudio.Kind.Select);
            }
            if (_pxCountDoneAt < 0f && (!_pxStarsOn || (_pxCount >= _pxTarget && now >= _pxShownAt + s.starsDelay))) _pxCountDoneAt = now;
            if (_pxStarsOn)
            {
                float b = (now - _pxBumpAt) / 0.2f;
                float bump = b < 1f ? 1f + s.starsBump * (1f - b) : 1f;
                _pxStarBadge.localScale = new Vector3(bump, bump, 1f);
                float lineAlpha = Mathf.Clamp01((now - _pxShownAt - s.starsDelay * 0.5f) / 0.2f);
                _pxStarText.alpha = lineAlpha;
                var badgeImg = _pxStarBadge.GetComponent<Image>();
                if (badgeImg != null) { Color c = badgeImg.color; c.a = lineAlpha; badgeImg.color = c; }
            }

            // The choices fade in once the count is done.
            float shown = _pxCountDoneAt < 0f ? 0f : Mathf.Clamp01((now - _pxCountDoneAt - s.choicesAfter) / 0.25f);
            if (_pxChoicesGroup.alpha != shown) _pxChoicesGroup.alpha = shown;
        }

        private System.Collections.IEnumerator RollCredits()
        {
            yield return new WaitForSecondsRealtime(creditsAfter);
            if (endCard != null && endCard.activeInHierarchy) CreditsRoll.Show(true);
        }

        /// <summary>The end card's star line (D-0220): made under the title the first time, filled with the count now.</summary>
        private void CountStars()
        {
            ObjectiveSet set = Objectives.Set;
            int total = Objectives.StarTotal;
            if (total <= 0 || string.IsNullOrEmpty(set.endCardFormat)) { if (_stars != null) _stars.transform.parent.gameObject.SetActive(false); return; }
            if (_stars == null)
            {
                var title = endCard.transform.Find("Title") != null ? endCard.transform.Find("Title").GetComponent<TMP_Text>() : null;
                var line = new GameObject("Stars", typeof(RectTransform));
                var lineRt = (RectTransform)line.transform;
                lineRt.SetParent(endCard.transform, false);
                lineRt.anchorMin = lineRt.anchorMax = lineRt.pivot = new Vector2(0.5f, 0.5f);
                lineRt.anchoredPosition = new Vector2(0f, starsY); lineRt.sizeDelta = new Vector2(1400f, starsSize * 1.3f);
                var words = new GameObject("Words", typeof(RectTransform));
                var wordsRt = (RectTransform)words.transform;
                wordsRt.SetParent(lineRt, false);
                wordsRt.anchorMin = wordsRt.anchorMax = wordsRt.pivot = new Vector2(0.5f, 0.5f);
                var text = words.AddComponent<TextMeshProUGUI>();
                if (title != null) text.font = title.font;   // the card's own letters
                text.fontSize = starsSize; text.color = Color.white; text.raycastTarget = false;
                text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.NoWrap;
                _stars = text;
                var icon = new GameObject("Star", typeof(RectTransform));
                _starsIcon = (RectTransform)icon.transform;
                _starsIcon.SetParent(lineRt, false);
                _starsIcon.anchorMin = _starsIcon.anchorMax = _starsIcon.pivot = new Vector2(0.5f, 0.5f);
                _starsIcon.sizeDelta = new Vector2(starsSize, starsSize);
                var img = icon.AddComponent<Image>(); img.sprite = ObjectiveHud.StarSprite; img.color = new Color32(0xff, 0xd1, 0x66, 0xff); img.raycastTarget = false;
                // The choices move down under it.
                var sub = endCard.transform.Find("Sub") as RectTransform;
                if (sub != null) sub.anchoredPosition += new Vector2(0f, -choicesDrop);
            }
            _stars.transform.parent.gameObject.SetActive(true);
            _stars.text = Objectives.Format(set.endCardFormat, Objectives.StarCount, total);
            // The star stands just left of the words, the pair centred.
            float wide = _stars.GetPreferredValues(_stars.text).x, gap = starsSize * 0.3f, all = starsSize + gap + wide;
            ((RectTransform)_stars.transform).sizeDelta = new Vector2(wide + 4f, starsSize * 1.3f);
            ((RectTransform)_stars.transform).anchoredPosition = new Vector2(-all * 0.5f + starsSize + gap + wide * 0.5f, 0f);
            _starsIcon.anchoredPosition = new Vector2(-all * 0.5f + starsSize * 0.5f, 0f);
        }

        /// <summary>The end card's second choice: the Workshop, where everything can be tried freely.</summary>
        public void Playroom()
        {
            if (AdBreaks.Showing) return;   // D-0400: the choice is taken once, the ad break runs, then the scene loads
            GameEvents.RaiseEndChoice(true);
            AdBreaks.Between(() => { Time.timeScale = 1f; SceneManager.LoadScene(TitleMenu.WorkshopScene); });
        }

        public void Restart()
        {
            if (AdBreaks.Showing) return;
            GameEvents.RaiseEndChoice(false);
            int scene = SceneManager.GetActiveScene().buildIndex;
            AdBreaks.Between(() => { Time.timeScale = 1f; SceneManager.LoadScene(scene); });
        }
    }
}
