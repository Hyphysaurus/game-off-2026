using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's voice (D-0590): sounds without words, from the Character Voice Pack, for what happens to it. Each has a man's and a
    /// woman's clips (the body that is on), how often it is heard and how long until it may be heard again. PlayerVoice plays them; edit
    /// the numbers on Resources/PlayerVoice.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Player Voice", fileName = "PlayerVoice")]
    public sealed class PlayerVoiceSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Cue
        {
            public AudioClip[] male = new AudioClip[0], female = new AudioClip[0];
            [Tooltip("How often it is heard when it could be.")] [Range(0f, 1f)] public float chance = 1f;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Seconds until the same one may be heard again.")] public float wait = 2f;
            [Tooltip("Cuts off what is being said; without it, it waits its turn (and is dropped).")] public bool cutsIn;
        }

        [Tooltip("OFF SWITCH: unticked, the toy is silent.")] public bool on = true;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("A toy speaks higher than a life-size body: the pitch at each size, and how much each one differs.")] public float toyPitch = 1.22f;
        public float lifePitch = 1f, spread = 0.04f;
        [Tooltip("Seconds between any two.")] public float gap = 0.35f;

        [Header("Moving")]
        public Cue jump = new Cue { chance = 0.28f, volume = 0.55f, wait = 2.5f };
        [Tooltip("A flip off the hook, or on the spring shoes.")] public Cue flip = new Cue { chance = 0.7f, volume = 0.9f, wait = 4f };
        [Tooltip("Swinging fast on the hook's line.")] public Cue swing = new Cue { chance = 0.5f, volume = 0.75f, wait = 9f };
        public Cue climb = new Cue { chance = 0.75f, volume = 0.7f, wait = 1.2f };
        [Tooltip("Falling, long and fast.")] public Cue fall = new Cue { volume = 0.8f, wait = 6f };
        [Tooltip("Down from high up.")] public Cue land = new Cue { chance = 0.8f, volume = 0.75f, wait = 1.5f };
        public float landFrom = 13f, fallAfter = 0.95f, fallFrom = 16f, swingFrom = 24f;
        [Header("What happens to it")]
        public Cue hurt = new Cue { volume = 0.9f, wait = 0.6f, cutsIn = true };
        public Cue down = new Cue { volume = 1f, wait = 2f, cutsIn = true };
        [Tooltip("A monster has seen it.")] public Cue spotted = new Cue { chance = 0.6f, volume = 0.75f, wait = 14f };
        [Tooltip("A new thing for the toy box.")] public Cue got = new Cue { chance = 0.8f, volume = 0.75f, wait = 3f };
        [Header("At a mini game (D-0592)")]
        public Cue cheer = new Cue { volume = 1f, wait = 2f, cutsIn = true };
        public Cue pleased = new Cue { chance = 0.5f, volume = 0.8f, wait = 6f };
        public Cue sulk = new Cue { chance = 0.3f, volume = 1f, wait = 7f };
        [Header("Left alone")]
        public Cue edge = new Cue { volume = 1f, wait = 5f };
        public Cue sleep = new Cue { volume = 1f, wait = 8f };
        public Cue wake = new Cue { volume = 0.8f, wait = 3f, cutsIn = true };

        private static PlayerVoiceSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null without the asset, or switched off.</summary>
        public static PlayerVoiceSettings Load() { if (_loaded == null) _loaded = Resources.Load<PlayerVoiceSettings>("PlayerVoice"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
