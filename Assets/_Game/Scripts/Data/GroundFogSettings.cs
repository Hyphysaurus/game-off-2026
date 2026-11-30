using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Low ground fog in the house's dark places (D-0309, his "think Ocarina of Time": the soft, knee-high fog that lies
    /// in its dark corners). Each patch is a small particle system of big, soft, slow puffs (GroundFog), drawn with URP's
    /// own particle shader, its soft-particle fade (no hard line where a puff meets the floor or a wall) and its camera
    /// fade (no grey wall when the camera passes through one). It never touches the scene's own fog (the house and garden
    /// atmospheres, D-0278) and costs a few dozen transparent quads a patch.
    /// Lives at Resources/GroundFogSettings; without the asset the defaults below are used. The patches' places are on the
    /// list below, read by the World Pass lander (Shift Jam > World Pass > Land); the look is read by every patch as the
    /// game starts, so a change to the look needs no new landing.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ground Fog Settings", fileName = "GroundFogSettings")]
    public sealed class GroundFogSettings : ScriptableObject
    {
        public const string ResourcePath = "GroundFogSettings";

        /// <summary>One patch of fog: where, how big, how thick.</summary>
        [Serializable]
        public sealed class Patch
        {
            [Tooltip("Its name in the scene and the report.")] public string name = "";
            [Tooltip("Optional: an object in the scene whose dark box (DarkZone) or whose drawn size gives the patch's floor plan. Its path from the scene's top, or a bare name. Empty or not found: Centre and Size are used.")]
            public string anchor = "";
            [Range(0.1f, 1f), Tooltip("With an anchor: the share of its floor plan the fog covers (keeps it off the edges).")] public float anchorShare = 0.85f;
            [Tooltip("The patch's middle (world units) when no anchor is used. Its height is found by dropping onto the floor under it, unless Fixed Floor is ticked.")]
            public Vector3 centre;
            [Tooltip("The patch's floor plan (x, z) when no anchor is used.")] public Vector2 size = new Vector2(40f, 40f);
            [Tooltip("Ticked: the fog lies on Centre's height (over a drop, say), no floor is looked for.")] public bool fixedFloor;
            [Min(0.1f), Tooltip("How high the fog reaches over its floor (world units; the toy is 1.8 tall).")] public float height = 2.5f;
            [Min(0f), Tooltip("Thicker or thinner than the look's own amount (1 = as it is).")] public float density = 1f;
        }

        [Tooltip("OFF SWITCH: unticked, every patch switches itself off as the game starts.")]
        public bool on = true;

        [Header("The look")]
        [Tooltip("The fog's colour. A cool blue-grey reads as night air in the dark rooms without glowing.")]
        public Color colour = new Color(0.46f, 0.52f, 0.66f);
        [Range(0f, 1f), Tooltip("How see-through one puff is at its thickest. Several overlap, so keep it low.")] public float opacity = 0.16f;
        [Min(1f), Tooltip("Puffs for every 1000 square units of floor (times the patch's Density).")] public float puffsPer1000 = 5f;
        [Min(1), Tooltip("Never more puffs than this in one patch (the cost's cap).")] public int mostPuffs = 40;
        [Min(0.1f), Tooltip("A puff's width as a multiple of the patch's height.")] public float puffWidth = 3.2f;
        [Range(0.1f, 1f), Tooltip("A puff's height against its width (low and wide, so it lies on the floor).")] public float puffFlatness = 0.4f;
        [Min(1f), Tooltip("Seconds a puff lives (it fades in and out over its life).")] public float puffSeconds = 16f;
        [Min(0f), Tooltip("How fast the puffs drift, as a share of the patch's height a second.")] public float drift = 0.06f;
        [Min(0f), Tooltip("Soft edge where a puff meets a floor or a wall: the depth over which it fades (world units, times the patch's height).")] public float softEdge = 0.6f;
        [Min(0f), Tooltip("A puff closer to the camera than this (times the patch's height) is not drawn; it comes in fully at twice that. No grey wall in the face.")] public float cameraFade = 1.2f;

        [Header("Where (read by the World Pass lander)")]
        public Patch[] patches = DefaultPatches();

        private static GroundFogSettings _loaded;

        /// <summary>The asset, or a copy with the defaults when there is none.</summary>
        public static GroundFogSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<GroundFogSettings>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<GroundFogSettings>();
            return _loaded;
        }

        public static Patch[] DefaultPatches() => new[]
        {
            // the cave under the bed (D-0251's dark box), first: the monsters' home
            new Patch { name = "Under the bed", anchor = "UnderBedDark", height = 2.6f, density = 1.3f },
            // the hallway's dark stretch: fog lying in the drop under the pencil bridge, just below the beams
            new Patch { name = "Hallway dark stretch", centre = new Vector3(189f, -3.5f, -150f), size = new Vector2(34f, 18f), fixedFloor = true, height = 3.5f, density = 1.2f },
            // the Stairway Run's tunnel under the house: its three long legs (the road at y -26)
            new Patch { name = "Tunnel west leg", centre = new Vector3(270f, -26f, 100f), size = new Vector2(420f, 10f), height = 1.6f, density = 0.8f },
            new Patch { name = "Tunnel south leg", centre = new Vector3(20f, -26f, -25f), size = new Vector2(10f, 230f), height = 1.6f, density = 0.8f },
            new Patch { name = "Tunnel east leg", centre = new Vector3(85f, -26f, -180f), size = new Vector2(100f, 10f), height = 1.6f, density = 0.8f },
            // under the blanket fort (the Colour Corner's room)
            new Patch { name = "Under the blanket fort", centre = new Vector3(365f, -160f, -185f), size = new Vector2(40f, 40f), height = 3f },
            // under the furniture: the living room's couch and coffee table, the bedroom's bedside table
            new Patch { name = "Under the couch", anchor = "Couch_08", anchorShare = 0.8f, height = 3f, density = 0.9f },
            new Patch { name = "Under the coffee table", anchor = "Coffee_Table_03", anchorShare = 0.8f, height = 3f, density = 0.9f },
            new Patch { name = "Under the bedside table", anchor = "BedsideTable", anchorShare = 0.8f, height = 2.2f, density = 0.9f },
        };
    }
}
