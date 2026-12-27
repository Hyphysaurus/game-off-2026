using UnityEngine;

namespace ShiftJam
{
    /// <summary>A horse to ride (Device Lab). Every number, look and sound: Resources/HorseSettings. World units: a horse is a toy's size, a toy sprints 12.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Horse")]
    public sealed class HorseSettings : ScriptableObject
    {
        [Header("On its feet")]
        [Tooltip("The stick, and with Sprint held.")] [Min(0.1f)] public float trot = 9.5f, gallop = 21f;
        [Tooltip("How quickly it speeds up, and slows down.")] [Min(0.1f)] public float gathers = 15f, slows = 22f;
        [Tooltip("Degrees a second it turns, standing and at a gallop.")] [Min(1f)] public float turns = 230f, turnsFast = 105f;
        [Min(1f)] public float falls = 32f;
        [Tooltip("How high it jumps.")] [Min(0.1f)] public float jumps = 2.9f;
        [Tooltip("Jump pressed this long before it lands still counts, and this long after an edge.")] [Min(0f)] public float early = 0.18f, late = 0.12f;

        [Header("Its steps")]
        [Tooltip("How fast the ground goes by under each clip as it was made (measured from the hooves): the steps are played so that a hoof that is down stays where it is.")] [Min(0.1f)] public float walkClip = 1.1f, trotClip = 5f, gallopClip = 11.6f;
        [Tooltip("Walks up to this speed, trots up to that, then gallops.")] [Min(0f)] public float walksTo = 3f, trotsTo = 12.5f;
        [Tooltip("When, in one round of its steps, hooves come down (0 to 1).")] public float[] treadsWalk = { 0.15f, 0.42f, 0.65f, 0.92f }, treadsTrot = { 0.05f, 0.55f }, treadsGallop = { 0.02f, 0.17f, 0.58f, 0.67f };
        [Tooltip("The jump clip: where it leaves the ground, is highest, and comes down (0 to 1).")] [Range(0f, 1f)] public float clipOff = 0.33f, clipTop = 0.5f, clipDown = 0.64f;

        [Header("The rider")]
        [Tooltip("The hips from the seat bone, the horse's own way (right, up, ahead).")] public Vector3 hips = new Vector3(0f, 0.34f, -0.15f);
        [Tooltip("The hands from the reins' bone, and how far apart.")] public Vector3 grip = new Vector3(0f, 0.02f, 0f);
        [Min(0f)] public float handsApart = 0.1f;
        [Tooltip("Degrees he leans ahead, standing, galloping and over a jump; how much of it his head takes back.")] public float leanSlow = 4f, leanFast = 26f, leanJump = 34f;
        [Range(0f, 1f)] public float headUp = 0.75f;
        [Tooltip("At a gallop he stands in the stirrups, this much higher.")] [Min(0f)] public float standsUp = 0.1f;

        [Header("The view")]
        public Vector3 viewAt = new Vector3(0f, 2.2f, 0f);
        [Min(0.1f)] public float viewLength = 5.2f, viewHeight = 3.4f;
        [Range(0f, 20f)] public float gallopView = 5f;
        [Range(0f, 1f)] public float landShake = 0.12f;

        [Header("Look and sound")]
        [Tooltip("Degrees it leans into a bend, and follows a slope.")] [Range(0f, 30f)] public float bank = 9f;
        [Range(0f, 40f)] public float slopes = 28f;
        public ParticleSystem dust;
        [Min(0f)] public float dustSize = 0.9f;
        public AudioClip[] hooves = new AudioClip[0], lands = new AudioClip[0], jumpsOff = new AudioClip[0];
        [Range(0f, 1f)] public float hoovesLoud = 0.35f, landsLoud = 0.5f, jumpsLoud = 0.4f;
        [Tooltip("The hooves' pitch.")] [Range(0.5f, 2.5f)] public float hoovesPitch = 1.5f;

        private static HorseSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        public static HorseSettings Load() { if (_loaded == null) _loaded = Resources.Load<HorseSettings>("HorseSettings"); return _loaded; }
    }
}
