#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0393 (after the jam, branch post-jam). His "i do want locked and gated areas but i do want the player to have
    /// freedom in exploring the house", then "claimed rooms and warp points will be essential, once discovered".
    ///
    /// Two jobs:
    /// - Make Warp Point Piece: `Prefabs/Pieces/Traversal/WarpPoint.prefab`: a flag (PLACEHOLDER, the Battle Stadium's
    ///   flag_002, until he picks the look), a trigger round it, a WarpPoint, an Arrive spot in front of it and a glow
    ///   shown once it is raised. For a new room: drag it in, type an Id and a Title.
    /// - Land Warp Points: one in each room of the house today, at the first of its listed spots that is on a floor, clear
    ///   for the flag and for a toy standing at its Arrive spot, and outside every Flat Zone. Where a kid would not fit at
    ///   the Arrive spot the flag is marked Toy Only. A room with no clear spot saves nothing. Re-run safe (root
    ///   "Warp Points (D-0393)").
    /// - Land The Bedroom's Flag (D-0580): only that one, to the corner of the toy box, where it goes up by itself as the
    ///   player grows out of the box. (It stood behind the box in the dark: 3 of 20 logged new games touched it.)
    /// </summary>
    public static class WarpPointsLander
    {
        private const string Tag = "[WarpPoints]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string PiecePath = "Assets/_Game/Prefabs/Pieces/Traversal/WarpPoint.prefab";
        private const string ModelPath = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Inflatable/flag_002.prefab";
        private const string RootName = "Warp Points (D-0393)";
        private const float FlagHeight = 13f;        // the pack's flag is 32.7 tall: a toy (1.8) sees it over the furniture's feet
        private const float ArriveAhead = 5f, ArriveUp = 0.4f;
        private static readonly Vector3 TriggerSize = new Vector3(9f, 7f, 9f);

        private sealed class Room
        {
            public string Id, Title; public int Order; public float Yaw, From; public bool Optional; public Vector2[] Spots;
            public Vector2? Stand; public float Look;   // where a traveller stands (x, z) and the way they face, when that is not straight in front of the flag
            public bool ByTheBox;                       // goes up when the player grows out of the box they woke in
        }

        // Each room's spots, best first (x, z); From = the height the floor is looked for from (under the furniture's tops).
        // The yaw is the way a traveller faces on arriving: into the room.
        private static readonly Room[] Rooms =
        {
            // By the toy box, clear of its walls when they lie on the carpet; a traveller stands clear of them at either size and looks at the bed.
            new Room { Id = "bedroom", Title = "Bedroom", Order = 0, Yaw = 180f, From = 20f, Spots = new[] { new Vector2(23f, -39f) }, Stand = new Vector2(31f, -47f), Look = 45f, ByTheBox = true },
            new Room { Id = "hallway", Title = "Hallway", Order = 1, Yaw = 270f, From = 20f, Optional = true, Spots = new[] { new Vector2(245f, -185f), new Vector2(258f, -185f), new Vector2(270f, -150f), new Vector2(240f, -150f) } },
            new Room { Id = "playroom", Title = "Playroom", Order = 2, Yaw = 90f, From = 20f, Spots = new[] { new Vector2(315f, -144f), new Vector2(320f, -144f), new Vector2(312f, -160f), new Vector2(325f, -125f) } },
            new Room { Id = "living-room", Title = "Living Room", Order = 3, Yaw = 90f, From = -140f, Spots = new[] { new Vector2(260f, -228f), new Vector2(232f, -200f) } },
            new Room { Id = "kitchen", Title = "Kitchen", Order = 4, Yaw = 90f, From = -140f, Spots = new[] { new Vector2(510f, -150f), new Vector2(540f, -100f), new Vector2(600f, -150f) } },
            new Room { Id = "front-hall", Title = "Front Hall", Order = 5, Yaw = 270f, From = -140f, Spots = new[] { new Vector2(120f, -40f), new Vector2(100f, 0f), new Vector2(85f, -20f) } },
            new Room { Id = "backyard", Title = "Backyard", Order = 6, Yaw = 0f, From = -140f, Spots = new[] { new Vector2(500f, 150f), new Vector2(450f, 150f), new Vector2(480f, 120f) } },
        };

        [MenuItem("Shift Jam/Traversal/Make Warp Point Piece (D-0393)")]
        public static void MakePieceMenu() => Debug.Log(MakePiece());

        [MenuItem("Shift Jam/Traversal/Land Warp Points (D-0393)")]
        public static void LandMenu() => Debug.Log(Land());

        [MenuItem("Shift Jam/Traversal/Land The Bedroom's Flag (D-0580)")]
        public static void LandBedroomMenu() => Debug.Log(LandBedroom());

        /// <summary>Headless: -executeMethod ShiftJam.WarpPointsLander.RunBatch</summary>
        public static void RunBatch()
        {
            string made = MakePiece();
            string landed = Land();
            Debug.Log(made + "\n" + landed);
            EditorApplication.Exit(landed.Contains("LANDED") ? 0 : 1);
        }

        public static string MakePiece()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) return $"{Tag} NOT: the pack's flag is missing ({ModelPath})";
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("WarpPoint");
                SceneManager.MoveGameObjectToScene(root, stage);
                Transform visual = Child(root.transform, "Visual");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                // Not solid (a traveller is put down beside it, and a kid walks over it), and none of the pack's own motion.
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (MonoBehaviour m in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    if (m != null && m.GetType().Namespace != null && m.GetType().Namespace.StartsWith("ithappy")) m.enabled = false;
                Bounds b = Drawn(inst);
                inst.transform.localScale *= FlagHeight / Mathf.Max(0.01f, b.size.y);
                b = Drawn(inst);
                inst.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);   // standing on the pivot
                b = Drawn(inst);

                Transform arrive = Child(root.transform, "Arrive");
                arrive.localPosition = new Vector3(0f, ArriveUp, ArriveAhead);

                Transform lit = Child(root.transform, "Lit when raised");
                lit.localPosition = new Vector3(0f, b.size.y * 0.75f, 0f);
                var glow = lit.gameObject.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.85f, 0.4f);
                glow.range = 40f;
                glow.intensity = 150f;   // seen from life size too; a DarkZone leaves it alone (Guides)
                glow.shadows = LightShadows.None;
                lit.gameObject.SetActive(false);

                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = TriggerSize;
                box.center = new Vector3(0f, TriggerSize.y * 0.5f, 0f);
                var point = root.AddComponent<WarpPoint>();
                var so = new SerializedObject(point);
                so.FindProperty("arrive").objectReferenceValue = arrive;
                so.FindProperty("visual").objectReferenceValue = visual;
                so.FindProperty("litWhenRaised").objectReferenceValue = lit.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PiecePath);
                return $"{Tag} PIECE: {PiecePath}: the flag {b.size.y:F1} tall, {b.size.x:F1} across (placeholder look); trigger {TriggerSize.x} x {TriggerSize.y} x {TriggerSize.z}; arrives {ArriveAhead} in front";
            }
            finally { EditorSceneManager.ClosePreviewScene(stage); }
        }

        public static string Land()
        {
            var log = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode) return $"{Tag} Greybox is not the open scene: nothing done.";
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes in the editor: nothing done (save or revert them first).";

            var piece = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath);
            if (piece == null) { log.AppendLine(MakePiece()); piece = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath); }
            if (piece == null) return log + $"{Tag} NOT: no warp point piece";

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            Physics.SyncTransforms();
            var flatZones = Object.FindObjectsByType<FlatZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .SelectMany(z => z.GetComponentsInChildren<Collider>()).Select(c => c.bounds).ToList();
            Transform root = new GameObject(RootName).transform;
            bool ok = true; int placed = 0;
            foreach (Room room in Rooms)
            {
                var why = new List<string>();
                bool found = FindSpot(room, flatZones, why, out Vector3 at, out bool kidFits);
                if (!found)
                {
                    log.AppendLine($"{Tag} {(room.Optional ? "skipped" : "NOT")} '{room.Title}': no clear spot ({string.Join("; ", why.Distinct())})");
                    if (!room.Optional) ok = false;
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(piece, root);
                go.name = "WarpPoint " + room.Title;
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, room.Yaw, 0f));
                Dress(go, room, kidFits);
                placed++;
                string sheet = HouseAtlasCatalog.Locate(scene.name, at + Vector3.up);
                log.AppendLine($"{Tag} '{room.Title}' ({room.Id}): flag at ({at.x:F1}, {at.y:F1}, {at.z:F1}), facing {room.Yaw:F0}; a kid {(kidFits ? "fits" : "does NOT fit: Toy Only")}; the atlas {(sheet != null ? "draws it on '" + sheet + "'" : "has no sheet for this room yet")}{(why.Count > 0 ? "; passed over: " + string.Join("; ", why.Distinct()) : "")}");
            }

            if (!ok || placed == 0)
            {
                Object.DestroyImmediate(root.gameObject);
                log.AppendLine($"{Tag} NOTHING SAVED: a room has no clear spot");
                return log.ToString();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{Tag} LANDED: {placed} warp point(s) in {scene.name}, saved");
            return log.ToString();
        }

        private static void Dress(GameObject go, Room room, bool kidFits)
        {
            var so = new SerializedObject(go.GetComponent<WarpPoint>());
            so.FindProperty("id").stringValue = room.Id;
            so.FindProperty("title").stringValue = room.Title;
            so.FindProperty("order").intValue = room.Order;
            so.FindProperty("toyOnly").boolValue = !kidFits;
            if (room.ByTheBox) so.FindProperty("box").objectReferenceValue = Object.FindFirstObjectByType<BoxBurst>();
            so.ApplyModifiedPropertiesWithoutUndo();
            Transform arrive = go.transform.Find("Arrive");
            if (!room.Stand.HasValue || arrive == null) return;
            arrive.SetPositionAndRotation(new Vector3(room.Stand.Value.x, go.transform.position.y + ArriveUp, room.Stand.Value.y), Quaternion.Euler(0f, room.Look, 0f));
        }

        /// <summary>D-0580: only the bedroom's flag, to its place by the toy box; the other flags stay where they are. Re-run safe.</summary>
        public static string LandBedroom()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return $"{Tag} Greybox is not the open scene: nothing done.";
            if (scene.isDirty) return $"{Tag} Greybox has unsaved changes in the editor: nothing done (save or revert them first).";
            Room room = Rooms.First(r => r.ByTheBox);
            WarpPoint flag = Object.FindObjectsByType<WarpPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(w => w.Id == room.Id);
            if (flag == null) return $"{Tag} NOT: no flag '{room.Id}' in the scene (Land Warp Points first)";
            if (Object.FindFirstObjectByType<BoxBurst>() == null) return $"{Tag} NOT: no box to grow out of";
            Physics.SyncTransforms();
            var flatZones = Object.FindObjectsByType<FlatZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).SelectMany(z => z.GetComponentsInChildren<Collider>()).Select(c => c.bounds).ToList();
            var why = new List<string>();
            if (!FindSpot(room, flatZones, why, out Vector3 at, out bool kidFits)) return $"{Tag} NOTHING SAVED: {string.Join("; ", why.Distinct())}";
            flag.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, room.Yaw, 0f));
            Dress(flag.gameObject, room, kidFits);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"{Tag} LANDED: the bedroom's flag at {flag.transform.position:F1}, arriving at {flag.ArrivePosition:F1}, a kid {(kidFits ? "fits" : "does NOT fit")}{(why.Count > 0 ? "; " + string.Join("; ", why.Distinct()) : "")}; saved";
        }

        // The first of the room's spots that is on a floor and clear for the flag and for who arrives there.
        private static bool FindSpot(Room room, List<Bounds> flatZones, List<string> why, out Vector3 at, out bool kidFits)
        {
            at = default; kidFits = false;
            bool found = false;
            Quaternion facing = Quaternion.Euler(0f, room.Yaw, 0f);
            // Two passes over its spots: first one where a kid fits too, then one for the toy alone.
            for (int pass = 0; pass < 2 && !found; pass++)
            foreach (Vector2 spot in room.Spots)
            {
                string where = $"({spot.x:F0}, {spot.y:F0})";
                if (!Floor(new Vector3(spot.x, room.From, spot.y), out RaycastHit floor)) { why.Add($"{where}: no floor"); continue; }
                Vector3 stand = room.Stand.HasValue ? new Vector3(room.Stand.Value.x, floor.point.y, room.Stand.Value.y) : floor.point + facing * new Vector3(0f, 0f, ArriveAhead);
                if (!Floor(stand + Vector3.up * 3f, out RaycastHit under) || Mathf.Abs(under.point.y - floor.point.y) > 0.6f) { why.Add($"{where}: no level floor at its Arrive spot"); continue; }
                var inFlag = Blocking(Physics.OverlapBox(floor.point + Vector3.up * (0.5f + FlagHeight * 0.5f), new Vector3(2.5f, FlagHeight * 0.5f, 2.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), floor.collider);
                if (inFlag.Count > 0) { why.Add($"{where}: {string.Join(", ", inFlag)} where the flag stands"); continue; }
                var inToy = Blocking(Physics.OverlapCapsule(under.point + Vector3.up * 0.7f, under.point + Vector3.up * 1.9f, 0.4f, ~0, QueryTriggerInteraction.Ignore), under.collider);
                if (inToy.Count > 0) { why.Add($"{where}: {string.Join(", ", inToy)} where a toy arrives"); continue; }
                if (flatZones.Any(z => z.Contains(floor.point + Vector3.up) || z.Contains(under.point + Vector3.up))) { why.Add($"{where}: inside a Flat Zone"); continue; }
                // A kid: 35 times the toy (a capsule 63 tall, 10.5 round), standing at the Arrive spot.
                var inKid = Blocking(Physics.OverlapCapsule(under.point + Vector3.up * 12f, under.point + Vector3.up * 52f, 11f, ~0, QueryTriggerInteraction.Ignore), under.collider);
                kidFits = inKid.Count == 0;
                if (pass == 0 && !kidFits) { why.Add($"{where}: a kid would stand in {string.Join(", ", inKid)}"); continue; }
                at = floor.point; found = true;
                break;
            }
            return found;
        }

        private static bool Floor(Vector3 from, out RaycastHit hit) => Physics.Raycast(from, Vector3.down, out hit, 60f, ~0, QueryTriggerInteraction.Ignore);

        private static List<string> Blocking(Collider[] hits, Collider floor) =>
            hits.Where(c => c != floor && !(c is TerrainCollider)).Select(c => c.name).Distinct().Take(3).ToList();

        private static Transform Child(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Bounds Drawn(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
#endif
