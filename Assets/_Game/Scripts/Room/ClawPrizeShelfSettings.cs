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

        [Header("Snap help for big hands (D-0313)")]
        [Tooltip("A won toy that comes to rest near a free pad is set on it, however it got there (dropped from third person, let go in first person, tossed). Off = it must be set down squarely on a pad.")]
        public bool snapAssist = true;
        [Min(0f), Tooltip("How near, across, a resting toy's middle must be to a free pad's middle: in pad widths (the pad's larger side).")]
        public float snapReachPads = 2.5f;
        [Min(0f), Tooltip("How far above a pad's top a resting toy's bottom may be, in the toy's own heights (it may rest on the shelf's rail or lean on another toy).")]
        public float snapAbove = 1.5f;
        [Min(0f), Tooltip("How far below a pad's top a resting toy's bottom may be, in the toy's own heights (it slid off the shelf's front).")]
        public float snapBelow = 0.5f;
        [Min(0f), Tooltip("A toy slower than this (units a second) counts as resting.")]
        public float restSpeed = 0.6f;
        [Tooltip("The nearest free pad's label pulses while a won toy is carried near the shelf.")]
        public bool pulseNearestPad = true;
        [Min(0f), Tooltip("How near, in pad widths, a carried toy must be for its pad to pulse.")]
        public float pulseReachPads = 6f;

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
