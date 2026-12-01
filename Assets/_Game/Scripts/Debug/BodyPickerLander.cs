#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0329: points PlayerBodySettings > Picker Controller at the house characters' controller (Idle, Wave,
    /// LookAround), for the "Who are you?" stage. Shift Jam > Polish > Land Body Picker (D-0329); re-run safe.</summary>
    public static class BodyPickerLander
    {
        private const string Controller = "Assets/_Game/Animation/HouseCharacter.controller";

        [MenuItem("Shift Jam/Polish/Land Body Picker (D-0329)")]
        public static void Land()
        {
            var s = PlayerBodySettings.Load();
            var c = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Controller);
            if (s == null || c == null) { Debug.LogWarning($"[BodyPicker] NOT: settings {(s != null)}, controller {(c != null)}"); return; }
            s.pickerController = c;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BodyPicker] PlayerBodySettings > Picker Controller = {c.name}");
        }
    }
}
#endif
