using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spring shoes (D-0582): the double jump, found later in the game. Every number, sound and word: Resources/SpringShoes.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Spring Shoes")]
    public sealed class SpringShoesSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH: unticked, there is no second jump, found or not.")] public bool on = true;
        [Tooltip("How high the second jump goes, in the toy's own units (the first is 2).")] [Min(0.2f)] public float height = 3.4f;
        [Tooltip("Seconds in the air before it can be done.")] [Min(0f)] public float after = 0.1f;
        [Tooltip("Falling faster than this (own units a second) the springs do not help any more: the press is the plane's at once. 20 = after a fall of 5.")] public float tooFast = 20f;

        [Header("Look")]
        [Tooltip("The coil under each foot, one unit high and wide.")] public Mesh coil;
        public Material coilMaterial, soleMaterial;
        [Tooltip("How wide the coil is, how long it shoots out, how long it stays as the toy walks (own units).")] public float wide = 0.2f;
        public float shootsOut = 0.62f, walks = 0.05f;
        [Tooltip("Seconds it is out.")] public float seconds = 0.42f;
        [Tooltip("The puff at the feet, own units.")] public float puff = 1.1f;
        public ParticleSystem puffEffect;

        [Header("Sound")]
        public AudioClip[] boings = new AudioClip[0];
        [Range(0f, 1f)] public float loud = 0.55f;

        [Header("Words (PLACEHOLDERS, his to rewrite)")]
        public string prompt = "Take the spring shoes";
        public string tooBig = "Far too small for these feet";
        public string gotTitle = "Got the spring shoes!";
        [Tooltip("{0} = the key.")] public string gotWords = "Press <b>{0}</b> again in the air. Then again for the plane.";

        private static SpringShoesSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        /// <summary>Null when the game has none, or they are switched off.</summary>
        public static SpringShoesSettings Load() { if (_loaded == null) _loaded = Resources.Load<SpringShoesSettings>("SpringShoes"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
