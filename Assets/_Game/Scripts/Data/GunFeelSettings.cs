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
            [Tooltip("How far one shot opens the crosshair, of all the way.")] [Range(0f, 1f)] public float bloom = 0.3f;
            [Tooltip("How hot one shot makes the barrel: at 1 it smokes once you let go.")] public float heat = 0.15f;
            [Tooltip("A spent foam cap hops out (a pumped gun's as it is worked).")] public bool caps = true;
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

        /// <summary>What a missed shot sounds like on one kind of thing.</summary>
        [Serializable]
        public sealed class Surface
        {
            public string name = "Wood";
            [Tooltip("Parts of the thing's name, its parent's or its material's. The first kind that fits is taken; none: only the dart's own sound.")] public string[] words = new string[0];
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1f)] public float volume = 0.35f;
            public float pitch = 1f;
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

        [Header("The crosshair opens (D-0607)")]
        [Tooltip("Its strokes' distance from the middle at rest and wide open, and how long and thick they are, pixels.")] public Vector2 bloomGap = new Vector2(9f, 30f);
        public Vector2 bloomStroke = new Vector2(11f, 4f);
        [Tooltip("How fast it shuts, and how much of it is left when a shot hits something with health.")] public float bloomShuts = 7f;
        [Range(0f, 1f)] public float bloomOnHit = 0.15f;
        [Tooltip("The side view's reticle grows by this much instead.")] public float bloomReticle = 0.45f;
        [Header("A hot barrel smokes")]
        public ParticleSystem smoke;
        [Min(0.1f), Tooltip("Seconds one puff lives, with our own look on (the pack's live 6).")] public float smokeLives = 1.3f;
        [Tooltip("In place of the pack's own look, which is dark in the shade.")] public Material smokeLook;
        public float smokeSize = 0.3f, smokeSeconds = 0.9f;
        [Header("Spent foam caps")]
        public Mesh capMesh; public Material capLook;
        [Tooltip("Own units: how big, how fast it is thrown, how hard it falls; and seconds it lies about.")] public float capSize = 0.07f;
        public float capSpeed = 1.9f, capGravity = 12f, capSeconds = 1.6f;
        public LayerMask capsLandOn = 1;
        [Tooltip("Heard after a pumped gun's: the clip, its volume, seconds after the cap is thrown.")] public AudioClip capLands;
        [Range(0f, 1f)] public float capLandsVolume = 0.12f; public float capLandsAfter = 0.42f;
        [Header("The last rounds of a magazine")]
        [Tooltip("How many; they are higher (up to this pitch) and click.")] public int lastShots = 3;
        public float lastPitch = 1.22f; public AudioClip lastClick; [Range(0f, 1f)] public float lastClickVolume = 0.45f;
        [Header("A miss sounds like what it hit")]
        public Surface[] surfaces = new Surface[0];
        [Tooltip("Heard this far off, own units.")] public float surfaceReach = 70f;
        [Header("A knock-down")]
        [Tooltip("The game holds still, seconds (never online). 0: not. What pops has its own.")] public float downFreeze = 0.045f;

        private static GunFeelSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null without the asset, or switched off.</summary>
        public static GunFeelSettings Load() { if (_loaded == null) _loaded = Resources.Load<GunFeelSettings>("GunFeel"); return _loaded != null && _loaded.on ? _loaded : null; }

        /// <summary>The first kind of surface one of whose words is in <paramref name="name"/>, or -1.</summary>
        public int SurfaceOf(string name)
        {
            for (int i = 0; i < surfaces.Length; i++) foreach (string w in surfaces[i].words) if (!string.IsNullOrEmpty(w) && name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return i;
            return -1;
        }

        public Gun Of(string weapon) { foreach (Gun g in guns) if (!string.IsNullOrEmpty(g.prefab) && weapon.StartsWith(g.prefab, StringComparison.Ordinal)) return g; return null; }
    }
}
