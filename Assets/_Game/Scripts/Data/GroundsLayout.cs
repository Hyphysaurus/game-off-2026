using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Where everything in the garden is (D-0280): the plot round the house, its gate, where the window's glide comes down,
    /// the paths, and each feature (ponds, picnic rows, clotheslines, playgrounds, flower beds, sheds). World x and z, in
    /// world units (about 50 a metre); the house stands where it stands. First laid out from his sketch of 26 Nov (Concepts,
    /// Drawing.concept: the house in the middle, the pond north, the shed north-west, the playground south-west, the
    /// clotheslines and four picnic tables south, the roses east, the gate north-east). Move anything here, add or remove
    /// entries, and run Shift Jam > House > Land Grounds (D-0280): the garden is made again from this. What the pieces look
    /// like (the kit) is GaiaYardSettings; this is only where they go.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Grounds Layout", fileName = "GroundsLayout")]
    public sealed class GroundsLayout : ScriptableObject
    {
        public const string AssetPath = "Assets/_Game/Data/Garden/GroundsLayout.asset";

        [Serializable]
        public sealed class Pond
        {
            public string name = "Pond";
            [Tooltip("The water's edge, as points round it (x, z), in order. Any shape.")] public Vector2[] outline = new Vector2[0];
            [Tooltip("How deep its middle is dug.")] public float depth = 10f;
            [Tooltip("How far past the water's edge the bank is dug and painted.")] public float bank = 14f;
            public int lilies = 14, reeds = 34, rocks = 18;
            [Tooltip("A log lying across one end.")] public bool log = true;
        }

        [Serializable]
        public sealed class PicnicRow
        {
            [Tooltip("The first and last table's middles; the tables stand evenly between.")] public Vector2 from, to;
            [Min(1)] public int tables = 4;
            [Tooltip("Degrees the tables turn from facing along the row.")] public float tableTurn = 90f;
            [Tooltip("An umbrella through every other table.")] public bool umbrellas = true;
        }

        [Serializable]
        public sealed class Clothesline
        {
            [Tooltip("Its two poles.")] public Vector2 from, to;
            [Tooltip("Pieces of laundry pegged on (their colours: the kit's Laundry list, in turn).")] [Min(0)] public int laundry = 5;
        }

        [Serializable]
        public sealed class Playground
        {
            [Tooltip("Its sandy patch: two opposite corners.")] public Vector2 min, max;
            public bool swing = true, trampoline = true;
            [Tooltip("How high the trampoline throws a kid, in the kid's own units (35 world units each): 3.5 is about 120, twice the kid's own height.")] [Min(0.5f)] public float bounce = 3.5f;
        }

        [Serializable]
        public sealed class FlowerBed
        {
            [Tooltip("Its soil patch: two opposite corners.")] public Vector2 min, max;
            [Min(0)] public int flowers = 24, bushes = 10;
        }

        [Serializable]
        public sealed class Shed
        {
            public Vector2 at;
            [Tooltip("Which way its door faces, degrees from north.")] public float facing = 90f;
            [Tooltip("A wheelbarrow and a shovel beside it.")] public bool tools = true;
        }

        /// <summary>Sides of a box seen from above (D-0281).</summary>
        [Flags]
        public enum Sides { None = 0, North = 1, South = 2, East = 4, West = 8 }

        /// <summary>A porch (D-0281): a roof on posts against the house, a deck under it. Its top is a roof or, for a
        /// balcony, a floor with rails round it.</summary>
        [Serializable]
        public sealed class Porch
        {
            public string name = "Porch";
            [Tooltip("Its roof's footprint: two opposite corners (x, z).")] public Vector2 min, max;
            [Tooltip("The roof's underside and top (world heights). What runs inside it between the two (the Stairway Run's tunnel) keeps its way: only the top and the underside are solid.")] public float underside = -4f, top = 2f;
            [Tooltip("Its top is a floor to walk on (deck boards: a balcony); else a roof (the house shell's slate).")] public bool floorOnTop;
            [Tooltip("The side against the house: no face, no posts, no rails there.")] public Sides back = Sides.South;
            [Tooltip("Posts stand along these sides, corners included, from the deck up to the underside.")] public Sides posts = Sides.North;
            [Tooltip("Posts at most this far apart.")] [Min(10f)] public float postSpacing = 80f;
            [Tooltip("A wooden deck on the ground under it, its top this high over the highest ground under it. 0: none, the posts stand on the lawn.")] [Min(0f)] public float deck = 2f;
            [Tooltip("Rails round its top (a balcony) along these sides.")] public Sides rails;
            [Tooltip("Openings in those rails: ranges along their side (x for north and south, z for east and west).")] public Vector2[] railGaps = new Vector2[0];
            [Tooltip("A bench against the back and pots by the front corners, on its deck.")] public bool dressing = true;
        }

        /// <summary>The way home (D-0281): the window that opens from outside, its sill as the game's last Goal, the
        /// trampoline that throws the kid up to it and the core that makes the toy a kid in the garden.</summary>
        [Serializable]
        public sealed class Climb
        {
            [Tooltip("The bedroom window that stays shut until it is reached from outside (a scene path).")] public string window = "Environment/Zones/R1_Bedroom/Furniture/Window";
            [Tooltip("Where a player standing opens it: a box's opposite corners (world), outside on the balcony.")] public Vector3 latchMin = new Vector3(-45f, 2f, 130f), latchMax = new Vector3(45f, 80f, 175f);
            [Tooltip("Degrees it swings open, outward, hinged on its east side.")] public float openAngle = 100f;
            [Tooltip("The sill: the game's last Goal (either size). A box's corners (world), inside the window's outer face, so nothing reaches it while the window is shut.")] public Vector3 goalMin = new Vector3(-22f, 43f, 130f), goalMax = new Vector3(22f, 80f, 134.5f);
            [Tooltip("The trampoline that throws a kid onto the balcony (x, z).")] public Vector2 trampoline = new Vector2(40f, 275f);
            [Tooltip("Its width (the kit's trampoline is scaled to it).")] [Min(10f)] public float trampolineWidth = 124f;
            [Tooltip("How high it throws, in the kid's own units (35 world units each): 5.5 is about 190, from its bed over the balcony.")] public float launchHeight = 5.5f;
            [Tooltip("A shift core by the landing (x, z), so the toy that glides into the garden can become the kid: awake, never spent, Toggle.")] public Vector2 core = new Vector2(510f, 140f);
            [Tooltip("The core's height over the ground.")] public float coreHeight = 3f;
        }

        /// <summary>A shift core out in the garden with a checkpoint beside it, under a lantern on a post to find it by (D-0564).</summary>
        [Serializable]
        public sealed class Lantern
        {
            [Tooltip("The core's object name, and its name on ObjectiveSet > Core Places.")] public string core = "CoreY_";
            [Tooltip("Where the core stands (x, z).")] public Vector2 at;
            [Tooltip("The side of the core its post stands on: degrees from north, clockwise.")] public float post;
            [Tooltip("Where it is, read after \"The nearest core is\" when a shift is refused.")] public string where = "";
        }

        [Serializable]
        public sealed class Path
        {
            [Tooltip("Points along it (x, z), in order.")] public Vector2[] points = new Vector2[0];
            public float width = 26f;
            [Tooltip("Stepping stones along it (else only the worn ground).")] public bool stones = true;
        }

        /// <summary>A mown field (D-0568: the football pitch): level, in stripes of the two kinds of grass.</summary>
        [Serializable]
        public sealed class Field
        {
            [Tooltip("Two opposite corners (x, z).")] public Vector2 min, max;
            [Tooltip("How wide a mown stripe is, along z.")] public float stripe = 13f;
        }

        [Tooltip("The house's outside zone (a scene path): the grounds and the garden's gameplay pieces live under it.")] public string outsideRoot = "Environment/Zones/R0_Outside";

        [Header("Plot")]
        [Tooltip("The fenced plot: two opposite corners (x, z). The house stands inside it.")] public Vector2 plotMin = new Vector2(-344f, -1246f);
        public Vector2 plotMax = new Vector2(1186f, 709f);
        [Tooltip("The fence's line round the plot when it is not a rectangle (D-0549): points in order. Empty: the rectangle above. Plot Min/Max must hold its bounds.")] public Vector2[] outline = new Vector2[0];
        public Wood[] woods = new Wood[0];
        public Bridge[] bridges = new Bridge[0];
        [Tooltip("No grass or flowers inside these circles: x, z, radius. Round things the player must see.")]
        public Vector3[] bare = { new Vector3(-60f, -1050f, 55f), new Vector3(-438f, -932f, 70f), new Vector3(-273f, 390f, 60f) };

        /// <summary>The fence's line, going round counter-clockwise.</summary>
        public Vector2[] Fence => outline != null && outline.Length > 2 ? outline : new[] { plotMin, new Vector2(plotMax.x, plotMin.y), plotMax, new Vector2(plotMin.x, plotMax.y) };

        [Serializable]
        public sealed class Wood
        {
            public string name = "Woods";
            [Tooltip("Its edge, as points round it (x, z).")] public Vector2[] outline = new Vector2[0];
            [Tooltip("About one tree each way this far.")] public float spacing = 60f;
            public Vector2 clearing;
            [Tooltip("No trees this close to the clearing's middle.")] public float clearingRadius;
        }

        [Serializable]
        public sealed class Bridge
        {
            public Vector2 from, to;
            public float width = 22f;
        }
        [Tooltip("Terrain past the fence: berms, then hills, before the mountain backdrop.")] public float margin = 220f;
        [Tooltip("Flat lawn kept round the house's walls.")] public float houseClearance = 10f;

        [Header("Gate and play")]
        [Tooltip("The gate in the fence: its middle (on the fence line). CP_gate stands just outside it (the \"Through the back fence\" star; the game's end is the bedroom window since D-0281).")] public Vector2 gate = new Vector2(1186f, 288f);
        public float gateWidth = 80f;
        [Tooltip("Where the window's glide comes down: the landing checkpoint.")] public Vector2 landing = new Vector2(480f, 470f);
        [Tooltip("The other checkpoints on the way to the gate.")] public Vector2[] checkpoints = { new Vector2(900f, 520f), new Vector2(1080f, 288f) };

        [Header("Features")]
        public Pond[] ponds = new Pond[0];
        public PicnicRow[] picnicRows = new PicnicRow[0];
        public Clothesline[] clotheslines = new Clothesline[0];
        public Playground[] playgrounds = new Playground[0];
        public FlowerBed[] flowerBeds = new FlowerBed[0];
        public Shed[] sheds = new Shed[0];
        public Path[] paths = new Path[0];
        public Field[] fields = new Field[0];

        [Header("Porches and the climb home (D-0281)")]
        public Porch[] porches = new Porch[0];
        public Climb climb = new Climb();

        [Header("Lanterns: the garden's shift cores (D-0564)")]
        public Lantern[] lanterns = new Lantern[0];

        [Header("Greenery")]
        [Tooltip("Trees round the outside of the fence: one every this many units of fence.")] public float treeSpacing = 160f;
        [Tooltip("Bushes inside the fence: one every this many units of fence.")] public float bushSpacing = 70f;
        [Tooltip("Grass tufts and flower patches per 100 x 100 units of open lawn.")] public float grassPer100 = 1.4f, flowersPer100 = 0.35f;
        public int seed = 280;
    }
}
