using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What a driven vehicle tells the chase camera (D-0036): how fast it is going, its top speed, and whether it is on the
    /// ground. The camera follows the way the car travels at speed, widens a little with speed, and turns slower in the air.
    /// A vehicle without it is still followed (its speed is measured from how it moves).
    /// </summary>
    public interface IChaseTarget
    {
        /// <summary>World units per second.</summary>
        Vector3 ChaseVelocity { get; }
        /// <summary>World units per second at its current size.</summary>
        float ChaseTopSpeed { get; }
        bool ChaseGrounded { get; }
    }

    /// <summary>D-0588: a vehicle that says itself how big it is for the chase camera, where what is drawn of it says too much (a dragon's wings).</summary>
    public interface IChaseFrame
    {
        /// <summary>The middle, in its own space; its length and height in world units.</summary>
        Vector3 ChaseCentre { get; }
        float ChaseLength { get; }
        float ChaseHeight { get; }
    }

    /// <summary>
    /// A vehicle that can hold on to the road it is on (a loop, a spiral, a banked bend: StickyTrack) says so here. While
    /// it holds, the chase camera rides in the road's own frame, behind the car and rolling with it, so a loop is seen
    /// from behind all the way round. A vehicle without this is always filmed the right way up.
    /// </summary>
    public interface IChaseHold
    {
        /// <summary>The vehicle stands on, or hangs just off, road it holds on to.</summary>
        bool ChaseHolds { get; }
    }
}
