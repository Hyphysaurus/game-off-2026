using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The garden's kit and ground (D-0275, D-0280): what each kind of piece is (prefab lists, target sizes), the ground's
    /// look (its layers, its lawn bumps, the berms and hills past the fence) and the yard terrain it is laid on. WHERE
    /// things go is GroundsLayout. Prefab lists start filled by the grounds maker from the SICS packs on disk (Toon Fantasy
    /// Nature, Toon Suburban Pack, Toon Nature Assets, ithappy) when empty; swap any list and run Shift Jam > House > Land
    /// Grounds (D-0280). Sizes are target HEIGHTS in world units (about 50 a metre): each piece is scaled to its height
    /// whatever the pack's own units.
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
        [Tooltip("Height of the berm just past the fence, and of the hills past it.")] public float bermHeight = 35f, hillHeight = 140f;
        [Tooltip("Gentle lawn bumps (kept flat round the house, the features, the paths and the fence).")] public float lawnBumps = 0.8f;
        [Tooltip("Height over the lawn the yard terrain settles to at its outer edge, where the mountain backdrop takes over.")] public float edgeLift = 20f;
        [Tooltip("Heightmap samples a side (power of two plus one).")] public int heightmapResolution = 1025;
        [Tooltip("Size in world units of one repeat of the ground textures.")] public float textureTile = 90f;
        [Tooltip("0 grass, 1 grass variation, 2 path dirt, 3 pond bank earth, 4 playground sand, 5 flower bed soil. Copies of the packs' layers (made on the first run).")] public TerrainLayer[] layers = new TerrainLayer[0];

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
        [Tooltip("The garden shed (about 2.5 m).")] public Piece shed = new Piece { height = new Vector2(125f, 125f) };
        [Tooltip("The playground's swing set.")] public Piece swing = new Piece { height = new Vector2(110f, 110f) };
        [Tooltip("The playground's trampoline: its WIDTH in world units (a trampoline is wide and low).")] public Piece trampoline = new Piece { height = new Vector2(140f, 140f) };
        [Tooltip("The flower beds' flowers: names alike but for the last letter are one kind in its colours. The first kind stands in front, Height X tall, the last at the back, Height Y tall.")] public Piece bedFlowers = new Piece { height = new Vector2(13f, 25f) };
        [Tooltip("The bushes along the back of each flower bed.")] public Piece bedBushes = new Piece { height = new Vector2(30f, 45f) };
        [Tooltip("Tools by the shed.")] public Piece wheelbarrow = new Piece { height = new Vector2(32f, 32f) };
        public Piece shovel = new Piece { height = new Vector2(52f, 52f) };

        [Header("Porch (D-0281)")]
        [Tooltip("A porch's posts, stood from its deck to its roof, Porch Post Width thick (Height is not used).")] public Piece porchPost = new Piece();
        [Min(1f)] public float porchPostWidth = 11f;
        [Tooltip("A balcony's rails, stretched along its sides between their ends and openings (Height is not used).")] public Piece porchRail = new Piece();
        [Min(1f)] public float porchRailHeight = 45f;
        [Tooltip("A bench against a porch's back.")] public Piece porchBench = new Piece { height = new Vector2(48f, 48f) };
        [Tooltip("The lantern over each of the garden's cores (D-0564).")] public Piece lamp = new Piece { height = new Vector2(19f, 19f) };
        [Tooltip("The flat stone each of those cores stands on (scaled by width).")] public Piece slab = new Piece();
        [Tooltip("By the garden's gate.")] public Piece mailbox = new Piece { height = new Vector2(46f, 46f) };
        [Tooltip("Flower pots by a porch's front corners.")] public Piece porchPot = new Piece { height = new Vector2(30f, 38f) };
        [Tooltip("A pot's width across (its widest side), which sizes it instead of Height: the pack's flower pots are low square planters (1.8 wide, 0.76 high), so sized by height they came out ~85 across and stood into the posts (30 Nov). 0: by Height.")] [Min(0f)] public float porchPotWidth = 40f;
        [Tooltip("Gap kept between a pot's widest point and the posts (and the porch's open edges): each pot is measured once placed and moved in by its own size plus this.")] [Min(0f)] public float porchPotClearance = 4f;
        [Tooltip("Plain colours (URP Lit, made once in Art/Garden/Materials): a deck's boards, a porch ceiling's pale blue, the fascia's white.")] public Color porchDeck = new Color(0.6f, 0.43f, 0.29f), porchCeiling = new Color(0.74f, 0.87f, 0.9f), porchFascia = new Color(0.95f, 0.94f, 0.9f);

        [Header("Look")]
        [Tooltip("The pond's water (D-0283): Art/Garden/Materials/Garden_Pond_Water, a copy of Stylized Water 3's Clear with its lengths and speeds scaled to 50 units a metre (tilings / 50, normal and foam speeds x 50) and a teal tint over the pond's 10 of depth. Tune it on the material. Empty: the plain lit Garden_Pond material.")] public Material pondWater;
        [Tooltip("Picnic blanket colour (a flat cloth beside the picnic row).")] public Color blanket = new Color(0.82f, 0.22f, 0.2f);
        public Color rope = new Color(0.92f, 0.9f, 0.84f);
        [Tooltip("The laundry on a line: one colour a piece, in turn.")] public Color[] laundry = { new Color(0.97f, 0.96f, 0.92f), new Color(0.55f, 0.75f, 0.95f), new Color(0.98f, 0.82f, 0.35f), new Color(0.95f, 0.6f, 0.68f), new Color(0.6f, 0.85f, 0.7f) };
        [Tooltip("Laundry width and drop ranges in world units (a towel is about 25 wide).")] public Vector2 laundryWidth = new Vector2(16f, 26f), laundryDrop = new Vector2(20f, 32f);
        [Tooltip("The pack's grass draws white in a plain Lit copy (its colour lives in its shader): this tints the grass copies.")] public Color grassTint = new Color(0.27f, 0.42f, 0.16f);
        [Tooltip("Smoothness of the URP Lit copies of the pack materials.")] public float swapSmoothness = 0.15f;
    }
}
