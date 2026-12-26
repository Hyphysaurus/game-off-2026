using UnityEngine;

namespace ShiftJam
{
    /// <summary>Whoever has feet for a <see cref="FootPlant"/> to put on the ground (D-0614): it says when the body stands on them.</summary>
    public interface IFooted
    {
        /// <summary>True while the body is on its feet: not in the air, on a rope, in a seat, in the water or on the floor.</summary>
        bool OnItsFeet { get; }
        /// <summary>How fast it goes over the ground, in its own units a second.</summary>
        float Pace { get; }
        /// <summary>World length of one of its own units (1 for the toy).</summary>
        float Size { get; }
        /// <summary>What is part of it: its own colliders are no ground.</summary>
        Transform Root { get; }
    }
}
