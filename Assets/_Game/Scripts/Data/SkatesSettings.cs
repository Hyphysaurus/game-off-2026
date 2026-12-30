using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The skates (D-0657): found once, then on the feet by themselves whenever a rail is under them. Resources/Skates.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Skates")]
    public sealed class SkatesSettings : ScriptableObject
    {
        /// <summary>The same feet in their own shoes and in the skates: the skates are moved by the same bones.</summary>
        [Serializable] public struct Pair { public Mesh shoes, skates; }

        [Tooltip("OFF SWITCH: unticked, rails need no skates and none are shown.")] public bool on = true;
        public Pair[] pairs = new Pair[0];
        [Tooltip("In the order of the mesh's parts.")] public Material[] materials = new Material[0];
        [Tooltip("So much higher the toy stands on them, own units.")] [Min(0f)] public float lift = 0.1f;

        [Header("How they come and go")]
        [Tooltip("Seconds: the wheels spring out from under the sole; and back in.")] [Min(0.02f)] public float comes = 0.26f;
        [Min(0.02f)] public float goes = 0.12f;
        [Tooltip("They stay so long in the air after a rail: long enough for a hop to the next one. On the ground they are gone at once.")] [Min(0f)] public float lingers = 0.9f;
        public ParticleSystem sparkle; [Tooltip("Own units.")] [Min(0f)] public float sparkleSize = 0.35f;
        public AudioClip chime; [Range(0f, 1f)] public float chimeLoud = 0.22f; [Range(0.5f, 2f)] public float chimePitch = 1.35f;
        [Tooltip("Not again within so many seconds.")] [Min(0f)] public float chimeEvery = 4f;

        [Header("Words (PLACEHOLDERS, his to rewrite)")]
        public string gotTitle = "Got the skates!";
        [TextArea] public string gotWords = "Jump on a rail and they are on your feet.";
        [TextArea] public string missing = "These shoes slide right off. There was a chest on the books by the way in...";

        private static SkatesSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when the game has none, or they are switched off.</summary>
        public static SkatesSettings Load() { if (_loaded == null) _loaded = Resources.Load<SkatesSettings>("Skates"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
