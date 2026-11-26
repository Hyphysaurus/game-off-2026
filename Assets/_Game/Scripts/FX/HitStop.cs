using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0246: a few frames of hit-stop. The whole game holds still for a blink when a hit lands, so the hit lands with
    /// weight (the monsters under the bed call it through MonsterJuice; anything else may).
    /// - OFFLINE ONLY: online, or in any party, it never touches time (the others' game goes on).
    /// - Never while the game is paused or held already (the time scale at 0), or while a menu or the console is up.
    /// - Never stacking: a stop asked for while one runs only makes the running one as long as the longer of the two
    ///   (both measured from when the first began), never the two added up.
    /// - Always restored, in unscaled time: the time scale goes back to what it was before the stop, and only while it is
    ///   still the stop's own 0 (a scene load, the console's "time", the opening's slow-down that changed it meanwhile
    ///   keep theirs). The pause menu cannot open while the time scale is 0, so it never keeps a stop's 0 as its own. The
    ///   stop also gives time back if its runner goes away (a scene change, leaving Play, quitting).
    /// Its runner is a plain object, "HitStop (D-0246)", made the first time a stop is asked for and kept across scenes;
    /// between stops it sleeps (switched off). Nothing allocated per frame.
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        private const float Held = 0f;   // the time scale during a stop

        private static HitStop _runner;
        private static bool _on;
        private static float _began, _until, _before = 1f;

        /// <summary>True while a stop holds the game still.</summary>
        public static bool Holding => _on;
        /// <summary>Stops held since the game started (for checks).</summary>
        public static int Count { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()   // the editor may enter Play without reloading scripts
        {
            _runner = null; _on = false; _began = _until = 0f; _before = 1f; Count = 0;
        }

        /// <summary>Holds the game still for <paramref name="seconds"/> of real time (see the class notes for when it does
        /// nothing). Asked again during a stop: the stop lasts the longer of the two, never their sum.</summary>
        public static void Hold(float seconds)
        {
            if (seconds <= 0f || !Application.isPlaying) return;
            if (NetSession.Online || NetSession.InParty) return;   // never online: time is everyone's there
            if (_on)
            {
                _until = Mathf.Max(_until, _began + seconds);
                return;
            }
            if (Time.timeScale <= 0f || PauseMenu.IsOpen || TitleMenu.IsOpen || DebugConsole.IsOpen || KeyHelp.IsOpen) return;
            if (_runner == null)
            {
                var go = new GameObject("HitStop (D-0246)");
                DontDestroyOnLoad(go);
                _runner = go.AddComponent<HitStop>();
            }
            _before = Time.timeScale;
            _began = Time.unscaledTime;
            _until = _began + seconds;
            _on = true;
            Count++;
            Time.timeScale = Held;
            _runner.enabled = true;
        }

        /// <summary>Ends a running stop at once (time back as it was, if the stop still holds it).</summary>
        public static void Release()
        {
            if (!_on) return;
            _on = false;
            if (Time.timeScale == Held) Time.timeScale = _before;   // still ours to give back
        }

        private void Update()   // runs while the time scale is 0: only scaled time stops
        {
            if (!_on) { enabled = false; return; }
            if (Time.unscaledTime >= _until) { Release(); enabled = false; }
        }

        private void OnDisable() { if (_runner == this) Release(); }

        private void OnDestroy()
        {
            if (_runner != this) return;
            Release();
            _runner = null;
        }

        private void OnApplicationQuit() => Release();
    }
}
