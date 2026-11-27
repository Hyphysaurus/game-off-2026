using UnityEngine;

namespace ShiftJam
{
    [CreateAssetMenu(menuName = "Shift Jam/House Skittles Settings", fileName = HouseSkittlesSettings.ResourceName)]
    public sealed class HouseSkittlesSettings : ScriptableObject
    {
        public const string ResourceName = "HouseSkittlesSettings";
        private static HouseSkittlesSettings _fallback;

        [Tooltip("Off leaves the skittles as static dressing. Skittles are always offline-only.")]
        public bool on = true;

        [Header("Roll (house units)")]
        [Min(1f), Tooltip("Initial ball speed in house units per second.")]
        public float launchSpeed = 39f;
        [Range(2f, 20f), Tooltip("Maximum angle to either side of the centerline. Turn your view to aim.")]
        public float aimHalfAngle = 14f;
        [Range(15f, 85f), Tooltip("How far the player may look away from the lane and still roll.")]
        public float lookHalfAngle = 65f;
        [Range(15f, 80f), Tooltip("Tilting at least this many degrees from upright counts as a fallen pin.")]
        public float fallenAngle = 42f;
        [Min(0.1f), Tooltip("Earliest the roll can score, even if motion stops sooner.")]
        public float earliestScore = 1.2f;
        [Min(0.5f), Tooltip("Latest the roll can score; remaining motion is stopped and the result is shown.")]
        public float latestScore = 4.5f;

        [Header("Prompts")]
        [Tooltip("Interaction prompt at the near end of the mat.")]
        public string aimPrompt = "Aim skittles";
        [Tooltip("One-time instruction when entering aim on each round.")]
        public string aimTip = "Look left or right to aim. Interact again to roll, or step away to cancel.";
        [Tooltip("Interaction prompt when aimed toward the lane.")]
        public string rollPrompt = "Roll ball";
        [Tooltip("Interaction prompt if the camera is turned away while aiming.")]
        public string turnPrompt = "Look down the mat to roll";

        /// <summary>Loads the tuning asset, with a transient default for an unconfigured scene.</summary>
        public static HouseSkittlesSettings Load()
        {
            var asset = Resources.Load<HouseSkittlesSettings>(ResourceName);
            if (asset != null) return asset;
            if (_fallback == null)
            {
                _fallback = CreateInstance<HouseSkittlesSettings>();
                _fallback.hideFlags = HideFlags.HideAndDontSave;
            }
            return _fallback;
        }
    }
}
