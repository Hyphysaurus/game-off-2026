using UnityEngine;

namespace ShiftJam
{
    [CreateAssetMenu(menuName = "Shift Jam/Family Computer Settings", fileName = ResourceName)]
    public sealed class FamilyComputerSettings : ScriptableObject
    {
        /// <summary>Resource key shared by the stand-alone runtime and Greybox maker.</summary>
        public const string ResourceName = "FamilyComputerSettings";

        [Tooltip("OFF SWITCH: untick to leave the computer as a landmark with no play prompt or active game.")]
        public bool on = true;
        [Tooltip("Allow the computer in a party. It remains local to the player using it, with no sync, awards or saves.")]
        public bool online;
        [Tooltip("Interaction prompt shown to a kid at the desk.")]
        public string playPrompt = "Play Paddle Rally";

        [Header("Match (court heights per second)")]
        [Range(1, 15)] public int pointsToWin = 3;
        [Range(0.5f, 3f)] public float paddleSpeed = 1.65f;
        [Range(0.1f, 2f)] public float rivalSpeed = 0.68f;
        [Range(0.15f, 0.4f)] public float paddleHeight = 0.23f;
        [Range(0.2f, 2f)] public float serveSpeed = 0.87f;
        [Range(0.3f, 3f)] public float maxBallSpeed = 1.95f;
        [Range(0f, 0.3f)] public float speedGainPerHit = 0.11f;
        [Range(0.1f, 2f)] public float serveDelay = 0.65f;
        [Range(0f, 0.55f)] public float stickDeadZone = 0.18f;

        /// <summary>Loads the project tuning or creates unsaved defaults owned by the caller.</summary>
        public static FamilyComputerSettings Load(out bool ownsFallback)
        {
            FamilyComputerSettings asset = Resources.Load<FamilyComputerSettings>(ResourceName);
            ownsFallback = asset == null;
            if (!ownsFallback) return asset;
            asset = CreateInstance<FamilyComputerSettings>();
            asset.hideFlags = HideFlags.HideAndDontSave;
            return asset;
        }
    }
}
