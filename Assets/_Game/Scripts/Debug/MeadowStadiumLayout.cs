#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The battle stadium in the garden's meadow (D-0642): where it stands and how big its gates are. World units. Change a number and run Shift Jam > House > Battle Stadium in the Meadow: Land.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Meadow Stadium Layout")]
    public sealed class MeadowStadiumLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/MeadowStadiumLayout.asset";

        [Tooltip("The middle of its field. The bowl is 216 across; this keeps it clear of the washing line (z -741) and of the lantern (z -997).")] public Vector3 middle = new Vector3(590f, -159.4f, -870f);
        [Header("The two gates, north (to the house) and south (to the lantern): cut through the bowl's foot")]
        [Tooltip("Half as wide, and how high.")] public float gateHalf = 3.6f; public float gateHigh = 7.2f;
        [Tooltip("The passage runs from here to here, from the field's middle.")] public float gateFrom = 41f; public float gateTo = 74f; [Tooltip("The ramp down to the grass goes on for so long.")] public float ramp = 6f;
        [Header("Coins, in the lanes")]
        public Vector2[] coins = { new Vector2(0f, 36f), new Vector2(-12f, 24f), new Vector2(12f, 24f), new Vector2(-24f, 0f), new Vector2(24f, 0f), new Vector2(-12f, -24f), new Vector2(12f, -24f), new Vector2(0f, -36f) }; public float coin = 1.5f, coinHigh = 1.1f;
        [Header("What is not drawn from afar (share of the view's height)")]
        [Range(0f, 0.5f)] public float piecesFrom = 0.13f;
        [Tooltip("Grass clumps this near its middle are switched off.")] public float clear = 80f;
    }
}
#endif
