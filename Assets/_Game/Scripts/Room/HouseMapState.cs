using UnityEngine;

namespace ShiftJam
{
    /// <summary>The paper map is a find in the active house save, not a global HUD preference.</summary>
    public static class HouseMapState
    {
        private const string MapKey = "item:paper-house-map";
        internal static event System.Action Collected;

        public static bool Owned => SaveGame.Seen(SaveGame.Slot, MapKey);
        public static bool ActiveGameplay => Application.isPlaying && Time.timeScale > 0f && !NetSession.InParty &&
            !GameFlow.ShowingCard && !TitleMenu.IsOpen && !PauseMenu.IsOpen && !Opening.Playing && !StarGot.TakesScreen &&
            !StickerChart.IsOpen && !KeyHelp.IsOpen && !DebugConsole.IsOpen && GameMode.Current != GameMode.Mode.Build;

        /// <summary>Records the find once in this slot. Clearing a slot also clears the map.</summary>
        public static void Collect()
        {
            if (!ActiveGameplay || Owned) return;
            SaveGame.MarkSeen(SaveGame.Slot, MapKey);
            Collected?.Invoke();
        }
    }
}
