#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Feet on the ground (D-0614): makes Resources/Feet and switches Unity's IK pass on in the base layer of the player's and the
    /// neighbours' controllers. The builders of those controllers call Pass too, so a rebuild keeps it. Safe to run again.</summary>
    internal static class FeetLander
    {
        private const string Settings = "Assets/_Game/Resources/Feet.asset";
        private static readonly string[] Controllers =
        {
            "Assets/_Game/Animation/PlayerMale.controller", "Assets/_Game/Animation/PlayerFemale.controller", HouseCharacterPieces.ControllerPath,
        };

        [MenuItem("Shift Jam/Animation/Land Feet On The Ground")]
        internal static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { Debug.LogWarning("FeetLander: not while playing or compiling."); return; }
            if (AssetDatabase.LoadAssetAtPath<FeetSettings>(Settings) == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<FeetSettings>(), Settings);
            foreach (string path in Controllers)
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (c == null) { Debug.LogWarning("FeetLander: no controller at " + path); continue; }
                if (Pass(c)) { EditorUtility.SetDirty(c); AssetDatabase.SaveAssetIfDirty(c); Debug.Log("FeetLander: IK pass on in " + path); }
            }
        }

        /// <summary>The IK pass on in the base layer. True when it was off.</summary>
        internal static bool Pass(AnimatorController c)
        {
            AnimatorControllerLayer[] layers = c.layers; if (layers[0].iKPass) return false;
            layers[0].iKPass = true; c.layers = layers;   // layers come back as copies: write them back
            return true;
        }
    }
}
#endif
