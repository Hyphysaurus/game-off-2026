using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0665: what each of the body's moves looks, sounds and feels like; one entry for each. The moves themselves are untouched by it. One asset: Resources/MoveJuice.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Move Juice", fileName = "MoveJuice")]
    public sealed class MoveJuiceSettings : ScriptableObject
    {
        [System.Serializable]
        public sealed class Look
        {
            public MoveJuice.Move move;
            [Header("Seen")] public ParticleSystem burst; [Min(0f)] public float burstSize = 1f; [Tooltip("Of his height, from the feet.")] [Range(0f, 1f)] public float burstAt = 0.05f;
            public ParticleSystem more; [Min(0f)] public float moreSize = 1f; [Range(0f, 1f)] public float moreAt = 0.6f;
            [Tooltip("A ring of light; 0: none. Own units.")] [Min(0f)] public float ring; [Tooltip("On: it faces the way he goes. Off: it lies flat.")] public bool ringFacesWay; [Range(0f, 1f)] public float ringAt = 0.05f; public Color ringColour = Color.white;
            [Tooltip("Ribbons after the hands and the feet for so long.")] [Min(0f)] public float hands, feet; public Color ribbon = new Color(1f, 1f, 1f, 0.7f);
            [Header("Felt")] [Tooltip("The body squashes and springs back.")] [Range(0f, 0.6f)] public float squash; [Tooltip("The body stands still a blink, seconds.")] [Range(0f, 0.15f)] public float holds;
            [Tooltip("The view widens, degrees.")] [Range(-12f, 14f)] public float view; [Range(0f, 0.6f)] public float shake; [Tooltip("The pad, 0 to 1.")] [Range(0f, 1f)] public float rumble;
            [Header("Heard")] public AudioClip[] sounds = new AudioClip[0]; [Range(0f, 1f)] public float loud = 0.5f; public Vector2 pitch = new Vector2(0.95f, 1.08f);
            [Tooltip("Under it, always the same way.")] public AudioClip under; [Range(0f, 1f)] public float underLoud = 0.4f; [Range(0.4f, 2f)] public float underPitch = 1f;
        }

        public bool on = true; public bool rumble = true;
        public Look[] looks = new Look[0];
        [Min(0.01f)] public float ribbonWidth = 0.1f, ribbonSeconds = 0.2f; public Material ribbonMaterial;
        [Header("The rolling ball")] [Tooltip("A puff every so many seconds while he rolls on the ground.")] [Min(0.03f)] public float puffEvery = 0.11f; public ParticleSystem puff; [Min(0f)] public float puffSize = 0.55f;
        public AudioClip rolls; [Range(0f, 1f)] public float rollsLoud = 0.35f; [Tooltip("Each roll kept going is this many half tones higher.")] [Min(0f)] public float higher = 1.5f;

        public Look Of(MoveJuice.Move move) { foreach (Look l in looks) if (l != null && l.move == move) return l; return null; }
        private static MoveJuiceSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() => _loaded = null;
        public static MoveJuiceSettings Load() { if (_loaded == null) _loaded = Resources.Load<MoveJuiceSettings>("MoveJuice"); return _loaded; }
    }
}
