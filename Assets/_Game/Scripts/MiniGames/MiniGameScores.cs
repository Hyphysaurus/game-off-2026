namespace ShiftJam
{
    /// <summary>The best score of each mini game on this save slot (D-0423), in the slot's own seen list, so a New Game starts
    /// clean: "best:(game):1x(score)".</summary>
    public static class MiniGameScores
    {
        private static string Prefix(string game) => "best:" + game + ":";
        public static int Best(string game) => SaveGame.SumSeen(SaveGame.Slot, Prefix(game));

        /// <summary>Keeps the score if it beats the best; true when it did.</summary>
        public static bool Keep(string game, int score)
        {
            int best = Best(game);
            if (score <= best || !UnityEngine.Application.isPlaying) return false;
            if (best > 0) SaveGame.Forget(SaveGame.Slot, Prefix(game) + "1x" + best);
            SaveGame.MarkSeen(SaveGame.Slot, Prefix(game) + "1x" + score);
            return true;
        }
    }
}
