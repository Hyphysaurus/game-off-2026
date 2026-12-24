#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Places the backyard's mobs, puzzles and stars (D-0550): slimes and three lanterns in the woods' clearing, a
    /// soldier camp by the stream, stepping stones to a star, a plate only life size presses that opens a toy-sized log, and
    /// three more lost mascots. Copies what the house already has. Re-run safe: replaces its own root. After Land Grounds.</summary>
    public static class YardQuestLander
    {
        private const string RootName = "Yard Quest (D-0550)", WoodPath = "Assets/_Game/Art/Garden/Materials/Garden_Bridge_Wood.mat";
        private const float Lawn = -160.3f;

        [MenuItem("Shift Jam/Grounds/Land Backyard Quest (D-0550)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Quest");
            if (!l.Open(RootName)) return;
            Physics.SyncTransforms();
            var wood = AssetDatabase.LoadAssetAtPath<Material>(WoodPath);
            var stone = Lit("Yard_Stone", new Color(0.55f, 0.55f, 0.52f), Color.black);
            var gold = Lit("Yard_Gold", new Color(1f, 0.8f, 0.2f), new Color(0.9f, 0.65f, 0.1f));
            Mesh star = StarMesh();
            foreach (var (id, title) in new[] { ("yard-lanterns", "Lanterns in the woods"), ("yard-soldiers", "Break the camp"), ("yard-stones", "Stepping stones"), ("yard-log", "The hollow log") })
                l.Star(id, title, "Garden");

            // ---- slimes and lanterns in the clearing
            var clearing = new Vector3(-350f, Lawn, -1180f);
            var bedNest = Object.FindObjectsByType<MonsterNest>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(n => n.transform.root.name != RootName);
            var bedLights = Object.FindObjectsByType<NestLight>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(n => n.transform.root.name != RootName).OrderBy(n => n.name).Take(3).ToArray();
            var bedBrood = Object.FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.transform.root.name != RootName && m.transform.parent != null && m.transform.parent.name == "BedMonsters").OrderBy(m => m.name).ToArray();
            MonsterNest nest = null;
            if (l.Check(bedNest != null && bedLights.Length == 3 && bedBrood.Length > 0, $"the bedroom's nest, {bedLights.Length} night-lights, {bedBrood.Length} monsters to copy"))
            {
                nest = Copy(bedNest.gameObject, l.Root, "Woods nest", Ground(clearing)).GetComponent<MonsterNest>();
                var lanterns = new List<Object>();
                Vector3[] at = { new Vector3(-55f, 0f, 20f), new Vector3(50f, 0f, 35f), new Vector3(5f, 0f, -60f) };
                for (int i = 0; i < 3; i++)
                {
                    var lamp = Copy(bedLights[i].gameObject, l.Root, "Woods lantern " + (i + 1), Ground(clearing + at[i]));
                    l.Set(lamp.GetComponent<NestLight>(), ("nest", nest));
                    lanterns.Add(lamp.GetComponent<NestLight>());
                }
                var brood = new List<Object>();
                var cave = new Bounds(clearing + Vector3.up * 40f, new Vector3(150f, 90f, 150f));
                Vector3[] homes = { new Vector3(-18f, 0f, -10f), new Vector3(20f, 0f, -6f), new Vector3(-6f, 0f, 24f), new Vector3(12f, 0f, -28f) };
                for (int i = 0; i < Mathf.Min(4, bedBrood.Length); i++)
                {
                    var m = Copy(bedBrood[i].gameObject, l.Root, "Woods slime " + (i + 1), Ground(clearing + homes[i]) + Vector3.up * 0.2f);
                    var cso = new SerializedObject(m.GetComponent<DarkMonster>()); cso.FindProperty("cave").boundsValue = cave; cso.ApplyModifiedPropertiesWithoutUndo();
                    l.Set(m.GetComponent<DarkMonster>(), ("caveBack", clearing + new Vector3(0f, 0f, -60f)), ("laneFrom", clearing), ("laneTo", clearing), ("laneHalfWidth", 0f), ("roomLights", null), ("starLamp", null));
                    brood.Add(m.GetComponent<DarkMonster>());
                }
                l.Set(nest, ("brood", brood.ToArray()), ("lights", lanterns.ToArray()), ("gate", null), ("key", "yard:nest-asleep"), ("backLine", "They keep coming back! Maybe the lanterns..."), ("sleepLine", "The woods are quiet now."));
            }

            // ---- the soldier camp
            var post = new Vector3(-225f, Lawn, -520f);
            var source = Object.FindObjectsByType<ToySoldier>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(s => s.transform.root.name != RootName).OrderBy(s => AnimationUtility.CalculateTransformPath(s.transform, null).Contains("Downstairs") ? 0 : 1).FirstOrDefault();
            SquadGate camp = null;
            if (l.Check(source != null, "a soldier to copy"))
            {
                Transform home = l.Child("Soldier camp", l.Root, Vector3.zero, Quaternion.identity);
                var squad = new List<Object>();
                Vector3[] at = { new Vector3(-14f, 0f, 10f), new Vector3(15f, 0f, 12f), new Vector3(-10f, 0f, -16f), new Vector3(18f, 0f, -12f) };
                for (int i = 0; i < at.Length; i++)
                {
                    var s = Copy(source.gameObject, home, "Yard soldier " + (i + 1), Ground(post + at[i]));
                    s.SetActive(true);
                    var so = new SerializedObject(s.GetComponent<ToySoldier>()); so.FindProperty("route").arraySize = 0; so.ApplyModifiedPropertiesWithoutUndo();
                    squad.Add(s.GetComponent<ToySoldier>());
                }
                // cover to fight round
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f;
                    Vector3 p = Ground(post + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 7f);
                    Box(home, "Sandbag", p + Vector3.up * 0.6f, new Vector3(4f, 1.2f, 1.4f), Quaternion.Euler(0f, a, 0f), wood);
                }
                camp = home.gameObject.AddComponent<SquadGate>();
                l.Set(camp, ("soldiers", squad.ToArray()), ("routed", "The camp is broken!"));
            }
            l.Set(l.Child("Fights", l.Root, Vector3.zero, Quaternion.identity).gameObject.AddComponent<YardQuest>(), ("nest", nest), ("camp", camp));

            // ---- stepping stones down the stream
            var layout = AssetDatabase.LoadAssetAtPath<GroundsLayout>("Assets/_Game/Data/Garden/GroundsLayout.asset");
            var outline = layout.ponds.First(p => p.name == "Stream").outline;
            var line = new List<Vector3>();
            for (int i = 0; i < outline.Length / 2; i++) { Vector2 m = (outline[i] + outline[outline.Length - 1 - i]) * 0.5f; line.Add(new Vector3(m.x, Lawn, m.y)); }
            // from the point nearest z -180 downstream, clear of both bridges
            int from = Enumerable.Range(0, line.Count).OrderBy(i => Mathf.Abs(line[i].z + 180f)).First();
            var course = Walk(line, from, 5.5f, 13);
            if (l.Check(course.Count == 13, $"13 places down the stream, {course.Count} found"))
            {
                Transform stones = l.Child("Stepping stones", l.Root, Vector3.zero, Quaternion.identity);
                Vector3 way = (course[1] - course[0]).normalized, side = Vector3.Cross(Vector3.up, way);
                // the start: a stone ramp from the grass on the house side
                Vector3 toBank = side * Mathf.Sign(Vector3.Dot(side, Vector3.right));
                Vector3 bank = Ground(course[0] + toBank * 34f) + Vector3.up * 0.5f;
                Transform start = l.Child("Start", stones, bank, Quaternion.identity);
                for (float d = 30f; d > 1f; d -= 5.5f) Pillar(stones, course[0] + toBank * d, 1.7f, stone);
                for (int i = 0; i < course.Count - 1; i++) Pillar(stones, course[i] + side * (i % 2 == 0 ? 1f : -1f), i % 4 == 0 ? 2.2f : 1.5f, stone);
                Vector3 end = course[course.Count - 1];
                Pillar(stones, end, 5f, stone);
                Star(stones, "yard-stones", end + Vector3.up * 2.4f, star, gold);
                for (int i = 0; i < course.Count - 1; i++)
                {
                    Vector3 a = course[i], b = course[i + 1], mid = (a + b) * 0.5f;
                    var water = l.Child("Water " + i, stones, new Vector3(mid.x, Lawn - 7f, mid.z), Quaternion.LookRotation(b - a));
                    var box = water.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(20f, 8f, (b - a).magnitude);
                    water.gameObject.layer = 2;
                    l.Set(water.gameObject.AddComponent<YardWater>(), ("start", start));
                }
            }

            // ---- the plate and the hollow log, by the pond woods
            Vector3 logAt = Free(new Vector3(430f, Lawn, 570f), new Vector3(5f, 4f, 14f));
            Vector3 plateAt = Free(new Vector3(250f, Lawn, 540f), new Vector3(30f, 20f, 30f));
            if (l.Check(logAt != Vector3.zero && plateAt != Vector3.zero, $"room for the log at {logAt:F0} and the plate at {plateAt:F0}"))
            {
                Transform log = l.Child("Hollow log", l.Root, logAt, Quaternion.identity);
                Box(log, "Left", logAt + new Vector3(-2.6f, 2f, 0f), new Vector3(1.2f, 4f, 22f), Quaternion.identity, wood);
                Box(log, "Right", logAt + new Vector3(2.6f, 2f, 0f), new Vector3(1.2f, 4f, 22f), Quaternion.identity, wood);
                Box(log, "Top", logAt + new Vector3(0f, 4.6f, 0f), new Vector3(6.4f, 1.2f, 22f), Quaternion.identity, wood);
                Box(log, "Back", logAt + new Vector3(0f, 2f, 11.4f), new Vector3(6.4f, 4f, 0.8f), Quaternion.identity, wood);
                var shutter = Box(log, "Shutter", logAt + new Vector3(0f, 2f, -11.2f), new Vector3(4f, 4f, 0.6f), Quaternion.identity, stone);
                Star(log, "yard-log", logAt + new Vector3(0f, 1.6f, 7f), star, gold);
                Transform plate = l.Child("Plate", l.Root, plateAt, Quaternion.identity);
                var top = Disc(plate, "Plate top", plateAt + Vector3.up * 0.7f, 22f, 0.8f, gold);
                PlateSolid(top);
                var press = plate.gameObject.AddComponent<BoxCollider>(); press.isTrigger = true; press.size = new Vector3(20f, 12f, 20f); press.center = Vector3.up * 6f;
                plate.gameObject.layer = 2;
                l.Set(plate.gameObject.AddComponent<YardPlate>(), ("shutter", shutter), ("top", top.transform));
            }

            // ---- three more lost mascots
            var lost = Object.FindFirstObjectByType<LostMascots>(FindObjectsInactive.Include);
            if (l.Check(lost != null, "the lost mascots"))
            {
                var so = new SerializedObject(lost); SerializedProperty list = so.FindProperty("mascots");
                var mine = new[] { ("The woods bird", new Vector3(-455f, Lawn, -1215f)), ("The bridge robot", new Vector3(-250f, Lawn, 412f)), ("The pond chick", new Vector3(600f, Lawn, 640f)) };
                var like = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue as Transform).Where(t => t != null && !mine.Any(m => m.Item1 == t.name)).ToArray();
                var keep = like.ToList();
                foreach (var (name, p) in mine)
                {
                    var old = lost.transform.parent.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
                    Vector3 at = Free(p, new Vector3(2f, 3f, 2f));
                    var copy = Copy(like[keep.Count % like.Length].gameObject, lost.transform.parent, name, at == Vector3.zero ? Ground(p) : at);
                    keep.Add(copy.transform);
                    l.Say($"{name} at {copy.transform.position:F0}");
                }
                list.arraySize = keep.Count;
                for (int i = 0; i < keep.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = keep[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (l.Ok)
            {
                Physics.SyncTransforms();
                l.Picture("quest-woods", clearing + new Vector3(40f, 70f, 120f), clearing, 60f);
                l.Picture("quest-camp", post + new Vector3(50f, 40f, 50f), post, 55f);
                l.Picture("quest-stones", course[0] + new Vector3(60f, 55f, 45f), course[6], 60f);
                l.Picture("quest-log", logAt + new Vector3(-90f, 70f, -90f), (logAt + plateAt) * 0.5f, 60f);
                EditorSceneManager.MarkSceneDirty(l.Scene);
                l.Check(EditorSceneManager.SaveScene(l.Scene), "the scene saved");
                AssetDatabase.SaveAssets();
            }
            Debug.Log(l.Log.ToString() + (l.Ok ? "[Quest] LANDED and saved." : "[Quest] NOT landed: nothing in the scene was saved."));
        }

        internal static GameObject Copy(GameObject of, Transform parent, string name, Vector3 at)
        {
            var go = Object.Instantiate(of);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = at;
            return go;
        }

        internal static Vector3 Ground(Vector3 p)
        {
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 12f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider is TerrainCollider) return h.point;
            return new Vector3(p.x, Lawn, p.z);
        }

        /// <summary>The nearest flat dry ground to <paramref name="wish"/> with nothing standing in a box of this half size; zero if none.</summary>
        internal static Vector3 Free(Vector3 wish, Vector3 half)
        {
            for (float r = 0f; r <= 160f; r += 8f)
                for (float a = 0f; a < 360f; a += r == 0f ? 360f : 20f)
                {
                    Vector3 p = Ground(wish + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r);
                    if (Mathf.Abs(p.y - Lawn) > 1f) continue;
                    if (!Physics.CheckBox(p + Vector3.up * (half.y + 1.2f), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return p;
                }
            return Vector3.zero;
        }

        private static List<Vector3> Walk(List<Vector3> line, int from, float step, int count)
        {
            var places = new List<Vector3> { line[from] };
            Vector3 at = line[from];
            for (int i = from + 1; i < line.Count && places.Count < count;)
            {
                Vector3 to = line[i] - at;
                float need = step - (at - places[places.Count - 1]).magnitude;
                if (to.magnitude < need) { at = line[i++]; continue; }
                at += to.normalized * need;
                places.Add(at);
            }
            return places;
        }

        private static GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion turn, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, turn); go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>D-0561: a toy steps onto the plate, it does not wade through it.</summary>
        internal static void PlateSolid(GameObject top) { foreach (Collider c in top.GetComponents<Collider>()) Object.DestroyImmediate(c); var m = top.AddComponent<MeshCollider>(); m.sharedMesh = top.GetComponent<MeshFilter>().sharedMesh; m.convex = true; }

        private static GameObject Disc(Transform parent, string name, Vector3 at, float wide, float tall, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = at; go.transform.localScale = new Vector3(wide, tall * 0.5f, wide);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>A stone standing from the stream bed to just over the grass, flat on top (a mesh collider: a cylinder's own is a capsule).</summary>
        private static void Pillar(Transform parent, Vector3 at, float radius, Material m)
        {
            var go = Disc(parent, "Stone", new Vector3(at.x, Lawn - 5.35f, at.z), radius * 2f, 11.9f, m);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var c = go.AddComponent<MeshCollider>(); c.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; c.convex = true;
        }

        internal static void Star(Transform parent, string id, Vector3 at, Mesh mesh, Material gold)
        {
            var go = new GameObject("Star " + id); go.transform.SetParent(parent, false); go.transform.position = at; go.layer = 2;
            var touch = go.AddComponent<SphereCollider>(); touch.isTrigger = true; touch.radius = 1.6f;
            var look = new GameObject("Look"); look.transform.SetParent(go.transform, false);
            look.AddComponent<MeshFilter>().sharedMesh = mesh;
            look.AddComponent<MeshRenderer>().sharedMaterial = gold;
            var so = new SerializedObject(go.AddComponent<YardStar>());
            so.FindProperty("star").stringValue = id;
            so.FindProperty("look").objectReferenceValue = look.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Material Lit(string name, Color colour, Color glow)
        {
            string path = "Assets/_Game/Art/Garden/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
            m.SetColor("_BaseColor", colour);
            if (glow != Color.black) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        internal static Mesh StarMesh()
        {
            const string path = "Assets/_Game/Art/Garden/Yard_Star.asset";
            var was = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (was != null) return was;
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 Point(int i, float z) { float a = i * Mathf.PI / 5f; float r = i % 2 == 0 ? 1.1f : 0.48f; return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, z); }
            void Tri(Vector3 a, Vector3 b, Vector3 c) { t.Add(v.Count); v.Add(a); t.Add(v.Count); v.Add(b); t.Add(v.Count); v.Add(c); }
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = Point(i, 0f), b = Point(i + 1, 0f);
                Tri(new Vector3(0f, 0f, 0.35f), b, a);
                Tri(new Vector3(0f, 0f, -0.35f), a, b);
            }
            var mesh = new Mesh { name = "Yard_Star" };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
#endif
