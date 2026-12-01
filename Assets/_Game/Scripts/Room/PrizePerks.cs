using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Prizes on show do something (D-0320, his "build up what exists": the claw machine's prizes were only kept). While
    /// a won prize stands on the claw prize shelf (ClawPrizeShelf.OnShow), its perk is on, and the pad's label names it:
    /// - the Chest Monster: COIN MAGNET, coins fly to the player from Magnet Factor times as far;
    /// - the Star Fish: LANTERN, the player's Ember light reaches Lantern Factor times as far and glows a little brighter.
    /// Offline (the shelf is offline only). Made by itself once a scene has loaded; nothing to place.
    /// </summary>
    public sealed class PrizePerks : MonoBehaviour
    {
        public const float MagnetBoost = 2f, LanternRange = 2.2f, LanternIntensity = 1.4f;
        private const string ChestName = "ChestMonster", StarName = "StarFish";

        private Light _ember;
        private float _emberRange, _emberIntensity, _lookAt;
        private bool _lantern;

        /// <summary>How much further coins are pulled from now (1 = as set).</summary>
        public static float MagnetFactor => Showing(ChestName) ? MagnetBoost : 1f;

        /// <summary>The perk's word for a prize named <paramref name="prize"/> on show, or null.</summary>
        public static string PerkOf(string prize)
        {
            if (string.IsNullOrEmpty(prize)) return null;
            if (prize.Contains(ChestName)) return "COIN MAGNET";
            if (prize.Contains(StarName)) return "LANTERN";
            return null;
        }

        private static bool Showing(string part)
        {
            foreach (string n in ClawPrizeShelf.OnShow) if (n != null && n.Contains(part)) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<PrizePerks>() != null) return;
            var go = new GameObject("PrizePerks (D-0320)");
            DontDestroyOnLoad(go);
            go.AddComponent<PrizePerks>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _lookAt) return;
            _lookAt = Time.unscaledTime + 0.5f;
            if (_ember == null)
            {
                foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
                {
                    if (!c.HasHud) continue;
                    Transform e = c.transform.Find("Ember");
                    if (e != null && e.TryGetComponent(out _ember)) { _emberRange = _ember.range; _emberIntensity = _ember.intensity; _lantern = false; }
                    break;
                }
                if (_ember == null) return;
            }
            bool want = Showing(StarName);
            if (want == _lantern) return;
            _lantern = want;
            _ember.range = _emberRange * (want ? LanternRange : 1f);
            _ember.intensity = _emberIntensity * (want ? LanternIntensity : 1f);
        }
    }
}
