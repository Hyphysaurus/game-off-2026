using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Full screen at the display's own size (D-0559, his note on v32: "full screen reduces quality and lighting"). Unity's own switch
    /// keeps the window's size: his window was 1280 x 720, so full screen was 1280 x 720 stretched over a 3440 x 1440 display.
    /// The options ask here. Alt+Enter, and a start with a small size remembered from a window, are put right a moment later.
    /// A size asked for on the command line (-screen-width, -screen-height) is left alone. A built desktop game only.
    /// </summary>
    public sealed class ScreenFit : MonoBehaviour
    {
        private const string WidthKey = "ShiftJam.WindowWidth", HeightKey = "ShiftJam.WindowHeight";
        private const float LookEvery = 0.5f, Settle = 1.5f;   // seconds between two looks, and of peace after a change
        private const int MostTries = 3;                        // a display that will not take its own size is not asked for ever

        private static float _quietUntil;
        private bool _wasFull;
        private float _lookAt;
        private int _tries;

        private static bool Works => !Application.isEditor && !Application.isBatchMode &&
            (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer);

        private static bool SizeAskedFor => System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-screen-width" || a == "-screen-height");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            _quietUntil = 0f;
            if (!Works || SizeAskedFor) return;
            var go = new GameObject("Screen Fit");
            DontDestroyOnLoad(go);
            go.AddComponent<ScreenFit>();
        }

        /// <summary>Full screen on or off, each at a size of its own.</summary>
        public static void Set(bool full)
        {
            if (!Works) Screen.fullScreen = full;
            else if (full) Fill();
            else Window();
        }

        /// <summary>The size of the display the game is on.</summary>
        private static Vector2Int Display()
        {
            DisplayInfo d = Screen.mainWindowDisplayInfo;
            return d.width > 0 && d.height > 0 ? new Vector2Int(d.width, d.height) : new Vector2Int(UnityEngine.Display.main.systemWidth, UnityEngine.Display.main.systemHeight);
        }

        private static void Fill()
        {
            if (!Screen.fullScreen) Remember();
            Vector2Int own = Display();
            Screen.SetResolution(own.x, own.y, FullScreenMode.FullScreenWindow);
            _quietUntil = Time.realtimeSinceStartup + Settle;
        }

        /// <summary>The window's last size again; without one, a good part of the display at 16 to 9.</summary>
        private static void Window()
        {
            Vector2Int own = Display();
            int w = PlayerPrefs.GetInt(WidthKey, 0), h = PlayerPrefs.GetInt(HeightKey, 0);
            if (w < 640 || h < 360 || w >= own.x || h >= own.y)
            {
                w = Mathf.RoundToInt(Mathf.Min(own.x * 0.85f, own.y * 0.7f * 16f / 9f));
                h = Mathf.RoundToInt(w * 9f / 16f);
            }
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
            _quietUntil = Time.realtimeSinceStartup + Settle;
        }

        private static void Remember()
        {
            if (PlayerPrefs.GetInt(WidthKey, 0) == Screen.width && PlayerPrefs.GetInt(HeightKey, 0) == Screen.height) return;
            PlayerPrefs.SetInt(WidthKey, Screen.width); PlayerPrefs.SetInt(HeightKey, Screen.height); PlayerPrefs.Save();
        }

        private void Awake() => _wasFull = Screen.fullScreen;

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (now < _lookAt || now < _quietUntil) return;
            _lookAt = now + LookEvery;
            Vector2Int own = Display();
            bool full = Screen.fullScreen;
            if (full && (Screen.width != own.x || Screen.height != own.y)) { if (_tries++ < MostTries) Fill(); }
            else if (full) _tries = 0;
            else if (_wasFull && Screen.width >= own.x && Screen.height >= own.y) Window();   // Alt+Enter out: Unity gives the window the whole display's size
            else if (Screen.width < own.x && Screen.height < own.y) Remember();
            _wasFull = full;
        }
    }
}
