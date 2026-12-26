using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What the toy's body does by itself (D-0590): it takes things out of its backpack and puts them back, turns a flip off the hook's
    /// line and on the spring shoes, kicks its legs off a wall, sways at an edge and falls asleep when nobody plays. TakeOut and
    /// PlayerAntics read it; edit the numbers on Resources/Antics.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Antics Settings", fileName = "Antics")]
    public sealed class AnticsSettings : ScriptableObject
    {
        [Header("Out of the backpack (TakeOut)")]
        [Tooltip("OFF SWITCH: unticked, weapons and tools appear in the hand as they used to.")] public bool takeOut = true;
        [Tooltip("Seconds the hand takes back over the shoulder, and forward again with the thing. A trigger or an aim cuts it short.")] [Min(0.02f)] public float backSeconds = 0.17f;
        [Min(0.05f)] public float outSeconds = 0.36f;
        [Tooltip("Of coming forward, how much is done when the arm goes over to holding the thing.")] [Range(0.2f, 1f)] public float armsFree = 0.58f;
        [Tooltip("The clip on the TakeRight and TakeLeft layers, in its own seconds: how long it is, where the hand starts back, is in the backpack, is out in front.")] public float clipLength = 1.667f;
        public float clipFrom = 0.3f, clipIn = 0.62f, clipTo = 1.16f;
        [Tooltip("The thing grows out of the backpack: how small it starts, how far it overshoots, in how many seconds.")] [Range(0f, 1f)] public float popFrom = 0.25f;
        [Range(1f, 1.6f)] public float popMost = 1.22f;
        [Min(0.02f)] public float popSeconds = 0.2f;
        [Tooltip("First person: how far under the view it comes up from (own units), and how far it is tipped (degrees), in how many seconds.")] public float viewDrop = 0.42f;
        public float viewTip = 44f;
        [Min(0.02f)] public float viewSeconds = 0.36f;
        [Tooltip("At the backpack as something comes out.")] public ParticleSystem puff;
        public float puffSize = 0.5f;
        public AudioClip[] open = new AudioClip[0], grab = new AudioClip[0], stow = new AudioClip[0];
        [Range(0f, 1f)] public float openVolume = 0.3f, grabVolume = 0.4f, stowVolume = 0.32f;
        [Tooltip("The sounds are quickened by this: a toy's zip is a small one.")] public float pitch = 1.45f;

        [Header("In the air (PlayerAntics)")]
        [Tooltip("OFF SWITCH for the flips.")] public bool flips = true;
        [Tooltip("Seconds a flip lasts; the clip runs as fast as that needs.")] [Min(0.15f)] public float flipSeconds = 0.52f;
        public float flipClip = 0.75f;
        [Tooltip("Let go of the hook's line at this speed or more (own units a second), it flips.")] public float flipFrom = 9f;
        [Tooltip("No flip with the ground nearer than this (own units).")] public float flipRoom = 1.7f;
        [Tooltip("The second jump on the spring shoes flips too.")] public bool flipOnSprings = true;
        [Tooltip("The legs push off a wall: seconds it shows, and the clip's own seconds.")] public float kickSeconds = 0.3f, kickClip = 0.42f;

        [Header("Left alone (PlayerAntics)")]
        [Tooltip("OFF SWITCH for swaying at an edge.")] public bool teeters = true;
        [Tooltip("Standing still this long with the way ahead dropping off: how far ahead, how deep a drop counts (own units), for how many seconds it sways.")] public float teeterAfter = 0.3f;
        public float teeterAhead = 0.5f, teeterDrop = 2.6f, teeterSeconds = 3.4f;
        [Tooltip("Seconds without anybody playing until it lies down to sleep; 0 = never.")] public float sleepAfter = 50f;
        [Tooltip("The Zs over it.")] public ParticleSystem zzz;
        public float zzzSize = 2.2f;

        [Header("The hook gun (GrappleLook)")]
        [Tooltip("Seconds it takes from the backpack into the hands, and back. 0 = at once, as it used to.")] public float whip = 0.13f;
        public float whipBack = 0.2f;
        [Tooltip("Where the backpack's mouth is, own units from the feet.")] public Vector3 backpack = new Vector3(0.05f, 1.32f, -0.3f);

        private static AnticsSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Never null: the defaults above without the asset.</summary>
        public static AnticsSettings Load() { if (_loaded == null) _loaded = Resources.Load<AnticsSettings>("Antics"); if (_loaded == null) _loaded = CreateInstance<AnticsSettings>(); return _loaded; }
    }
}
