#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0561, his "there's a lot of collision issues" (22 Dec): GroundsSolid on the grounds as they stand, the invisible walls behind the
    /// fence laid again, and what stood in something else moved out of it: the porch's bench and pot, the barrow and the balcony's fan, the
    /// shovel and the trampoline, the garage's skateboard and tyre, the four armchairs in the dining table, plants in games. Then it walks
    /// the yard at both sizes, before and after: every game, star, core and checkpoint that could be reached still can. Re-run safe.</summary>
    public static class YardSolidLander
    {
        internal static readonly Rect House = Rect.MinMaxRect(-131f, -335f, 692f, 64f);
        private static readonly string[] Matter = { "YardStar", "YardGem", "YardPlate", "YardKitten", "Checkpoint", "ShiftSource", "WarpPoint", "WeaponPickup", "LostToy", "DiscPickup", "LaunchPad", "ToyCar" };

        [MenuItem("Shift Jam/House/What Stops You Is What You See (D-0561)")]
        public static void Land()
        {
            var l = new MiniGameLanding("YardSolid"); if (!l.Open("Yard Solid (made and gone)")) return;
            GroundsKit k = GroundsBuilder.Standing(l.Scene); if (!l.Check(k != null, "the grounds stand")) { l.Finish(); return; }
            Rect house = House, plot = GroundsShape.Bounds(k.layout.Fence); var landing = new Vector3(k.layout.landing.x, k.G, k.layout.landing.y);
            List<(string name, Vector3 at, ShiftSize size)> places = Places(house); var was = Reached(places, landing, plot, out string first); l.Say("before: " + first);

            // ---- the grounds: what is solid is what is drawn
            GroundsSolid.Fit(k); Transform seals = k.root.Find("Seals"); if (seals != null) Object.DestroyImmediate(seals.gameObject);
            l.Check(GroundsFence.Seals(k.Group("Seals"), k.layout, GroundsFence.GateOf(k.layout), k.G) > 50, "the fence's invisible walls, flush with its pickets");
            foreach (Transform cloth in k.root.GetComponentsInChildren<Transform>().Where(t => t.name == "Blanket").ToList()) GroundsPicnic.Lay(k, cloth);

            // ---- things out of each other
            GameObject In(Transform on, string start) => on == null ? null : on.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith(start))?.gameObject;
            for (int i = 0; i < k.layout.sheds.Length; i++) { Transform shed = k.root.Find("Shed " + (i + 1)); GroundsShed.Tools(k, k.layout.sheds[i], In(shed, "TFP_Wheelbarrow"), In(shed, "TAI_Shovel")); }
            foreach (Transform porch in k.root.Cast<Transform>().Where(t => t.name.StartsWith("Porch"))) foreach (Transform pot in porch.Cast<Transform>().Where(t => t.name.Contains("Flower_Pot")).ToList()) GroundsPorch.ClearOfBench(In(porch, "TSP_Bench"), pot.gameObject);
            for (int i = 0; i < k.layout.porches.Length; i++)
            {
                Transform area = k.root.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("Porch " + (i + 1))); if (area == null) continue; int steps = GroundsPorch.Steps(k, area, k.layout.porches[i]); Physics.SyncTransforms(); l.Say($"{area.name}: {steps} steps along its deck");
                foreach (Transform step in area.Cast<Transform>().Where(t => t.name == "Deck Step")) foreach (Collider c in Physics.OverlapBox(step.position + Vector3.up * 0.3f, step.lossyScale * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) if (!c.transform.IsChildOf(k.root) && c.bounds.size.magnitude < 60f && MiniGameLanding.IsGame(c.transform.root.name)) l.Say($"LOOK: a deck step reaches into {c.transform.root.name} ({c.name})");
            }
            Transform dress = l.All.FirstOrDefault(t => t != null && t.name == "Dressing" && t.root.name == "House Garage"); if (l.Check(dress != null, "the garage's dressing")) { Move(dress.Find("Skateboard"), new Vector3(-46f, -160f, 121f), 90f); CourseBuilder.GarageTidy(dress, -160f); }
            Transform table = l.All.FirstOrDefault(t => t != null && t.name == "DiningTable"); if (l.Check(table != null, "the dining table"))
            {
                Vector3 at = table.position; foreach (Transform old in table.parent.Cast<Transform>().Where(t => t.name == "Dining Chair" || t.name == "Armchair_02" && Vector3.Distance(t.position, at) < 75f).ToList()) Object.DestroyImmediate(old.gameObject);
                CourseBuilder.DiningChairs(table.parent, GroundsKit.BoundsOf(table.gameObject)); l.Check(table.parent.Cast<Transform>().Count(t => t.name == "Dining Chair") == 4, "four chairs at it");
            }
            Transform maze = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Marble Maze"))?.transform.Find("Solid"); if (l.Check(maze != null, "the marble maze")) { Vector3 s = maze.GetComponents<BoxCollider>().OrderByDescending(b => b.size.x).First().size; MazeLander.Solids(maze, s.x, s.z); }
            foreach (Transform top in l.All.Where(t => t != null && t.name == "Plate top").ToList()) YardQuestLander.PlateSolid(top.gameObject);
            // the life-size weapons' stands are as high as a toy: it waded through the foam finger's in the playroom
            int stands = 0; foreach (Transform stand in l.All.Where(t => t != null && t.name == "Pedestal" && t.TryGetComponent(out MeshFilter _) && t.TryGetComponent(out Renderer r) && r.bounds.size.y > 0.5f).ToList()) { YardQuestLander.PlateSolid(stand.gameObject); stands++; }
            l.Say(stands + " life-size weapon stands are solid");
            int hidden = 0; Renderer[] plants = k.root.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Grass") || r.name.Contains("Flower_Patch") || r.name.Contains("Reed")).ToArray();
            foreach (GameObject game in l.Scene.GetRootGameObjects().Where(g => MiniGameLanding.IsGame(g.name)))
                foreach (Renderer part in game.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer) && r.bounds.size.magnitude > 1f && r.bounds.size.magnitude < 220f && r.bounds.min.y < -150f))
                    foreach (Renderer p in plants) { if (p == null) continue; Bounds b = p.bounds; b.Expand(new Vector3(b.size.x * -0.25f, 0f, b.size.z * -0.25f)); Transform whole = PrefabUtility.GetNearestPrefabInstanceRoot(p.gameObject)?.transform; if (whole != null && whole.gameObject.activeSelf && part.bounds.Intersects(b)) { whole.gameObject.SetActive(false); hidden++; } }
            l.Say($"{hidden} more plants that stood in a game are switched off"); Physics.SyncTransforms();

            // ---- checks
            void Apart(string what, GameObject a, GameObject b, float slack = 0f) { if (a == null || b == null) { l.Fail(what + ": not found"); return; } Bounds x = GroundsKit.BoundsOf(a), y = GroundsKit.BoundsOf(b); x.Expand(-slack * 2f); l.Check(!x.Intersects(y), what + " stand apart"); }
            GameObject Named(string name, string on) => l.All.FirstOrDefault(t => t != null && t.name == name && t.GetComponentsInParent<Transform>().Any(p => p.name.StartsWith(on)))?.gameObject; Transform one = k.root.Find("Shed 1"), front = k.root.Cast<Transform>().First(t => t.name.StartsWith("Porch 1"));
            Bounds barrow = GroundsKit.BoundsOf(In(one, "TFP_Wheelbarrow")); foreach (Collider c in Physics.OverlapBox(barrow.center + Vector3.up * 2f, barrow.extents * 0.8f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(one) && !(c is TerrainCollider)) l.Fail("the barrow stands in " + c.name + " of " + c.transform.root.name);
            Apart("the barrow and the balcony's fan", In(one, "TFP_Wheelbarrow"), Named("Fan", "Fan to the balcony")); Apart("the shovel and the trampoline", In(one, "TAI_Shovel"), In(k.root.Find("Climb"), "trampoline"));
            foreach (Transform pot in front.Cast<Transform>().Where(t => t.name.Contains("Flower_Pot"))) Apart("the porch's bench and " + pot.name, In(front, "TSP_Bench"), pot.gameObject);
            if (dress != null) { Apart("the garage's tyre and car", dress.Find("Tire")?.gameObject, dress.Find("Kart")?.gameObject); foreach (string n in new[] { "Skateboard", "Tire" }) { Bounds b = GroundsKit.BoundsOf(dress.Find(n).gameObject); l.Check(b.min.x > -128f && b.max.x < 24f && b.min.z > -127.5f && b.max.z < 127.5f, $"the {n.ToLower()} is inside the garage"); } }
            if (table != null) { GameObject[] chairs = table.parent.Cast<Transform>().Where(t => t.name == "Dining Chair").Select(t => t.gameObject).ToArray(); GameObject hutch = In(table.parent, "Cabinet_001"); foreach (GameObject c in chairs) { Apart("a dining chair and the hutch", c, hutch); foreach (GameObject d in chairs) if (d.GetInstanceID() > c.GetInstanceID()) Apart("two dining chairs", c, d); } }
            var now = Reached(places, landing, plot, out string then); l.Say("after: " + then);
            foreach (var p in places.Where((p, i) => was[i] && !now[i])) l.Fail($"{p.size}: {p.name} at {p.at:F0} could be reached before");
            foreach (var p in places.Where((p, i) => !was[i] && !now[i])) l.Say($"not on foot, before or after: {p.name} ({p.size}) at {p.at:F0}");
            foreach (string line in k.log.ToString().Split('\n')) if (line.Trim().Length > 0) l.Say(line.Trim());
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }

        private static void Move(Transform t, Vector3 at, float yaw)
        {
            if (t == null) return; t.rotation = Quaternion.Euler(0f, yaw, 0f); Bounds b = GroundsKit.BoundsOf(t.gameObject); t.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
        }

        /// <summary>Everything out in the yard a player goes to, and the size he goes there at.</summary>
        internal static List<(string name, Vector3 at, ShiftSize size)> Places(Rect house)
        {
            bool Out(Vector3 p) => p.y < -120f && p.y > -175f && !house.Contains(new Vector2(p.x, p.z)); var all = new List<(string, Vector3, ShiftSize)>();
            foreach (Component g in GameStops.All()) if (Out(g.transform.position)) foreach (var (size, scale) in new[] { (ShiftSize.Toy, 1f), (ShiftSize.Kid, 35f) }) if (GameStops.Stand(g, size, scale, null, out Vector3 at, out _)) all.Add((GameStops.Name(g), at, size));
            foreach (MonoBehaviour m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (m != null && Matter.Contains(m.GetType().Name) && Out(m.transform.position)) { all.Add((m.GetType().Name + " " + m.name, m.transform.position, ShiftSize.Toy)); all.Add((m.GetType().Name + " " + m.name, m.transform.position, ShiftSize.Kid)); }
            return all;
        }

        internal static bool[] Reached(List<(string name, Vector3 at, ShiftSize size)> places, Vector3 from, Rect plot, out string words)
        {
            var toy = new YardReach(from, 1f, 4f, plot, 11.5f); var kid = new YardReach(from, 35f, 8f, plot, 60f);
            bool[] ok = places.Select(p => p.size == ShiftSize.Toy ? toy.Near(p.at, 9f, 9f) : kid.Near(p.at, 34f, 40f)).ToArray();
            words = $"a toy walks {toy.Count * 16} of the yard, a kid {kid.Count * 64}; {ok.Count(o => o)} of {places.Count} places within reach"; return ok;
        }
    }
}
#endif
