#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>D-0374, his "we should have some monster slimes to defeat up there!" (the hallway's flat run): copies of the
    /// run's own slime (Flat_Slime: the flat run's monster, already set for the lane) at more places along the run, each
    /// standing on the hallway floor at its spot (its home: where it stands when the game starts). Re-run safe (its copies
    /// named "Flat_Slime (D-0374) N" are made again). Shift Jam > House > Land Hallway Slimes (D-0374).</summary>
    public static class HallSlimesLander
    {
        private const string Tag = "[HallSlimes]";
        private static readonly float[] AlongX = { 105f, 185f };

        [MenuItem("Shift Jam/House/Land Hallway Slimes (D-0374)")]
        public static void Land()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }
            var log = new StringBuilder();
            var all = Object.FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            DarkMonster source = all.FirstOrDefault(m => m.name == "Flat_Slime");
            if (source == null) { Debug.LogWarning($"{Tag} NOT: no Flat_Slime in the hallway"); return; }
            foreach (DarkMonster m in all.Where(m => m.name.StartsWith("Flat_Slime (D-0374)")).ToList()) Object.DestroyImmediate(m.gameObject);
            Transform parent = source.transform.parent;
            float z = source.transform.position.z;
            for (int i = 0; i < AlongX.Length; i++)
            {
                // D-0377: at the run's own slime's height (a floor ray found the floor's underside: the copies fell through)
                Vector3 at = new Vector3(AlongX[i], source.transform.position.y, z);
                GameObject copy = PrefabUtility.GetPrefabInstanceHandle(source.gameObject) != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(PrefabUtility.GetCorrespondingObjectFromSource(source.gameObject), parent)
                    : Object.Instantiate(source.gameObject, parent);
                if (PrefabUtility.GetPrefabInstanceHandle(source.gameObject) != null) PrefabUtility.SetPropertyModifications(copy, PrefabUtility.GetPropertyModifications(source.gameObject));
                copy.name = $"Flat_Slime (D-0374) {i + 1}";
                copy.transform.SetPositionAndRotation(at, source.transform.rotation);
                log.AppendLine($"{Tag} {copy.name} at {copy.transform.position}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{Tag} LANDED and saved.");
            Debug.Log(log.ToString());
        }

    }
}
#endif
