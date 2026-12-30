#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where the road loop runs (D-0637): world units. Change a number and run Shift Jam > House > Road Loop: Land (D-0637).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Road Loop Layout")]
    public sealed class RoadLoopLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/RoadLoopLayout.asset";

        [System.Serializable] public struct Toy { public string name; [Tooltip("What it hangs under. Empty: the playroom.")] public string under; [Tooltip("Where it stood and where it stands now (x, z).")] public Vector2 from, to; }

        [Header("The way through the wall, from the hallway's tall end to the playroom")]
        [Tooltip("The opening's middle (z), its width and its height.")] public float archZ = -181f; public float archWide = 14f, archHigh = 13f;
        [Tooltip("The door inside it stands here (x), in the thick of the shelf, and slides up into it.")] public float archDoorX = 272f;
        [Tooltip("The room on the house map that must have been visited before it opens: the climb over the shelf comes first.")] public string archRoom = "playroom";
        internal const string ArchWords = "Shut from here. Try the little door up on the shelf.";

        [Header("Road up on to the raceway")]
        [Tooltip("Its line on the floor (x, z): straight from the first point to the second, then in one bend to the third, running along the raceway there.")] public Vector2 upFrom = new Vector2(262f, -181f); public Vector2 upStraightTo = new Vector2(400f, -181f), upJoins = new Vector2(490f, -208f);
        [Tooltip("Its height along the way: x, then height. It passes under the raceway's west bend, then climbs.")] public Vector2[] upHeights = { new Vector2(262f, 0.05f), new Vector2(286f, 0.05f), new Vector2(302f, 0.85f), new Vector2(362f, 0.85f), new Vector2(441f, 9.9f) };
        [Tooltip("The barrier at its foot (x).")] public float upBarrierX = 372f;
        [Tooltip("Pillars under it (x).")] public float[] upPillars = { 425f, 446f };

        [Header("Road off the raceway to the lift")]
        [Tooltip("Where it leaves: distance along the lap, and how far right of the middle.")] public float offAt = 440f; public float offRight = 2f;
        [Tooltip("How far round the bend pulls (1 = plain).")] public float offPull = 1.1f;

        [Header("The car lift")]
        [Tooltip("Its middle (x, z). It stands beside the army's sandbags and clear of the dining chair below.")] public Vector2 lift = new Vector2(562f, -53f);
        [Tooltip("The height a car drives on to it, a little under the raceway's 10.")] public float liftTop = 9.6f;
        [Tooltip("The pack's piece is 6.6 x 8.4 at 1.")] public float liftScale = 1.6f;
        [Tooltip("Room between the platform and its shaft.")] public float liftGap = 0.3f;
        public float liftSeconds = 7f;
        [Tooltip("The board over its far end, read while driving on.")] public string liftWords = "CAR LIFT\nstop here to ride down to the kitchen";
        [Tooltip("The board, wide and high, and how far over the platform its lower edge hangs.")] public Vector2 liftBoard = new Vector2(10f, 3.4f); public float liftBoardOver = 4.2f;
        [Tooltip("The bay painted on the platform, half of it across and along.")] public Vector2 liftBay = new Vector2(2.9f, 4.6f);

        [Header("The taped road downstairs, from the lift to the start of the stair road")]
        public Vector2[] floor = { new Vector2(562f, -61f), new Vector2(560f, -74f), new Vector2(545f, -89f), new Vector2(520f, -95f), new Vector2(480f, -97f), new Vector2(400f, -102f), new Vector2(300f, -112f), new Vector2(235f, -121f), new Vector2(206f, -124.5f), new Vector2(196f, -123.8f), new Vector2(190.6f, -119f) };
        [Tooltip("And upstairs, from the tunnel's mouth to the opening.")] public Vector2[] hall = { new Vector2(242.5f, -180f), new Vector2(250f, -180.3f), new Vector2(262f, -181f) };
        public float lane = 9f, tapeWide = 0.7f; public Vector2 dash = new Vector2(5f, 6f);
        [Tooltip("Boost arrows on it (x of each).")] public float[] boosts = { 455f, 330f };

        [Header("Toys that stood in the way")]
        public Toy[] toys =
        {
            new Toy { name = "Ball", from = new Vector2(298.6f, -192.1f), to = new Vector2(299f, -197.5f) },
            new Toy { name = "Wooden_Plane_01", from = new Vector2(308.1f, -177.1f), to = new Vector2(331f, -146f) },
            new Toy { name = "Wooden_Cylinder_01", from = new Vector2(310.2f, -187.9f), to = new Vector2(310.2f, -190.3f) },
            new Toy { name = "Wooden_Pyramid_02", from = new Vector2(319.7f, -180f), to = new Vector2(319.7f, -170.5f) },
            new Toy { name = "Wooden_Pyramid_02", from = new Vector2(320f, -187f), to = new Vector2(338f, -192.5f) },
            new Toy { name = "Constructor_05", from = new Vector2(315.6f, -185.2f), to = new Vector2(316f, -188f) },
            new Toy { name = "Constructor_03", from = new Vector2(327.6f, -183f), to = new Vector2(331.7f, -190f) },
            new Toy { name = "Color_Cube_03", from = new Vector2(324.3f, -185.4f), to = new Vector2(327.6f, -193f) },
            new Toy { name = "WarpPoint Hallway", under = "Warp Points (D-0393)", from = new Vector2(258f, -185f), to = new Vector2(258f, -171.5f) },
            new Toy { name = "Army_Soldier_01", from = new Vector2(561f, -58f), to = new Vector2(552.5f, -57f) },
        };
    }
}
#endif
