using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0352, the tiers of a gun family (WeaponTiers), per save slot: which tiers are bought (the slot's seen list,
    /// "tier:&lt;family&gt;:&lt;n&gt;") and which one the player carries (PlayerPrefs per slot and family). Tier 0 is the first tier
    /// (the bench's dressed gun, D-0167); 1 and up are the pack's bigger builds.
    /// Apply puts the picked tier on a gun in the hand: its model (the first tier's own model is kept, hidden, so going
    /// back down shows it again with its look), its numbers (damage, rate, magazine, reload, as shares of the first
    /// tier's, which are kept), the muzzle moved to the new barrel's end. Called by WeaponHolder as a gun comes to hand
    /// (after its saved look) and by the bench on a change.
    /// </summary>
    public static class WeaponTier
    {
        private const string OwnedPrefix = "tier:";

        /// <summary>The family a gun belongs to (by the parts list's gun id), or null.</summary>
        public static WeaponTiers.Family FamilyOf(Weapon weapon, out WeaponTiers tiers)
        {
            tiers = WeaponTiers.Load();
            if (tiers == null || weapon == null) return null;
            if (weapon.TryGetComponent(out TierMark mark)) return tiers.FamilyOf(mark.family);
            ArmoryCatalog catalog = ArmoryCatalog.Load();
            ArmoryCatalog.Gun gun = catalog != null ? catalog.GunOf(weapon.transform) : null;
            return gun != null ? tiers.FamilyOf(gun.id) : null;
        }

        public static bool Owned(string family, int tier) => tier <= 0 || SaveGame.Seen(SaveGame.Slot, OwnedPrefix + family + ":" + tier);

        /// <summary>Buys a tier: the coins out of the purse and the tier kept on this slot. False when the purse is short.</summary>
        public static bool Buy(string family, int tier, int cost)
        {
            if (Owned(family, tier)) return true;
            if (!CoinWallet.TrySpend(cost)) return false;
            SaveGame.MarkSeen(SaveGame.Slot, OwnedPrefix + family + ":" + tier);
            return true;
        }

        private static string PickKey(string family) => "ShiftJam.TierPick." + SaveGame.Slot + "." + family;

        /// <summary>The tier carried for this family on this slot (only ever an owned one).</summary>
        public static int Picked(string family)
        {
            int t = PlayerPrefs.GetInt(PickKey(family), 0);
            while (t > 0 && !Owned(family, t)) t--;
            return t;
        }

        public static void Pick(string family, int tier)
        {
            PlayerPrefs.SetInt(PickKey(family), Mathf.Max(0, tier));
            PlayerPrefs.Save();
        }

        /// <summary>Puts the picked tier on this gun (see the class). Nothing happens to a gun with no family.</summary>
        public static void Apply(Weapon weapon)
        {
            WeaponTiers.Family family = FamilyOf(weapon, out _);
            if (family == null) return;
            Apply(weapon, family, Picked(family.id));
        }

        public static void Apply(Weapon weapon, WeaponTiers.Family family, int tier)
        {
            if (weapon == null || family == null) return;
            tier = Mathf.Clamp(tier, 0, family.tiers.Length);
            TierMark mark = weapon.GetComponent<TierMark>();
            if (mark == null)
            {
                if (tier == 0) return;   // a gun nobody tiered stays exactly as it came
                mark = weapon.gameObject.AddComponent<TierMark>();
                if (!mark.Take(weapon, family.id)) { Object.Destroy(mark); return; }
            }
            mark.Show(tier == 0 ? null : family.tiers[tier - 1], tier);
        }
    }
}
