using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Stairway Run (D-0265): his "diegetic mistake" made the route. Miss the hallway's sprint gap, glide down into the
    /// living room, drive a toy car up the stairs, through a mouse hole halfway up and a tunnel in the walls, out at the
    /// hallway's tall end; a second car parked up there stays locked until that run has been done once, then it is the
    /// ride back down. On Resources/StairwayRun (Land Stairway Run makes it when missing and never overwrites it; without
    /// it these defaults are used). The words are Claude's PLACEHOLDERS for him to rewrite.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Stairway Run", fileName = "StairwayRun")]
    public sealed class StairwaySettings : ScriptableObject
    {
        public const string ResourceName = "StairwayRun";

        [Header("Switches (the maker reads these; off = that part is not built, and a re-run takes it away)")]
        [Tooltip("Off = Land Stairway Run takes the whole run away and builds nothing.")] public bool on = true;
        [Tooltip("The cushion where the glide comes down, and a checkpoint on it.")] public bool landing = true;
        [Tooltip("Baby gates closing off the kitchen, the dining nook and the front-door hall.")] public bool blockers = true;
        [Tooltip("The toy track from the couch up the stairs, the landing, the mouse hole and the tunnel to the hallway.")] public bool track = true;
        [Tooltip("Boost arrows on the steep part of the stairs and the tunnel's climb.")] public bool boosts = true;
        [Tooltip("Repair hearts along the road (a car runs through one to mend).")] public bool repairs = true;
        [Tooltip("The car parked by the couch and the locked one at the top.")] public bool cars = true;
        [Tooltip("Monsters round the couch and on the road.")] public bool monsters = true;
        [Tooltip("Monsters in the hallway (R3) and its Flat Zone.")] public bool hallMonsters = true;
        [Tooltip("A Toggle shift core by the landing cushion (awake from the start, never spent), so a player who comes down at either size can shrink and drive.")] public bool landingCore = true;
        [Tooltip("An ammo box by the landing cushion (the AmmoBox piece, MazeAmmo's).")] public bool landingAmmo = true;
        [Tooltip("Glide boost rings on the way down from the hallway's sprint gap to the landing cushion.")] public bool glideRings = true;
        [Tooltip("Switch the Tan Splinter (Room/Course/Downstairs/TanSplinter, its squad and its prompts) off for now; a re-run puts it back on first, and builds it off again only while this is on.")] public bool tanSplinterOff = true;
        [Tooltip("Hallway dressing (anything under R3_SkirtingRun/Dressing, such as the wooden rocket) that stands in the road is switched off; a re-run puts it back first. Off = it is only reported.")] public bool hideHallDressingInRoad = true;

        [Header("The run")]
        [Tooltip("Saved per slot once the run up is done: the top car unlocks.")] public string climbedKey = "stairway:climbed";
        [Tooltip("The road's middle across the stairs (z). The stairs run z 6 to 59.5; the banister is at 7.")] public float stairLaneZ = 30f;
        [Tooltip("Height the toy track clears the stairs' front edges by, so no step pokes through it.")] public float stairClear = 1.5f;
        [Tooltip("Steepest climb in the tunnel, degrees (the stairs set their own: about 32).")] [Range(5f, 32f)] public float tunnelClimb = 25f;
        [Tooltip("The car pieces: by the couch, and at the top.")] public string bottomCar = "CyberCar14", topCar = "CyberCar09";
        [Tooltip("Monster size, as the bedroom cave's (MonsterSettings > Cave Scale).")] public float monsterScale = 1.8f;

        [Header("The top of the stairs (the road runs all the way up, D-0265)")]
        [Tooltip("Road height at the top (y). The stairs' top step is y -30 (the downstairs ceiling); the tunnel under the house runs at -26, so the road comes up level with it and needs no climb in the tunnel.")] public float topRoadY = -26f;
        [Tooltip("How far past the stairwell's east wall (into the gap under the floors) the road runs before it turns north.")] public float topRunPast = 6f;
        [Tooltip("Space round the road in the mouse hole, each side and over the tunnel's height.")] public float holeMargin = 2f;
        [Tooltip("Shortest flat road on the top before the wall; less is reported (the climb ends too near the hole).")] public float topMinFlat = 2f;
        [Tooltip("Repair hearts up the stairs, as shares of the steady climb (0 = its foot, 1 = its top).")] public float[] stairRepairs = { 0.2f, 0.55f, 0.9f };
        [Tooltip("Boost arrows up the stairs, as shares of the steady climb.")] public float[] stairBoosts = { 0.3f, 0.7f };
        [Tooltip("The checkpoint on the top step: its size.")] public Vector3 topCheckpointSize = new Vector3(8f, 4f, 12f);
        [Tooltip("The Beholder on the top step, off the road on its north side (z), kept within the top step's north part.")] public float topBeholderZ = 48f;

        [Header("Downstairs helpers (by the landing cushion at 232, -228)")]
        [Tooltip("Where the shift core stands (x, z; y is ignored: it sits Core Height over whatever is under it).")] public Vector3 coreSpot = new Vector3(212f, 0f, -222f);
        [Tooltip("The core's middle over the floor under it (CoreD_Window's on the sill: 2.5).")] public float coreHeight = 2.5f;
        [Tooltip("Where the ammo box stands (x, z; it sits on whatever is under it).")] public Vector3 ammoSpot = new Vector3(222f, 0f, -205f);
        [Tooltip("The ammo box's magazines for each blaster carried; 0 = fill every reserve to the top.")] [Min(0)] public int ammoMagazines = 1;
        [Tooltip("Seconds before the taken box comes back.")] [Min(0f)] public float ammoRespawnSeconds = 15f;
        [Tooltip("Clear space a helper wants round it; anything else solid there is reported.")] public float helperClear = 2f;
        [Tooltip("Glide boost rings, in the order they are flown through: on the straight line from under the sprint gap (71, -40, -150) to the cushion (232, -150, -228), at a quarter, a half and three quarters.")]
        public Vector3[] glideRingSpots = { new Vector3(111f, -67.5f, -169.5f), new Vector3(151.5f, -95f, -189f), new Vector3(192f, -122.5f, -208.5f) };
        [Tooltip("The rings' size (the piece is 2.5 across: 3 = 7.5, a target from the air).")] public float glideRingScale = 3f;

        [Header("Bends and obstacles (his 26 Nov: \"feel free to add some loops, bends, obstacles\"; the kit has no loop-the-loop piece)")]
        [Tooltip("S-bends on the floor leg from the couch (each a 45 degree corner one way and one back). More than fit is reported and none are made.")] [Min(0)] public int floorBends = 1;
        [Tooltip("Straight road from the track's start before the first S-bend (the bottom car and CP_TrackStart sit on it).")] public float bendsFrom = 22f;
        [Tooltip("Toy pieces on the tunnel's long run south, to steer round (not walls across).")] public bool obstacles = true;
        [Tooltip("Each obstacle: x = share along the run south (0 = its start, 1 = its end), y = how far off the road's middle, as a share of the road's half width (+ = the driver's right).")]
        public Vector2[] obstacleSpots = { new Vector2(0.2f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.8f, -0.5f) };
        [Tooltip("The Playroom pack pieces used, in turn (Book_09: one of the books the course's steps are made of).")] public string[] obstaclePieces = { "Book_09" };
        [Tooltip("Obstacle size.")] public float obstacleScale = 1f;

        [Header("Words (PLACEHOLDERS)")]
        [Tooltip("The prompt on the locked top car.")] public string lockedPrompt = "Not yet";
        [Tooltip("Said when the locked car is tried.")] public string lockedLine = "Locked. Drive up from the living room first.";
        [Tooltip("Said once, the first time the run up is done.")] public string climbedLine = "Made it up! The car up here is free now.";

        static StairwaySettings _loaded;

        public static StairwaySettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<StairwaySettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<StairwaySettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }
    }
}
