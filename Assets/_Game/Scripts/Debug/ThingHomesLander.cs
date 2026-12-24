#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>What the player picks up and uses, in its homes, with what guards it (D-0569, <see cref="ThingHomes"/>). Shift Jam > House > Thing Homes: "Keep It
    /// As It Stands" after things were moved by hand, "Put It As Written", "Look For Unfair Dangers" (one that reaches a checkpoint or a mini game's Play spot).
    /// Runs last, after the rooms' builders and Game Homes: the cores of the new rooms are made again by their builders and come back here to their places.</summary>
    public static class ThingHomesLander
    {
        public const string RootName = "House Things";
        private const string Menu = "Shift Jam/House/Thing Homes/", Ours = "Assets/_Game/";

        [MenuItem(Menu + "Keep It As It Stands", priority = 0)]
        public static void Keep() => Debug.Log(KeepAll());

        public static string KeepAll()
        {
            ThingHomes all = Asset(); var said = new StringBuilder(); GameObject root = GameObject.Find(RootName);
            if (root != null)
            {
                var pieces = new List<ThingHomes.Piece>();
                foreach (Transform room in root.transform) foreach (Transform t in room)
                {
                    GameObject from = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject); Renderer r = t.GetComponentInChildren<Renderer>(), was = from != null ? from.GetComponentInChildren<Renderer>() : null; bool ours = Scripted(from);
                    if (from == null && (!t.TryGetComponent(out MeshFilter f) || f.sharedMesh == null || f.sharedMesh.name != "Cube")) { said.AppendLine($"LOOK: '{t.name}' in {room.name} is neither from a prefab nor a plain box, it is not written down"); continue; }
                    pieces.Add(new ThingHomes.Piece { room = room.name, name = t.name, prefab = from, position = t.position, turn = t.eulerAngles, scale = t.localScale, paint = !ours && r != null && (was == null || was.sharedMaterial != r.sharedMaterial) ? r.sharedMaterial : null, solid = ours || t.GetComponentInChildren<Collider>() != null, reach = ReachOf(t) });
                }
                all.pieces = pieces.ToArray();
            }
            int moved = 0;
            for (int i = 0; i < all.things.Length; i++)
            {
                ThingHomes.Thing h = all.things[i]; Transform t = Find(h.path); if (t == null) { said.AppendLine($"LOOK: no '{h.path}' in the scene"); continue; }
                if ((h.position - t.position).magnitude > 0.05f) moved++; h.position = t.position; h.turn = t.eulerAngles; if (h.size > 0f) h.size = t.localScale.x; h.off = !t.gameObject.activeSelf; all.things[i] = h;
            }
            EditorUtility.SetDirty(all); AssetDatabase.SaveAssets(); return $"[Things] written down: {all.things.Length} things ({moved} of them moved), {all.pieces.Length} pieces\n{said}";
        }

        /// <summary>A thing gets a home: the words, the danger. Where it stands is read from the scene by Keep.</summary>
        public static void Name(string path, string room, string what, string danger, float size = 0f)
        {
            ThingHomes all = Asset(); int i = System.Array.FindIndex(all.things, h => h.path == path); var h = i >= 0 ? all.things[i] : new ThingHomes.Thing { path = path }; h.room = room; h.what = what; h.danger = danger; if (size > 0f) h.size = size; if (i >= 0) all.things[i] = h; else ArrayUtility.Add(ref all.things, h); EditorUtility.SetDirty(all);
        }

        private static ThingHomes Asset() { ThingHomes all = ThingHomes.Load(); if (all == null) { all = ScriptableObject.CreateInstance<ThingHomes>(); AssetDatabase.CreateAsset(all, ThingHomes.Path); } return all; }

        /// <summary>One of our own prefabs: it keeps its scripts. A pack's piece is furniture here.</summary>
        public static bool Scripted(GameObject prefab) => prefab != null && AssetDatabase.GetAssetPath(prefab).StartsWith(Ours);

        [MenuItem(Menu + "Put It As Written", priority = 1)]
        public static void Land()
        {
            var l = new MiniGameLanding("Things"); if (!l.Open(RootName)) return; ThingHomes all = ThingHomes.Load(); if (!l.Check(all != null, "Data/ThingHomes.asset")) { l.Finish(); return; }
            var rooms = new Dictionary<string, Transform>();
            foreach (ThingHomes.Piece p in all.pieces)
            {
                if (!rooms.TryGetValue(p.room, out Transform on)) { on = new GameObject(p.room).transform; on.SetParent(l.Root, false); rooms[p.room] = on; }
                GameObject g = p.prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(p.prefab, on) : GameObject.CreatePrimitive(PrimitiveType.Cube); if (p.prefab == null) g.transform.SetParent(on, false);
                g.name = p.name; g.transform.SetPositionAndRotation(p.position, Quaternion.Euler(p.turn)); g.transform.localScale = p.scale; if (Scripted(p.prefab)) { Reach(g.transform, p.reach); continue; }
                GameHomesLander.Settle(g, p.solid); if (p.paint != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(p.paint, r.sharedMaterials.Length).ToArray();
            }
            int n = 0; foreach (ThingHomes.Thing h in all.things) { Transform t = Find(h.path); if (!l.Check(t != null, h.path)) continue; if (h.off) t.gameObject.SetActive(false); else { t.SetPositionAndRotation(h.position, Quaternion.Euler(h.turn)); if (h.size > 0f) t.localScale = Vector3.one * h.size; } EditorUtility.SetDirty(t); n++; }
            Physics.SyncTransforms(); l.Say($"{all.pieces.Length} pieces and {n} things stand as written"); foreach (string line in Unfair()) l.Say("LOOK: " + line); l.Finish();
        }

        /// <summary>A way from the root down; "#1" is the second of its name. Things that are switched off are found too.</summary>
        public static Transform Find(string path)
        {
            string[] way = path.Split('/'); int Nth(ref string name) { int k = name.LastIndexOf('#'); if (k < 0 || !int.TryParse(name.Substring(k + 1), out int n)) return 0; name = name.Substring(0, k); return n; }
            string first = way[0]; int nth = Nth(ref first); GameObject root = SceneManager.GetActiveScene().GetRootGameObjects().Where(g => g.name == first).Skip(nth).FirstOrDefault(); Transform t = root != null ? root.transform : null;
            for (int i = 1; i < way.Length && t != null; i++) { string name = way[i]; int k = Nth(ref name); t = t.Cast<Transform>().Where(c => c.name == name).Skip(k).FirstOrDefault(); }
            return t;
        }

        public static string PathOf(Transform t)
        {
            var way = new List<string>(); for (; t != null; t = t.parent) { Transform[] same = t.parent != null ? t.parent.Cast<Transform>().Where(c => c.name == t.name).ToArray() : t.gameObject.scene.GetRootGameObjects().Select(g => g.transform).Where(c => c.name == t.name).ToArray(); int k = System.Array.IndexOf(same, t); way.Insert(0, k > 0 ? t.name + "#" + k : t.name); }
            return string.Join("/", way);
        }

        // ---- how far a monster goes from its place, a soldier from his post

        private static float ReachOf(Transform t)
        {
            if (t.TryGetComponent(out DarkMonster m)) return new SerializedObject(m).FindProperty("cave").boundsValue.extents.x;
            if (t.TryGetComponent(out ToySoldier s)) { float w = new SerializedObject(s).FindProperty("wanderRadius").floatValue; return w > 0f ? w : -1f; } return 0f;
        }

        public static void Reach(Transform t, float reach)
        {
            if (reach == 0f) return;   // as its prefab has it; a soldier's -1: he stands where he stands
            if (t.TryGetComponent(out DarkMonster m) && reach > 0f)
            {
                var so = new SerializedObject(m); so.FindProperty("cave").boundsValue = new Bounds(t.position + Vector3.up * 6f, new Vector3(reach * 2f, 24f, reach * 2f)); so.FindProperty("caveBack").vector3Value = t.position;
                so.FindProperty("laneFrom").vector3Value = t.position; so.FindProperty("laneTo").vector3Value = t.position; so.FindProperty("laneHalfWidth").floatValue = 0f; so.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (t.TryGetComponent(out ToySoldier s)) { var so = new SerializedObject(s); so.FindProperty("wanderRadius").floatValue = Mathf.Max(0f, reach); so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // ---- looking

        [MenuItem(Menu + "Look For Unfair Dangers", priority = 2)]
        public static void Look() { List<string> lines = Unfair(); Debug.Log($"[Things] {lines.Count} things to see to\n{string.Join("\n", lines)}"); }

        /// <summary>A danger that reaches the place a player comes back to, or the spot a game is played from.</summary>
        public static List<string> Unfair()
        {
            var lines = new List<string>(); GameObject root = GameObject.Find(RootName); if (root == null) return lines;
            var back = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(c => (c.name, at: c.transform.position)).ToList();
            var spots = GameStops.All().Where(g => !(g is DiscPickup)).Select(g => (name: GameStops.Name(g), at: g.transform.position)).ToList();
            foreach (Transform room in root.transform) foreach (Transform t in room)
            {
                float far = 0f; foreach (Danger d in t.GetComponentsInChildren<Danger>()) far = Mathf.Max(far, d is BigAnimal ? new SerializedObject(d).FindProperty("hearsWalk").floatValue : d is Swarm ? new SerializedObject(d).FindProperty("toyNear").floatValue + 4f : Zone(d));
                if (t.TryGetComponent(out DarkMonster _)) far = Mathf.Max(ReachOf(t), 8f) + 12f; else if (t.TryGetComponent(out ToySoldier _)) far = 32f; if (far <= 0f) continue;
                foreach (var (name, at) in back) if (Mathf.Abs(at.y - t.position.y) < 14f && Flat(at - t.position) < far && (!(t.TryGetComponent(out ToySoldier _)) || Clear(t.position, at))) lines.Add($"{t.name} ({room.name}) reaches the checkpoint {name}: {Flat(at - t.position):F0} away, it reaches {far:F0}");
                foreach (var (name, at) in spots) if (Mathf.Abs(at.y - t.position.y) < 14f && Flat(at - t.position) < far && (!(t.TryGetComponent(out ToySoldier _)) || Clear(t.position, at))) lines.Add($"{t.name} ({room.name}) reaches the game {name}: {Flat(at - t.position):F0} away, it reaches {far:F0}");
            }
            return lines;
        }

        private static float Zone(Danger d) { float far = 0f; foreach (Collider c in d.GetComponentsInChildren<Collider>()) if (c.isTrigger) far = Mathf.Max(far, new Vector2(c.bounds.extents.x, c.bounds.extents.z).magnitude); return far + 2f; }
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a + Vector3.up * 1.4f, b + Vector3.up * 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }
}
#endif
