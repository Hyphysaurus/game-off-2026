#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The games in their homes (D-0568, <see cref="GameHomes"/>). Three things to do with it, all under Shift Jam > House > Game Homes:
    /// "Keep It As It Stands" writes down what was moved by hand in the scene; "Put It As Written" makes the scene like the asset again; "Look For Rows and Misfits"
    /// only looks: is a game laid out in a row with others, does it hang over an edge, is something in it or before its camera, does its player get to it.</summary>
    public static class GameHomesLander
    {
        public const string RootName = "House Homes";
        private const string Menu = "Shift Jam/House/Game Homes/";

        // ---- writing down

        [MenuItem(Menu + "Keep It As It Stands", priority = 0)]
        public static void Keep() => Debug.Log(KeepAll());

        /// <summary>The scene's furniture and games into the asset. Pieces are the children of the rooms under "House Homes": what is dragged in there is kept too.</summary>
        public static string KeepAll()
        {
            GameHomes all = GameHomes.Load(); if (all == null) { all = ScriptableObject.CreateInstance<GameHomes>(); AssetDatabase.CreateAsset(all, GameHomes.Path); }
            var said = new StringBuilder(); GameObject root = GameObject.Find(RootName);
            if (root != null)
            {
                var pieces = new List<GameHomes.Piece>();
                foreach (Transform room in root.transform) foreach (Transform t in room)
                {
                    GameObject from = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject); Renderer r = t.GetComponentInChildren<Renderer>(), was = from != null ? from.GetComponentInChildren<Renderer>() : null;
                    if (from == null && (!t.TryGetComponent(out MeshFilter f) || f.sharedMesh == null || f.sharedMesh.name != "Cube")) { said.AppendLine($"LOOK: '{t.name}' in {room.name} is neither from a prefab nor a plain box, it is not written down"); continue; }
                    pieces.Add(new GameHomes.Piece { room = room.name, name = t.name, prefab = from, position = t.position, turn = t.eulerAngles, scale = t.localScale, paint = r != null && (was == null || was.sharedMaterial != r.sharedMaterial) ? r.sharedMaterial : null, solid = t.GetComponentInChildren<Collider>() != null });
                }
                all.pieces = pieces.ToArray();
            }
            MiniGamePlaces places = MiniGamePlaces.Load(); int moved = 0;
            for (int i = 0; i < all.homes.Length; i++)
            {
                GameHomes.Home h = all.homes[i]; if (!Find(h.game, out Transform game, out Component spot)) { said.AppendLine($"LOOK: no '{h.game}' in the scene"); continue; }
                if ((h.position - spot.transform.position).magnitude > 0.05f || Quaternion.Angle(Quaternion.Euler(h.turn), game.rotation) > 0.2f) moved++;
                h.position = spot.transform.position; h.turn = game.eulerAngles; string at = MiniGameLanding.RoomAt(h.position + Vector3.up * 0.9f); if (at != h.room) { said.AppendLine($"{h.game} is in the {at} now, it was in the {h.room}"); h.room = at; }
                all.homes[i] = h; if (places == null) continue; int k = System.Array.FindIndex(places.places, p => p.game == h.game); var place = new MiniGamePlaces.Place { game = h.game, room = h.room, wish = h.position, within = 0f, fair = k >= 0 && places.places[k].fair }; if (k >= 0) places.places[k] = place; else ArrayUtility.Add(ref places.places, place);
            }
            Locks(all); Stars(all, said); EditorUtility.SetDirty(all); if (places != null) EditorUtility.SetDirty(places); AssetDatabase.SaveAssets();
            return $"[Homes] written down: {all.homes.Length} games ({moved} of them moved), {all.pieces.Length} pieces\n{said}";
        }

        /// <summary>A game gets a home, or another one: the words, the room and who plays there. Where it stands is read from the scene by Keep.</summary>
        public static void Name(string game, string room, string what, GameHomes.Player player)
        {
            GameHomes all = GameHomes.Load(); if (all == null) { KeepAll(); all = GameHomes.Load(); }
            int i = System.Array.FindIndex(all.homes, h => h.game == game); var home = i >= 0 ? all.homes[i] : new GameHomes.Home { game = game }; home.room = room; home.what = what; home.player = player; if (i >= 0) all.homes[i] = home; else ArrayUtility.Add(ref all.homes, home); EditorUtility.SetDirty(all);
        }

        // who may play what is asked at run time from Resources/SizeLocks
        private static void Locks(GameHomes all)
        {
            var locks = AssetDatabase.LoadAssetAtPath<SizeLocks>("Assets/_Game/Resources/SizeLocks.asset"); if (locks == null) return; var toy = locks.toy.ToList(); var life = locks.lifeSize.ToList();
            foreach (GameHomes.Home h in all.homes) { toy.RemoveAll(n => n == h.game); life.RemoveAll(n => n == h.game); if (h.player == GameHomes.Player.Toy) toy.Add(h.game); if (h.player == GameHomes.Player.LifeSize) life.Add(h.game); }
            locks.toy = toy.ToArray(); locks.lifeSize = life.ToArray(); EditorUtility.SetDirty(locks);
        }

        // a star is filed under the room its game stands in
        private static void Stars(GameHomes all, StringBuilder said)
        {
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset"); if (set == null) return; var so = new SerializedObject(set); SerializedProperty stars = so.FindProperty("stars");
            foreach (GameHomes.Home h in all.homes)
            {
                if (!Find(h.game, out _, out Component spot)) continue; string id = null;
                foreach (MonoBehaviour b in spot.GetComponents<MonoBehaviour>()) { string n = b.GetType().Name; if (!n.EndsWith("Game") && n != "BoardTable") continue; Object s = Resources.Load((n.EndsWith("Game") ? n.Substring(0, n.Length - 4) : n) + "Settings"); if (s != null && s.GetType().GetField("star")?.GetValue(s) is string star && star.Length > 0) id = star; }
                if (id == null) continue; for (int i = 0; i < stars.arraySize; i++) { SerializedProperty e = stars.GetArrayElementAtIndex(i), room = e.FindPropertyRelative("room"); if (e.FindPropertyRelative("id").stringValue != id || room.stringValue == h.room) continue; if (set.zones == null || !set.zones.Any(z => z != null && z.room == h.room)) { said.AppendLine($"LOOK: no zone for the room '{h.room}' ({h.game}'s star)"); continue; } said.AppendLine($"star '{id}' moved from '{room.stringValue}' to '{h.room}'"); room.stringValue = h.room; }
            }
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set);
        }

        // ---- putting there

        [MenuItem(Menu + "Put It As Written", priority = 1)]
        public static void Land()
        {
            var l = new MiniGameLanding("Homes"); if (!l.Open(RootName)) return; GameHomes all = GameHomes.Load(); if (!l.Check(all != null, "Data/GameHomes.asset")) { l.Finish(); return; }
            var rooms = new Dictionary<string, Transform>();
            foreach (GameHomes.Piece p in all.pieces)
            {
                if (!rooms.TryGetValue(p.room, out Transform on)) { on = new GameObject(p.room).transform; on.SetParent(l.Root, false); rooms[p.room] = on; }
                GameObject g = p.prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(p.prefab, on) : GameObject.CreatePrimitive(PrimitiveType.Cube); if (p.prefab == null) g.transform.SetParent(on, false);
                g.name = p.name; g.transform.SetPositionAndRotation(p.position, Quaternion.Euler(p.turn)); g.transform.localScale = p.scale; Settle(g, p.solid); if (p.paint != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(p.paint, r.sharedMaterials.Length).ToArray();
            }
            int n = 0; foreach (GameHomes.Home h in all.homes) if (l.Check(Find(h.game, out Transform game, out Component spot), h.game)) { Pose(game, spot, h.position, h.turn); n++; }
            Locks(all); Physics.SyncTransforms(); l.Say($"{all.pieces.Length} pieces and {n} games stand as written"); foreach (string line in Misfits(all)) l.Say("LOOK: " + line); l.Finish();
        }

        /// <summary>A pack's piece as furniture: nothing on it runs or falls, and it is solid, or it is not.</summary>
        public static void Settle(GameObject g, bool solid)
        {
            foreach (MonoBehaviour m in g.GetComponentsInChildren<MonoBehaviour>()) if (m is not UnityEngine.Rendering.Universal.UniversalAdditionalLightData) Object.DestroyImmediate(m); foreach (Rigidbody r in g.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(r);
            if (!solid) foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            else if (g.GetComponentInChildren<Collider>() == null) foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
        }

        public static bool Find(string game, out Transform root, out Component spot)
        {
            root = null; spot = GameStops.All().FirstOrDefault(c => c.transform.root.name.StartsWith(game + " (D-")); if (spot == null) return false; root = spot.transform.root; return true;
        }

        /// <summary>Turned as asked, its Play spot on a place.</summary>
        public static void Pose(Transform game, Component spot, Vector3 position, Vector3 turn) { game.rotation = Quaternion.Euler(turn); game.position += position - spot.transform.position; EditorUtility.SetDirty(game); }

        /// <summary>For a game that was landed again: back to its home. False: it has none.</summary>
        internal static bool Home(Transform root)
        {
            if (!GameHomes.Has(root.name, out GameHomes.Home h)) return false; Component spot = GameStops.All().FirstOrDefault(c => c.transform.root == root); if (spot == null) return false; Pose(root, spot, h.position, h.turn); return true;
        }

        // ---- looking

        [MenuItem(Menu + "Look For Rows and Misfits", priority = 2)]
        public static void Look()
        {
            GameHomes all = GameHomes.Load(); if (all == null) return; List<string> lines = Misfits(all); Debug.Log($"[Homes] {all.homes.Length} games looked at, {lines.Count} things to see to\n{string.Join("\n", lines)}");
        }

        public static List<string> Misfits(GameHomes all, string onlyRoom = null)
        {
            Physics.SyncTransforms(); var lines = new List<string>(); var stand = new Dictionary<string, List<(string game, Vector3 at, float yaw, float floor, string thing)>>();
            foreach (GameHomes.Home h in all.homes)
            {
                if (onlyRoom != null && h.room != onlyRoom || !Find(h.game, out Transform game, out Component spot)) continue; if (string.IsNullOrWhiteSpace(h.what)) lines.Add($"{h.game}: no word of why it is there");
                Bounds own = Body(game, out Vector3 middle); Vector3 half = own.extents; Quaternion turn = game.rotation; float foot = spot.transform.position.y; Vector3 World(float x, float y, float z) => new Vector3(0f, foot, 0f) + Vector3.Scale(new Vector3(1f, 0f, 1f), middle) + turn * new Vector3(half.x * x, 0f, half.z * z) + Vector3.up * y;
                string room = MiniGameLanding.RoomAt(spot.transform.position + Vector3.up * 0.9f); if (room != h.room) lines.Add($"{h.game}: stands in the {room}, not in the {h.room}");

                // places its lander found for it in the world (where the treasures lie, where the rabbit runs) do not move with it
                foreach (MonoBehaviour b in game.GetComponentsInChildren<MonoBehaviour>(true)) { SerializedProperty used = b == null ? null : new SerializedObject(b).FindProperty("places"); if (used == null || !used.isArray || used.arraySize == 0 || used.GetArrayElementAtIndex(0).propertyType != SerializedPropertyType.Vector3) continue; float near = float.MaxValue; for (int i = 0; i < used.arraySize; i++) near = Mathf.Min(near, (used.GetArrayElementAtIndex(i).vector3Value - spot.transform.position).magnitude); if (near > 6f) lines.Add($"{h.game}: the places it uses lie {near:F0} away, where it stood before: run its lander again"); }

                // it lies on something, with all four corners
                float under = float.NaN; int air = 0; foreach (var (x, z) in new[] { (-0.85f, -0.85f), (0.85f, -0.85f), (-0.85f, 0.85f), (0.85f, 0.85f), (0f, 0f) }) { float top = Down(World(x, 3f, z), game, 9f); if (float.IsNaN(top) || top < foot - 1.6f) air++; else under = float.IsNaN(under) ? top : Mathf.Max(under, top); }
                bool hung = h.what != null && (h.what.Contains("on the wall") || h.what.Contains("on the pond")), wide = Mathf.Max(half.x, half.z) > 60f;
                if (air > 0 && !hung && !wide) lines.Add($"{h.game}: {air} of its corners stand on nothing");
                // nothing stands in it
                float tall = Mathf.Max(1.5f, own.size.y); var inIt = Physics.OverlapBox(World(0f, 0.45f + tall * 0.5f, 0f), new Vector3(half.x * 0.96f, tall * 0.5f, half.z * 0.96f), turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(game) && !(c is TerrainCollider) && c.GetComponentInParent<CharacterController>() == null).Select(c => c.transform.parent != null && c.transform.parent.parent != null ? c.transform.parent.name + "/" + c.name : c.name).Distinct().ToArray(); if (inIt.Length > 0 && !wide) lines.Add($"{h.game}: in it {string.Join(", ", inIt.Take(4))}");
                // its camera sees it
                Transform view = MiniGameLanding.Seat(game); if (view != null && game.GetComponentInChildren<MiniGameSession>(true) != null && (view.position - middle).magnitude < 120f)
                {
                    int hidden = 0; string by = ""; foreach (var (x, z) in new[] { (0f, 0f), (-0.8f, -0.8f), (0.8f, -0.8f), (-0.8f, 0.8f), (0.8f, 0.8f) }) { Vector3 to = World(x, Mathf.Min(2f, own.size.y), z); foreach (RaycastHit hit in Physics.RaycastAll(view.position, to - view.position, (to - view.position).magnitude - 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!hit.collider.transform.IsChildOf(game) && hit.collider.GetComponentInParent<CharacterController>() == null) { hidden++; by = hit.collider.name; break; } }
                    string eye = MiniGameLanding.RoomAt(view.position); if (hidden > 0) lines.Add($"{h.game}: {by} stands before its camera ({hidden} of 5)"); if (eye != h.room && h.room != "Garden") lines.Add($"{h.game}: its camera stands in the {eye}");
                }
                // who plays it can stand at it
                bool life = GameStops.Stand(spot, ShiftSize.Kid, 35f, game, out _, out _), toy = GameStops.Stand(spot, ShiftSize.Toy, 1f, game, out _, out _); if (h.player != GameHomes.Player.Toy && !life) lines.Add($"{h.game}: no place for life size to stand"); if (h.player != GameHomes.Player.LifeSize && !toy) lines.Add($"{h.game}: no place for a toy to stand");
                if (!stand.TryGetValue(h.room, out var list)) stand[h.room] = list = new List<(string, Vector3, float, float, string)>(); list.Add((h.game, middle, game.eulerAngles.y, foot, Thing(h.what)));
            }
            // three of a room that lie the same way on one line: that is a row, unless they are parts of one thing (both goals and the circle of the football pitch)
            foreach (var room in stand)
            {
                var seen = new HashSet<string>(); for (int i = 0; i < room.Value.Count; i++) for (int axis = 0; axis < 2; axis++)
                {
                    var a = room.Value[i]; var line = room.Value.Where(b => Mathf.Abs(b.floor - a.floor) < 1.5f && Mathf.Abs(Mathf.DeltaAngle(b.yaw * 4f, a.yaw * 4f)) < 12f && Mathf.Abs(axis == 0 ? b.at.z - a.at.z : b.at.x - a.at.x) < 7f).ToList();
                    if (line.Count > 2 && line.Select(b => b.thing).Distinct().Count() > 1 && seen.Add(string.Join(",", line.Select(b => b.game).OrderBy(n => n)))) lines.Add($"a row in the {room.Key}: {string.Join(", ", line.Select(b => b.game))}");
                }
            }
            return lines;
        }

        /// <summary>What a game is part of: the last two of its words.</summary>
        private static string Thing(string what) { string[] w = (what ?? "").Trim().Split(' '); return w.Length < 3 ? "" + what : w[w.Length - 2] + " " + w[w.Length - 1]; }

        /// <summary>What is drawn of a game, measured along its own sides: half sizes and height; its middle in the world.</summary>
        public static Bounds Body(Transform game, out Vector3 middle)
        {
            Quaternion back = Quaternion.Inverse(game.rotation); var box = new Bounds(); bool any = false;
            foreach (MeshRenderer r in game.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue; Bounds m = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++) { Vector3 p = back * r.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1f))); if (any) box.Encapsulate(p); else { box = new Bounds(p, Vector3.zero); any = true; } }
            }
            middle = game.rotation * box.center; return box;
        }

        private static float Down(Vector3 from, Transform game, float reach)
        {
            float top = float.NaN; foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!h.collider.transform.IsChildOf(game) && (float.IsNaN(top) || h.point.y > top)) top = h.point.y; return top;
        }
    }
}
#endif
