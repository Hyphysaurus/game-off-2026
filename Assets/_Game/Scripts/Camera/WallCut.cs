using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// See-through walls (D-0634): the sums for a camera that keeps its distance when a wall is behind the player, instead of being pushed into his
    /// back. It stands in or past the wall and draws nothing nearer than a plane just behind the body (the near clip plane), so no wall needs a
    /// material of its own for it. The plane also cuts the floor at the bottom of the picture once it is far from the camera, so the camera comes in as
    /// far as it must for the whole floor to stay in view. Lengths are world units, angles degrees.
    /// </summary>
    internal static class WallCut
    {
        /// <summary>How far behind the pivot the plane has to stay to leave the body whole: more from above, where the feet and the head lie at different depths.</summary>
        internal static float BodyRoom(float pitch, float deep, float tall) { float a = Mathf.Abs(pitch) * Mathf.Deg2Rad; return deep * Mathf.Cos(a) + tall * Mathf.Sin(a); }

        /// <summary>The camera's distance with the plane <paramref name="plane"/> behind the pivot: as wanted, or less where the floor would be cut.
        /// <paramref name="up"/>: the pivot over the floor; <paramref name="half"/>: half the view's height in degrees.</summary>
        internal static float Distance(float wanted, float plane, float up, float pitch, float half)
        {
            float p = pitch * Mathf.Deg2Rad, h = half * Mathf.Deg2Rad, low = Mathf.Sin(p + h);
            if (low <= 0.05f) return wanted;                     // no floor in the picture
            float k = Mathf.Cos(h) / low, left = 1f - k * Mathf.Sin(p);   // the lowest line of the picture meets the floor k * (camera's height) deep
            return left <= 0.01f ? wanted : Mathf.Min(wanted, (k * up + plane) / left);
        }

        /// <summary>1 = walls are seen through, 0 = they stop the camera as ever: looking up, the camera would go under the floor.</summary>
        internal static float Share(float pitch) => Mathf.InverseLerp(-2f, 6f, pitch);
    }
}
