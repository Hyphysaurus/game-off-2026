#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0380, his "that fan is still in a weird orientation.. the bottom portion of that is the base seems to be missing?".
    /// D-0333 had laid the whole desk fan on its back and hidden its stand, leaving a head lying on the floor. Now the fan
    /// stands as a fan does: its stand upright on the floor (every part shown again) and only its head tilted back a quarter
    /// turn, so the blades face the ceiling and read as blowing up. The head's blades sit over the wind column's middle.
    /// Done to the piece (Prefabs/Pieces/Traversal/UpdraftFan) and every copy in Greybox. Re-run safe.
    /// Shift Jam > Polish > Land Standing Fans (D-0380).
    /// </summary>
    public static class FanStandLander
    {
        private const string Piece = "Assets/_Game/Prefabs/Pieces/Traversal/UpdraftFan.prefab";
        private const string Head = "Fan_Cap_01";
        private static readonly Vector3 HeadTilt = new Vector3(-90f, 0f, 0f);   // the head's front (+z) turned to face up

        [MenuItem("Shift Jam/Polish/Land Standing Fans (D-0380)")]
        public static void Land()
        {
            var log = new StringBuilder();
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning("[FanStand] the scene has unsaved changes: nothing done."); return; }
            GameObject root = PrefabUtility.LoadPrefabContents(Piece);
            Transform pf = root.transform.Find("Fan");
            if (pf != null) { Stand(pf, root.transform, log); PrefabUtility.SaveAsPrefabAsset(root, Piece); }
            else log.AppendLine("[FanStand] NOT: no Fan in the piece");
            PrefabUtility.UnloadPrefabContents(root);

            int n = 0;
            foreach (Updraft up in Object.FindObjectsByType<Updraft>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform pieceRoot = up.transform.parent;
                Transform f = pieceRoot != null ? pieceRoot.Find("Fan") : null;
                if (f == null) continue;
                Stand(f, pieceRoot, log);
                n++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"[FanStand] LANDED: {n} fan(s) in {scene.name} stand on their bases, heads up");
            Debug.Log(log.ToString());
        }

        private static void Stand(Transform fan, Transform piece, StringBuilder log)
        {
            Undo.RecordObject(fan, "stand fan");
            fan.localRotation = Quaternion.identity;   // the desk fan as modelled: upright on its stand
            foreach (Renderer r in fan.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                foreach (Collider c in r.GetComponents<Collider>()) c.enabled = true;
            }
            Transform head = fan.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == Head);
            if (head == null) { log.AppendLine($"[FanStand] NOT: no {Head} under {piece.name}"); return; }
            Undo.RecordObject(head, "tilt head");
            head.localRotation = Quaternion.Euler(HeadTilt);
            Renderer[] rs = fan.GetComponentsInChildren<Renderer>(true);
            Bounds all = rs[0].bounds; foreach (Renderer r in rs) all.Encapsulate(r.bounds);
            Renderer[] hr = head.GetComponentsInChildren<Renderer>(true);
            Bounds hb = hr[0].bounds; foreach (Renderer r in hr) hb.Encapsulate(r.bounds);
            Vector3 floor = piece.position;
            fan.position += new Vector3(floor.x - hb.center.x, floor.y - all.min.y, floor.z - hb.center.z);
            EditorUtility.SetDirty(fan); EditorUtility.SetDirty(head);
            log.AppendLine($"[FanStand] {piece.name}: stand upright, head tilted up, {all.size.y:F1} tall, head over the column");
        }
    }
}
#endif
