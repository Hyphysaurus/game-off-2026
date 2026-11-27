#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>Lands only the skittles station in the active Greybox, without opening or saving a scene.</summary>
    public static class HouseSkittlesBuilder
    {
        private const string Menu = "Shift Jam/House/Land House Skittles";
        private const string GreyboxPath = "Assets/_Game/Scenes/Greybox.unity";
        private const string SettingsPath = "Assets/_Game/Resources/" + HouseSkittlesSettings.ResourceName + ".asset";
        private const string Prefabs = "Assets/_Imports/ithappy/Playroom/Prefabs/";
        private const string StationName = "House Skittles";
        private const string FloorAnchor = "Shell/Floor_4_0";
        private const string WallAnchor = "Shell/Wall_South_4";
        private const string UndoName = "Land House Skittles";

        // The house's furniture scale is 55 units/meter. This is a roughly 1 m mat with 10 cm pins.
        private const float HalfWidth = 16f, HalfLength = 27f, MatHeight = 0.38f, WallGap = 4f;
        private const float BallRadius = 2.05f, BallStart = -21f, HeadPin = 11f;
        private const float PinHeight = 5.5f, PinMaxWidth = 2.8f, PinSpacing = 3.65f, RowSpacing = 3.25f;
        private const int PinRows = 3;
        private const float ClearanceSide = 3f, ClearanceNorth = 46f, ClearanceHeight = 10f;
        private const float FloorTolerance = 0.2f, FloorProbe = 8f;
        private const float BallMass = 66f, PinMass = 24f;
        private static readonly Bounds StandingArea = new Bounds(new Vector3(0f, 2f, -34f), new Vector3(30f, 8f, 20f));
        private static readonly Vector3 TriggerCenter = new Vector3(0f, 3f, -25f);
        private static readonly Vector3 TriggerSize = new Vector3(24f, 7f, 6f);

        /// <summary>Runs the maker and prints its placement or why it did not land.</summary>
        [MenuItem(Menu)]
        public static void LandMenu()
        {
            string result = Land();
            if (result.StartsWith("[House Skittles] NOT", StringComparison.Ordinal)) Debug.LogWarning(result);
            else Debug.Log(result);
        }

        /// <summary>Replaces this maker's own station under Room/Course/Downstairs and leaves Greybox dirty, not saved.</summary>
        public static string Land()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded || scene.path != GreyboxPath)
                return NotLanded("open Greybox in Edit Mode first");
            GameObject room = Array.Find(scene.GetRootGameObjects(), go => go.name == "Room");
            Transform downstairs = room != null ? room.transform.Find("Course/Downstairs") : null;
            Transform floor = downstairs != null ? downstairs.Find(FloorAnchor) : null;
            Transform wall = downstairs != null ? downstairs.Find(WallAnchor) : null;
            if (floor == null || wall == null || !floor.gameObject.activeInHierarchy || !wall.gameObject.activeInHierarchy)
                return NotLanded($"could not find the active downstairs anchors {FloorAnchor} and {WallAnchor}");
            if ((downstairs.lossyScale - Vector3.one).sqrMagnitude > 0.0001f)
                return NotLanded("the downstairs parent is not at the house's authored 1:1 world scale");

            GameObject mat = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Furniture/Mat_02.prefab");
            GameObject ball = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Wooden_Toys/Wooden_Sphere_01.prefab");
            GameObject pinA = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Wooden_Toys/Wooden_Skittle_01.prefab");
            GameObject pinB = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Wooden_Toys/Wooden_Skittle_02.prefab");
            if (mat == null || ball == null || pinA == null || pinB == null)
                return NotLanded("the imported Playroom mat, ball or skittle prefabs are missing");
            if (!TryBounds(floor.gameObject, out Bounds floorBounds) || !TryBounds(wall.gameObject, out Bounds wallBounds))
                return NotLanded("a downstairs anchor has no measurable renderer");

            // South-wall alcove east of both couches and the toy door. Throw south, away from the Stairway start.
            float wallFace = Mathf.Max(wallBounds.max.z, floorBounds.min.z);
            Vector3 at = new Vector3(floor.position.x, floor.position.y, wallFace + WallGap + HalfLength);
            Physics.SyncTransforms();
            if (!TryFloorHeight(floor, at, out float floorY)) return NotLanded($"no solid floor below {at:F2}");
            at.y = floorY;
            Transform previous = downstairs.Find(StationName);
            Collider blocker = FindBlocker(scene, downstairs.Find("Shell"), previous, at);
            if (blocker != null) return NotLanded($"the lane or its approach at {at:F2} is blocked by {blocker.name}");

            GameObject station = Child(downstairs, StationName, Vector3.zero);
            station.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.back));
            try
            {
                Build(station.transform, mat, ball, pinA, pinB);
                EnsureSettings();
            }
            catch (Exception exception)
            {
                Object.DestroyImmediate(station);
                return NotLanded(exception.Message);
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            Undo.RegisterCreatedObjectUndo(station, UndoName);
            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            return $"[House Skittles] Landed Room/Course/Downstairs/{StationName} at {at:F2}. " +
                $"Mat {HalfWidth * 2f:F0} × {HalfLength * 2f:F0}; stand north, roll toward the south wall. Greybox is not saved.";
        }

        private static string NotLanded(string reason) => $"[House Skittles] NOT landed: {reason}.";

        private static void EnsureSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<HouseSkittlesSettings>(SettingsPath) != null) return;
            if (AssetDatabase.LoadMainAssetAtPath(SettingsPath) != null)
                throw new InvalidOperationException($"{SettingsPath} is already occupied by a different asset type");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<HouseSkittlesSettings>(), SettingsPath);
        }

        private static void Build(Transform station, GameObject matPrefab, GameObject ballPrefab, GameObject pinA, GameObject pinB)
        {
            var baseObject = Child(station, "Green Playroom Mat", Vector3.zero);
            var matLook = CopyLook(matPrefab, baseObject.transform);
            Fit(matLook, new Vector3(HalfWidth * 2f, MatHeight, HalfLength * 2f), true, true);
            var matBed = baseObject.AddComponent<BoxCollider>();
            matBed.size = new Vector3(HalfWidth * 2f, MatHeight, HalfLength * 2f);
            matBed.center = Vector3.up * (MatHeight / 2f);

            var ballObject = Child(station, "Wooden Ball", new Vector3(0f, MatHeight + BallRadius, BallStart));
            var ballLook = CopyLook(ballPrefab, ballObject.transform);
            Fit(ballLook, Vector3.one * (BallRadius * 2f), true, false);
            ballObject.AddComponent<SphereCollider>().radius = BallRadius;
            Rigidbody ball = Body(ballObject, BallMass);

            var pins = new Rigidbody[PinRows * (PinRows + 1) / 2];
            int index = 0;
            for (int row = 0; row < PinRows; row++)
            {
                for (int col = 0; col <= row; col++)
                {
                    var position = new Vector3((col - row * 0.5f) * PinSpacing, MatHeight, HeadPin + row * RowSpacing);
                    var pinObject = Child(station, $"Pin {index + 1}", position);
                    var look = CopyLook(index % 2 == 0 ? pinA : pinB, pinObject.transform, convex: true);
                    Fit(look, new Vector3(PinMaxWidth, PinHeight, PinMaxWidth), false, true);
                    Rigidbody pin = Body(pinObject, PinMass);
                    pin.angularDamping = 0.35f;
                    pins[index++] = pin;
                }
            }
            Transform head = Child(station, "Head Pin Aim Mark", new Vector3(0f, MatHeight, HeadPin)).transform;
            var rack = station.gameObject.AddComponent<HouseSkittlesRack>();
            var rackWiring = new SerializedObject(rack);
            rackWiring.FindProperty("ball").objectReferenceValue = ball;
            var pinArray = rackWiring.FindProperty("pins");
            pinArray.arraySize = pins.Length;
            for (int i = 0; i < pins.Length; i++) pinArray.GetArrayElementAtIndex(i).objectReferenceValue = pins[i];
            rackWiring.FindProperty("halfMat").vector2Value = new Vector2(HalfWidth, HalfLength);
            rackWiring.FindProperty("radius").floatValue = BallRadius;
            rackWiring.FindProperty("headMark").objectReferenceValue = head;
            rackWiring.ApplyModifiedPropertiesWithoutUndo();

            var spot = Child(station, "Interact at Launch End", Vector3.zero);
            spot.layer = LayerMask.NameToLayer("Ignore Raycast");
            var trigger = spot.AddComponent<BoxCollider>();
            trigger.center = TriggerCenter;
            trigger.size = TriggerSize;
            trigger.isTrigger = true;
            var game = new SerializedObject(spot.AddComponent<HouseSkittles>());
            game.FindProperty("rack").objectReferenceValue = rack;
            game.FindProperty("standingArea").boundsValue = StandingArea;
            game.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Child(Transform parent, string name, Vector3 at)
        {
            var child = new GameObject(name);
            SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = at;
            return child;
        }

        private static Rigidbody Body(GameObject owner, float mass)
        {
            var body = owner.AddComponent<Rigidbody>();
            body.mass = mass;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            return body;
        }

        private static GameObject CopyLook(GameObject prefab, Transform parent, bool convex = false)
        {
            // Copy the prefab's visual objects while keeping their shared imported meshes and materials.
            GameObject look = Object.Instantiate(prefab, parent, false);
            look.name = prefab.name;
            bool foundHull = false;
            foreach (var collider in look.GetComponentsInChildren<Collider>(true))
            {
                if (convex && collider is MeshCollider mesh && mesh.sharedMesh != null) { mesh.convex = true; foundHull = true; }
                else Object.DestroyImmediate(collider);
            }
            if (convex && !foundHull) throw new InvalidOperationException($"{prefab.name} has no native pin hull");
            return look;
        }

        private static void Fit(GameObject look, Vector3 size, bool fitEachAxis, bool restOnBase)
        {
            if (!TryBounds(look, out Bounds bounds) || bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f)
                throw new InvalidOperationException($"{look.name} has no usable mesh bounds");
            var fit = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            if (!fitEachAxis) fit = Vector3.one * Mathf.Min(fit.x, Mathf.Min(fit.y, fit.z));
            Transform model = look.transform;
            model.localScale = Vector3.Scale(model.localScale, fit);
            TryBounds(look, out bounds);
            Vector3 pivot = bounds.center;
            if (restOnBase) pivot.y = bounds.min.y;
            model.position += model.parent.position - pivot;
        }

        private static bool TryBounds(GameObject root, out Bounds bounds)
        {
            bounds = default;
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        private static bool TryFloorHeight(Transform tile, Vector3 at, out float height)
        {
            height = float.NegativeInfinity;
            var ray = new Ray(at + Vector3.up * FloorProbe, Vector3.down);
            foreach (var collider in tile.GetComponentsInChildren<Collider>())
                if (collider.enabled && !collider.isTrigger && collider.Raycast(ray, out RaycastHit hit, FloorProbe * 2f) && hit.normal.y > 0.75f)
                    height = Mathf.Max(height, hit.point.y);
            return !float.IsNegativeInfinity(height);
        }

        private static Collider FindBlocker(Scene scene, Transform shell, Transform previous, Vector3 center)
        {
            Vector3 probe = center + new Vector3(0f, (ClearanceHeight + FloorTolerance) / 2f, (ClearanceNorth - HalfLength) / 2f);
            Vector3 half = new Vector3(HalfWidth + ClearanceSide, (ClearanceHeight - FloorTolerance) / 2f, (ClearanceNorth + HalfLength) / 2f);
            PhysicsScene physics = scene.GetPhysicsScene();
            var results = new Collider[32];
            int count;
            while ((count = physics.OverlapBox(probe, half, results, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) == results.Length)
                Array.Resize(ref results, results.Length * 2);
            for (int i = 0; i < count; i++)
            {
                Collider collider = results[i];
                if (collider.gameObject.scene != scene || (previous != null && collider.transform.IsChildOf(previous))) continue;
                Transform piece = collider.transform;
                while (piece.parent != null && piece.parent != shell) piece = piece.parent;
                if (piece.parent == shell && piece.name.StartsWith("Floor_", StringComparison.Ordinal)) continue;
                return collider;
            }
            return null;
        }
    }
}
#endif
