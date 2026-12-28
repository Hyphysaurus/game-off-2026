#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0628: the treasure chests of the house, each with its item, under a root of their own, so that building a place again (the treehouse) leaves them
    /// alone. The first: the jetpack on the treehouse's top shelf. Only the spring shoes get a toy up there, so what the shoes open stays theirs to open.
    /// </summary>
    public static class TreasureLander
    {
        private const string Tag = "[Treasure]", RootName = "Treasure chests (D-0628)";

        /// <summary>Beside the top shelf's star, as a place over the oak's foot; its front to the way he comes.</summary>
        private static readonly Vector3 TopShelf = TreehouseLander.Foot + new Vector3(-82.4f, TreehouseLander.Deck + TreehouseLander.TopShelf, 49.4f);

        [MenuItem("Shift Jam/House/Treasure Chests: Put Them Again (D-0628)")] public static void LandMenu() => Debug.Log(Land());

        public static string Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MiniGameLanding.ScenePath) { if (!Application.isBatchMode) return Tag + " Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return Tag + " Greybox has unsaved changes: nothing done (save or revert them first).";
            var item = AssetDatabase.LoadAssetAtPath<TreasureItem>("Assets/_Game/Resources/Treasure/jetpack.asset"); if (item == null || item.model == null || item.chest == null) return Tag + " the jetpack's treasure item is missing a part: nothing done.";
            Physics.SyncTransforms(); if (!Physics.Raycast(TopShelf + Vector3.up * 2f, Vector3.down, out RaycastHit wood, 4f, ~0, QueryTriggerInteraction.Ignore)) return Tag + " no shelf under the chest: nothing done.";
            foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToList()) Object.DestroyImmediate(old);
            var root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); var chest = new GameObject("Treasure chest (jetpack)"); chest.transform.SetParent(root.transform, false);
            chest.transform.SetPositionAndRotation(wood.point, Quaternion.LookRotation(Vector3.back)); chest.AddComponent<TreasureChest>().Fit(item, tryOut: false);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return $"{Tag} LANDED: the jetpack's chest at {wood.point} on {wood.collider.name}.";
        }
    }
}
#endif
