using UnityEngine;

namespace ShiftJam
{
    [CreateAssetMenu(menuName = "Shift Jam/Stairway Stunt Settings", fileName = StuntLaunchSettings.ResourceName)]
    public sealed class StuntLaunchSettings : ScriptableObject
    {
        public const string ResourceName = "StuntLaunch";

        [Tooltip("Master switch. Off hides the optional station, its target and its interact prompt. The stair route is never affected.")]
        public bool on = true;

        [Header("Aiming and flight")]
        [Range(20f, 45f), Tooltip("Upward angle of the launcher in degrees. The player steers yaw and shot distance.")]
        public float pitch = 31f;
        [Range(5f, 16f), Tooltip("Degrees that the launcher pivots either side of the cushion's bearing.")]
        public float yawLimit = 14f;
        [Range(1f, 60f), Tooltip("Degrees per second at full left or right input.")]
        public float yawSpeed = 16f;
        [Range(2f, 8f), Tooltip("How far short or long the player can set the shot, in room units.")]
        public float rangeLimit = 8f;
        [Range(1f, 24f), Tooltip("Room units per second of range adjustment at full forward or back input.")]
        public float rangeSpeed = 10f;
        [Range(20f, 80f), Tooltip("Downward acceleration in room units per second squared, only for this spare car.")]
        public float gravity = 42f;
        [Range(0.75f, 3f), Tooltip("Radius of the scoring circle on the small cushion, in room units.")]
        public float targetRadius = 2.25f;
        [Range(0.1f, 1.5f), Tooltip("Seconds the missed car rests before it automatically returns to the launcher.")]
        public float missResetDelay = 0.45f;

        private static StuntLaunchSettings _loaded;

        /// <summary>Loads the shared stunt settings or supplies in-memory defaults if the maker has not created the asset.</summary>
        public static StuntLaunchSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<StuntLaunchSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<StuntLaunchSettings>();
                _loaded.hideFlags = HideFlags.HideAndDontSave;
            }
            return _loaded;
        }
    }
}
