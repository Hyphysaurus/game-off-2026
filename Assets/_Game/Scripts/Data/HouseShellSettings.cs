using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The house seen from outside (D-0279): its rooms were built to be seen from inside, so from the garden the upper
    /// rooms float over the ground floor with a gap between the floors, and every room is open to the sky. Shift Jam >
    /// House > Land House Shell makes a skin over it from this: under each upper room, along its outer edges, a skirt wall
    /// from the ground floor's roof (or the ground, where nothing is below) up to that room's floor; on top of each room a
    /// roof. Every face looks outward only (one-sided, no colliders): nothing changes inside the house, for the eye or for
    /// play. Rooms are measured from their own walls, floors and ceilings each run, so a moved room gets its skin back by
    /// running the maker again.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/House Shell Settings", fileName = "HouseShellSettings")]
    public sealed class HouseShellSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/_Game/Data/House/HouseShellSettings.asset";

        [Tooltip("The house: every room is a child of this (a scene path).")] public string houseRoot = "Environment/Zones";
        [Tooltip("Children of the house root that are not rooms (the outside, the rides).")] public string[] notRooms = { "R0_Outside", "Rides" };
        [Tooltip("The room on the ground: the upper rooms' skirts start on its roof where they stand over it.")] public string groundFloor = "Downstairs";
        [Tooltip("Rooms that get no roof (their own tall parts would show through a flat one).")] public string[] noRoof = { "R2_FlatzoneHallway" };

        [Header("Look")]
        [Tooltip("The upper rooms' skirts: the brick of their own outer walls.")] public Material skirt;
        [Tooltip("The roofs. Empty: a plain slate made on the first run.")] public Material roof;
        [Tooltip("World units of one texture repeat on the skirts (the walls' own brick repeats every 130).")] public float textureTile = 130f;
        [Tooltip("Skirts are laid in pieces this long, each deciding on its own whether the ground floor's roof or the ground is under it.")] public float skirtStep = 16f;
        [Tooltip("The roofs' colour when the maker makes their material.")] public Color roofColour = new Color(0.33f, 0.35f, 0.4f);
        [Tooltip("How far a roof stands above its room's highest wall, so it never flickers with the wall tops.")] public float roofLift = 0.6f;
        [Tooltip("D-0389: the roofs are solid (a mesh collider on the Roofs part). Off: drawn only, as before, and a player on the roof falls in wherever the room below has no solid ceiling (his fall into the kitchen).")] public bool roofsSolid = true;
        [Tooltip("D-0419: the shell's brick walls are solid (the skirts under the upper rooms, the bare walls' brick, the covers' sides): a box behind each brick face, Wall Thickness deep into the house, never into what is Kept Clear. Off: drawn only, as before, and a player walks through the brick from the garden (his 7 Dec play).")] public bool wallsSolid = true;
        [Tooltip("D-0555: ways in through the brick (boxes in the world): the garage's door.")] public Bounds[] openings = new Bounds[0];
        [Tooltip("How deep each brick face's box reaches in behind it. Thick enough that a sprinting toy or a car cannot step through it in one frame.")] public float wallThickness = 1f;

        [Header("Ways down through the roofs (D-0390)")]
        [Tooltip("Drops through an upper floor (the hallway trapdoor's). Round each, under the floor of the room it is cut in, the roofs are drawn as before but are not solid: who drops through lands in the room below, not on its roof (his v26 play: the trapdoor put him on the ground floor's roof, and from its edge in the garden).")] public WayDown[] waysDown = { new WayDown() };
        [Tooltip("How far round a drop's box the roofs are left open, never past the edge of its room's floor. A toy that lets go of a rope at a sprint drifts about 20 on the way down to the ground floor's roof.")] public float dropReach = 30f;
        [Tooltip("How far under a drop's box the roofs are left open (the ground floor's roof lies 30 under the hallway's floor).")] public float dropDepth = 60f;

        [Header("Bare parts and covers (D-0281)")]
        [Tooltip("Name starts of walls built to be seen from inside only (the hallway's tall end): each gets brick on its outer face, the one away from the middle of all of them.")] public string[] bareWalls = { "TallWall" };
        [Tooltip("Name starts of ceilings that get a roof even in a No Roof room (the tall end's own ceiling).")] public string[] bareRoofs = { "TallCeiling" };
        [Tooltip("Boxes of brick with a roof over what pokes out of the house (the Stairway Run's tunnel on the roofs and round the hallway). One-sided like the rest of the shell; their sides are solid since D-0419 (Walls Solid), never into what is Kept Clear, so what runs inside keeps working.")] public Cover[] covers = new Cover[0];

        [System.Serializable]
        public sealed class WayDown
        {
            [Tooltip("The drop: a scene path to the object that carries its box collider.")] public string box = "Hallway Trapdoor (D-0359)";
            [Tooltip("The room whose floor it is cut in (a child of the house root). Named, not guessed: a drop at a room's edge touches the next room's floor too.")] public string room = "R2_FlatzoneHallway";
        }

        [System.Serializable]
        public sealed class Cover
        {
            public string name = "Cover";
            [Tooltip("Two opposite corners (x, z).")] public Vector2 min, max;
            [Tooltip("Its bottom and top (world heights).")] public float bottom, top;
            [Tooltip("Sides with no face: against the house, or carried on by the next cover.")] public GroundsLayout.Sides open;
        }

        [Header("Kept clear (D-0284)")]
        [Tooltip("What runs through the house (scene paths): no face of the shell is drawn across any piece under these. The Stairway Run's track: a skirt or a cover across it showed inside the tunnel as a brick wall the car drove through, and hid the road ahead (his 30 Nov play).")] public string[] keepClear = { "Environment/Zones/Downstairs/StairwayRun (D-0265)/Track" };
        [Tooltip("Each piece is kept clear this far over its top (the tunnel's inside and its roof) and this far to its sides.")] public float clearHeight = 9f, clearSide = 1.5f;

        [Header("Nets under the overhangs (D-0282)")]
        [Tooltip("Under every upper room's floor where no ground floor room stands below, a trigger that puts a player who falls in back at its checkpoint: a gap in an upper floor (the hallway's hop) is a fall, not a way out to the garden. Off: Land Under-Floor Nets takes them away.")] public bool nets = true;
        [Tooltip("How far under the floor's underside a net starts, so the fall shows for a moment first. Keep it well inside the hallway's hop shaft (its walls end 12 under the floor): a toy that opens its glider at once must meet the net before it can glide out under the walls.")] public float netGap = 5f;
        [Tooltip("Rooms that get none: what lies under them has a floor and ways out of its own (under the bedroom: the garage's ceiling, D-0641).")] public string[] noNets = new string[0];
        [Tooltip("How deep a net is at most.")] public float netDepth = 40f;
        [Tooltip("What is built under a floor keeps its way: a net stops this far above the highest thing below its top (the Stairway Run's tunnel runs under the bedroom and the hallway's west end at 17 under the floors), so a toy car in the tunnel never meets one.")] public float netClearance = 2f;
        [Tooltip("A net that would be thinner than this is not hung (the report says where).")] public float netMinDepth = 3f;
    }
}
