using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What happens when a neighbour is hit (D-0608): a fist gets a fist bump back, anything harder and it goes floppy, lies there a moment,
    /// gets up and has something to say about it. It is never hurt. CharacterFlop reads it; edit the numbers and words on
    /// Resources/CharacterFlop.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Character Flop", fileName = "CharacterFlop")]
    public sealed class CharacterFlopSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH: unticked, neighbours are solid scenery again.")] public bool on = true;

        [Header("Knocked over")]
        [Tooltip("How fast it is thrown, times the hit's own shove (a blast's push too), and the least and most, units a second at its own size.")] public float fling = 0.8f;
        public Vector2 flingLimits = new Vector2(5f, 13f);
        [Tooltip("Seconds it lies still before it gets up.")] public float lieSeconds = 0.7f;
        [Tooltip("Seconds from lying as it fell to the get-up's own pose, and of the whole get-up.")] public float blendSeconds = 0.45f;
        public float riseSeconds = 1.7f;
        [Tooltip("Thrown further than this from its spot, or onto another level (own units), it pops back there instead of walking.")] public float leash = 16f;
        public float levelLeash = 1.2f;
        [Tooltip("How fast one that stands about walks back to its spot.")] public float walkHome = 2f;
        [Tooltip("One of these as it falls, and as it is back up.")] public AudioClip[] downClips = new AudioClip[0];
        public AudioClip[] upClips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("What it says once it stands again. Placeholder wording.")] public string[] upLines = { "Hey!", "I was standing there.", "Do that again. No, don't." };

        [Header("Bumped with a fist")]
        public ParticleSystem bumpStar;
        public float bumpStarSize = 0.6f;
        public AudioClip[] bumpClips = new AudioClip[0];
        [Range(0f, 1f)] public float bumpVolume = 0.6f;
        [Tooltip("Where its own punch clip starts, a share of it: just before the arm is out.")] [Range(0f, 1f)] public float bumpFrom = 0.42f;
        [Tooltip("What it says to a fist bump, now and then. Placeholder wording.")] public string[] bumpLines = { "Yeah!", "Nice one.", "Up top!" };
        [Tooltip("Seconds until it says one again.")] public float bumpLineEvery = 6f;

        public static CharacterFlopSettings Load() { var s = Resources.Load<CharacterFlopSettings>("CharacterFlop"); return s != null && s.on ? s : null; }
    }
}
