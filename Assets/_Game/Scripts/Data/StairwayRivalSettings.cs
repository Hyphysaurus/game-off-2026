using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Stairway Run's rivals (D-0335..D-0337), as numbers: who races, how they drive (their characters and the rubber
    /// band, on top of the Raceway's Resources/Rivals for everything else), the countdown and its sounds, when a race arms
    /// on the start grid, what earns the star, and the words. Lives at Resources/StairwayRivals (made once by Shift Jam >
    /// House > Land Stairway Rivals, never overwritten); without the asset the code's defaults below are used.
    /// Off: no rivals race, and the Stairway Run is the D-0319 time trial again (StairwayTimer).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Stairway Rival Settings", fileName = "StairwayRivals")]
    public sealed class StairwayRivalSettings : ScriptableObject
    {
        public const string ResourcePath = "StairwayRivals";

        [Tooltip("Off: no rivals, the run is the time trial (StairwayTimer, D-0319) and the rival cars stay parked on the grid.")]
        public bool on = true;

        [Header("The rivals (the lander reads Pieces and Names; re-run it after changing them)")]
        [Tooltip("The car pieces (Prefabs/Pieces/Vehicles) the lander parks on the grid, one per rival, front row first.")]
        public string[] pieces = { "CyberCar05", "CyberCar01", "CyberCar09" };
        [Tooltip("Each rival's name on the results card, same order.")]
        public string[] names = { "YELLOW", "PINK", "GREEN" };
        [Tooltip("Each rival's character, same order. Pace is a share of the car's top speed; the front row is a touch gentler so the player has someone to catch at once.")]
        public RivalProfile[] rivals =
        {
            new RivalProfile(0.93f, 0.95f, -0.5f, 0.45f),
            new RivalProfile(0.95f, 0.97f, 0.5f, 0.35f),
            new RivalProfile(0.97f, 1f, 0f, 0.3f),
        };

        [Header("Driving on the toy track (overrides Resources/Rivals for this race only)")]
        [Tooltip("A rival keeps this far from each rail (half a car is 1.1). The toy track is narrower than the Raceway's road.")]
        [Min(0.5f)] public float wallMargin = 1.6f;
        [Tooltip("Off = every rival drives its own race whatever the player does.")] public bool rubberBand = true;
        [Tooltip("The gap to the player, along the road, at which the band pulls its hardest.")]
        [Min(5f)] public float rubberDistance = 60f;
        [Range(0f, 0.5f), Tooltip("A rival this far AHEAD of the player eases off by this share of its pace.")] public float rubberEase = 0.18f;
        [Range(0f, 0.5f), Tooltip("A rival this far BEHIND the player pushes by this share (never past the car's own top speed).")] public float rubberPush = 0.1f;
        [Tooltip("On: the rivals pass through the player's car (a ghost touch: the track is narrow and the stairs are steep, so a bump would be unfair). They still steer round it.")]
        public bool ghostPlayer = true;

        [Header("The start grid")]
        [Tooltip("The player's car arms the race when it stands on the grid (from the track's start to just past the line) slower than this, units per second...")]
        [Min(0f)] public float armSpeed = 4f;
        [Tooltip("...for this many seconds (getting into the parked car there counts).")]
        [Min(0f)] public float armSeconds = 0.4f;
        [Tooltip("Seconds lined up before the count begins (the camera settles).")]
        [Min(0f)] public float lineUpSeconds = 0.8f;
        [Range(1, 5), Tooltip("The count starts from this number.")] public int counts = 3;
        [Min(0.2f), Tooltip("Seconds each number stays up.")] public float countSeconds = 0.9f;

        [Header("Sounds (made in code when empty)")]
        [Tooltip("3, 2, 1 (the lander sets race_gate).")] public AudioClip countClip;
        [Tooltip("GO (the lander sets race_start).")] public AudioClip goClip;
        [Tooltip("Home first (the lander sets race_finish).")] public AudioClip winClip;
        [Tooltip("Home, not first (the lander sets race_lap).")] public AudioClip loseClip;
        [Tooltip("The player moves up a place (the lander sets race_gate; played high).")] public AudioClip passClip;
        [Range(0f, 1f)] public float volume = 0.7f;
        public float countPitch = 0.9f;
        public float goPitch = 1.15f;
        public float passPitch = 1.6f;
        [Range(0f, 1f)] public float passVolume = 0.35f;

        [Header("The finish")]
        [Tooltip("On: the star is for coming home FIRST (the time does not matter). Off: for coming home under Target Seconds, first or not.")]
        public bool starForFirst = true;
        [Min(1f)] public float targetSeconds = 36f;
        [Tooltip("Seconds the results card stays up after the player is home.")]
        [Min(0f)] public float resultsSeconds = 7f;
        [Tooltip("A rival parked away from its grid slot (after a race) is put back on it once the player is this far from both.")]
        [Min(5f)] public float homeDistance = 45f;

        [Header("Words (placeholders: his to rewrite)")]
        [Tooltip("The star's name on ObjectiveSet (the lander writes it over the old \"Stairway sprint\" only).")]
        public string starTitle = "Stairway race";
        [Tooltip("{0} = the time in seconds.")] public string winWords = "1st up the stairs! {0:0.0} s";
        [Tooltip("{0} = the place (2nd, 3rd...), {1} = the time in seconds.")] public string loseWords = "{0} place, {1:0.0} s. Back to the start line for another go!";
        public string abandonWords = "Race off. Back to the start line to race again";

        private static StairwayRivalSettings _loaded;

        /// <summary>The asset, or a copy with the defaults when there is none.</summary>
        public static StairwayRivalSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<StairwayRivalSettings>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<StairwayRivalSettings>();
            return _loaded;
        }

        /// <summary>The character of rival <paramref name="i"/> (the list wraps round when it is short).</summary>
        public RivalProfile Profile(int i)
        {
            if (rivals == null || rivals.Length == 0) return new RivalProfile();
            return rivals[((i % rivals.Length) + rivals.Length) % rivals.Length] ?? new RivalProfile();
        }

        /// <summary>1st, 2nd, 3rd, 4th...</summary>
        public static string Ordinal(int n)
        {
            int teen = n % 100;
            if (teen >= 11 && teen <= 13) return n + "th";
            switch (n % 10) { case 1: return n + "st"; case 2: return n + "nd"; case 3: return n + "rd"; default: return n + "th"; }
        }
    }
}
