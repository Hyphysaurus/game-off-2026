namespace ShiftJam
{
    /// <summary>
    /// The coin purse (D-0317, his "build up what exists": coins should be worth something). What the player holds:
    /// the coins of the trails collected on this save slot, plus the bonus coins from toys broken the first time, less
    /// what was spent (the claw machine's tries). It is all kept on the slot's seen list, so New Game and another slot
    /// start from their own: "bonus:&lt;toy&gt;:&lt;n&gt;" per bonus coin, "spent:&lt;n&gt;x&lt;coins&gt;" per spend.
    /// </summary>
    public static class CoinWallet
    {
        public const string BonusPrefix = "bonus:";
        public const string SpentPrefix = "spent:";

        /// <summary>Bonus coins collected on this slot.</summary>
        public static int Bonus => SaveGame.CountSeen(SaveGame.Slot, BonusPrefix);
        /// <summary>Coins spent on this slot.</summary>
        public static int Spent => SaveGame.SumSeen(SaveGame.Slot, SpentPrefix);
        /// <summary>The purse now: collected + bonus - spent (never below 0).</summary>
        public static int Amount => System.Math.Max(0, Collectible.CoinsGot + Collectible.GemsGot * CollectibleSettings.Load().gemValue + Bonus - Spent);   // D-0341: a gem is worth Gem Value

        /// <summary>Takes <paramref name="coins"/> from the purse when it holds that many; false (nothing taken) else.</summary>
        public static bool TrySpend(int coins)
        {
            if (coins <= 0) return true;
            if (Amount < coins) return false;
            int n = SaveGame.CountSeen(SaveGame.Slot, SpentPrefix) + 1;
            SaveGame.MarkSeen(SaveGame.Slot, SpentPrefix + n + "x" + coins);
            return true;
        }

        /// <summary>True when the bonus coin <paramref name="id"/> was collected on this slot.</summary>
        public static bool HasBonus(string id) => SaveGame.Seen(SaveGame.Slot, BonusPrefix + id);

        /// <summary>Keeps the bonus coin <paramref name="id"/> on this slot.</summary>
        public static void AddBonus(string id) => SaveGame.MarkSeen(SaveGame.Slot, BonusPrefix + id);
    }
}
