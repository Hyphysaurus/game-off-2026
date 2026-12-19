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
        public Rect hall = Rect.MinMaxRect(135f, 62f, 340f, 124f);
        [Tooltip("From the hall to the playroom's door, over the lower half of the stairs.")] public Rect bridge = Rect.MinMaxRect(285f, 28f, 416f, 62f);
        [Tooltip("The bridge is whole up to here; past it only a doorstep this deep is left, so a life-size head passes on the stairs.")] public float bridgeEnd = 398.5f, doorstep = 8f;
        public Rect games = Rect.MinMaxRect(135f, -119f, 279.4f, 60f);
        [Tooltip("The rooms' ceiling, and the low one over the stairs' turn (under the playroom window's sill).")] public float tall = 96f, low = 36f;

        [Header("The turn on the stairs")]
        [Tooltip("The old step one turns off at: its number and so the landing's height.")] public int turnStep = 18;
        [Tooltip("The ceiling over the old steps opens from here.")] public float openFrom = 355f;
        public float stairsSouth = 28f, stairsNorth = 60f;
        [Tooltip("It ends before the playroom window (x 458), so the glide out of that stays free.")] public Rect landing = Rect.MinMaxRect(420f, 65f, 456f, 92f);
        public int steps = 8; public float run = 10f;
        [Tooltip("Steps and landing hang under the veranda's ceiling from here on.")] public float hangsFrom = 388f;
        public float rail = 20f;

        [Header("Doors: where they open, and how high")]
        public Vector2 bedroomDoor = new Vector2(78f, 117f), playroomDoor = new Vector2(383f, 415f), arch = new Vector2(184f, 232f);
        public float bedroomHigh = 90f, playroomHigh = 84f, archHigh = 86f;

        [Header("What it changes in the house")]
        public string bedroomWall = "Environment/Zones/R1_Bedroom/Furniture/Wall_East_97.5";
        public string playroomWalls = "Environment/Zones/R3_Playroom", playroomWall = "Wall_N";
        public string downstairs = "Environment/Zones/Downstairs", ceiling = "Shell/Ceiling_5_5", northWall = "Shell/Wall_North_6", stairs = "Dressing/Stairs", track = "StairwayRun (D-0265)/Track";
        public string porch = "Environment/Zones/R0_Outside/Grounds (D-0280)/Porch 2 (Veranda)/Roof/Top", porchUnder = "Environment/Zones/R0_Outside/Grounds (D-0280)/Porch 2 (Veranda)/Roof/Underside";
        public string deskSign = "Environment/Zones/R3_Playroom/ZoneSigns/Zone_Desk"; public float deskSignX = 365f;
        public string poster = "Environment/Zones/R3_Playroom/Poster_10"; public float posterX = 436f;
        [Tooltip("The desk fan and its trampoline stand this far north, out of the door's way.")] public string[] fan = { "Environment/Zones/R3_Playroom/GlideBoosters/DeskFan", "Trampolines (D-0392)/Trampoline to DeskFan" }; public float fanZ = -13f;
    }
}
#endif
