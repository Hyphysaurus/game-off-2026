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

        [Serializable]
        public sealed class Path
        {
            [Tooltip("Points along it (x, z), in order.")] public Vector2[] points = new Vector2[0];
            public float width = 26f;
            [Tooltip("Stepping stones along it (else only the worn ground).")] public bool stones = true;
        }

        [Tooltip("The house's outside zone (a scene path): the grounds and the garden's gameplay pieces live under it.")] public string outsideRoot = "Environment/Zones/R0_Outside";

        [Header("Plot")]
        [Tooltip("The fenced plot: two opposite corners (x, z). The house stands inside it.")] public Vector2 plotMin = new Vector2(-344f, -1246f);
        public Vector2 plotMax = new Vector2(1186f, 709f);
        [Tooltip("Terrain past the fence: berms, then hills, before the mountain backdrop.")] public float margin = 220f;
        [Tooltip("Flat lawn kept round the house's walls.")] public float houseClearance = 10f;

        [Header("Gate and play")]
        [Tooltip("The gate in the fence: its middle (on the fence line). The Goal stands just outside it.")] public Vector2 gate = new Vector2(1186f, 288f);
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

        [Header("Greenery")]
        [Tooltip("Trees round the outside of the fence: one every this many units of fence.")] public float treeSpacing = 160f;
        [Tooltip("Bushes inside the fence: one every this many units of fence.")] public float bushSpacing = 70f;
        [Tooltip("Grass tufts and flower patches per 100 x 100 units of open lawn.")] public float grassPer100 = 1.4f, flowersPer100 = 0.35f;
        public int seed = 280;
    }
}
