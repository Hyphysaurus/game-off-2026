#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>Lands the optional prize display next to the claw in the active Greybox, without opening or saving it.</summary>
    public static class ClawPrizeShelfBuilder
    {
        private const string Menu = "Shift Jam/House/Land Claw Prize Shelf";
        private const string GreyboxPath = "Assets/_Game/Scenes/Greybox.unity";
        private const string SettingsPath = "Assets/_Game/Resources/" + ClawPrizeShelfSettings.ResourceName + ".asset";
        private const string FontPath = "Assets/_Game/Resources/HUD/Fredoka SDF.asset";
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/";
        private const string StationName = "Claw Prize Shelf";
        private const string UndoName = "Land Claw Prize Shelf";
        private const float BaseHeight = 1.05f, PadHeight = 0.25f, PlaqueHeight = 2.5f, PlaqueDepth = 0.65f;
        private const float SlotGap = 1.2f, Rim = 0.55f, MinPad = 3.4f, PrizeMargin = 0.45f;
        private const float ClawGap = 10f, Approach = 22f, Clearance = 1f, FloorTolerance = 0.22f, FloorProbe = 6f;
        private const float MinFloorNormal = 0.85f, FirstPersonFloorClearance = 3f;
        private static readonly float[] ForeOffsets = { -6f, -16f, 4f, 14f, 24f, -26f, 34f, -36f };
        private static readonly float[] SideOffsets = { 0f, 6f, 12f, 18f, 24f, 30f };
        private static readonly string[] PadArt = { "Wooden_Cylinder_01", "Wooden_Cylinder_02", "Wooden_Cylinder_01" };
        private static readonly Color TextColor = new Color32(255, 246, 209, 255);

        /// <summary>Runs the maker and logs its placement or the reason it could not land.</summary>
        [MenuItem(Menu)]
        public static void LandMenu()
        {
            string report = Land();
            if (report.StartsWith("[Claw Prize Shelf] NOT", StringComparison.Ordinal)) Debug.LogWarning(report);
            else Debug.Log(report);
        }

        /// <summary>Replaces only its own shelf, creates settings if absent and leaves the active Greybox unsaved.</summary>
        public static string Land()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded || scene.path != GreyboxPath)
                return NotLanded("make Greybox the active scene in Edit Mode first");
            GameObject room = Array.Find(scene.GetRootGameObjects(), root => root.name == "Room");
            Transform bedroom = room != null ? room.transform.Find("Bedroom") : null;
            Transform holder = bedroom != null ? bedroom.Find("ClawMachine") : null;
            if (holder == null || !holder.gameObject.activeInHierarchy || !holder.TryGetComponent(out ClawGame claw))
                return NotLanded("no active Room/Bedroom/ClawMachine with ClawGame; land the claw game first");
            if ((bedroom.lossyScale - Vector3.one).sqrMagnitude > 0.0001f)
                return NotLanded("the bedroom is not at the authored 1:1 world scale");

            var clawFields = new SerializedObject(claw);
            var machine = clawFields.FindProperty("machine").objectReferenceValue as Transform;
            var pool = clawFields.FindProperty("prizes").objectReferenceValue as Transform;
            var cabinet = clawFields.FindProperty("body").objectReferenceValue as Collider;
            if (machine == null || pool != bedroom.Find("ClawPrizes") || pool == null || cabinet == null || !cabinet.enabled)
                return NotLanded("the claw's cabinet or authored prize pool is not wired");

            Transform previous = null;
            foreach (Transform child in bedroom)
            {
                if (child.name != StationName) continue;
                if (previous != null || !child.TryGetComponent(out ClawPrizeShelf _))
                    return NotLanded($"'{StationName}' is already used by an unrecognized or duplicate object");
                previous = child;
            }

            GameObject wood = AssetDatabase.LoadAssetAtPath<GameObject>(Wood + "Wooden_Bar_01.prefab");
            GameObject back = AssetDatabase.LoadAssetAtPath<GameObject>(Wood + "Wooden_Bar_02.prefab");
            var padArt = Array.ConvertAll(PadArt, name => AssetDatabase.LoadAssetAtPath<GameObject>(Wood + name + ".prefab"));
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (wood == null || back == null || Array.Exists(padArt, prefab => prefab == null) || font == null)
                return NotLanded("the Playroom wooden toys or bedroom HUD font are missing");
            if (AssetDatabase.LoadMainAssetAtPath(SettingsPath) is Object existing && !(existing is ClawPrizeShelfSettings))
                return NotLanded($"the settings path is occupied: {SettingsPath}");

            float padSize = MinPad, tallest = 0f;
            foreach (Transform child in pool)
            {
                if (!child.TryGetComponent(out DarkMonster _) || !child.TryGetComponent(out CharacterController walker)) continue;
                Bounds bounds = ClawGamePrize.CapsuleBox(walker);
                padSize = Mathf.Max(padSize, bounds.size.x + PrizeMargin);
                tallest = Mathf.Max(tallest, bounds.size.y);
            }
            if (tallest <= 0f) return NotLanded("the claw pool has no measurable prizes");

            float width = ClawPrizeShelf.Capacity * padSize + (ClawPrizeShelf.Capacity - 1) * SlotGap + Rim * 2f;
            float depth = padSize + Rim * 2f + PlaqueDepth;
            float height = Mathf.Max(BaseHeight + PadHeight + tallest, BaseHeight + PlaqueHeight);
            Vector3 front = Vector3.ProjectOnPlane(machine.forward, Vector3.up).normalized;
            if (front == Vector3.zero) return NotLanded("the claw has no level front direction");
            Quaternion facing = Quaternion.LookRotation(front);
            Physics.SyncTransforms();
            if (!TryPlacement(scene.GetPhysicsScene(), cabinet.bounds, pool, previous, facing, width, depth, height, out Vector3 at))
                return NotLanded("no clear, level floor pocket beside the claw with room to approach; the previous shelf was kept");

            GameObject station = Child(bedroom, StationName, Vector3.zero);
            station.transform.SetPositionAndRotation(at, facing);
            try
            {
                Build(station.transform, claw, pool, wood, back, padArt, font, padSize, width, depth);
                if (AssetDatabase.LoadAssetAtPath<ClawPrizeShelfSettings>(SettingsPath) == null)
                    AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ClawPrizeShelfSettings>(), SettingsPath);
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
            return $"[Claw Prize Shelf] Landed Room/Bedroom/{StationName} at {at:F2}. Three pads, {padSize:F1} units across. Greybox is not saved.";
        }

        private static string NotLanded(string reason) => "[Claw Prize Shelf] NOT landed: " + reason + ".";

        private static bool TryPlacement(PhysicsScene physics, Bounds cabinet, Transform pool, Transform previous,
            Quaternion rotation, float width, float depth, float height, out Vector3 at)
        {
            Vector3 right = rotation * Vector3.right;
            Vector3 front = rotation * Vector3.forward;
            float cabinetSide = Mathf.Abs(right.x) * cabinet.extents.x + Mathf.Abs(right.z) * cabinet.extents.z;
            Vector3 center = cabinet.center;
            center.y = cabinet.min.y;
            var hits = new RaycastHit[32];
            var blockers = new Collider[32];
            foreach (float offset in SideOffsets)
            foreach (float across in new[] { 1f, -1f })
            foreach (float forward in ForeOffsets)
            {
                at = center + right * ((cabinetSide + ClawGap + width * 0.5f + offset) * across) + front * forward;
                if (!FloorAt(physics, at, previous, hits, out float floor)) continue;
                bool level = true;
                Vector3 sideEdge = right * (width * 0.5f);
                Vector3 endEdge = front * (depth * 0.5f);
                foreach (Vector3 edge in new[] { -sideEdge - endEdge, sideEdge - endEdge, -sideEdge + endEdge, sideEdge + endEdge, endEdge + front * Approach })
                    if (!FloorAt(physics, at + edge, previous, hits, out float edgeY) || Mathf.Abs(edgeY - floor) > FloorTolerance)
                    { level = false; break; }
                if (!level) continue;
                at.y = floor;
                float clearHeight = Mathf.Max(height + Clearance, FirstPersonFloorClearance);
                Vector3 box = at + front * (Approach * 0.5f) + Vector3.up * ((clearHeight + FloorTolerance) * 0.5f);
                var half = new Vector3(width * 0.5f + Clearance, (clearHeight - FloorTolerance) * 0.5f, (depth + Approach) * 0.5f);
                int count;
                while ((count = physics.OverlapBox(box, half, blockers, rotation, ~0, QueryTriggerInteraction.Ignore)) == blockers.Length)
                    Array.Resize(ref blockers, blockers.Length * 2);
                bool blocked = false;
                for (int i = 0; i < count; i++)
                {
                    Transform obstacle = blockers[i].transform;
                    if ((previous != null && obstacle.IsChildOf(previous)) || obstacle.IsChildOf(pool)) continue;
                    blocked = true;
                    break;
                }
                if (!blocked) return true;
            }
            at = default;
            return false;
        }

        private static bool FloorAt(PhysicsScene physics, Vector3 at, Transform previous, RaycastHit[] hits, out float height)
        {
            int count = physics.Raycast(at + Vector3.up * FloorProbe, Vector3.down, hits, FloorProbe * 2f, ~0, QueryTriggerInteraction.Ignore);
            height = float.NegativeInfinity;
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.normal.y < MinFloorNormal || (previous != null && hit.transform.IsChildOf(previous))) continue;
                height = Mathf.Max(height, hit.point.y);
            }
            // The cabinet collider starts at the cabinet body, not necessarily at floor level.
            // Accept a nearby support here; the corner/approach checks compare actual heights.
            return !float.IsNegativeInfinity(height) && Mathf.Abs(height - at.y) <= FloorProbe;
        }

        private static void Build(Transform station, ClawGame claw, Transform pool, GameObject wood, GameObject back,
            GameObject[] padArt, TMP_FontAsset font, float padSize, float width, float depth)
        {
            const string Title = "CLAW PRIZE SHELF";
            const float LabelGap = 0.025f, PlaqueFont = 12f, PadFont = 3.5f;
            float frontEdge = depth * 0.5f;
            float backZ = -frontEdge + PlaqueDepth * 0.5f;
            float padZ = PlaqueDepth * 0.5f;
            Part(station, "Wooden base", wood, Vector3.up * (BaseHeight * 0.5f), new Vector3(width, BaseHeight, depth));
            Part(station, "Header board", back, new Vector3(0f, BaseHeight + PlaqueHeight * 0.5f, backZ), new Vector3(width, PlaqueHeight, PlaqueDepth));
            TMP_Text sign = Label(station, "Header", font, new Vector3(0f, BaseHeight + PlaqueHeight * 0.5f, backZ + PlaqueDepth * 0.5f + LabelGap),
                new Vector2(width - Rim, PlaqueHeight), PlaqueFont, Title);

            var wiring = new SerializedObject(station.gameObject.AddComponent<ClawPrizeShelf>());
            wiring.FindProperty("claw").objectReferenceValue = claw;
            wiring.FindProperty("prizePool").objectReferenceValue = pool;
            wiring.FindProperty("sign").objectReferenceValue = sign;
            SerializedProperty pads = wiring.FindProperty("slots");
            pads.arraySize = ClawPrizeShelf.Capacity;
            for (int i = 0; i < pads.arraySize; i++)
            {
                float x = (i - (pads.arraySize - 1) * 0.5f) * (padSize + SlotGap);
                BoxCollider pad = Part(station, $"Display pad {i + 1}", padArt[i], new Vector3(x, BaseHeight + PadHeight * 0.5f, padZ),
                    new Vector3(padSize, PadHeight, padSize));
                TMP_Text label = Label(station, $"Number {i + 1}", font, new Vector3(x, BaseHeight * 0.5f, frontEdge + LabelGap),
                    new Vector2(padSize, BaseHeight), PadFont, (i + 1).ToString());
                SerializedProperty slot = pads.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("pad").objectReferenceValue = pad;
                slot.FindPropertyRelative("label").objectReferenceValue = label;
            }
            wiring.ApplyModifiedPropertiesWithoutUndo();
        }

        private static BoxCollider Part(Transform station, string name, GameObject prefab, Vector3 at, Vector3 size)
        {
            GameObject part = Child(station, name, at);
            GameObject art = Object.Instantiate(prefab, part.transform, false);
            art.name = prefab.name;
            foreach (Collider collider in art.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            Bounds bounds = LocalMeshBounds(art);
            if (bounds.size.x <= 0f || bounds.size.y <= 0f || bounds.size.z <= 0f)
                throw new InvalidOperationException(prefab.name + " has no usable visual bounds");
            Vector3 fit = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            art.transform.localScale = Vector3.Scale(art.transform.localScale, fit);
            art.transform.localPosition = -Vector3.Scale(bounds.center, fit);
            var colliderBox = part.AddComponent<BoxCollider>();
            colliderBox.size = size;
            return colliderBox;
        }

        private static Bounds LocalMeshBounds(GameObject art)
        {
            // Work in the part's axes, not a world AABB that grows when the shelf faces diagonally.
            Matrix4x4 worldToPart = art.transform.parent.worldToLocalMatrix;
            Bounds result = default;
            bool any = false;
            foreach (MeshFilter filter in art.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                Bounds bounds = filter.sharedMesh.bounds;
                Matrix4x4 toPart = worldToPart * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    Vector3 point = toPart.MultiplyPoint3x4(corner);
                    if (!any) { result = new Bounds(point, Vector3.zero); any = true; }
                    else result.Encapsulate(point);
                }
            }
            return result;
        }

        private static TMP_Text Label(Transform parent, string name, TMP_FontAsset font, Vector3 at, Vector2 size, float max, string words)
        {
            var label = Child(parent, name, at, true).AddComponent<TextMeshPro>();
            // TextMeshPro is front-facing on local -Z; the player's approach sees the shelf from +Z.
            label.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.up);
            label.rectTransform.sizeDelta = size;
            label.font = font;
            label.fontStyle = FontStyles.Bold;
            label.color = TextColor;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.5f;
            label.fontSizeMax = max;
            label.text = words;
            return label;
        }

        private static GameObject Child(Transform parent, string name, Vector3 at, bool rect = false)
        {
            var child = rect ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = at;
            return child;
        }
    }
}
#endif
