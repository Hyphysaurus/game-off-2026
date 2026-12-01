#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0341: CollectibleSettings > Gem Model = Battle Stadium's diamond, and the counter's words show coins and gems
    /// ("{0}/{1}" coins, then the gems in blue; the kind this size cannot take dimmed). Then the coins are landed again, so
    /// each piece is made as a coin or a gem. Shift Jam > Collectibles > Land Gems (D-0341).</summary>
    public static class GemsLander
    {
        private const string Diamond = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/diamond_001.prefab";

        [MenuItem("Shift Jam/Collectibles/Land Gems (D-0341)")]
        public static void Land()
        {
            var s = AssetDatabase.LoadAssetAtPath<CollectibleSettings>(CollectibleSettings.AssetPath);
            if (s == null) { Debug.LogWarning("[Gems] NOT: no CollectibleSettings"); return; }
            if (s.gemModel == null) s.gemModel = AssetDatabase.LoadAssetAtPath<GameObject>(Diamond);
            s.counterFormat = "{5}{0}/{1}  <color=#6FD0FF>{6}{3}/{4}</color>";
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gems] gem model {(s.gemModel != null ? s.gemModel.name : "MISSING (the coin's model stands in)")}; counter \"{s.counterFormat}\"");
        }
    }
}
#endif
