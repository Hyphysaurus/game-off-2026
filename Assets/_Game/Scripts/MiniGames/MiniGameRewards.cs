namespace ShiftJam
{
    /// <summary>Coins a mini game gives once per save slot (D-0422).</summary>
    public static class MiniGameRewards
    {
        /// <summary>True when the coins were given now (false: had before, or a party, or none to give).</summary>
        public static bool CoinsOnce(string id, int coins)
        {
            if (coins <= 0 || !UnityEngine.Application.isPlaying || NetSession.InParty || CoinWallet.HasBonus("game:" + id + ":1")) return false;
            for (int i = 1; i <= coins; i++) CoinWallet.AddBonus("game:" + id + ":" + i);
            return true;
        }
    }
}
