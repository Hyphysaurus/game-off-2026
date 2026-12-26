using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What makes each blaster feel like itself (D-0591): the flash at its barrel, the crack over the dart's own pop, the light it throws,
    /// the pump or the bolt worked after the shot, and the star where it lands. GunFeel reads it; edit the numbers on Resources/GunFeel.
    /// The flashes and stars are Polygon Arsenal's, the sounds Feel's.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Gun Feel", fileName = "GunFeel")]
    public sealed class GunFeelSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Gun
        {
            [Tooltip("The weapon's prefab, by its name.")] public string prefab = "";
            [Header("As it fires")]
            public ParticleSystem flash;
            public float flashSize = 1.5f;
            [Tooltip("Over the dart's own pop: what this gun sounds like.")] public AudioClip[] shot = new AudioClip[0];
            [Range(0f, 1f)] public float shotVolume = 0.28f;
            [Tooltip("Over 1: a smaller gun than the one that was recorded.")] public float shotPitch = 1.3f;
            [Tooltip("Of the light below.")] public float light = 1f;
            [Tooltip("On a pad.")] [Range(0f, 1f)] public float rumble = 0.25f;
            [Header("Worked after the shot (a pump, a bolt)")]
            public AudioClip after;
            [Tooltip("Seconds after the shot; it must be done before the next.")] public float afterDelay = 0.34f;
            [Range(0f, 1f)] public float afterVolume = 0.35f;
            public float afterPitch = 1.2f;
            [Tooltip("The gun tips as it is worked: degrees up and over, and units back.")] public Vector3 work;
            [Min(0.05f)] public float workSeconds = 0.28f;
            [Header("Where it lands")]
            [Tooltip("On something with health.")] public ParticleSystem hit;
            public float hitSize = 0.8f;
        }

        [Tooltip("OFF SWITCH: unticked, every gun sounds and looks as it did.")] public bool on = true;
        public Gun[] guns = new Gun[0];
        [Header("All of them")]
        [Tooltip("On a wall, a floor, anything without health.")] public ParticleSystem wall;
        public float wallSize = 0.5f;
        [Tooltip("The hit that knocks something down.")] public ParticleSystem down;
        public float downSize = 1.5f;
        [Tooltip("The barrel lights up what is round it for a moment: colour, how far (own units), how strong, seconds.")] public Color lightColour = new Color(1f, 0.78f, 0.42f);
        public float lightRange = 7f, lightStrength = 2.2f, lightSeconds = 0.06f;
        [Tooltip("At the eye, down the sight, the flash is this much of its size.")] [Range(0f, 1f)] public float flashAtSight = 0.55f;

        private static GunFeelSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null without the asset, or switched off.</summary>
        public static GunFeelSettings Load() { if (_loaded == null) _loaded = Resources.Load<GunFeelSettings>("GunFeel"); return _loaded != null && _loaded.on ? _loaded : null; }

        public Gun Of(string weapon) { foreach (Gun g in guns) if (!string.IsNullOrEmpty(g.prefab) && weapon.StartsWith(g.prefab, StringComparison.Ordinal)) return g; return null; }
    }
}
