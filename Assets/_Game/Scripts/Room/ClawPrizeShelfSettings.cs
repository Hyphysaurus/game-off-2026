using UnityEngine;

namespace ShiftJam
{
    [CreateAssetMenu(menuName = "Shift Jam/Claw Prize Shelf Settings", fileName = ClawPrizeShelfSettings.ResourceName)]
    public sealed class ClawPrizeShelfSettings : ScriptableObject
    {
        public const string ResourceName = "ClawPrizeShelfSettings";
        private static ClawPrizeShelfSettings _fallback;

        [Tooltip("Off leaves the shelf as furniture. Display interactions are always offline-only.")]
        public bool on = true;
        [Tooltip("Play a soft UI sound when a prize snaps into place or is taken back.")]
        public bool sounds = true;
        [Tooltip("Briefly assemble the prize's visual copy when you set it on a pad. Also respects Build FX > Rebuild On.")]
        public bool placementReveal = true;

        /// <summary>Loads the authored settings; without them the station remains inert.</summary>
        public static ClawPrizeShelfSettings Load()
        {
            var asset = Resources.Load<ClawPrizeShelfSettings>(ResourceName);
            if (asset != null) return asset;
            if (_fallback == null)
            {
                _fallback = CreateInstance<ClawPrizeShelfSettings>();
                _fallback.hideFlags = HideFlags.HideAndDontSave;
                _fallback.on = false;
            }
            return _fallback;
        }
    }
}
