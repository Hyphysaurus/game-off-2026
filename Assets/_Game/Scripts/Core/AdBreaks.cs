using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0400: an ad between levels on GamePix, then the game carries on. Call it where one part of the game ends and the
    /// next loads (the end card's choice, Back to Title, a sandbox from the title): <c>AdBreaks.Between(() => load)</c>.
    /// GamePix's rules: ads between levels, never during play and never on a timer; one at a time; game and sound paused
    /// while it shows (their plugin pauses both itself).
    ///
    /// Only a build with SHIFTJAM_GAMEPIX (the web copy, where their plugin is; webpatch.py step 11) shows ads; every
    /// other build carries on at once. MinGapSeconds keeps two breaks close together (a quick Back to Title, then a
    /// sandbox) to one ad: it only ever skips an ad, it never starts one.
    ///
    /// Callers leave the game as it is (paused under a menu or card) and put time and sound back INSIDE <c>then</c>.
    /// Their plugin stops time and sound when the ad starts and puts back what it found when the ad ends; <c>then</c> runs
    /// only after that (Gpx.IsGamePaused false, one frame on), so what it sets is what the next scene gets, and the game
    /// does not run behind the menu while the ad loads.
    /// </summary>
    public static class AdBreaks
    {
        /// <summary>Real seconds after an ad before another may show.</summary>
        public const float MinGapSeconds = 180f;

        /// <summary>An ad is up (or asked for): a second break is not started, and the caller should not act twice.</summary>
        public static bool Showing { get; private set; }

        private static float _lastShown = float.NegativeInfinity;

        /// <summary>An ad if one is due, then <paramref name="then"/>; with an ad up already, nothing (that ad's own
        /// <c>then</c> runs when it ends).</summary>
        public static void Between(Action then)
        {
            if (Showing) return;
#if SHIFTJAM_GAMEPIX
            if (Time.realtimeSinceStartup - _lastShown < MinGapSeconds) { then?.Invoke(); return; }
            Showing = true;
            GamePix.Gpx.Ads.InterstitialAd(
                () => { _lastShown = Time.realtimeSinceStartup; Done(then); },
                () => Done(then));   // no ad to show (no fill, blocked): carry on, and the next break may try again
#else
            then?.Invoke();
#endif
        }

#if SHIFTJAM_GAMEPIX
        private static void Done(Action then)
        {
            var host = new GameObject("AdBreak (D-0400)").AddComponent<Waiter>();
            UnityEngine.Object.DontDestroyOnLoad(host.gameObject);
            host.Run(then);
        }

        /// <summary>Waits out the plugin's own resume (it puts time and sound back as it found them), then carries on.</summary>
        private sealed class Waiter : MonoBehaviour
        {
            public void Run(Action then) => StartCoroutine(After(then));

            private System.Collections.IEnumerator After(Action then)
            {
                while (GamePix.Gpx.IsGamePaused) yield return null;   // unscaled: a coroutine's null yield ignores timeScale
                yield return null;
                Showing = false;
                Destroy(gameObject);
                then?.Invoke();
            }
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Showing = false; _lastShown = float.NegativeInfinity; }
    }
}
