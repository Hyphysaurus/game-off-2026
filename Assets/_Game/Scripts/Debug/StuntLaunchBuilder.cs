#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>Places the optional living-room stunt beside the stair foot, independently of CourseBuilder's StairwayRun.</summary>
    public static class StuntLaunchBuilder
    {
        private const string Greybox = "Assets/_Game/Scenes/Greybox.unity";
        private const string RootName = "StairwayStuntLaunch";
        private const string FloorPath = "Course/Downstairs/Shell/Floor_4_4";
        private const string StairPath = "Course/Downstairs/Dressing/Stairs/Step_1";
        private const string SettingsPath = "Assets/_Game/Resources/" + StuntLaunchSettings.ResourceName + ".asset";
        private const string PiecesPath = "Assets/_Game/Prefabs/Pieces/";
        private const string AssetsPath = "Assets/_Game/";
        private const string UndoName = "Land Stairway Stunt";
        private const float FloorProbe = 8f;
        private const float FloorTolerance = 0.25f;
        private const float LauncherOffset = -24f;
        private const float StationOffset = -30f;
        private const float CushionOffset = 10f;
        private const float CushionSpan = 8.4f;
        private const float CushionEdgeInset = 0.88f;
        private const float SpareLength = 2.8f;
        private const float FabricClearance = 0.035f;
        private const float SignWidth = 9.5f;
        private const float SignHeight = 5.2f;
        private static readonly Vector3 ViewOffset = new Vector3(-17f, 21f, -25f);
        private static readonly Vector3 ViewSubjectOffset = new Vector3(17f, 4.5f, 0f);
        private static readonly Vector3 SignOffset = new Vector3(3f, 6.5f, 7f);
        private static readonly Vector3 TriggerSize = new Vector3(9f, 20f, 14f);

        /// <summary>Replaces only Room/StairwayStuntLaunch in the active, already-open Greybox. Does not open or save a scene.</summary>
        [MenuItem("Shift Jam/House/Land Stairway Stunt")]
        public static void LandStuntLaunch()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded || scene.path != Greybox)
            {
                Debug.LogError("[Stairway Stunt] Open Greybox as the active scene in Edit Mode, then run the maker.");
                return;
            }
            Transform room = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Room")?.transform;
            Transform tile = room != null ? room.Find(FloorPath) : null;
            Transform step = room != null ? room.Find(StairPath) : null;
            Collider walkable = tile != null ? tile.GetComponent<Collider>() : null;
            if (walkable == null || step == null)
            {
                Debug.LogError("[Stairway Stunt] Missing the downstairs Floor_4_4 / Step_1 anchors. Build Downstairs first.");
                return;
            }

            GameObject cannon = AssetDatabase.LoadAssetAtPath<GameObject>(PiecesPath + "Traversal/CarCannon.prefab");
            GameObject cushion = AssetDatabase.LoadAssetAtPath<GameObject>(PiecesPath + "Traversal/PillowPad.prefab");
            GameObject car = AssetDatabase.LoadAssetAtPath<GameObject>(PiecesPath + "Vehicles/CyberCar03.prefab");
            Transform cannonArt = cannon != null ? cannon.transform.Find("Model") : null;
            Transform cannonAxle = cannon != null ? cannon.transform.Find("Barrel") : null;
            Transform cannonMuzzle = cannonAxle != null ? cannonAxle.Find("Muzzle") : null;
            Transform pillowArt = cushion != null ? cushion.transform.Find("Pillow") : null;
            Transform carArt = car != null ? car.transform.Find("Body") : null;
            var keys = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetsPath + "Input/InputSystem_Actions.inputactions");
            var signMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetsPath + "Data/SignCard.mat");
            var signFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetsPath + "Resources/HUD/Fredoka SDF.asset");
            if (cannonArt == null || cannonMuzzle == null || pillowArt == null || carArt == null || keys == null
                || signMaterial == null || signFont == null)
            {
                Debug.LogError("[Stairway Stunt] Missing the cannon, spare car, pillow, sign art or project input actions. Nothing was replaced.");
                return;
            }

            Vector3 launcherAt = tile.position + Vector3.right * LauncherOffset;
            Vector3 stationAt = tile.position + Vector3.right * StationOffset;
            Vector3 cushionAt = tile.position + Vector3.right * CushionOffset;
            Physics.SyncTransforms();
            if (!SampleFloor(walkable, ref launcherAt) || !SampleFloor(walkable, ref stationAt)
                || !SampleFloor(walkable, ref cushionAt) || Mathf.Abs(launcherAt.y - cushionAt.y) > FloorTolerance)
            {
                Debug.LogError("[Stairway Stunt] No level floor in the expected lane beside the stairs. Nothing was replaced.");
                return;
            }

            Transform old = room.Find(RootName);
            Transform root = Point(room, RootName, launcherAt, Quaternion.identity);
            try
            {
                EnsureSettings();
                Transform props = Point(root, "Props", launcherAt, Quaternion.identity);
                Vector3 heading = Vector3.ProjectOnPlane(cushionAt - launcherAt, Vector3.up);
                Transform turntable = Point(props, "Launcher", launcherAt, Quaternion.LookRotation(heading));
                Transform model = CopyVisual(cannonArt, turntable, true);
                Transform barrel = model.Find("cannon_001/cannon_002");
                if (barrel == null) throw new InvalidOperationException("No cannon barrel visual in the source prefab.");
                Transform pivot = Point(turntable, "PitchPivot", launcherAt, Quaternion.identity);
                pivot.localPosition = cannonAxle.localPosition;
                pivot.localRotation = cannonAxle.localRotation;
                Transform muzzle = Point(pivot, "Muzzle", launcherAt, Quaternion.identity);
                muzzle.localPosition = cannonMuzzle.localPosition;
                muzzle.localRotation = cannonMuzzle.localRotation;

                Transform targetRoot = Point(props, "TargetCushion", cushionAt, Quaternion.identity);
                Transform copiedPillow = CopyVisual(pillowArt, targetRoot, false);
                Bounds pillowBounds = FitVisual(copiedPillow, cushionAt, CushionSpan, false);
                Transform target = Point(targetRoot, "ScoreCenter", new Vector3(cushionAt.x,
                    pillowBounds.max.y + FabricClearance, cushionAt.z), Quaternion.identity);

                Transform spare = Point(props, "SpareCar", launcherAt, Quaternion.identity);
                Transform copiedCar = CopyVisual(carArt, spare, true);
                FitVisual(copiedCar, launcherAt, SpareLength, true);
                spare.SetPositionAndRotation(muzzle.position, muzzle.rotation);

                Vector3 cameraAt = launcherAt + ViewOffset;
                Vector3 subject = launcherAt + ViewSubjectOffset;
                Transform view = Point(props, "StuntView", cameraAt, Quaternion.LookRotation(subject - cameraAt));
                TMP_Text sign = MakeSign(props, launcherAt + SignOffset, cameraAt, signFont, signMaterial);
                Transform station = Point(props, "InteractPanel", stationAt, Quaternion.identity);
                station.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                BoxCollider panel = station.gameObject.AddComponent<BoxCollider>();
                panel.isTrigger = true;
                panel.size = TriggerSize;
                panel.center = Vector3.up * (TriggerSize.y * 0.5f);
                station.gameObject.AddComponent<StuntLaunchPlaySpot>();

                var controller = new SerializedObject(root.gameObject.AddComponent<StuntLaunch>());
                controller.FindProperty("pieces").objectReferenceValue = props.gameObject;
                controller.FindProperty("turntable").objectReferenceValue = turntable;
                controller.FindProperty("pitchPivot").objectReferenceValue = pivot;
                controller.FindProperty("barrelArt").objectReferenceValue = barrel;
                controller.FindProperty("muzzle").objectReferenceValue = muzzle;
                controller.FindProperty("spare").objectReferenceValue = spare;
                controller.FindProperty("target").objectReferenceValue = target;
                controller.FindProperty("station").objectReferenceValue = station;
                controller.FindProperty("viewPoint").objectReferenceValue = view;
                controller.FindProperty("cushionHalfSize").vector2Value = new Vector2(pillowBounds.extents.x, pillowBounds.extents.z) * CushionEdgeInset;
                controller.FindProperty("sign").objectReferenceValue = sign;
                controller.FindProperty("actions").objectReferenceValue = keys;
                controller.ApplyModifiedPropertiesWithoutUndo();

                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(UndoName);
                Undo.RegisterCreatedObjectUndo(root.gameObject, UndoName);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                Undo.CollapseUndoOperations(group);
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log($"[Stairway Stunt] Launcher {launcherAt:F2}, panel {stationAt:F2}, cushion score centre {target.position:F2}. "
                    + "Only the dedicated root was built; save Greybox explicitly when ready.", root);
            }
            catch (Exception exception)
            {
                if (root != null) Object.DestroyImmediate(root.gameObject);
                Debug.LogException(exception);
            }
        }

        private static void EnsureSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<StuntLaunchSettings>(SettingsPath) != null) return;
            if (AssetDatabase.LoadMainAssetAtPath(SettingsPath) != null)
                throw new InvalidOperationException("Settings path is occupied by a different asset: " + SettingsPath);
            var settings = ScriptableObject.CreateInstance<StuntLaunchSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        private static bool SampleFloor(Collider floor, ref Vector3 at)
        {
            if (!floor.Raycast(new Ray(at + Vector3.up * FloorProbe, Vector3.down), out RaycastHit hit, FloorProbe * 2f)) return false;
            at.y = hit.point.y;
            return true;
        }

        private static Transform Point(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.SetPositionAndRotation(position, rotation);
            return child;
        }

        // Only meshes/materials cross from the prefab: no bodies, vehicle/launcher behaviours, lights or colliders.
        private static Transform CopyVisual(Transform source, Transform parent, bool includeChildren)
        {
            Transform copy = new GameObject(source.name).transform;
            copy.SetParent(parent, false);
            copy.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            copy.localScale = source.localScale;
            MeshFilter filter = source.GetComponent<MeshFilter>();
            MeshRenderer renderer = source.GetComponent<MeshRenderer>();
            if (filter != null && filter.sharedMesh != null && renderer != null)
            {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var copyRenderer = copy.gameObject.AddComponent<MeshRenderer>();
                copyRenderer.sharedMaterials = renderer.sharedMaterials;
                copyRenderer.enabled = renderer.enabled;
            }
            if (includeChildren)
                foreach (Transform child in source)
                    if (child.gameObject.activeSelf) CopyVisual(child, copy, true);
            return copy;
        }

        private static Bounds FitVisual(Transform art, Vector3 floorCentre, float span, bool useLength)
        {
            Bounds bounds = VisualBounds(art);
            float measuredSpan = useLength ? bounds.size.z : Mathf.Max(bounds.size.x, bounds.size.z);
            if (measuredSpan <= Mathf.Epsilon) throw new InvalidOperationException("Empty visual bounds: " + art.name);
            art.localScale *= span / measuredSpan;
            bounds = VisualBounds(art);
            art.position += floorCentre - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return VisualBounds(art);
        }

        private static Bounds VisualBounds(Transform art)
        {
            var renderers = art.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("No active visual meshes: " + art.name);
            Bounds bounds = renderers[0].bounds;
            foreach (MeshRenderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static TMP_Text MakeSign(Transform parent, Vector3 at, Vector3 cameraAt, TMP_FontAsset font, Material material)
        {
            // TMP reads from its -Z side. Face the same side as the authored shot and the approach from the west.
            var sign = Point(parent, "StuntSign", at, Quaternion.LookRotation(Vector3.ProjectOnPlane(at - cameraAt, Vector3.up)));
            GameObject card = GameObject.CreatePrimitive(PrimitiveType.Cube);
            card.name = "Card";
            Object.DestroyImmediate(card.GetComponent<Collider>());
            card.transform.SetParent(sign, false);
            card.transform.localPosition = Vector3.forward * 0.11f;
            card.transform.localScale = new Vector3(SignWidth, SignHeight, 0.12f);
            card.GetComponent<Renderer>().sharedMaterial = material;
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshPro>();
            label.transform.SetParent(sign, false);
            label.rectTransform.sizeDelta = new Vector2(SignWidth, SignHeight) * 0.92f;
            label.font = font;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.14f, 0.16f, 0.23f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 3f;
            label.fontSizeMax = 18f;
            label.text = StuntLaunch.IdleText;
            return label;
        }
    }
}
#endif
