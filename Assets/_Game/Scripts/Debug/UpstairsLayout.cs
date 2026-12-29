#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where the upstairs hall, the games room and the top of the stairs are (D-0542): world units, x and z. Change a number
    /// and run Shift Jam > House > Land Upstairs.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Upstairs Layout")]
    public sealed class UpstairsLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/UpstairsLayout.asset";
        [Header("Floors, at height 0")]
        public Rect hall = Rect.MinMaxRect(135f, 62f, 320f, 162f);
        [Tooltip("From the hall to the playroom's door, over the lower half of the stairs.")] public Rect bridge = Rect.MinMaxRect(285f, 28f, 416f, 62f);
        [Tooltip("The bridge is whole up to here; past it only a doorstep this deep is left, so a life-size head passes on the stairs.")] public float bridgeEnd = 398.5f, doorstep = 6.5f;
        public Rect games = Rect.MinMaxRect(135f, -119f, 279.4f, 60f);
        [Tooltip("The rooms' ceiling. D-0567, his \"still feels a bit cramped upstairs\": it was 96, and 36 over the stairs' turn; the stairs, the hall and the gallery are one open room now.")] public float tall = 120f;
        [Tooltip("The floor before the playroom's door (D-0594): between the bridge, the flight's railing and the landing's.")] public Rect gallery = Rect.MinMaxRect(320f, 62f, 398f, 110f);
        [Tooltip("The upper flight (D-0594): the z of its railing's side and of the windows' wall. Up to D-0593 the Stairway Run's tunnel lay in the way, and it was 30 wide.")] public Vector2 flight = new Vector2(112f, 161f);
        /// <summary>The middle of the upper flight (z).</summary>
        public float FlightZ => (flight.x + flight.y) * 0.5f;

        [Header("The turn on the stairs")]
        [Tooltip("The old step one turns off at: its number and so the landing's height.")] public int turnStep = 18;
        [Tooltip("The ceiling over the old steps opens from here.")] public float openFrom = 355f;
        public float stairsSouth = 28f, stairsNorth = 60f;
        [Tooltip("It ends before the playroom window (x 458), so the glide out of that stays free.")] public Rect landing = Rect.MinMaxRect(400f, 65f, 456f, 161f);
        public int steps = 8; public float run = 10f;
        [Tooltip("Steps and landing hang under the veranda's ceiling from here on.")] public float hangsFrom = 319f;
        [Tooltip("The stairwell beside the playroom's door (D-0565): a railing this long from the steps' own, then a board this high round the doorstep. A toy jumps 2; a life-size body steps over 10.")] public float wellWall = 8f, wellBoard = 3f;
        [Tooltip("The hall's rug: x and z of its middle.")] public Vector2 rug = new Vector2(240f, 143f);

        [Header("The deck on the landing (D-0635)")]
        [Tooltip("The deck: x and z. It takes the place of the veranda's flat roof east of the landing, no farther out, so the garden under the playroom's window stays as it is.")] public Rect deck = Rect.MinMaxRect(457f, 62f, 545f, 124f);
        [Tooltip("The opening from the landing on to it (z), and the height of its top.")] public Vector2 deckDoor = new Vector2(68f, 116f); public float deckDoorHigh = 56f;
        [Tooltip("The top of the roof that is left behind the deck, under the playroom's window.")] public float deckRoof = -6f;
        [Tooltip("The gap in its railing (x), under the way of the glide out of the playroom's window (x 480). A life-size body is 21 wide.")] public Vector2 deckGap = new Vector2(465f, 495f);

        [Header("Doors: where they open, and how high")]
        public Vector2 bedroomDoor = new Vector2(78f, 117f), playroomDoor = new Vector2(383f, 415f), arch = new Vector2(184f, 232f);
        [Tooltip("The wide way from the games room into the playroom (D-0567): z, in the wall between them.")] public Vector2 wideArch = new Vector2(-92f, -44f);
        public float bedroomHigh = 90f, playroomHigh = 84f, archHigh = 100f, wideHigh = 100f;

        [Header("The old stairs, for toys only (D-0644)")]
        [Tooltip("Of the old steps downstairs these stay, as a platform hung beside the road: the fairy lights end there, and the last one meets the landing.")] public int[] toySteps = { 16, 17, 18 };
        [Tooltip("The race road's middle line over the old steps (z), and every how many places of 5 a trestle stands under it.")] public float toyRoadZ = 30f; public int trestleEvery = 6;
        [Tooltip("How high a toy's railing is, and from how high over the floor the road has one.")] public float toyRail = 5f, toyRailFrom = 10f;
        [Tooltip("Where the fairy lights come in over the platform's south edge (x): no railing there.")] public Vector2 fairyGap = new Vector2(420f, 436f);
        [Tooltip("The toy's door from the landing to the deck (z), and how high it is: too low for life size.")] public Vector2 toyDoor = new Vector2(80f, 104f); public float toyDoorHigh = 18f;
        [Tooltip("Where the living room's north wall has no panelling of its own: x from, to.")] public Vector2 wallGap = new Vector2(262f, 486f);
        [Tooltip("The headroom over the old lower flight that is ceiling again (x, z), up to the road; and the stretch of brick beside the road's top end (x from, to).")] public Rect oldHeadroom = Rect.MinMaxRect(420f, -4.5f, 484.5f, 22.65f); public Vector2 brickBesideRoad = new Vector2(456f, 479.9f);

        [Header("What it changes in the house")]
        public string bedroomWall = "Environment/Zones/R1_Bedroom/Furniture/Wall_East_97.5";
        public string playroomWalls = "Environment/Zones/R3_Playroom", playroomWall = "Wall_N", playroomWest = "Wall_W";
        [Tooltip("What stood in the wide arch: the playroom's bookshelf with all that is on it, along the south wall now (the x of its middle).")] public string shelf = "Shelf"; public float shelfX = 425f;
        public string downstairs = "Environment/Zones/Downstairs", ceiling = "Shell/Ceiling_5_5", ceilingWest = "Shell/Ceiling_4_5", northWallEast = "Shell/Wall_North_7", northWall = "Shell/Wall_North_6", northWallWest = "Shell/Wall_North_5", stairs = "Dressing/Stairs", track = "StairwayRun (D-0265)/Track";
        public string porch = "Environment/Zones/R0_Outside/Grounds (D-0280)/Porch 2 (Veranda)/Roof/Top", porchUnder = "Environment/Zones/R0_Outside/Grounds (D-0280)/Porch 2 (Veranda)/Roof/Underside";
        public string deskSign = "Environment/Zones/R3_Playroom/ZoneSigns/Zone_Desk"; public float deskSignX = 365f;
        public string poster = "Environment/Zones/R3_Playroom/Poster_10"; public float posterX = 436f;
        [Tooltip("The desk fan and its trampoline stand this far north, out of the door's way.")] public string[] fan = { "Environment/Zones/R3_Playroom/GlideBoosters/DeskFan", "Trampolines (D-0392)/Trampoline to DeskFan" }; public float fanZ = -17f;
    }
}
#endif
