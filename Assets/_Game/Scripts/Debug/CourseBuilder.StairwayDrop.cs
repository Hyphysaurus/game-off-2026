#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    public static partial class CourseBuilder
    {
        private const string StairDropName = "SprintGapDrop";
        private const string StairDropUndo = "Bind Stairway Hallway Drop";
        private const float StairDropDepth = 1f;
        private const string StairDropGreybox = "Assets/_Game/Scenes/Greybox.unity";

        /// <summary>Binds the drop in the open Greybox only; no rebuild, geometry changes or save.</summary>
        [MenuItem("Shift Jam/House/Bind Stairway Hallway Drop")]
        public static void BindStairwayHallwayDrop()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != StairDropGreybox)
            {
                Debug.LogError($"[{StairDropUndo}] Open Greybox in Edit Mode; nothing changed.");
                return;
            }

            var rooms = scene.GetRootGameObjects().Where(go => go.name == "Room").Take(2).ToArray();
            var room = rooms.Length == 1 ? rooms[0].transform : null;
            var root = room != null ? room.Find(StairRoot) : null;
            var hall = room != null ? room.Find("Course/R3_SkirtingRun") : null;
            if (!BindStairDrop(root, hall))
                Debug.LogError($"[{StairDropUndo}] Need the current Stairway tunnel, hallway checkpoints and Player Respawn; nothing changed.");
        }

        private static bool BindStairDrop(Transform root, Transform hall)
        {
            if (root == null || hall == null || root.Find("TallEndHole/Climbed") == null) return false;
            var scene = root.gameObject.scene;
            var players = scene.GetRootGameObjects().Where(go => go.name == "Player").ToArray();
            var retry = hall.Find("CP_beforeSprint")?.GetComponent<Checkpoint>();
            var tallEnd = hall.Find("CP_tall")?.GetComponent<Checkpoint>();
            if (players.Length != 1 || !players[0].TryGetComponent(out Respawn respawn) || retry == null || tallEnd == null) return false;

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(StairDropUndo);
            Transform marker = root.Find(StairDropName);
            if (marker == null)
            {
                var go = new GameObject(StairDropName);
                Undo.RegisterCreatedObjectUndo(go, StairDropUndo);
                Undo.SetTransformParent(go.transform, root, StairDropUndo);
                marker = go.transform;
                Undo.RecordObject(marker, StairDropUndo);
                marker.SetPositionAndRotation(new Vector3((HallSprint0 + HallSprint1) * 0.5f, -StairDropDepth, LaneZ), Quaternion.identity);
            }
            if (!marker.TryGetComponent(out StairwayDrop drop))
            {
                drop = Undo.AddComponent<StairwayDrop>(marker.gameObject);
                var authored = new SerializedObject(drop);
                authored.FindProperty("entrySize").vector2Value = new Vector2(HallSprint1 - HallSprint0, HallW);
                authored.ApplyModifiedProperties();
            }

            var route = new SerializedObject(drop);
            route.FindProperty("retry").objectReferenceValue = retry;
            route.FindProperty("tallEnd").objectReferenceValue = tallEnd;
            route.ApplyModifiedProperties();
            var player = new SerializedObject(respawn);
            player.FindProperty("stairwayDrop").objectReferenceValue = drop;
            player.ApplyModifiedProperties();
            Undo.CollapseUndoOperations(undo);
            Debug.Log($"[{StairDropUndo}] {marker.name} at {marker.position}: {tallEnd.name} retries at {retry.name} only on a failed first sprint-gap descent. No save performed.");
            return true;
        }
    }
}
#endif
