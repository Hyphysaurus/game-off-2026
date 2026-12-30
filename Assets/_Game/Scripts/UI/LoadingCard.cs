using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace ShiftJam
{
    /// <summary>
    /// D-0375, his "loading cards or diegetic loading scenes": the first frames after a scene loads freeze for seconds while
    /// the house warms up (his play logs: a 9-10 s hitch "just after scene Greybox loaded"), showing a stopped picture. This
    /// covers them with the game's own card: the pixel panel, SHIFTBOX in pink capitals, the shift orb itself turning (the
    /// live mini orb, MiniOrbView) and a line, over the whole screen. It shows as a scene loads and stays until the frames
    /// have run smooth for a moment (Settle Frames under Smooth Ms), then fades out; never longer than Most Seconds. One for
    /// the whole game, made before the first scene and kept. Words: placeholders (his to rewrite).
    /// D-0570: "smooth" is measured against the PC's own usual frame: on a slow one no frame is ever under Smooth Ms, and it looked
    /// at this card for the whole 30 seconds. And while it is up, FirstLook draws the house once, so growing later has nothing to wait for.
    /// </summary>
    public sealed class LoadingCard : MonoBehaviour
    {
        private const int Sorting = 3000;
        private const float SmoothMs = 60f, LeastSeconds = 0.8f, MostSeconds = 30f, FadeSeconds = 0.35f;
        private const int SettleFrames = 20;
        private const string Line = "Shaking the toy box awake...";

        private static LoadingCard _card;
        private CanvasGroup _group;
        private RawImage _orb;
        private float _shownAt;
        private int _smooth;
        private float _usual;
        private bool _showing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            if (_card != null || Application.isBatchMode) return;
            var go = new GameObject("Loading Card (D-0375)");
            DontDestroyOnLoad(go);
            _card = go.AddComponent<LoadingCard>();
            _card.Build();
            _card.Show();
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene s, LoadSceneMode m) { if (_card == null) return; _card.Show(); if (m == LoadSceneMode.Single) _card.StartCoroutine(FirstLook.Run(s)); }

        private void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _group = PixelKit.MakeCanvas(canvasGo, Sorting);
            var back = BuildUiKit.Rect("Back", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            back.color = PixelKit.Ink;
            back.raycastTarget = false;
            var mid = new Vector2(0.5f, 0.5f);
            var title = PixelKit.Text(BuildUiKit.Rect("Title", canvasGo.transform, mid, mid, mid, new Vector2(0f, 70f), new Vector2(900f, 90f)), PixelKit.Huge * 2, PixelKit.Pink, true, TextAlignmentOptions.Center, true);
            title.text = "SHIFTBOX";
            var line = PixelKit.Text(BuildUiKit.Rect("Line", canvasGo.transform, mid, mid, mid, new Vector2(0f, -110f), new Vector2(900f, 40f)), PixelKit.Body, PixelKit.Lilac, false, TextAlignmentOptions.Center);
            line.text = Line;
            _orb = BuildUiKit.Rect("Orb", canvasGo.transform, mid, mid, mid, new Vector2(0f, -30f), new Vector2(96f, 96f)).gameObject.AddComponent<RawImage>();
            _orb.raycastTarget = false;
        }

        private void Show()
        {
            _showing = true;
            _shownAt = Time.realtimeSinceStartup;
            _smooth = 0; _usual = 0f;
            if (_group != null) { _group.alpha = 1f; _group.gameObject.SetActive(true); }
        }

        private void LateUpdate()
        {
            if (_group == null) return;
            if (_orb != null)
            {
                if (_orb.texture == null) _orb.texture = MiniOrbView.Lit;
                _orb.enabled = _orb.texture != null;
            }
            if (_showing)
            {
                float ms = Time.unscaledDeltaTime * 1000f;
                bool steady = ms < Mathf.Max(SmoothMs, _usual * 1.5f);
                _usual = _usual <= 0f ? ms : Mathf.Lerp(_usual, ms, 0.2f);
                _smooth = steady && !FirstLook.Busy ? _smooth + 1 : 0;
                float shown = Time.realtimeSinceStartup - _shownAt;
                if ((shown >= LeastSeconds && _smooth >= SettleFrames) || shown >= MostSeconds) _showing = false;
                return;
            }
            if (_group.alpha > 0f)
            {
                _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.unscaledDeltaTime / FadeSeconds);
                if (_group.alpha <= 0f) _group.gameObject.SetActive(false);
            }
        }
    }
}
