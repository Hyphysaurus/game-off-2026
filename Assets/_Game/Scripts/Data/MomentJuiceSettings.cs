using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ShiftJam
{
    /// <summary>
    /// The juice on two moments that had little of their own (D-0296): a pad's throw (the garden's trampoline, the
    /// pillows, every LaunchPad) and the bedroom window swinging open at the end. MomentJuice reads these. Lives at
    /// Resources/MomentJuiceSettings; without the asset the defaults below are used, with no sounds and no burst (those
    /// need the asset: Shift Jam > FX > Make Moment Juice Settings (D-0296) makes it with the picks filled in).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Moment Juice Settings", fileName = "MomentJuiceSettings")]
    public sealed class MomentJuiceSettings : ScriptableObject
    {
        public const string ResourcePath = "MomentJuiceSettings";

        [Tooltip("Off: neither moment gets anything from here (the pads and the window work as before).")]
        public bool on = true;

        [Header("A pad's throw (not a pillow's side hop)")]
        public bool bounceOn = true;
        [Tooltip("The dust ring at the feet as the pad throws (the glider's landing puff, GlideSettings > Land Puff), times the player's size. 0 = none.")]
        [Min(0f)] public float puffSize = 0.3f;
        [Tooltip("The view kicks wider by this many degrees and eases back (third person only). 0 = no kick.")]
        [Min(0f)] public float kickDegrees = 5f;
        [Min(0.05f)] public float kickSeconds = 0.45f;
        [Tooltip("Only the kid's throws kick the view (the toy bounces on pillows all the time: a kick each time would tire).")]
        public bool kickKidOnly = true;
        [Tooltip("Played at the pad when the pad has no sound of its own (its On Launch is empty: the garden's trampoline). Empty = none.")]
        public AudioClip bounceCue;
        [Range(0f, 1f)] public float bounceCueVolume = 0.8f;

        [Header("The window swings open (WindowLatch)")]
        public bool windowOn = true;
        [Tooltip("A burst played at the window as it starts to swing (Polygon Arsenal). Empty = none.")]
        public GameObject windowBurst;
        [Tooltip("The burst's size (its systems scale with it).")]
        [Min(0f)] public float windowBurstSize = 12f;
        [Tooltip("Played at the window as it starts to swing. Empty = none.")]
        public AudioClip windowCue;
        [Range(0f, 1f)] public float windowCueVolume = 1f;
        [Tooltip("Players whose camera follows them within this of the window (our units) get the kick and the shake.")]
        [Min(0f)] public float windowReach = 600f;
        [Min(0f)] public float windowKickDegrees = 7f;
        [Min(0.05f)] public float windowKickSeconds = 0.8f;
        [Range(0f, 1f)] public float windowShake = 0.2f;
        [Min(0f)] public float windowShakeSeconds = 0.35f;

        private static MomentJuiceSettings _loaded;

        /// <summary>The asset, or a copy with the defaults when there is none.</summary>
        public static MomentJuiceSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MomentJuiceSettings>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<MomentJuiceSettings>();
            return _loaded;
        }

#if UNITY_EDITOR
        private const string AssetPath = "Assets/_Game/Resources/MomentJuiceSettings.asset";
        private const string BurstPath = "Assets/Magic Pig Games (Infinity PBR)/Archanor Polygon Arsenal/Particles/Impacts & Explosions/Polygon Arsenal - Energy Nova Yellow Impact.prefab";
        private const string WindowCuePath = "Assets/_Imports/CasePortman/UI/Unlock_02.wav";
        private const string BounceCuePath = "Assets/_Imports/ShiftJamMix/launch_twang (GameBurp Twang Spring 16).wav";

        /// <summary>Makes Resources/MomentJuiceSettings with the picks (or fills in an empty pick on the one there is). A
        /// pick already set is left as he set it. Also the batch's way in (-executeMethod ShiftJam.MomentJuiceSettings.Make).</summary>
        [MenuItem("Shift Jam/FX/Make Moment Juice Settings (D-0296)")]
        public static void Make()
        {
            var s = AssetDatabase.LoadAssetAtPath<MomentJuiceSettings>(AssetPath);
            bool made = s == null;
            if (made)
            {
                s = CreateInstance<MomentJuiceSettings>();
                AssetDatabase.CreateAsset(s, AssetPath);
            }
            if (s.windowBurst == null) s.windowBurst = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath);
            if (s.windowCue == null) s.windowCue = AssetDatabase.LoadAssetAtPath<AudioClip>(WindowCuePath);
            if (s.bounceCue == null) s.bounceCue = AssetDatabase.LoadAssetAtPath<AudioClip>(BounceCuePath);
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            _loaded = null;
            Debug.Log($"[MomentJuice D-0296] {(made ? "made" : "filled")} {AssetPath}: burst {(s.windowBurst != null ? s.windowBurst.name : "MISSING")}, " +
                      $"window cue {(s.windowCue != null ? s.windowCue.name : "MISSING")}, bounce cue {(s.bounceCue != null ? s.bounceCue.name : "MISSING")}", s);
        }
#endif
    }
}
