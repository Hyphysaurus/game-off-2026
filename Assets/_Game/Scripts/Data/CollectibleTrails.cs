using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0293: where the breadcrumb coins go, as trails between landmarks. Each trail is a list of waypoints: a waypoint is
    /// either an object in the scene by its path ("Environment/Zones/R3_Playroom/CoreA_Grow", or a bare name looked for
    /// everywhere) or a spot written as "x,y,z". Coins go evenly between each waypoint and the next (Per Segment each);
    /// Shift Jam > Collectibles > Land Coins drops each one straight down onto whatever is under it and lifts it Lift
    /// above. Edit here and land again: the coins are made again from nothing each time, nothing in code changes.
    /// A coin's save name is "coin:trail name:its number along the trail", so renaming a trail, or changing its waypoints
    /// or Per Segment, makes its coins new (not collected) on every save slot.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Collectible Trails", fileName = "CollectibleTrails")]
    public sealed class CollectibleTrails : ScriptableObject
    {
        /// <summary>Where Land Coins keeps the asset (not in Resources: only the builder reads it).</summary>
        public const string AssetPath = "Assets/_Game/Data/CollectibleTrails.asset";
        /// <summary>The scene path the zones hang under; a trail's Zone is one of its children.</summary>
        public const string ZonesRoot = "Environment/Zones";

        /// <summary>One line of coins.</summary>
        [Serializable]
        public sealed class Trail
        {
            [Tooltip("Its name: part of each coin's save name, so keep it once players have collected it. Letters, numbers and _ only.")]
            public string name = "trail";
            [Tooltip("The zone its coins hang under (a child of Environment/Zones): R1_Bedroom, R2_FlatzoneHallway, R3_Playroom, Downstairs or R0_Outside.")]
            public string zone = "R0_Outside";
            [Tooltip("The landmarks it runs through, in order: an object's path in the scene, or a spot written \"x,y,z\".")]
            public string[] waypoints = Array.Empty<string>();
            [Min(1), Tooltip("Coins from each waypoint to the next (the first one sits on the waypoint). The last waypoint gets one too, unless the trail is a loop.")]
            public int perSegment = 6;
            [Min(0f), Tooltip("How high the middle of each coin floats over the ground under it, world units.")]
            public float lift = 1.2f;
            [Min(0.05f), Tooltip("The coin's size, world units (its widest side). Toy trails about 1.5, kid and garden trails about 12.")]
            public float size = 1.5f;
            [Tooltip("Ticked: the trail runs on from its last waypoint back to its first (a ring).")]
            public bool loop;
        }

        [Tooltip("Every trail of coins. Land Coins places them all.")]
        public Trail[] trails = Array.Empty<Trail>();
    }
}
