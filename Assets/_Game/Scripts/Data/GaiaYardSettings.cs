using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Gaia backyard (D-0275): the garden behind the house on the Gaia terrain, with a small pond, a picnic area and a
    /// clothesline area. Every number and prefab the maker uses lives here (Shift Jam > House > Land Gaia Backyard makes
    /// it again from nothing on each run). World units: the house is about 50 a metre, the toy stands about 2, the kid 63.
    /// Prefab lists start filled by the maker from the SICS packs on disk (Toon Fantasy Nature, Toon Suburban Pack, Toon
    /// Adventure Island cloths) when empty; swap any list and run the maker again. Sizes are target HEIGHTS in world units:
    /// each piece is scaled to its height whatever the pack's own units.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Gaia Yard Settings", fileName = "GaiaYardSettings")]
    public sealed class GaiaYardSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/_Game/Resources/GaiaYardSettings.asset";

        [Serializable]
        public sealed class Piece
        {
            [Tooltip("Picked from at random (seeded: a second run places the same).")] public GameObject[] prefabs = new GameObject[0];
            [Tooltip("Target height range in world units.")] public Vector2 height = new Vector2(40f, 40f);
        }

        [Header("Ground")]
        [Tooltip("The yard's own terrain data (recorded by the maker): the yard terrain is the one wearing it (D-0277). The mountain backdrop reads its edges.")] public TerrainData ground;
        [Tooltip("The lawn's height: the living-room floor meets it at the house's back wall (D-0274).")] public float groundY = -160.3f;
        [Tooltip("The yard inside the fence: x from..to, z from (the house's back wall)..to (the back fence).")] public Vector2 yardX = new Vector2(280f, 680f);
        public Vector2 yardZ = new Vector2(60f, 560f);
        [Tooltip("Terrain past the fence on the sides and back (berms, then hills).")] public float margin = 200f;
        [Tooltip("Height of the berm just past the fence, and of the far hills.")] public float bermHeight = 35f, hillHeight = 140f;
        [Tooltip("Gentle lawn bumps inside the yard (kept flat round the areas and the paths).")] public float lawnBumps = 0.8f;
        [Tooltip("Heightmap samples a side (power of two plus one).")] public int heightmapResolution = 513;
        [Tooltip("Size in world units of one repeat of the ground textures.")] public float textureTile = 90f;
        public TerrainLayer[] layers = new TerrainLayer[0];   // 0 grass, 1 grass variation, 2 path dirt, 3 pond bank earth

        [Header("Areas (x, z centres)")]
        public Vector2 landing = new Vector2(480f, 160f);
        public Vector2 pond = new Vector2(365f, 330f);
        [Tooltip("Water radius; the bowl is dug a little wider.")] public float pondRadius = 50f;
        public float pondDepth = 12f;
        public Vector2 picnic = new Vector2(590f, 240f);
        [Tooltip("The two clothesline poles.")] public Vector2 clothesFrom = new Vector2(520f, 455f), clothesTo = new Vector2(650f, 455f);
        [Tooltip("Width of the open gate in the back fence; the Goal stands just past it.")] public float gateWidth = 70f;

        [Header("Pieces")]
        public Piece trees = new Piece { height = new Vector2(320f, 480f) };
        public Piece bushes = new Piece { height = new Vector2(35f, 55f) };
        public Piece grass = new Piece { height = new Vector2(8f, 14f) };
        public Piece flowers = new Piece { height = new Vector2(10f, 16f) };
        public Piece reeds = new Piece { height = new Vector2(30f, 50f) };
        public Piece lilies = new Piece { height = new Vector2(1.5f, 3f) };
        public Piece rocks = new Piece { height = new Vector2(5f, 9f) };
        public Piece pondLog = new Piece { height = new Vector2(14f, 14f) };
        public Piece fence = new Piece { height = new Vector2(60f, 60f) };
        public Piece fencePost = new Piece { height = new Vector2(66f, 66f) };
        public Piece stones = new Piece { height = new Vector2(1.5f, 1.5f) };
        public Piece picnicTable = new Piece { height = new Vector2(38f, 38f) };
        public Piece umbrella = new Piece { height = new Vector2(115f, 115f) };
        public Piece bench = new Piece { height = new Vector2(24f, 24f) };
        public Piece grill = new Piece { height = new Vector2(48f, 48f) };
        public Piece clothesPole = new Piece { height = new Vector2(95f, 95f) };

        [Header("Counts and look")]
        public int treeCount = 16, bushCount = 26, grassCount = 220, flowerCount = 60, reedCount = 18, lilyCount = 9, rockCount = 12;
        public int seed = 275;
        [Tooltip("Picnic blanket colour (a flat cloth beside the table).")] public Color blanket = new Color(0.82f, 0.22f, 0.2f);
        public Color rope = new Color(0.92f, 0.9f, 0.84f);
        [Tooltip("The laundry on the line: one colour a piece, hung in this order.")] public Color[] laundry = { new Color(0.97f, 0.96f, 0.92f), new Color(0.55f, 0.75f, 0.95f), new Color(0.98f, 0.82f, 0.35f), new Color(0.95f, 0.6f, 0.68f), new Color(0.6f, 0.85f, 0.7f) };
        [Tooltip("Laundry width and drop ranges in world units (a towel is about 25 wide).")] public Vector2 laundryWidth = new Vector2(16f, 26f), laundryDrop = new Vector2(20f, 32f);
        [Tooltip("The pack's grass draws white in a plain Lit copy (its colour lives in its shader): this tints the grass copies.")] public Color grassTint = new Color(0.48f, 0.7f, 0.32f);
        [Tooltip("Smoothness of the URP Lit copies of the pack materials.")] public float swapSmoothness = 0.15f;
    }
}
