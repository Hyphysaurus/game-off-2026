using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0352, his "tiered weapon upgrades (pack tiers)" with choice A: a gun's first tier is the one the bench dresses
    /// (skins and parts, D-0167); its higher tiers are the pack's bigger ready-made builds of the same family, bought with
    /// coins at the Armory bench and stronger. Resources/WeaponTiers. A family is found by its first tier's pack name (the
    /// parts list's gun id, e.g. Pistol1). The models are referenced here so a built game has them (the pack's own folder
    /// is not in the repo); game code names no gun.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Weapon Tiers", fileName = "WeaponTiers")]
    public sealed class WeaponTiers : ScriptableObject
    {
        [Serializable]
        public sealed class Tier
        {
            [Tooltip("Shown on the bench (II, III).")] public string label = "II";
            [Tooltip("The pack's ready-made build worn at this tier.")] public GameObject model;
            [Min(0), Tooltip("Coins to buy it at the bench (once per save slot).")] public int cost = 25;
            [Min(0.1f), Tooltip("Damage, times the first tier's.")] public float power = 1.3f;
            [Min(0.1f), Tooltip("Shots a second, times the first tier's.")] public float rate = 1.1f;
            [Min(0.1f), Tooltip("Magazine size and reserve, times the first tier's.")] public float magazine = 1.25f;
            [Min(0.1f), Tooltip("Reload time, times the first tier's (below 1 = quicker).")] public float reload = 0.9f;
        }

        [Serializable]
        public sealed class Family
        {
            [Tooltip("The first tier's pack name: the parts list's gun id (Pistol1, SMG1...).")] public string id;
            [Tooltip("Tier II, tier III...")] public Tier[] tiers = new Tier[0];
        }

        public Family[] families = new Family[0];
        [Tooltip("The bench row's name.")] public string rowLabel = "TIER";
        [Tooltip("The first tier's name on the bench.")] public string firstLabel = "I";
        [Tooltip("After a tier the player does not own yet. {0} = its cost.")] public string costLabel = "{0} coins";
        [Tooltip("Shown when the purse is short. {0} = the cost, {1} = coins held.")] public string shortText = "That tier costs {0} coins. You have {1}.";
        [Tooltip("Shown on buying. {0} = the gun's name, {1} = the tier.")] public string boughtText = "{0} tier {1}!";

        private static WeaponTiers _loaded;
        private static bool _looked;

        /// <summary>Resources/WeaponTiers, or null (no tiers anywhere).</summary>
        public static WeaponTiers Load()
        {
            if (!_looked) { _loaded = Resources.Load<WeaponTiers>("WeaponTiers"); _looked = true; }
            return _loaded;
        }

        public Family FamilyOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (Family f in families) if (f != null && f.id == id) return f;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _loaded = null; _looked = false; }
    }
}
