#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0333, his "i dont want to see fans oriented like this anymore" (a screenshot: the updraft fan stood up like a desk
    /// fan blowing sideways while its wind lifts straight up): every UpdraftFan lies on its back, blades flat, facing the
    /// ceiling, so it reads as blowing up. Measured, not guessed: the fan's blades are its flattest large part; of the
    /// quarter turns, the one that points the blades' thin side up with the blades over the base is kept; the model is then
    /// set down on its feet (its lowest point at the piece's floor) and centred over the wind column. Done to the piece
    /// (Prefabs/Pieces/Traversal/UpdraftFan) and every copy in Greybox (their Fan child set the same way). The bedroom's
    /// summit fan moves clear of the claw machine. Re-run safe. Shift Jam > Polish > Land Fan Orientation (D-0333).
    /// </summary>
    public static class FanOrientLander
    {
        private const string Piece = "Assets/_Game/Prefabs/Pieces/Traversal/UpdraftFan.prefab";
        private static readonly Vector3[] Turns =
        {
            Vector3.zero, new Vector3(-90f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, 90f),
            new Vector3(0f, 0f, -90f), new Vector3(180f, 0f, 0f), new Vector3(-90f, 90f, 0f), new Vector3(90f, 90f, 0f),
        };

        [MenuItem("Shift Jam/Polish/Land Fan Orientation (D-0333)")]
        public static void Land()
        {
            var log = new StringBuilder();
            GameObject root = PrefabUtility.LoadPrefabContents(Piece);
            Transform fan = root.transform.Find("Fan");
            if (fan == null) { Debug.LogWarning("[FanOrient] NOT: no Fan in the piece"); PrefabUtility.UnloadPrefabContents(root); return; }
            Lay(fan, root.transform, log);
            Quaternion rot = fan.localRotation; Vector3 pos = fan.localPosition;
            var shown = new System.Collections.Generic.HashSet<string>(fan.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).Select(r => r.name));
            PrefabUtility.SaveAsPrefabAsset(root, Piece);
            PrefabUtility.UnloadPrefabContents(root);

            var scene = EditorSceneManager.GetActiveScene();
            int n = 0;
            foreach (Updraft up in Object.FindObjectsByType<Updraft>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform pieceRoot = up.transform.parent;
                Transform f = pieceRoot != null ? pieceRoot.Find("Fan") : null;
                if (f == null) continue;
                f.localRotation = rot; f.localPosition = pos;
                Renderer[] mine = f.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in mine) r.enabled = shown.Contains(r.name);
                EditorUtility.SetDirty(f);
                n++;
            }
            Transform summit = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Fan to the claw machine's top");
            if (summit != null) { summit.position = new Vector3(-46f, summit.position.y, 95f); EditorUtility.SetDirty(summit); log.AppendLine("[FanOrient] the bedroom summit fan moved to x -46 (clear of the claw machine)"); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"[FanOrient] {n} fan(s) in {scene.name} set the same way");
            Debug.Log(log.ToString());
        }

        /// <summary>Turns <paramref name="fan"/> so its blades lie flat facing up over its base, then sets it on the piece's floor
        /// centred over the piece's middle.</summary>
        private static void Lay(Transform fan, Transform piece, StringBuilder log)
        {
            Renderer[] rs = fan.GetComponentsInChildren<Renderer>(true);
            // the blades: the flattest of the large parts (by their own mesh, so the test does not depend on the turn)
            Renderer blades = null; float flattest = float.MaxValue;
            float biggest = rs.Max(r => r.bounds.size.magnitude);
            foreach (Renderer r in rs)
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                Vector3 sz = Vector3.Scale(mf.sharedMesh.bounds.size, r.transform.lossyScale);
                float big = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z)), small = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z));
                if (big < biggest * 0.35f) continue;
                float flat = small / Mathf.Max(1e-4f, big);
                if (flat < flattest) { flattest = flat; blades = r; }
            }
            if (blades == null) { log.AppendLine("[FanOrient] NOT: no blades found"); return; }
            Quaternion bestTurn = fan.localRotation; float bestScore = float.MaxValue;
            foreach (Vector3 e in Turns)
            {
                fan.localRotation = Quaternion.Euler(e);
                Bounds bb = blades.bounds, all = Whole(rs);
                float thinY = bb.size.y / Mathf.Max(1e-4f, Mathf.Max(bb.size.x, bb.size.z));   // small = flat, facing up
                float headUp = bb.center.y >= all.center.y ? 0f : 1f;                        // blades over the base
                float score = thinY + headUp;
                if (score < bestScore) { bestScore = score; bestTurn = fan.localRotation; }
            }
            fan.localRotation = bestTurn;
            // D-0333 follow-up (his "fan orientation still needs fixing"; the render showed the desk fan's base standing on its
            // edge beside the head, held out on its neck): only the head is shown, set flat on the floor facing up. The base
            // and neck (every renderer that is not the blades or the blades' cap) are hidden; their colliders too.
            Renderer cap = rs.Where(r => r != blades && r.name.Contains("Cap")).OrderByDescending(r => r.bounds.size.magnitude).FirstOrDefault();
            foreach (Renderer r in rs)
            {
                bool head = r == blades || r == cap;
                r.enabled = head;
                foreach (Collider c in r.GetComponents<Collider>()) c.enabled = head;
            }
            rs = rs.Where(r => r.enabled).ToArray();
            Bounds w = Whole(rs);
            Vector3 floor = piece.position;
            fan.position += new Vector3(floor.x - w.center.x, floor.y - w.min.y, floor.z - w.center.z);
            log.AppendLine($"[FanOrient] blades = '{blades.name}'; the fan turned to {bestTurn.eulerAngles} (score {bestScore:F2}), set on its feet at the piece's middle");
        }

        private static Bounds Whole(Renderer[] rs)
        {
            Bounds b = rs[0].bounds; foreach (Renderer r in rs) b.Encapsulate(r.bounds); return b;
        }
    }
}
#endif
