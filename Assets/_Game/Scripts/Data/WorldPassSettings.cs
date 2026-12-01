using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The world pass (D-0307..D-0312): every number the World Pass lander places things by, and the few the placed things
    /// read while the game runs (the pickups' glint, the hallway's way-back star). Lives at Resources/WorldPassSettings;
    /// without the asset the defaults below are used. Edit here, then run Shift Jam > World Pass > Land (D-0307..D-0312)
    /// again: the lander takes its own last run away and places everything anew; nothing in code changes.
    /// Spots are first guesses in world units (the house is about 50 units a metre: the toy is 1.8 tall, the kid 63). The
    /// lander drops each one onto the ground under it and, when that spot is blocked, looks round it for a clear one.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/World Pass Settings", fileName = "WorldPassSettings")]
    public sealed class WorldPassSettings : ScriptableObject
    {
        public const string ResourcePath = "WorldPassSettings";

        /// <summary>A thing to stand somewhere along the route: a weapon stand, an ammo box or a supply crate.</summary>
        [Serializable]
        public sealed class Spot
        {
            [Tooltip("Its name in the scene and in the report.")] public string label = "";
            [Tooltip("The piece, by its file name under Prefabs/Pieces/Weapons (DartRiflePickup, AmmoBox, SupplyCrate...).")] public string piece = "";
            [Tooltip("Where it should stand (world units). The lander drops it onto the ground under this point.")] public Vector3 at;
            [Min(0f), Tooltip("How far round the spot the lander may look for clear ground when the spot itself is blocked.")] public float search = 6f;
            [Min(0.01f), Tooltip("Its size: 1 for the toy's route, about 12 to 16 where only the kid goes.")] public float scale = 1f;
            [Tooltip("The way it faces (degrees round the up axis).")] public float facing;
            [Tooltip("Ticked: a kid-size spot (the clear space and the light are measured at the kid's size).")] public bool kid;
            [Tooltip("Why it is here (only for the report and for him).")] public string why = "";
        }

        /// <summary>A shift core to add where he ran out of charge.</summary>
        [Serializable]
        public sealed class CoreSpot
        {
            [Tooltip("Its object name; also its place name on ObjectiveSet > Core Places.")] public string name = "";
            [Tooltip("Where it should stand (world units, the floor under it is found).")] public Vector3 at;
            [Min(0f)] public float search = 30f;
            [Min(0f), Tooltip("Clear space it needs over the floor so a kid can grow beside it (the kid is 63 tall).")] public float headroom = 75f;
            [Tooltip("The words after 'No charge. The nearest core is ...'. Placeholder wording: his to rewrite.")] public string where = "";
        }

        [Header("D-0307 Weapons, ammo and cores along the route")]
        [Tooltip("Off: the lander takes its last weapons, ammo and cores away and places none.")]
        public bool placeRoute = true;
        public Spot[] weapons = DefaultWeapons();
        public Spot[] ammo = DefaultAmmo();
        [Tooltip("The scene core every new core is copied from (its look, glow and sound), by object name.")]
        public string coreSource = "Core_Landing";
        public CoreSpot[] cores = DefaultCores();
        [Tooltip("The pedestal under each weapon stand: its colour (it glows faintly) and its size against the stand.")]
        public Color pedestalColour = new Color(0.32f, 0.85f, 1f);
        [Min(0f)] public float pedestalRadius = 0.9f;
        [Min(0f)] public float pedestalHeight = 0.12f;
        [Tooltip("The glint light over each weapon stand (times the stand's size for its reach).")]
        public Color glintColour = new Color(1f, 0.86f, 0.45f);
        [Min(0f)] public float glintIntensity = 2.2f;
        [Min(0f)] public float glintRange = 7f;
        [Min(0.1f), Tooltip("Seconds for one breath of the glint.")] public float glintSeconds = 1.8f;
        [Range(0f, 1f), Tooltip("How far the glint dims between breaths (0 = steady).")] public float glintDepth = 0.6f;

        [Header("D-0308 The hallway's way-back star")]
        public bool hallStar = true;
        [Tooltip("Saved per slot as star:<id>; the lander adds it to ObjectiveSet > Gold stars when it is missing.")] public string starId = "hall-wayback";
        [Tooltip("Its title on the star card. Placeholder wording: his to rewrite.")] public string starTitle = "The long way back";
        [Tooltip("Its chart row (a Zones Room word).")] public string starRoom = "Hallway";
        [Tooltip("The chart zone that must have been visited first (the living room).")] public string unlockZone = "downstairs";
        [Tooltip("Where the star floats: the west end of the hallway's middle, just short of the sprint gap.")] public Vector3 starAt = new Vector3(81f, 0f, -150f);
        [Min(0f)] public float starLift = 1.6f;
        [Min(0.1f)] public float starSize = 1.8f;
        [Tooltip("Where the guiding lights start (the tall end, where the Stairway Run comes out).")] public Vector3 trailFrom = new Vector3(234f, 0f, -146f);
        [Min(0)] public int trailLights = 22;
        public Color trailColour = new Color(1f, 0.85f, 0.35f);
        public Color starGlow = new Color(1f, 0.8f, 0.3f);

        [Header("D-0309 Ground fog in the dark")]
        [Tooltip("Off: the lander takes its fog patches away (the runtime switch is GroundFogSettings > On).")]
        public bool placeFog = true;

        [Header("D-0310 The Bedside Book Run")]
        public bool bedside = true;
        [Tooltip("The ruler bridge's look: its thickness as a share of what the run's prefab gave it (3.33 times a ruler: its dark edge filled the view).")]
        [Range(0.1f, 1f)] public float rulerThickness = 0.3f;
        [Tooltip("The moving book: the two ends it shuttles between, along the run (world x), its height and its seconds for one way.")]
        public Vector2 shuttleX = new Vector2(22f, 30f);
        public float shuttleY = 1.6f;
        [Min(0.5f)] public float shuttleSeconds = 2.4f;
        [Tooltip("Pins on the floor under the shuttle (world x).")] public float[] pinsX = { 24f, 27f };
        [Tooltip("The secret: a bounce pad's spot (world x) and the ledge it throws you to (world x, height).")] public float secretPadX = 38f;
        public Vector2 secretLedge = new Vector2(34.5f, 6.5f);
        [Min(0f), Tooltip("How high the pad throws, in the toy's own units (1 = half its height).")] public float secretPadHeight = 10f;

        [Header("D-0311 The Stairway Run")]
        public bool stairway = true;
        [Tooltip("Invisible fairings over the seams where the road dips (each a thin slab from this far before the seam to this far after).")]
        public bool smoothSeams = true;
        [Min(0.5f)] public float fairReach = 5f;
        [Min(0f), Tooltip("Seams whose dip is under this are left alone.")] public float fairMinDip = 0.03f;
        [Header("Crests (D-0389): where a climb levels out and the car hops")]
        [Tooltip("An invisible smooth ribbon is laid over each run of crests (Shift Jam > Polish > Land Post-Jam Patch).")] public bool smoothCrests = true;
        [Min(1f), Tooltip("How far the road's line is averaged to round a crest, world units: longer = rounder and a little higher.")] public float crestWindow = 9f;
        [Min(1f), Tooltip("How far before and after a run of crests the ribbon rises from the road and settles back onto it.")] public float crestRunIn = 10f;
        [Min(0.1f), Tooltip("World units between the ribbon's cross lines.")] public float crestStep = 0.5f;
        [Min(0f), Tooltip("How far the ribbon clears the road's own crest.")] public float crestMargin = 0.03f;
        [Tooltip("A boost arrow every this far along the tunnel's long straights.")] [Min(20f)] public float tunnelBoostEvery = 120f;
        [Tooltip("A pair of light strips on the tunnel's walls every this far.")] [Min(4f)] public float stripEvery = 10f;
        public Color[] stripColours = { new Color(1f, 0.45f, 0.75f), new Color(0.35f, 0.9f, 1f), new Color(1f, 0.85f, 0.35f) };
        [Min(0f)] public float stripGlow = 2.5f;
        [Tooltip("Window panels: every this many strips one wall panel glows like a lit window.")] [Min(1)] public int windowEvery = 6;
        [Tooltip("Gentle hops on the tunnel's straights: how many, their rise and their length.")] [Min(0)] public int hops = 2;
        [Min(0f)] public float hopRise = 0.6f;
        [Min(1f)] public float hopLength = 9f;

        [Header("D-0312 The window burst")]
        [Tooltip("Where the clean copy of the window burst is kept.")] public string burstCopyPath = "Assets/_Game/Prefabs/FX/WindowBurst_EnergyNovaYellow.prefab";

        private static WorldPassSettings _loaded;

        /// <summary>The asset, or a copy with the defaults when there is none.</summary>
        public static WorldPassSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<WorldPassSettings>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<WorldPassSettings>();
            return _loaded;
        }

        public static Spot[] DefaultWeapons() => new[]
        {
            new Spot { label = "Hall_DartRifle", piece = "DartRiflePickup", at = new Vector3(124f, 0f, -150f), scale = 1.4f, facing = 90f,
                why = "the hallway's flat zone, before the soldier behind his cover (x 142): a longer reach for the first fight that shoots back" },
            new Spot { label = "Living_DartShotgun", piece = "DartShotgunPickup", at = new Vector3(246f, -160f, -206f), scale = 1.4f, facing = 90f,
                why = "beside the landing cushion, the first thing seen after the glide down: the couch slimes and the Tan Splinter are close work" },
            new Spot { label = "Stairway_DartSMG", piece = "DartSMGPickup", at = new Vector3(178f, -160f, -96f), scale = 1.4f, facing = 0f,
                why = "beside the car at the Stairway Run's start: monsters wait on the road and in the tunnel on the way back up" },
            new Spot { label = "Playroom_FoamFinger", piece = "FoamFingerPickup", at = new Vector3(522f, 0f, -78f), scale = 14f, facing = 200f, kid = true,
                why = "kid-size, by the army fort's sandbags where the kid grows (core A): a big melee for the fort's soldiers" },
            new Spot { label = "Sill_DartSniper", piece = "DartSniperPickup", at = new Vector3(472f, 46f, 16.5f), search = 4f, scale = 1.4f, facing = 0f,
                why = "on the playroom sill, over the garden: the long view down to the trampoline and the balcony" },
            new Spot { label = "Garden_ToyKnife", piece = "ToyKnifePickup", at = new Vector3(492f, -160f, 150f), search = 10f, scale = 1.4f, facing = 180f,
                why = "by the garden landing: a quick melee for the walk to the trampoline" },
        };

        public static Spot[] DefaultAmmo() => new[]
        {
            new Spot { label = "Tall_AmmoBox", piece = "AmmoBox", at = new Vector3(246f, 0f, -160f), why = "the hallway's tall end, where the Stairway Run comes out" },
            new Spot { label = "Stairway_SupplyCrate", piece = "SupplyCrate", at = new Vector3(204f, -160f, -112f), search = 10f, why = "the Stairway Run's start: fills every reserve and the grenades before the ride" },
            new Spot { label = "Playroom_AmmoBox", piece = "AmmoBox", at = new Vector3(312f, 0f, -132f), why = "by the playroom's save point, where the toy comes in" },
            new Spot { label = "Garden_AmmoBox", piece = "AmmoBox", at = new Vector3(470f, -160f, 150f), search = 10f, why = "the garden landing" },
        };

        public static CoreSpot[] DefaultCores() => new[]
        {
            new CoreSpot { name = "CoreW_ToyDoor", at = new Vector3(-36f, 0f, -98f), where = "by the little door",
                headroom = 75f },
            new CoreSpot { name = "CoreW_LivingRoom", at = new Vector3(300f, -160f, -150f), search = 40f, where = "in the middle of the living room",
                headroom = 75f },
        };
    }
}
