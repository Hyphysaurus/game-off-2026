#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where the way from the garage to the playroom runs (D-0641): world units. Change a number and run Shift Jam > House > Garage to Playroom Way: Land.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Garage Way Layout")]
    public sealed class GarageWayLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/GarageWayLayout.asset";

        [System.Serializable] public struct Step { public string name; [Tooltip("Its east face (x), the side that is climbed.")] public float face; public float foot, top; [Tooltip("How high up the bright hold is, as a share of the pitch. 0: none.")] public float bright; }

        [Header("The climb: lockers with pegboards, one over the other, from the garage's top plank up into the bedroom's corner")]
        [Tooltip("They all stand in the corner: from here (x) to their own face, and between these two (z).")] public float back = -128f; public Vector2 lockers = new Vector2(-128f, -119f);
        [Tooltip("No pitch is 12 high: from 12 a toy's fall is its last.")] public Step[] steps =
        {
            new Step { name = "Locker 1", face = -104f, foot = -62f, top = -50.5f }, new Step { name = "Locker 2", face = -109f, foot = -50.5f, top = -39f, bright = 0.42f }, new Step { name = "Locker 3", face = -113.5f, foot = -39f, top = -27.8f, bright = 0.42f },
            new Step { name = "Crate 1", face = -116.5f, foot = -30f, top = -18.5f }, new Step { name = "Crate 2", face = -120f, foot = -18.5f, top = -9.3f }, new Step { name = "Crate 3", face = -124f, foot = -9.3f, top = -0.05f, bright = 0.4f },
        };
        [Tooltip("The plank that joins the garage's climb to the first locker (x from, x to).")] public Vector2 plank = new Vector2(-104f, -102f); public float plankTop = -60.8f;
        [Tooltip("Cut in the garage's ceiling, and in the bedroom's floor (x, z).")] public Rect ceilingHole = Rect.MinMaxRect(-128f, -128f, -109f, -119f); public Rect bedroomHole = Rect.MinMaxRect(-124f, -126.5f, -120f, -120.5f);

        [Header("Copper pipe under the bedroom")]
        [Tooltip("Half as thick as the pipe.")] public float pipe = 0.55f;
        [Tooltip("It goes over the roof of the stair road's tunnel (x 13 to 31, top at -16).")] public Vector3[] bedroomPipe =
        {
            new Vector3(-115.5f, -19.1f, -123.5f), new Vector3(-100f, -20f, -116f), new Vector3(-84f, -21.5f, -92f), new Vector3(-62f, -21.5f, -64f), new Vector3(-34f, -20f, -50f), new Vector3(-8f, -17f, -50f), new Vector3(12f, -14f, -58f),
            new Vector3(25f, -13.2f, -69f), new Vector3(42f, -14.5f, -82f), new Vector3(64f, -18f, -98f), new Vector3(88f, -19.6f, -112f), new Vector3(106f, -19.3f, -121f), new Vector3(118f, -19.1f, -125f),
        };
        [Tooltip("The rings, as shares of its length.")] public float[] bedroomRings = { 0.27f, 0.66f };

        [Header("The run in the walls")]
        public float laneZ = -125f; [Tooltip("Between the faces of the boards.")] public float laneWide = 5.5f;
        [Tooltip("The two decks (x from, x to), their top, the boards that catch a miss, and the lid.")] public Vector2 westDeck = new Vector2(119f, 149f); public Vector2 eastDeck = new Vector2(270f, 294f); public float deckTop = -18.5f, laneFloor = -24f, laneLid = -3f;
        [Tooltip("Half as wide as the passage between its side walls.")] public float passage = 6f;
        [Tooltip("The house's walls it goes through (x), and half as wide, and how high over the deck.")] public float[] through = { 129.5f, 285.5f }; public float doorHalf = 3.8f, doorHigh = 10.5f;
        [Tooltip("The first board begins here; each is so long, and the next one, across from it, begins so much further on.")] public float boardsFrom = 150f; public float boardLong = 18f, boardEvery = 15f; public int boards = 8; public Vector2 boardHigh = new Vector2(-22f, -3.2f);
        [Tooltip("Rings in the air between the walls (x), at this height.")] public float[] laneRings = { 187.5f, 232.5f }; public float laneRingY = -12.5f;

        [Header("Copper pipe under the playroom, up to the fan")]
        public Vector3[] playroomPipe =
        {
            new Vector3(295f, -19.1f, -125f), new Vector3(312f, -20f, -129f), new Vector3(345f, -20.5f, -152f), new Vector3(385f, -18.9f, -176f), new Vector3(425f, -20.5f, -152f), new Vector3(462f, -21.5f, -112f), new Vector3(494f, -19f, -104f), new Vector3(517f, -14.6f, -117f), new Vector3(530.5f, -11.6f, -130f),
        };
        public float[] playroomRings = { 0.16f, 0.44f, 0.72f };

        [Header("The way out beside the playroom's fan")]
        [Tooltip("Cut in the playroom's floor (x, z), clear of the raceway over it.")] public Rect playroomHole = Rect.MinMaxRect(536f, -136f, 544f, -128f);
        [Tooltip("The deck under it.")] public Rect fanDeck = Rect.MinMaxRect(531.5f, -138f, 546f, -126f); public float fanDeckTop = -11f; [Tooltip("A lower step beside it, for whoever fell off.")] public Rect fanStep = Rect.MinMaxRect(536f, -145f, 546f, -138f); public float fanStepTop = -20.5f;
        [Tooltip("The wind blows and rests so long, so that one can also drop in.")] public float blows = 3.5f; public float rests = 3f; [Tooltip("It carries up to here.")] public float windTop = 2.5f;

        [Header("Over the openings")]
        [Tooltip("Both are shut until this room has been visited: from above, the way would lead past the stairs.")] public string openedBy = "garage"; public string shutWords = "Shut from below. This way opens once you have been in the garage.";
        [Tooltip("The rim round an opening: too high for a car, low enough to hop.")] public float rim = 1.1f; public float rimWide = 0.7f;

        [Header("Under the floors, seen from the inside")]
        [Tooltip("A joist under them every so many units.")] public float joists = 13f;
        [Tooltip("The bricks in these spaces get a back too: from inside they were not drawn.")] public Bounds[] insideOf = { new Bounds(new Vector3(0f, -15f, 0f), new Vector3(264f, 40f, 300f)), new Bounds(new Vector3(485f, -15f, -200f), new Vector3(404f, 40f, 700f)) };

        [Header("Coins")]
        public float coin = 1.5f; [Tooltip("On the pipes: groups of so many, so far apart, a new group each so many units. Every third group is an arc to be hopped.")] public int coinGroup = 4; public float coinEvery = 4.5f, coinGroups = 46f;
    }
}
#endif
