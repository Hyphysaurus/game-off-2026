using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The mountains round the house and garden (D-0277): one wide, low-detail terrain under everything, made by Shift Jam >
    /// House > Land Mountain Backdrop (D-0277). Flat under the house and hidden under the yard's own terrain; past the yard
    /// it carries on from the yard terrain's edge heights (no seam), settles to a low rolling plain, then rises into ridged
    /// peaks. Distances are from the play area (the house and the yard terrain together), so a bigger yard pushes the
    /// mountains out with it: change the yard, run the yard maker, then this one. World units: about 50 a metre.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Backdrop Settings", fileName = "BackdropSettings")]
    public sealed class BackdropSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/_Game/Data/Garden/BackdropSettings.asset";

        [Header("Ground")]
        [Tooltip("The backdrop's own terrain data (made on the first run). The maker finds the backdrop terrain by it.")] public TerrainData ground;
        [Tooltip("Width and depth of the whole backdrop, centred on the play area. Past the camera's view distance it is never seen.")] public float size = 9000f;
        [Tooltip("Heightmap samples a side (power of two plus one). 513 over 9000 units is a sample every 17.5.")] public int heightmapResolution = 513;
        [Tooltip("Under the house and the yard terrain the backdrop sits this far below the lawn, out of sight.")] public float hiddenDepth = 25f;
        [Tooltip("Width over which the yard terrain's edge heights settle into the plain.")] public float blendWidth = 220f;
        [Tooltip("The plain's gentle rise and fall, in world units, and how wide its swells are.")] public float plainBumps = 45f, plainScale = 1100f;

        [Header("Foothills")]
        [Tooltip("Low ridges out on the plain, between the garden and the mountains: their heights over the lawn.")] public Vector2 foothillHeight = new Vector2(60f, 240f);
        [Tooltip("Where the foothills begin past the play area, how far they take to rise, and how wide a ridge is.")] public float foothillStart = 350f, foothillRise = 800f, foothillScale = 700f;

        [Header("Mountains")]
        [Tooltip("Distance from the play area where the mountains begin to rise, and how far they take to reach full height.")] public float mountainStart = 1200f, mountainRise = 2200f;
        [Tooltip("How much nearer or further the mountains' foot comes round the ring (no even crater wall), and how many big swells it has.")] public float startVariation = 500f, ringSwells = 1.6f;
        [Tooltip("How much the peaks' height changes round the ring: 0 even, 1 from passes to the highest peaks.")] [Range(0f, 1f)] public float sectorVariation = 0.6f;
        [Tooltip("Peak heights above the lawn: the lowest and the highest.")] public Vector2 peakHeight = new Vector2(700f, 1700f);
        [Tooltip("How wide a ridge is (bigger: broader mountains) and how sharp the ridges are (1 soft, 3 sharp).")] public float ridgeScale = 1600f, ridgeSharpness = 2f;
        public int seed = 277;

        [Header("Look")]
        [Tooltip("0 grass, 1 earth, 2 stone. Copies of the packs' layers at Texture Tile (the packs' own untouched); empty: made on the first run.")] public TerrainLayer[] layers = new TerrainLayer[0];
        [Tooltip("Size in world units of one repeat of the ground textures (large: it is seen from far).")] public float textureTile = 320f;
        [Tooltip("Above this height over the lawn the ground turns to stone; and slopes steeper than this (degrees) are stone too.")] public float stoneAbove = 650f, stoneSlope = 34f;
        [Tooltip("Slopes steeper than this (degrees) are bare earth.")] public float earthSlope = 18f;
        [Tooltip("The terrain material. Empty: the yard terrain's.")] public Material material;
    }
}
