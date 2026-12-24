using UnityEngine;

namespace ShiftJam
{
    /// <summary>Something the body hangs from by its hands: a rope (RopeRider) or the grappling hook's line (Grapple). RopeBody leans the
    /// body along it and swings its legs.</summary>
    public interface IHangs
    {
        bool isActiveAndEnabled { get; }
        bool Riding { get; }
        /// <summary>The speed, world units a second.</summary>
        Vector3 Velocity { get; }
        /// <summary>From where the line is tied to the hands (unit).</summary>
        Vector3 Line { get; }
        Vector3 HandPoint { get; }
        /// <summary>The stick's push, in the world (flat; length up to 1).</summary>
        Vector3 Push { get; }
        bool Climbing { get; }
        bool Sliding { get; }
    }
}
