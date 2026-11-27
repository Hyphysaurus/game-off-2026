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

        [Header("The run")]
        [Tooltip("Saved per slot once the run up is done: the top car unlocks.")] public string climbedKey = "stairway:climbed";
        [Tooltip("The road's middle across the stairs (z). The stairs run z 6 to 59.5; the banister is at 7.")] public float stairLaneZ = 30f;
        [Tooltip("Height the toy track clears the stairs' front edges by, so no step pokes through it.")] public float stairClear = 1.5f;
        [Tooltip("Steepest climb in the tunnel, degrees (the stairs set their own: about 32).")] [Range(5f, 32f)] public float tunnelClimb = 25f;
        [Tooltip("The car pieces: by the couch, and at the top.")] public string bottomCar = "CyberCar14", topCar = "CyberCar09";
        [Tooltip("Monster size, as the bedroom cave's (MonsterSettings > Cave Scale).")] public float monsterScale = 1.8f;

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
