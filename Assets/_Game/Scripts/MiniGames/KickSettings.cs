using UnityEngine;

namespace ShiftJam
{
    /// <summary>The penalty shootout's numbers, words and sounds (D-0448). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Kick Settings")]
    public sealed class KickSettings : ScriptableObject
    {
        public const string ResourceName = "KickSettings";
        [Tooltip("The off switch: goal and keeper only stand there.")] public bool on = true;
        public bool online;
        public string star = "penalty-kicks";
        [Min(1), Tooltip("This many goals in one round win the star.")] public int starGoals = 5;
        [Min(1), Tooltip("This many misses end the round.")] public int misses = 3;

        [Header("Goal and ball (world units, seconds)")]
        public Vector2 goal = new Vector2(22f, 9f);
        public float distance = 34f, ball = 1.3f;
        [Tooltip("The ball's flight: x at no strength, y at full.")] public Vector2 flight = new Vector2(1.5f, 0.55f);
        public float aimSpeed = 13f;
        [Tooltip("The strength goes up and down, once up in this time.")] public float strengthSeconds = 0.8f;
        [Range(0f, 1f), Tooltip("Harder than this and the ball climbs over.")] public float tooHard = 0.88f;
        [Tooltip("How far over at full strength.")] public float climbs = 8f;

        [Header("The keeper")]
        public float walk = 5.5f;
        public float walkSeconds = 2.6f;
        public float react = 0.17f, dive = 10f;
        [Tooltip("The dive is this much faster for each goal scored.")] public float faster = 0.05f;
        [Tooltip("His reach to the side and up.")] public Vector2 reach = new Vector2(2.2f, 7.2f);
        public float after = 1.3f;
        public float fieldOfView = 48f;

        [Header("Words")]
        public string prompt = "Take a penalty";
        public string title = "Goals: {0}   Missed: {1} of {2}";
        public string keys = "<color=#8FE3FF>W/A/S/D</color> aim  hold <color=#8FE3FF>E/Space</color> strength, let go to shoot  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: stick, A, B)</color>";
        public string scored = "Goal!", saved = "Saved.", wide = "Off the mark.";
        public string over = "Goals: {0}. Best: {1}";
        public string starHint = "Goals: {0}. {1} in one round win a star.";
        public string againKeys = "<color=#8FE3FF>E/Space</color> again  <color=#8FE3FF>Esc</color> leave  <color=#7F8C99>(pad: A, B)</color>";

        [Header("Sounds")]
        public CourseSounds.Cue kick = new CourseSounds.Cue(null, 0.7f, 0.05f);
        public CourseSounds.Cue goalSound = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue miss = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.6f);

        private static KickSettings _loaded;
        public static KickSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<KickSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<KickSettings>();
            return _loaded;
        }
    }
}
