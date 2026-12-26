#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Moves one root of the house scene into a scene file of its own, which HouseParts merges back at Play.
    /// Saves both scenes. Check The Scene before and after.</summary>
    public static class HouseSplit
    {
        private const string House = "Assets/_Game/Scenes/Greybox.unity";
        private const string HolderName = "House Parts";

        public static bool IsSplit(string part) =>
            Object.FindObjectsByType<HouseParts>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(h => h.Parts.Contains(part));

        [MenuItem("Shift Jam/House/Split Out The Street")]
        public static void Street() => Split("Street (D-0583)", "Street");

        public static void Split(string rootName, string part)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene house = EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
            GameObject root = house.GetRootGameObjects().FirstOrDefault(g => g.name == rootName);
            if (root == null) { Debug.LogError($"[HouseSplit] no root '{rootName}' in the house: nothing done"); return; }

            string path = HouseParts.PathOf(part);
            if (System.IO.File.Exists(path)) { Debug.LogError($"[HouseSplit] {path} is already there: nothing done"); return; }
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/House")) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "House");

            Scene own = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.MoveGameObjectToScene(root, own);
            if (!EditorSceneManager.SaveScene(own, path)) { Debug.LogError($"[HouseSplit] could not save {path}: the house is not saved"); return; }

            HouseParts holder = house.GetRootGameObjects().Select(g => g.GetComponent<HouseParts>()).FirstOrDefault(h => h != null);
            if (holder == null)
            {
                var go = new GameObject(HolderName);
                SceneManager.MoveGameObjectToScene(go, house);
                holder = go.AddComponent<HouseParts>();
            }
            var serialized = new SerializedObject(holder);
            SerializedProperty names = serialized.FindProperty("parts");
            names.arraySize++;
            names.GetArrayElementAtIndex(names.arraySize - 1).stringValue = part;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != path)) { scenes.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = scenes.ToArray(); }

            EditorSceneManager.CloseScene(own, true);
            EditorSceneManager.MarkSceneDirty(house);
            Debug.Log($"[HouseSplit] '{rootName}' moved to {path}; house saved {EditorSceneManager.SaveScene(house)}");
        }
    }
}
#endif
