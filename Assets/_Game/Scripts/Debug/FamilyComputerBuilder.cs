#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Fits the pack CRT and play spot to Greybox's existing Playroom workstation.</summary>
    public static class FamilyComputerBuilder
    {
        private const string Menu = "Shift Jam/House/Land Family Computer (Paddle Rally)";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string ResourcesFolder = "Assets/_Game/Resources";
        private const string SettingsPath = ResourcesFolder + "/" + FamilyComputerSettings.ResourceName + ".asset";
        private const string ShiftSettingsPath = "Assets/_Game/Data/ShiftSettings.asset";
        private const string Pack = "Assets/_Imports/ithappy/Playroom/";
        private const string MonitorPath = Pack + "Prefabs/Other/Computer_Display_01.prefab";
        private const string GlassMaterialPath = Pack + "Materials/Display.mat";
        private const string KitName = "Family Computer (Paddle Rally)";
        private const string ScreenName = "Computer_Display_01_Screen";
        private const float FullMonitorScale = 1f;
        private const float SmallestMonitorScale = 0.70f;
        private const float MonitorScaleStep = 0.075f;
        private const float GlassInset = 0.96f;
        private const float GlassOffsetFraction = 0.003f;
        private const float SpotWidth = 0.46f;
        private const float SpotDepth = 0.82f;
        private const float SpotOutset = 0.49f;
        private const float SpotHeight = 0.94f;
        private const float SpotElevation = 0.51f;
        private const int SlotsAcross = 13;
        private const int SlotsDeep = 7;
        private static readonly string[] DeskProps =
        {
            "Computer", "Keyboard", "Globe", "DeskLamp", "Mouse", "Mug", "Marker", "Marker2", "Note", "Calc", "CoreB_Shrink", "Glider_Desk"
        };
        private static readonly string[] FloorProps = { "Chair", "Ruler", "Box12a", "Box24", "Box12", "Ramp1", "Ramp2", "Ramp3" };

        /// <summary>Menu entry for <see cref="Land"/>.</summary>
        [MenuItem(Menu)]
        public static void LandMenu() => Debug.Log(Land());

        /// <summary>Rebuilds only this station in the active Greybox. Marks it dirty, never opens or saves it.</summary>
        public static string Land()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.path != ScenePath)
                return "[Family Computer] Not landed: open Greybox in Edit Mode first.";

            Transform room = FindPlayroom(scene);
            Transform desk = room != null ? room.Find("Table") : null;
            Transform tower = room != null ? room.Find("Computer") : null;
            Transform chair = room != null ? room.Find("Chair") : null;
            Transform keyboard = room != null ? room.Find("Keyboard") : null;
            if (desk == null || tower == null || keyboard == null || chair == null || !TryBounds(desk, desk, out Bounds deskSize) ||
                !TryBounds(chair, desk, out Bounds chairSize) || !TryBounds(keyboard, desk, out Bounds keysSize))
                return "[Family Computer] Not landed: Greybox's Playroom table, tower, keyboard or chair is missing.";

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonitorPath);
            Material glassMaterial = AssetDatabase.LoadAssetAtPath<Material>(GlassMaterialPath);
            ShiftSettings shift = AssetDatabase.LoadAssetAtPath<ShiftSettings>(ShiftSettingsPath);
            if (prefab == null || glassMaterial == null || shift == null || shift.kidScale <= 0f)
                return "[Family Computer] Not landed: missing the ithappy CRT/display material or kid-scale settings.";
            if (!TryGlass(prefab, glassMaterial, out Bounds glass, out float glassFront))
                return "[Family Computer] Not landed: cannot find the display glass submesh on the imported CRT.";
            int triggerLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (triggerLayer < 0) return "[Family Computer] Not landed: missing the Ignore Raycast layer.";

            float deskFront = chairSize.center.z >= deskSize.center.z ? 1f : -1f;
            Vector3 front = desk.TransformDirection(Vector3.forward * deskFront);
            Vector3 up = desk.up;
            float approachX = ApproachX(room, desk, deskSize, chairSize, keysSize, deskFront, shift.kidScale);
            List<Bounds> obstacles = Measure(room, desk, DeskProps);
            Transform previous = room.Find(KitName);
            if (previous != null && previous.GetComponentInChildren<FamilyComputer>(true) == null)
                return $"[Family Computer] Not landed: '{KitName}' is already used by another object.";
            if (AssetDatabase.LoadMainAssetAtPath(SettingsPath) != null && AssetDatabase.LoadAssetAtPath<FamilyComputerSettings>(SettingsPath) == null)
                return $"[Family Computer] Not landed: another asset occupies {SettingsPath}.";

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Land Family Computer");
            try
            {
                GameObject root = MakeChild(room, KitName);
                var monitor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                Undo.RegisterCreatedObjectUndo(monitor, "Place imported family CRT");
                monitor.transform.rotation = Quaternion.LookRotation(glassFront * front, up);
                monitor.transform.position = desk.position;
                monitor.transform.localScale = Vector3.one;
                if (!TryBounds(monitor.transform, desk, out Bounds monitorSize)) throw new InvalidOperationException("The CRT has no visible mesh.");

                Vector3 monitorAt = TabletopPosition(deskSize, keysSize, monitorSize, obstacles, approachX, deskFront, shift.kidScale, out float modelScale);
                monitor.transform.localScale = Vector3.one * modelScale;
                monitor.transform.position = desk.TransformPoint(monitorAt);
                Transform screen = monitor.transform.Find(ScreenName);
                GameObject display = MakeChild(root.transform, "Paddle Rally Screen Anchor");
                display.layer = screen.gameObject.layer;
                display.transform.SetPositionAndRotation(screen.TransformPoint(new Vector3(glass.center.x, glass.center.y,
                    (glassFront > 0f ? glass.max.z : glass.min.z) + glassFront * glass.size.x * GlassOffsetFraction)),
                    Quaternion.LookRotation(-screen.TransformDirection(Vector3.forward * glassFront), screen.up));
                Vector3 displayScale = new Vector3(glass.size.x * Mathf.Abs(screen.lossyScale.x) * GlassInset / FamilyComputerDisplay.Width,
                    glass.size.y * Mathf.Abs(screen.lossyScale.y) * GlassInset / FamilyComputerDisplay.Height, 1f);
                // The anchor is independent of the prefab: no override of the pack's mesh, materials or colliders.
                Vector3 parentScale = root.transform.lossyScale;
                display.transform.localScale = new Vector3(displayScale.x / parentScale.x, displayScale.y / parentScale.y, 1f / parentScale.z);

                float deskEdge = deskFront > 0f ? deskSize.max.z : deskSize.min.z;
                float deskHeight = deskSize.size.y;
                float kid = shift.kidScale;
                GameObject use = MakeChild(root.transform, "Paddle Rally Play Spot");
                use.layer = triggerLayer;
                use.transform.SetPositionAndRotation(desk.TransformPoint(new Vector3(approachX,
                    deskSize.min.y + deskHeight * SpotElevation, deskEdge + deskFront * kid * SpotOutset)), Quaternion.LookRotation(front, up));
                FamilyComputer station = Undo.AddComponent<FamilyComputer>(use);
                var box = use.GetComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(kid * SpotWidth, deskHeight * SpotHeight, kid * SpotDepth);
                var serialized = new SerializedObject(station);
                serialized.FindProperty("screenAnchor").objectReferenceValue = display.transform;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                if (AssetDatabase.LoadAssetAtPath<FamilyComputerSettings>(SettingsPath) == null)
                {
                    var settings = ScriptableObject.CreateInstance<FamilyComputerSettings>();
                    AssetDatabase.CreateAsset(settings, SettingsPath);
                }
                if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undo);
                return $"[Family Computer] Landed {KitName} under /Room/Course/R4_Playroom. CRT {monitor.transform.position} (scale {modelScale:0.00}), play spot {use.transform.position}. Greybox changed, not saved. Tuning: {SettingsPath}.";
            }
            catch (Exception exception)
            {
                Undo.RevertAllDownToGroup(undo);
                return "[Family Computer] Not landed: " + exception.Message;
            }
        }

        private static Transform FindPlayroom(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "Room") return root.transform.Find("Course/R4_Playroom");
            return null;
        }

        private static GameObject MakeChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            return go;
        }

        private static bool TryGlass(GameObject prefab, Material material, out Bounds glass, out float front)
        {
            glass = default;
            front = 1f;
            Transform screen = prefab.transform.Find(ScreenName);
            if (screen == null || !screen.TryGetComponent(out MeshFilter filter) || !screen.TryGetComponent(out MeshRenderer renderer)) return false;
            Mesh mesh = filter.sharedMesh;
            int index = Array.IndexOf(renderer.sharedMaterials, material);
            if (mesh == null || index < 0 || index >= mesh.subMeshCount) return false;

            using (var data = MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                Mesh.MeshData geometry = data[0];
                int count = geometry.GetSubMesh(index).indexCount;
                if (count == 0) return false;
                using (var indices = new NativeArray<int>(count, Allocator.Temp))
                using (var vertices = new NativeArray<Vector3>(geometry.vertexCount, Allocator.Temp))
                {
                    geometry.GetIndices(indices, index);
                    geometry.GetVertices(vertices);
                    glass = new Bounds(vertices[indices[0]], Vector3.zero);
                    foreach (int vertex in indices) glass.Encapsulate(vertices[vertex]);
                }
            }
            front = glass.center.z >= mesh.bounds.center.z ? 1f : -1f;
            return glass.size.x > 0f && glass.size.y > 0f;
        }

        private static List<Bounds> Measure(Transform room, Transform frame, string[] names)
        {
            var results = new List<Bounds>();
            foreach (string name in names)
            {
                Transform prop = room.Find(name);
                if (prop != null && TryBounds(prop, frame, out Bounds box)) results.Add(box);
            }
            return results;
        }

        private static bool TryBounds(Transform subject, Transform frame, out Bounds box)
        {
            box = default;
            bool found = false;
            foreach (MeshFilter mesh in subject.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh == null || !mesh.TryGetComponent(out MeshRenderer _)) continue;
                Bounds local = mesh.sharedMesh.bounds;
                Matrix4x4 matrix = frame.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = matrix.MultiplyPoint3x4(new Vector3((corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y, (corner & 4) == 0 ? local.min.z : local.max.z));
                    if (!found) { box = new Bounds(point, Vector3.zero); found = true; }
                    else box.Encapsulate(point);
                }
            }
            return found;
        }

        private static float ApproachX(Transform room, Transform desk, Bounds table, Bounds chair, Bounds keyboard, float front, float kid)
        {
            List<Bounds> obstacles = Measure(room, desk, FloorProps);
            float edge = front > 0f ? table.max.z : table.min.z;
            float bestScore = float.PositiveInfinity;
            float best = table.center.x;
            for (int i = 0; i < SlotsAcross; i++)
            {
                float x = Mathf.Lerp(table.min.x + kid * SpotWidth * 0.5f, table.max.x - kid * SpotWidth * 0.5f, i / (SlotsAcross - 1f));
                var approach = new Bounds(new Vector3(x, table.min.y + chair.size.y * 0.5f, edge + front * kid * SpotOutset),
                    new Vector3(kid * SpotWidth, chair.size.y, kid * SpotDepth));
                float score = Mathf.Abs(x - keyboard.center.x) * 0.12f;
                foreach (Bounds obstacle in obstacles) score += Overlap(approach, obstacle) * 2f;
                if (score < bestScore) { bestScore = score; best = x; }
            }
            return best;
        }

        private static Vector3 TabletopPosition(Bounds desk, Bounds keys, Bounds unitMonitor, List<Bounds> obstacles,
            float approachX, float front, float kid, out float bestScale)
        {
            float margin = kid * 0.025f;
            float bestCost = float.PositiveInfinity;
            Vector3 best = default;
            bestScale = FullMonitorScale;
            for (int scaleIndex = 0; scaleIndex <= 4; scaleIndex++)
            {
                float scale = Mathf.Max(SmallestMonitorScale, FullMonitorScale - scaleIndex * MonitorScaleStep);
                Vector3 extents = unitMonitor.extents * scale;
                float minX = desk.min.x + extents.x + margin, maxX = desk.max.x - extents.x - margin;
                float minZ = desk.min.z + extents.z + margin, maxZ = desk.max.z - extents.z - margin;
                if (minX > maxX || minZ > maxZ) continue;
                for (int x = 0; x < SlotsAcross; x++)
                for (int z = 0; z < SlotsDeep; z++)
                {
                    var center = new Vector3(Mathf.Lerp(minX, maxX, x / (SlotsAcross - 1f)), desk.max.y + extents.y,
                        Mathf.Lerp(minZ, maxZ, z / (SlotsDeep - 1f)));
                    var footprint = new Bounds(center, extents * 2f);
                    float behindKeys = (keys.center.z - center.z) * front;
                    float cost = Mathf.Abs(center.x - approachX) * 0.18f + (FullMonitorScale - scale) * kid * 0.6f +
                        Mathf.Max(0f, keys.extents.z * 0.6f - behindKeys) * 2f;
                    foreach (Bounds obstacle in obstacles)
                        cost += Overlap(footprint, obstacle) * Mathf.Min(1f, obstacle.size.y / (kid * 0.14f));
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    bestScale = scale;
                    best = center - unitMonitor.center * scale;
                }
            }
            if (float.IsPositiveInfinity(bestCost)) throw new InvalidOperationException("The CRT footprint does not fit on the existing desk.");
            return best;
        }

        private static float Overlap(Bounds a, Bounds b)
        {
            if (!a.Intersects(b)) return 0f;
            float x = Mathf.Max(0f, Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x));
            float z = Mathf.Max(0f, Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z));
            return x * z;
        }
    }
}
#endif
