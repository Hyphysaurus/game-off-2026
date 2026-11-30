#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Lands the 30 Nov UI polish (D-0298..D-0302). Everything it changes is done at run time by the code (the end card,
    /// the paper plane's prompt, the running bedroom count, the ammo by the aim, the coins' finish), so no scene, prefab
    /// or material is touched here. It only makes Resources/UiPolish (the words and numbers he tunes) when it is missing,
    /// and reports what the coins will wear from CollectibleSettings. Safe to run again: an asset already there is kept
    /// as he set it. Run headless with -executeMethod ShiftJam.UiPolishLander.Land, or from Shift Jam > UI.
    /// </summary>
    public static class UiPolishLander
    {
        public const string AssetPath = "Assets/_Game/Resources/" + UiPolishSettings.ResourcePath + ".asset";

        [MenuItem("Shift Jam/UI/Make UI Polish Settings (D-0298..D-0302)")]
        public static void Land()
        {
            var s = AssetDatabase.LoadAssetAtPath<UiPolishSettings>(AssetPath);
            bool made = s == null;
            if (made)
            {
                s = ScriptableObject.CreateInstance<UiPolishSettings>();
                AssetDatabase.CreateAsset(s, AssetPath);
                AssetDatabase.SaveAssets();
            }
            var coins = Resources.Load<CollectibleSettings>(CollectibleSettings.ResourceName);
            string coinWords = coins == null
                ? "no Resources/CollectibleSettings (the coins use the code's defaults: tone down on)"
                : $"coins: tone down {(coins.toneDown ? "ON" : "off")}, tint {ColorUtility.ToHtmlStringRGB(coins.coinTint)}, glow {coins.coinGlow}, shine {coins.coinShine} (CollectibleSettings; the pack's material is untouched)";
            Debug.Log($"[UiPolish] {(made ? "Made" : "Kept (already there)")} {AssetPath}: end title \"{s.endTitle}\", choices \"{s.endChoices}\", " +
                      $"plane words \"{s.planeWords}\" / \"{s.planeHeldWords}\", ammo by the aim {(s.aimAmmo ? "on" : "off")} (offset {s.aimOffset}, " +
                      $"pips up to {s.mostPips}), corner box {(s.compactCorner ? "compact " + s.cornerWidth : "full width")}. {coinWords}. " +
                      "No scene, prefab or material was changed: the end card, the plane prompt, the running bedroom count, the aim " +
                      "ammo and the coins' finish are all made at run time.", s);
        }
    }
}
#endif
