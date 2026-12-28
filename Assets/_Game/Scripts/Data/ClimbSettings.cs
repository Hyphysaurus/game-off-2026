using UnityEngine;

namespace ShiftJam
{
    /// <summary>Climbing walls (Device Lab, D-0619). Resources/Climb. Lengths and speeds are the climber's own units (a toy is 1.8 tall and sprints 12.2).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Climb")]
    public sealed class ClimbSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH.")] public bool on = true;
        [Tooltip("Who may.")] public bool toy = true, lifeSize;

        [Header("What can be climbed")]
        [Tooltip("Only what has a ClimbFace on it or on what holds it (D-0633). Off: everything that is not slick by its name.")] public bool onlyMarked = true;
        [Tooltip("Parts of the name of the material or the thing. Hands slip off it. A ClimbFace on a thing overrules this. Not asked with Only Marked on.")]
        public string[] slick = { "Glass", "Window", "Mirror", "Tile", "Ceramic", "Porcelain", "Marble", "Metal", "Steel", "Chrome", "Plastic", "Fridge", "Oven", "Sink", "Washer", "Microwave", "Slick" };

        [Header("Getting on")]
        [Tooltip("How far in front a wall is felt.")] [Min(0.05f)] public float reach = 0.35f;
        [Tooltip("How straight the stick must point at the wall: 1 = dead straight. More of a slant than this is the wall run's.")] [Range(0f, 1f)] public float straight = 0.75f;
        [Min(0f)] public float leastAir = 0.08f;
        [Tooltip("Standing: push against the wall for so many seconds. 0: only by a jump.")] [Range(0f, 2f)] public float pushSeconds = 0.35f;
        [Tooltip("Not the same moment it let go.")] [Range(0f, 2f)] public float againAfter = 0.35f;

        [Header("Climbing")]
        [Min(0.1f)] public float up = 3.6f;
        [Min(0.1f)] public float side = 2.8f, down = 4.5f, gathers = 30f;
        [Tooltip("Jump on the wall: a leap up (or the way the stick points) of this length, and how long it takes.")] [Min(0f)] public float leap = 2f;
        [Min(0.05f)] public float leapSeconds = 0.3f;

        [Header("Jumping off: Jump with the stick away from the wall")]
        [Min(0f)] public float offOut = 6.5f;
        [Min(0.1f)] public float offHeight = 1.6f;
        [Min(0f)] public float offSteer = 8f, offDrag = 0.2f;

        [Header("Stamina (100 = full)")]
        [Tooltip("Used up a second while moving; resting on the wall uses the second. A leap costs the third.")] [Min(0f)] public float drain = 14f;
        [Min(0f)] public float restDrain, leapCost = 12f;

        [Header("A slick wall")]
        [Tooltip("The hands scrabble for so long, sliding down up to this fast, then it falls.")] [Range(0f, 3f)] public float slips = 0.6f;
        [Min(0f)] public float slipSpeed = 5f;

        [Header("Look")]
        [Tooltip("The climb, on the spot; it goes this far up in one round.")] public AnimationClip clip;
        [Min(0.01f)] public float clipRise = 0.43f;
        [Tooltip("Never played faster than this.")] [Min(0.1f)] public float mostPace = 2.4f;
        [Tooltip("How fast it scrabbles on a slick wall.")] [Min(0.1f)] public float slipPace = 3.2f;
        [Tooltip("The drawn body is put this much closer to the wall, so the hands touch it.")] public float bodyIn = 0.2f;
        [Min(0.01f)] public float fade = 0.12f;
        [Tooltip("One tap of a hand or foot each so many units, and how loud.")] [Min(0.1f)] public float tapsEvery = 0.9f;
        [Range(0f, 1f)] public float tapLoud = 0.6f;

        [Header("Words, once each")]
        public string keysTitle = "Climbing", keysHint = "<b>Space</b> leaps up  <b>Back + Space</b> jumps off  <b>C</b> lets go";
        public string slickTitle = "Too slick", slickHint = "Glass, metal and tiles can't be climbed.";

        private static ClimbSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when there is none, or it is switched off.</summary>
        public static ClimbSettings Load() { if (_loaded == null) _loaded = Resources.Load<ClimbSettings>("Climb"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
