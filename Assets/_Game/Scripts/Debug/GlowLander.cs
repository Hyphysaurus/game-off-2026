#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// One place for how much bright things glow, in the house and outside (D-0636). Gaia's volume over the garden and the house's grade, which was made from
    /// it (D-0285), both set the bloom to 5, where the game's own look has 0.35: sunlit walls, stalls and the player burnt out. This volume lies over both and
    /// says nothing but the bloom. Tune it in Data/Atmosphere/Glow.asset; switch the object "Glow" off for the old look.
    /// </summary>
    public static class GlowLander
    {
        private const string Asset = "Assets/_Game/Data/Atmosphere/Glow.asset", Named = "Glow";
        private const float First = 0.8f, Over = 2f;   // the garden's volume is 0, the house's grade 1

        [MenuItem("Shift Jam/House/Glow: One Setting In And Out (D-0636)")]
        public static void Land()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Asset);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, Asset); Bloom bloom = profile.Add<Bloom>(false); bloom.name = nameof(Bloom); bloom.intensity.Override(First);
                AssetDatabase.AddObjectToAsset(bloom, profile); EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            }
            GameObject g = null; foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == Named && root.GetComponent<Volume>() != null) g = root; if (g == null) g = new GameObject(Named);
            Volume v = g.GetComponent<Volume>(); if (v == null) v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = Over; v.weight = 1f; v.sharedProfile = profile;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); Debug.Log($"[Glow] bloom {(profile.TryGet(out Bloom now) ? now.intensity.value : -1f)} over the house and the garden, saved");
        }
    }
}
#endif
