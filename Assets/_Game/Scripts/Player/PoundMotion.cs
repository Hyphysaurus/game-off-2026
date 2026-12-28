using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sums of the ground pound (D-0630), own units, nothing of Unity's scene in them: how the flip and the slam move, and what the fall weighs. A pound
    /// stops a fall and then goes faster than one, so its speed says nothing about the height; the fall rule gets the speed a plain fall would have had.</summary>
    public static class PoundMotion
    {
        /// <summary>The flip, <paramref name="t"/> seconds in: what is left of the speed over the ground runs out, and it rises <paramref name="rises"/> in all.</summary>
        public static Vector3 Flip(Vector3 flat, float t, float seconds, float carries, float rises)
        {
            float left = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, seconds)); return flat * (carries * left) + Vector3.up * (2f * rises / Mathf.Max(0.01f, seconds) * left);
        }

        /// <summary>The slam's speed down, so many seconds in.</summary>
        public static float Slam(float t, float from, float gathers, float fastest) => Mathf.Min(fastest, from + gathers * Mathf.Max(0f, t));

        /// <summary>The landing speed a plain fall would have had: it came down at <paramref name="was"/> where the pound began, and lands <paramref name="drop"/> below that.</summary>
        public static float Weighs(float was, float drop, float gravity) => Mathf.Sqrt(was * was + 2f * gravity * Mathf.Max(0f, drop));

        /// <summary>What a dive still owes the fall rule when it leaves <paramref name="drop"/> below where the pound began: with its own hop of <paramref name="up"/> it
        /// weighs the plain fall again, no more and no less.</summary>
        public static float Owes(float was, float drop, float up, float gravity) => Mathf.Sqrt(Mathf.Max(0f, was * was + 2f * gravity * (drop - up)));
    }
}
