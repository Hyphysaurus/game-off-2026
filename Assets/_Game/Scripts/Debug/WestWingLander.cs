#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the west wing (D-0567): the Tool Room, the Study and the Attic, their zones, cores and checkpoints, and the games that
    /// move there out of the playroom's computer corner, the living room and the upstairs hall. Run Land Garage and Land Garage Climb before it, The House
    /// From The Garden and Land Map Rooms after it. Re-run safe.</summary>
    public static class WestWingLander
    {
        // the games of these rooms have their homes in Data/GameHomes (D-0568); a new one without a home can be given a floor place here
        private static readonly (string game, string room, float x, float z)[] Games = new (string, string, float, float)[0];

        [MenuItem("Shift Jam/House/Land West Wing (D-0567)")]
        public static void Land()
        {
            AreaMusicLander.Land(); var l = new MiniGameLanding("WestWing"); if (!l.Open(CourseBuilder.WingRoot)) return;
            var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(shell != null, "the house shell's settings")) { l.Finish(); return; }
            Openings(l, shell); CourseBuilder.BuildWestWing(l); if (!l.Ok) { l.Finish(); return; }
            string laid = HouseShellBuilder.Land(l.Scene); l.Check(!laid.Contains("NOT"), "the house shell laid again: " + laid.Split('\n').FirstOrDefault(x => x.Contains("openings")));
            var foot = new Bounds(); foot.SetMinMax(new Vector3(-146f, -175f, -346f), new Vector3(34f, -130f, -126f)); int grass = 0; foreach (LODGroup g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(g => (g.name.Contains("Grass") || g.name.Contains("Flower")) && foot.Contains(g.transform.position))) { g.gameObject.SetActive(false); grass++; } l.Say(grass + " grass patch(es) off its place");
            // the yard's ground rose through the tool room's floor by the bench (it was hidden under the kart)
            Rect inside = CourseBuilder.ToolRoom; int dug = 0; foreach (Terrain ground in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (ground.SampleHeight(new Vector3(inside.center.x, 0f, inside.center.y)) + ground.transform.position.y > CourseBuilder.ToolY - 12f) dug += CourseBuilder.Holes(ground, Rect.MinMaxRect(inside.xMin + 4f, inside.yMin + 4f, inside.xMax - 6f, inside.yMax - 4f)); l.Say(dug + " squares of the yard taken away under the tool room");

            Rect s = CourseBuilder.Study, t = CourseBuilder.ToolRoom, w = CourseBuilder.StairWell; const float Y = CourseBuilder.ToolY, A = CourseBuilder.AtticY;
            Zone(l, "study", "Study", 10, new Vector3(s.xMin, -1f, s.yMin), new Vector3(CourseBuilder.PlayroomWall - 3f, A - 2f, s.yMax)); Zone(l, "tool-room", "Tool Room", 11, new Vector3(w.xMin, Y - 1f, t.yMin), new Vector3(t.xMax + 2f, CourseBuilder.ToolTop, t.yMax + 2f)); Zone(l, "attic", "Attic", 12, new Vector3(s.xMin, A - 1f, s.yMin), new Vector3(s.xMax, CourseBuilder.AtticRidge, s.yMax));
            Core(l, "Core_Study", new Vector3(-80f, 0f, -214f), "at the foot of the attic stairs, in the study", 14f); Core(l, "Core_ToolRoom", new Vector3(-22f, Y, -141f), "by the way from the garage into the tool room", 14f); Core(l, "Core_Attic", new Vector3(74f, A, -214f), "at the top of the attic stairs", 14f);
            Pile(l); Physics.SyncTransforms();
            Places(l); MiniGamePlaces places = MiniGamePlaces.Load(); foreach (var g in Games) BedroomCalmLander.Move(l, places, g.game);
            Ways(l);

            l.Picture("wing-study", new Vector3(-120f, 84f, -318f), new Vector3(120f, 10f, -250f), 75f); l.Picture("wing-study-east", new Vector3(20f, 70f, -240f), new Vector3(279f, 30f, -270f), 75f); l.Picture("wing-arch", new Vector3(420f, 70f, -180f), new Vector3(280f, 40f, -230f), 62f); l.Picture("wing-attic", new Vector3(-118f, A + 74f, -316f), new Vector3(110f, A, -262f), 78f);
            l.Picture("wing-tool", new Vector3(14f, -60f, -140f), new Vector3(-60f, -140f, -270f), 82f); l.Picture("wing-stairs", new Vector3(-111f, -95f, -100f), new Vector3(-111f, -70f, -240f), 70f); l.Picture("wing-living", new Vector3(190f, -90f, -230f), new Vector3(30f, -115f, -292f), 62f); l.Picture("wing-outside", new Vector3(-420f, -40f, -620f), new Vector3(60f, 10f, -260f), 48f);
            l.Finish();
        }

        /// <summary>The brick of the hallway's underside that stood on the lawn where the Tool Room is now, and the ways through the garage's wall.</summary>
        private static void Openings(MiniGameLanding l, HouseShellSettings shell)
        {
            const float Y = CourseBuilder.ToolY; Vector2 d = CourseBuilder.StairDoor, w = CourseBuilder.ToolWay; Bounds Of(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }
            var want = new[] { Of(-128.9f, 24.4f, Y - 3f, -29f, -334f, -131.6f), Of(d.x, d.y, Y - 1f, Y + CourseBuilder.StairDoorHigh, -131.5f, -127.5f), Of(w.x, w.y, Y - 1f, Y + CourseBuilder.ToolWayHigh, -131.5f, -127.5f) };
            List<Bounds> all = shell.openings.ToList(); int n = 0; foreach (Bounds b in want) { int i = all.FindIndex(o => (o.center - b.center).magnitude < 6f); if (i >= 0) all[i] = b; else { all.Add(b); n++; } } shell.openings = all.ToArray();
            for (int i = 0; i < shell.covers.Length; i++) if (shell.covers[i].name == "Tunnel Hood (corner)") shell.covers[i].bottom = -28.6f;   // it stood on the lawn; the Tool Room is under it now
            EditorUtility.SetDirty(shell); l.Say(n + " way(s) through the house's brick added");
        }

        /// <summary>A place on the sticker chart, and the box that says one is there.</summary>
        internal static void Zone(MiniGameLanding l, string id, string title, int order, Vector3 lo, Vector3 hi)
        {
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet"); var so = new SerializedObject(set); SerializedProperty zones = so.FindProperty("zones");
            if (set.zones.All(z => z.id != id))
            {
                SerializedProperty z = zones.GetArrayElementAtIndex(zones.arraySize++); z.FindPropertyRelative("id").stringValue = id; z.FindPropertyRelative("title").stringValue = title; z.FindPropertyRelative("room").stringValue = title; z.FindPropertyRelative("order").intValue = order; z.FindPropertyRelative("scene").stringValue = ObjectiveSet.House;
                foreach (string no in new[] { "wholeScene", "fromStart", "outdoors" }) z.FindPropertyRelative(no).boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set); l.Say($"a zone for the {title} added to the sticker chart");
            }
            var g = new GameObject("Zone " + id); g.layer = 2; g.transform.SetParent(l.Root, false); g.transform.position = (lo + hi) * 0.5f; var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = hi - lo; g.AddComponent<ZoneBox>().Setup(id);
        }

        /// <summary>A shift core with a checkpoint round it, and its place in words.</summary>
        internal static void Core(MiniGameLanding l, string name, Vector3 floor, string where, float wide)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ShiftCore.mat"); if (!l.Check(mat != null, "a core's look")) return; Transform on = l.Root.Find("Cores"); if (on == null) on = l.Child("Cores", l.Root, Vector3.zero, Quaternion.identity);
            GameObject core = CourseBuilder.Core(name, on, floor + Vector3.up * 3.2f, ShiftSource.Mode.Toggle, mat, false); core.AddComponent<CoreMarker>().Setup(name, true, true); CourseBuilder.Checkpoint("CP_" + name.Substring(5), on, floor + Vector3.up * 5f, new Vector3(wide * 2f, 10f, wide * 2f));
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset"); List<CorePlace> words = (set.corePlaces ?? new CorePlace[0]).ToList(); CorePlace said = words.FirstOrDefault(w => w != null && w.core == name); if (said != null) said.where = where; else words.Add(new CorePlace { core = name, where = where }); set.corePlaces = words.ToArray(); EditorUtility.SetDirty(set);
        }

        /// <summary>The games' new places into Data/MiniGamePlaces.asset: from where the middle of the whole board should be to where its Play spot is then.
        /// A game that already stands in the room meant for it keeps the place it has (his to move).</summary>
        internal static void Places(MiniGameLanding l, params (string game, string room, float x, float z)[] games)
        {
            if (games.Length == 0) games = Games; MiniGamePlaces has = MiniGamePlaces.Load(); List<MiniGamePlaces.Place> all = has.places.ToList(); var floors = new Dictionary<string, float> { ["Study"] = 0f, ["Tool Room"] = CourseBuilder.ToolY, ["Attic"] = CourseBuilder.AtticY, ["Basement"] = CourseBuilder.BasementY };
            foreach (var g in games)
            {
                if (GameHomes.Has(g.game + " (D-", out _)) continue; int i = all.FindIndex(p => p.game == g.game); if (i >= 0 && all[i].room == g.room) continue; GameObject root = l.Scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith(g.game + " (D-")); if (!l.Check(root != null, g.game)) continue;
                Component play = GameStops.All().FirstOrDefault(c => c.transform.root == root.transform); if (!l.Check(play != null, g.game + "'s spot")) continue;
                var box = new Bounds(play.transform.position, Vector3.one * 0.1f); bool any = false; foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) if (!(r is ParticleSystemRenderer) && r.bounds.size.magnitude > 0.01f) { if (any) box.Encapsulate(r.bounds); else { box = r.bounds; any = true; } }
                Vector3 off = play.transform.position - box.center; var place = new MiniGamePlaces.Place { game = g.game, room = g.room, wish = new Vector3(g.x + off.x, floors[g.room], g.z + off.z), within = 60f }; if (i >= 0) all[i] = place; else all.Add(place);
                foreach (MonoBehaviour m in root.GetComponentsInChildren<MonoBehaviour>(true)) { if (m == null) continue; var so = new SerializedObject(m); var it = so.GetIterator(); while (it.NextVisible(true)) if (it.propertyType == SerializedPropertyType.Vector3 && it.vector3Value.magnitude > 60f && (it.vector3Value - play.transform.position).magnitude < 120f) l.Say($"LOOK: {g.game} keeps a point of the world: {m.GetType().Name}.{it.propertyPath} {it.vector3Value:F0}"); }
            }
            has.places = all.ToArray(); EditorUtility.SetDirty(has); AssetDatabase.SaveAssets();
        }

        /// <summary>The playroom's heap of blocks, right before the study's arch: on to the mats beside it, as it lies.</summary>
        private static void Pile(MiniGameLanding l)
        {
            Transform room = Objectives.Resolve(l.Scene, "Environment/Zones/R3_Playroom"); if (!l.Check(room != null, "the playroom")) return; int n = 0; var by = new Vector3(0f, 0f, 38f);
            foreach (Transform t in room) { if (t.GetComponentInChildren<Renderer>() == null) continue; Bounds b = MiniGameLanding.Box(t); if (b.size.x > 40f || b.size.y > 20f || b.center.x < 288f || b.center.x > 346f || b.center.z < -246f || b.center.z > -194f || !(t.name.StartsWith("Ball") || t.name.StartsWith("Color_") || t.name.StartsWith("Constructor") || t.name.StartsWith("Puzzle") || t.name.StartsWith("Wooden_"))) continue; t.position += by; EditorUtility.SetDirty(t); n++; }
            l.Say(n + " toys of the playroom's heap moved off the study's arch");
        }

        private static void Ways(MiniGameLanding l)
        {
            var w = new HouseWalker(l); w.Doors(false); const float Y = CourseBuilder.ToolY, A = CourseBuilder.AtticY; Vector2 V(float x, float z) => new Vector2(x, z);
            try
            {
                float lane = CourseBuilder.StairWell.center.x, top = CourseBuilder.LowTop, up = CourseBuilder.HighFlight.x + 14f;
                w.Life("out of the garage and up the stairs to the study", new Vector3(lane, Y, -98f), V(lane, -135f), V(lane, top - 14f), V(-78f, top - 14f)); w.Life("down them again", new Vector3(-78f, 0f, top - 14f), V(lane, top - 14f), V(lane, -135f), V(lane, -98f));
                w.Life("the study to the playroom and back", new Vector3(20f, 0f, -247f), V(60f, -240f), V(270f, -229f), V(330f, -229f), V(270f, -229f), V(60f, -240f), V(20f, -247f)); l.Check(w.High < 12f, $"over nothing higher than a step ({w.High:F1})");
                w.Life("up to the attic", new Vector3(-78f, 0f, -300f), V(-78f, up), V(CourseBuilder.HighTop + 14f, up), V(CourseBuilder.HighTop + 14f, -250f), V(-60f, -246f)); w.Life("and down", new Vector3(CourseBuilder.HighTop + 14f, A, -250f), V(CourseBuilder.HighTop + 14f, up), V(-78f, up));
                w.Life("the garage through the tool room to the living room", new Vector3(-76f, Y, -100f), V(-76f, -150f), V(-61f, -180f), V(-61f, -250f), V(-50f, -287f), V(0f, -290f), V(66f, -294f)); w.Life("and back in", new Vector3(66f, Y, -294f), V(0f, -290f), V(-50f, -287f), V(-61f, -250f), V(-61f, -180f), V(-76f, -150f), V(-76f, -100f));
                float edge = CourseBuilder.StairWell.xMax + 4f; int fell = 0; for (float z = top + 6f; z < -204f; z += 6f) foreach (bool jump in new[] { false, true }) if (w.Falls(new Vector3(edge, 0f, z), Vector3.left, jump)) fell++; for (float x = CourseBuilder.HighWellFrom + 4f; x < CourseBuilder.HighTop - 4f; x += 6f) foreach (bool jump in new[] { false, true }) if (w.Falls(new Vector3(x, A, CourseBuilder.HighFlight.x - 4f), Vector3.forward, jump)) fell++;
                l.Check(fell == 0, $"no toy falls through the railings ({fell})");
            }
            finally { w.Doors(true); }
        }
    }
}
#endif
