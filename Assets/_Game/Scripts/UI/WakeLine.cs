using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's first words (D-0213): once it gets up in New Game's opening, it says OpeningSettings' Wake Line in a
    /// speech sticker (Toasts.Say). Then, once that sticker has gone, the first-minute goal (D-0220): OpeningSettings' Goal
    /// Line, a second speech sticker that names the whole game's goal. Both are queued only when the opening has ended
    /// and the HUD is back, never when the spark starts the get-up animation.
    /// Said at most once per save slot (the save's "toast:wake-line" mark covers both lines); New Game clears the slot
    /// first, so every New Game says them again. Only New Game plays the opening;
    /// Continue, a respawn, a sandbox and the other players online never hear them. An empty line says nothing
    /// (both empty: no mark either).
    /// </summary>
    public static class WakeLine
    {
        /// <summary>Its first-time mark in the save slot (Toasts.FirstTime).</summary>
        public const string SeenId = "wake-line";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Listen()
        {
            // The editor may enter Play without reloading scripts: take the old hooks off before putting them on.
            GameEvents.OpeningEnded -= OnEnded;
            GameEvents.OpeningEnded += OnEnded;
        }

        // Both a full viewing and a skip finish the wake before this event; an interrupted scene does not raise it.
        private static void OnEnded(bool skipped) => Say();

        private static void Say()
        {
            if (Application.isBatchMode) return;   // batch runs draw nothing (and leave the save's marks alone)
            var s = OpeningSettings.Load();
            bool wake = !string.IsNullOrWhiteSpace(s.wakeLine), goal = !string.IsNullOrWhiteSpace(s.goalLine);
            if (!wake && !goal) return;
            if (!Toasts.FirstTime(SeenId)) return;
            if (wake) Toasts.Say(s.wakeLine, s.WakeLineStyle());
            if (goal) Toasts.Say(s.goalLine, s.GoalLineStyle(wake));   // waits until the wake-up line has gone
        }
    }
}
