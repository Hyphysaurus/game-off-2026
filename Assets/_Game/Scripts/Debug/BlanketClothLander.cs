#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>D-0371 (see BlanketCloth): in Greybox, the fort's blanket as one cloth, measured from the old carpet pieces
    /// (the crown and the two folds) and the four chairs it rests on; the old pieces' looks hidden (their colliders stay: the
    /// fort's roof and sides are as solid as before). Re-run safe. Shift Jam > House > Land Blanket Cloth (D-0371).</summary>
    public static class BlanketClothLander
    {
        private const string Tag = "[Blanket]";
        private const string RootName = "Blanket cloth (D-0371)";

        [MenuItem("Shift Jam/House/Land Blanket Cloth (D-0371)")]
        public static void Land()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }
            Transform fort = Objectives.Resolve(scene, "Environment/Zones/Downstairs/BlanketFort");
            Renderer crown = fort != null ? fort.Find("Blanket crown")?.GetComponent<Renderer>() : null;
            Renderer foldL = fort != null ? fort.Find("Left blanket fold")?.GetComponent<Renderer>() : null;
            Renderer foldR = fort != null ? fort.Find("Right blanket fold")?.GetComponent<Renderer>() : null;
            if (crown == null || foldL == null || foldR == null) { Debug.LogWarning($"{Tag} NOT: the fort's blanket pieces are missing"); return; }
            // the old looks back on for measuring (a re-run)
            crown.enabled = foldL.enabled = foldR.enabled = true;
            Bounds c = crown.bounds, l = foldL.bounds, r = foldR.bounds;
            if (l.center.x > r.center.x) { var t = l; l = r; r = t; }
            var chairs = fort.Cast<Transform>().Where(t => t.name.StartsWith("Playroom chair")).Select(t => t.GetComponent<Renderer>()).Where(x => x != null)
                .Select(x => new Rect(x.bounds.min.x, x.bounds.min.z, x.bounds.size.x, x.bounds.size.z)).ToArray();

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var go = new GameObject(RootName);
            go.AddComponent<MeshFilter>();
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = crown.sharedMaterial;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            var cloth = go.AddComponent<BlanketCloth>();
            cloth.Setup(c.max.y, c.min.x, c.max.x, c.min.z, c.max.z, l.min.x, r.max.x, Mathf.Min(l.min.y, r.min.y), chairs);
            EditorUtility.SetDirty(cloth);
            crown.enabled = foldL.enabled = foldR.enabled = false;   // the cloth is the look now; the pieces stay solid
            EditorUtility.SetDirty(crown); EditorUtility.SetDirty(foldL); EditorUtility.SetDirty(foldR);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"{Tag} LANDED: crown {c.min}..{c.max}, hems at x {l.min.x:F1} / {r.max.x:F1}, y {Mathf.Min(l.min.y, r.min.y):F1}; {chairs.Length} chairs held; the old pieces' looks hidden.");
        }
    }
}
#endif
