#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    public static partial class GarageLander
    {
        public static readonly string[] Moved = { "Parking Jam", "Car Jump", "Cross The Traffic", "Hurdle Race", "Block Shower", "Sliding Walls", "Slot Race", "Cannon Forts", "Crumbling Floor", "Bull Ring", "Box Pushing", "Skip Bar" };

        /// <summary>The garage (D-0555), its zone, its music, its way in, and the games that move there from the playroom and the downstairs.
        /// Then run Land Map Rooms. Re-run safe.</summary>
        [MenuItem("Shift Jam/House/Land Garage (D-0555)")]
        public static void Land()
        {
            AreaMusicLander.Land(); BedroomCalmLander.Places(Moved);
            var l = new MiniGameLanding("Garage"); if (!l.Open(CourseBuilder.GarageRoot)) return;
            var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(shell != null, "the house shell's settings")) { l.Finish(); return; }
            if (shell.openings.Length == 0) { var way = new Bounds(); way.SetMinMax(new Vector3(-131f, -161f, -CourseBuilder.GarageGateHalf), new Vector3(-128.5f, CourseBuilder.GarageGateTop, CourseBuilder.GarageGateHalf)); shell.openings = new[] { way }; EditorUtility.SetDirty(shell); }
            CourseBuilder.BuildGarage(l); if (!l.Ok) { l.Finish(); return; }
            string laid = HouseShellBuilder.Land(l.Scene); l.Check(!laid.Contains("NOT") && laid.Contains("openings"), "the house shell laid again: " + laid.Split('\n').FirstOrDefault(x => x.Contains("openings")));
            Transform outside = Objectives.Resolve(l.Scene, "House Upstairs/Outside"); if (l.Check(outside != null, "the upstairs' brick off the map (D-0554)")) { MapPiece m = outside.GetComponent<MapPiece>(); if (m == null) m = outside.gameObject.AddComponent<MapPiece>(); m.Show = MapPiece.Showing.Hide; EditorUtility.SetDirty(m); }
            foreach (Transform t in Objectives.Resolve(l.Scene, "House Upstairs").GetComponentsInChildren<Transform>(true).Where(t => t.name == "Daylight" || t.name == "Over the turn" || t.name == "Landing N over")) { MapPiece m = t.GetComponent<MapPiece>(); if (m == null) m = t.gameObject.AddComponent<MapPiece>(); m.Show = MapPiece.Showing.Hide; }
            var drive = new Bounds(new Vector3(-160f, -160f, 0f), new Vector3(76f, 30f, CourseBuilder.GarageGateHalf * 2f + 10f)); int grass = 0;
            foreach (LODGroup g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(g => g.name.StartsWith("TFF_Grass") && drive.Contains(g.transform.position))) { g.gameObject.SetActive(false); grass++; } l.Say($"{grass} grass patch(es) off the drive");
            Zone(l); Physics.SyncTransforms();
            MiniGamePlaces places = MiniGamePlaces.Load(); foreach (string name in Moved) BedroomCalmLander.Move(l, places, name);
            foreach (string name in Moved) { Component c = GameStops.All().FirstOrDefault(x => x.transform.root.name.StartsWith(name + " (D-")); if (c != null) l.Say($"{name}: life size {(GameStops.Stand(c, ShiftSize.Kid, 35f, c.transform.root, out _, out _) ? "can" : "CANNOT")} stand there"); }
            Belt(l);
            Collider shut = Object.FindObjectsByType<HouseDoor>(FindObjectsSortMode.None).Where(d => d.name == "Garage Door").SelectMany(d => d.GetComponentsInChildren<Collider>()).FirstOrDefault(c => c.name == "Shut");
            if (l.Check(shut != null, "the inner door")) { shut.enabled = false; Physics.SyncTransforms(); UpstairsLander.Walk(l, "the lawn through the garage to the front hall", new Vector3(-215f, -160f, -20f), new Vector3(-100f, 0f, -20f), new Vector3(70f, 0f, -20f)); shut.enabled = true; }
            l.Picture("garage-outside", new Vector3(-330f, -70f, -150f), new Vector3(-100f, -100f, 0f), 55f); l.Picture("garage-in", new Vector3(-120f, -70f, 0f), new Vector3(0f, -130f, -10f), 90f); l.Picture("garage-north", new Vector3(16f, -60f, -10f), new Vector3(-70f, -145f, 90f), 80f); l.Picture("garage-south", new Vector3(16f, -60f, 10f), new Vector3(-70f, -145f, -90f), 80f);
            l.Picture("garage-toy", new Vector3(-70f, -157.5f, -18f), new Vector3(-40f, -152f, 40f), 65f); l.Picture("garage-hall-side", new Vector3(125f, -100f, -40f), new Vector3(30f, -115f, -18f), 70f); l.Picture("belt", new Vector3(-20f, 12f, -146f), new Vector3(-36f, 0f, -150f), 70f); l.Picture("garage-air", new Vector3(-420f, 60f, -260f), new Vector3(-60f, -80f, 0f), 50f);
            l.Finish();
        }

        private static void Zone(MiniGameLanding l)
        {
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet"); var so = new SerializedObject(set); SerializedProperty zones = so.FindProperty("zones");
            if (set.zones.All(z => z.id != "garage"))
            {
                SerializedProperty z = zones.GetArrayElementAtIndex(zones.arraySize++); z.FindPropertyRelative("id").stringValue = "garage"; z.FindPropertyRelative("title").stringValue = "Garage"; z.FindPropertyRelative("room").stringValue = "Garage"; z.FindPropertyRelative("order").intValue = 9; z.FindPropertyRelative("scene").stringValue = ObjectiveSet.House;
                foreach (string no in new[] { "wholeScene", "fromStart", "outdoors" }) z.FindPropertyRelative(no).boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set); l.Say("a zone for the garage added to the sticker chart");
            }
            Rect f = CourseBuilder.GarageFloor; var g = new GameObject("Zone garage"); g.layer = 2; g.transform.SetParent(l.Root, false); float y0 = CourseBuilder.GarageY - 1f, y1 = CourseBuilder.GarageTop; g.transform.position = new Vector3(f.center.x, (y0 + y1) * 0.5f, f.center.y); var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(f.width, y1 - y0, f.height); g.AddComponent<ZoneBox>().Setup("garage");
        }

        /// <summary>D-0554: the Colour Belt clear of the hallway's glowing core: along the hallway to the first free floor.</summary>
        private static void Belt(MiniGameLanding l)
        {
            GameObject g = l.Scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith("Colour Belt (D-")); if (!l.Check(g != null, "Colour Belt")) return;
            Bounds Of(Transform t) { var b = new Bounds(t.position, Vector3.one * 0.1f); foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds); return b; }
            Bounds belt = Of(g.transform); belt.Expand(new Vector3(8f, 6f, 0f)); var cores = Object.FindObjectsByType<ShiftSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => (c.transform.position - belt.center).magnitude < 90f).ToList();
            foreach (ShiftSource c in cores) l.Say($"core {c.name} at {c.transform.position:F1}, size {Of(c.transform).size:F1}; belt {belt.min:F0} to {belt.max:F0}");
            for (int i = 0; i <= 24; i++) foreach (float way in i == 0 ? new[] { 0f } : new[] { 1f, -1f })
            {
                Vector3 by = Vector3.right * (way * i * 2f); var there = new Bounds(belt.center + by, belt.size); if (cores.Any(c => Of(c.transform).Intersects(there))) continue;
                bool ground = true; foreach (float x in new[] { there.min.x + 4f, there.center.x, there.max.x - 4f }) ground &= Physics.RaycastAll(new Vector3(x, 8f, there.center.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore).Any(h => Mathf.Abs(h.point.y) < 0.6f);
                if (!ground || Physics.OverlapBox(there.center + Vector3.up * 0.8f, new Vector3(there.extents.x - 4f, 1f, there.extents.z - 0.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide).Any(c => !c.transform.IsChildOf(g.transform) && c.GetComponent<ZoneBox>() == null && c.GetComponent<ArrivalCard>() == null && c.bounds.size.x < 60f)) continue;
                g.transform.position += by; EditorUtility.SetDirty(g.transform); Physics.SyncTransforms(); l.Say($"Colour Belt moved by {by.x:F0}"); return;
            }
            l.Fail("no free place in the hallway for the Colour Belt");
        }

        /// <summary>Every game of the full rooms: its spot, its size, and any point of the world it keeps (it could not be moved as it is).</summary>
        public static void List()
        {
            var sc = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); Physics.SyncTransforms(); var b = new StringBuilder("[Garage] list\n");
            foreach (Component c in GameStops.All())
            {
                Transform r = c.transform.root; if (!MiniGameLanding.IsGame(r.name)) continue; string room = MiniGameLanding.RoomAt(c.transform.position + Vector3.up * 0.9f); if (room == "Garden" || room == "Games Room") continue;
                Vector3 at = c.transform.position; var box = new Bounds(at, Vector3.one); foreach (Renderer q in r.GetComponentsInChildren<Renderer>(true)) if (!(q is ParticleSystemRenderer)) box.Encapsulate(q.bounds);
                string pts = ""; foreach (MonoBehaviour m in r.GetComponentsInChildren<MonoBehaviour>(true)) { if (m == null) continue; var it = new SerializedObject(m).GetIterator(); while (it.NextVisible(true)) if (it.propertyType == SerializedPropertyType.Vector3 && it.vector3Value.magnitude > 60f && (it.vector3Value - at).magnitude < 120f) pts += " " + m.GetType().Name + "." + it.propertyPath; }
                b.AppendLine($"G {room} | {r.name} | {at:F0} | low {box.min - at:F0} high {box.max - at:F0}{(pts.Length > 0 ? " | WORLD" + (pts.Length > 120 ? pts.Substring(0, 120) : pts) : "")}");
            }
            foreach (string f in new[] { "Assets/_Imports/ithappy/Modular_Cyber_Racing_Cars", "Assets/_Imports/ithappy/Battle_Stadium" }) foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { f }).Take(60)) b.AppendLine("P " + AssetDatabase.GUIDToAssetPath(g).Replace("Assets/_Imports/ithappy/", ""));
            foreach (string n in new[] { "Garage", "Tool", "Workbench", "Ladder", "Bicycle", "Tire", "Barrel" }) foreach (string g in AssetDatabase.FindAssets(n + " t:Prefab").Take(6)) b.AppendLine("Q " + AssetDatabase.GUIDToAssetPath(g));
            Debug.Log(b.ToString()); EditorApplication.Exit(0);
        }
    }

    /// <summary>For -landers: pictures of the map after the others.</summary>
    public static class MapPictures { public static void Land() => Debug.Log(MapRoomsLander.Picture()); }
}
#endif
