using UnityEngine;

namespace ShiftJam
{
    /// <summary>The family computer's game menu and its discs: numbers, words and sounds (D-0424). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Arcade Settings")]
    public sealed class ArcadeSettings : ScriptableObject
    {
        public const string ResourceName = "ArcadeSettings";
        [Tooltip("The off switch: the computer goes back to Paddle Rally alone, and the discs are gone.")] public bool on = true;
        public bool online;

        [Min(0), Tooltip("Coins for reaching a game's target score, once a game.")] public int targetCoins = 10;
        [Min(1), Tooltip("This many games' targets reached give the gold star.")] public int starTargets = 3;
        [Tooltip("The gold star for reaching enough targets.")] public string star = "disc-scores";

        [Header("Words")]
        public string prompt = "Use the computer";
        public string discFound = "Disc found: {0}. Play it on the computer in the playroom.";
        [Tooltip("Where a missing disc is (D-0569), shown when its line is chosen: at most 26 letters, the computer has no more room.")] public Clue[] clues = new Clue[0];

        [System.Serializable] public struct Clue { [Tooltip("The game's id, as on its disc.")] public string game; public string words; }
        public string ClueFor(string game) { foreach (Clue c in clues) if (c.game == game && !string.IsNullOrEmpty(c.words)) return c.words; return "W/S CHOOSE"; }

        [Header("Sounds")]
        public CourseSounds.Cue boot = new CourseSounds.Cue(null, 0.4f);
        public CourseSounds.Cue move = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue pick = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue refuse = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue hit = new CourseSounds.Cue(null, 0.35f, 0.04f);
        public CourseSounds.Cue score = new CourseSounds.Cue(null, 0.4f, 0.04f);
        public CourseSounds.Cue lose = new CourseSounds.Cue(null, 0.5f);
        public CourseSounds.Cue win = new CourseSounds.Cue(null, 0.6f);
        public CourseSounds.Cue disc = new CourseSounds.Cue(null, 0.7f);

        private static ArcadeSettings _loaded;
        public static ArcadeSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ArcadeSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<ArcadeSettings>();
            return _loaded;
        }

        public bool Available => on && (!NetSession.InParty || online);
        public static string DiscKey(string game) => "disc:" + game;
        public static bool HasDisc(string game) => SaveGame.Seen(SaveGame.Slot, DiscKey(game));
    }
}
