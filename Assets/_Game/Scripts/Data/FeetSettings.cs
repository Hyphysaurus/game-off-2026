using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// How feet meet the ground (D-0614): each foot finds the floor under it and lies on it, the hips sink so the lower foot reaches, and a
    /// foot that stands stays where it is while the body turns above it, until it takes a small step after it. FootPlant does it, for the
    /// player and for the neighbours; edit the numbers on Resources/Feet. Lengths are in the body's own units (the toy is 1.8 tall), so
    /// they fit toy and life size alike.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Feet On The Ground", fileName = "Feet")]
    public sealed class FeetSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH: unticked, the feet do only what the animation does.")] public bool on = true;
        [Tooltip("The same, for the neighbours alone.")] public bool neighbours = true;

        [Header("When")]
        [Tooltip("Own units a second: up to the first the feet follow the ground fully (the walk is 7.75), from the second on not at all (the sprint is 12.2).")] public float fullUpTo = 8f;
        public float noneFrom = 12f;
        [Tooltip("Seconds the feet take to find the ground after a landing, and to let go of it for a jump.")] public float comesIn = 0.14f;
        public float goesOut = 0.07f;
        [Tooltip("Bodies further from the camera than this many of their own units are left to the animation.")] public float farAway = 60f;

        [Header("The ground")]
        [Tooltip("How far above and below the body's own floor a foot looks for the ground.")] public float reachUp = 0.38f;
        public float reachDown = 0.5f;
        [Tooltip("The steepest a foot tilts to lie on the ground, in degrees. Steeper ground is stood on flat.")] [Range(0f, 60f)] public float mostTilt = 38f;
        [Tooltip("Seconds a foot takes to settle to a higher and to a lower floor.")] public float settlesUp = 0.035f;
        public float settlesDown = 0.07f;

        [Header("The hips")]
        [Tooltip("The most the hips sink so the lower foot reaches, and the most they rise.")] public float hipsSink = 0.34f;
        public float hipsRise = 0.06f;
        [Tooltip("The same while it walks: less, or it goes up stairs in a squat. The back foot hangs a little instead.")] public float hipsSinkWalking = 0.14f;
        [Tooltip("Seconds the hips take to follow.")] public float hipsFollow = 0.09f;
        [Tooltip("Seconds over which the jolts of stairs are evened out while it walks. 0: the hips go up with every stair.")] public float stairsEven = 0.12f;

        [Header("Standing")]
        [Tooltip("Own units a second: slower than this a body stands, and its feet stay where they are.")] public float still = 0.15f;
        [Tooltip("A standing foot steps after the body once it is this far from its place, or turned this far from it (degrees).")] public float stepsAt = 0.16f;
        [Range(5f, 90f)] public float turnsAt = 32f;
        [Tooltip("How long such a step takes, in seconds, and how high it lifts the foot.")] public float stepSeconds = 0.2f;
        public float stepLift = 0.09f;
        [Tooltip("A standing foot with nothing under it is drawn in at most this share of the way to the middle of the body, to find the edge. 0: it hangs.")] [Range(0f, 1f)] public float drawsIn = 0.9f;
        [Tooltip("A foot further than this from its place is put there at once (the body was moved, not walked).")] public float lost = 0.7f;

        private static FeetSettings _s;
        /// <summary>The settings, or null with the off switch off.</summary>
        public static FeetSettings Load() { if (_s == null) _s = Resources.Load<FeetSettings>("Feet"); return _s != null && _s.on ? _s : null; }
    }
}
