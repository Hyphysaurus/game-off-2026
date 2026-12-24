#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0563: the yard's colours. Its flowers, 40 in the bed and 60 patches on the lawn, were invisible. The grass tufts shone lime over a dark lawn (their tint: GaiaYardSettings > Grass Tint); the pond and the
    /// stream were milk with a rainbow on it (a sun glint ten times too strong over the whole water, coloured caustics, a clear shallow colour
    /// over orange clay); the house's shaded walls nearly black (the Garden atmosphere's three ambient colours). Sets the assets, not the scene; run again to put them back to these. His to change on the materials.</summary>
    public static class YardLookLander
    {
        private const string Folder = GroundsKit.MaterialFolder + "/";

        [MenuItem("Shift Jam/House/Yard Colours (D-0563)")]
        public static void Land()
        {
            GaiaYardSettings kit = GroundsBuilder.Kit(); kit.grassTint = new Color(0.27f, 0.42f, 0.16f); EditorUtility.SetDirty(kit); int grass = 0;
            foreach (string path in AssetDatabase.FindAssets("Grass_Patch t:Material", new[] { GroundsKit.MaterialFolder }).Select(AssetDatabase.GUIDToAssetPath)) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); m.SetColor("_BaseColor", kit.grassTint); EditorUtility.SetDirty(m); grass++; }
            // every flower was there and none could be seen: their copies had kept the toon shader's alpha (0 to 0.2) and the cut-out drops what is under half
            int flowers = 0; foreach (string path in AssetDatabase.FindAssets("t:Material", new[] { GroundsKit.MaterialFolder }).Select(AssetDatabase.GUIDToAssetPath)) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null || !m.HasProperty("_AlphaClip") || m.GetFloat("_AlphaClip") < 0.5f) continue; Color c = m.GetColor("_BaseColor"); if (c.a >= 1f) continue; c.a = 1f; m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); flowers++; }
            Material water = kit.pondWater; bool all = water != null;
            void Is(string name, float v) { if (water == null) return; if (!water.HasProperty(name)) { all = false; Debug.LogWarning("[YardLook] the water has no " + name); return; } water.SetFloat(name, v); }
            Is("_SunReflectionStrength", 1f); Is("_SunReflectionSize", 0.4f); Is("_CausticsBrightness", 0.2f); Is("_CausticsChromance", 0f); Is("_DepthVertical", 0.35f); Is("_DepthHorizontal", 0.2f);
            if (water != null) { water.SetColor("_ShallowColor", new Color(0.16f, 0.58f, 0.6f, 0.72f)); water.SetColor("_BaseColor", new Color(0.03f, 0.26f, 0.34f, 0.97f)); EditorUtility.SetDirty(water); }
            // the garden's own light on whatever the sun does not reach: its walls were nearly black, and a bright blue came up out of the lawn under every roof
            var air = AssetDatabase.LoadAssetAtPath<AtmosphereProfile>("Assets/_Game/Data/Atmosphere/Garden.asset"); all &= air != null;
            if (air != null) { air.skyColor = new Color(0.64f, 0.69f, 0.73f); air.equatorColor = new Color(0.56f, 0.55f, 0.54f); air.groundColor = new Color(0.34f, 0.36f, 0.28f); EditorUtility.SetDirty(air); }
            AssetDatabase.SaveAssets(); Debug.Log($"[YardLook] {(all && grass >= 4 ? "ok" : "FAILED")}: {grass} grass colours, {flowers} flower and leaf materials to be seen again, the water {(water != null ? water.name : "MISSING")}");
        }
    }
}
#endif
