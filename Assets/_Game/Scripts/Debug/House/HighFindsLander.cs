#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ShiftJam.HookPlacesLander;

namespace ShiftJam
{
    /// <summary>
    /// D-0600, his "more collectibles in vertical locations where we can get them with the hookshot". On top of what stands high in a room anyway (a shelf, the
    /// wardrobe, a lamp's shade, the fridge, the shed, the ice-cream van) lies a handful of coins; a brass ring at the edge holds the hook from the floor, and three
    /// coins hang in the air on the way up: where the lowest one is, there is the place to stand, and the line of them is the way to aim. The place to stand is
    /// looked for: the nearest free floor from which the ring is seen at a comfortable angle. Nothing of it stands on a floor. Root "High Finds (D-0600)"; to
    /// add one, add a line to Finds.
    /// </summary>
    public static class HighFindsLander
    {
        private const string RootName = "High Finds (D-0600)", Trail = "high";

        private sealed class Find
        {
            public string name; public Vector3 top; public float yaw; public int coins = 4; public string danger; public int dangers; public string star;
            public Find(string name, float x, float y, float z, float yaw, int coins = 4, string danger = null, int dangers = 1, string star = null) { this.name = name; top = V(x, y, z); this.yaw = yaw; this.coins = coins; this.danger = danger; this.dangers = dangers; this.star = star; }
        }

        /// <summary>Name, a point on its top, the way out into the room (degrees), coins up there, what else is up there.</summary>
        private static readonly Find[] Finds =
        {
            new Find("Bedroom shelf", -121f, 41f, -45f, 90f), new Find("Bedside table", 96.7f, 32f, -113.4f, 290f),
            new Find("Playroom wardrobe", 654f, 113f, -265f, 315f, 6, "MouseTrap", 3, "high-wardrobe"), new Find("Playroom window sill", 480f, 43f, 15f, 180f), new Find("Playroom sofa", 665f, 44f, -118f, 270f),
            new Find("Games room couch", 235f, 47f, 147.8f, 180f),
            new Find("Last bookcase", 213f, 92f, -215f, 180f, 6),
            new Find("Attic trunk", 60f, 141f, -317f, 20f),
            new Find("Living room closet", 180f, -74.6f, 48f, 180f, 5, "Cobweb"), new Find("Living room lamp", 268f, -83f, -149f, 90f, 3), new Find("Armchair", 94f, -102f, -275f, 60f),
            new Find("Kitchen cabinet", 588f, -116f, 46f, 180f),
            new Find("Garage shelf", 11f, -111.7f, 89f, 270f, 5), new Find("Tool room shelf", 10f, -111.7f, -190f, 270f, 5),
            new Find("Basement fridge", 86f, -198f, -19f, 135f, 5),
            new Find("Garden shed", -90f, -43f, 331f, 90f, 6), new Find("Picnic table", 570f, -129f, 221f, 0f),
            new Find("Number seven's minivan", 1770f, -48f, 721f, 150f, 6), new Find("Yard sale dresser", 2205f, -63f, 211f, 270f, 4, "MouseTrap"),
        };

        private static readonly System.Reflection.MethodInfo RayMesh = typeof(HandleUtility).GetMethod("IntersectRayMesh", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        private static List<(MeshFilter f, Bounds b)> _seen;
        /// <summary>There is something to be seen at this place too, not only something solid (a mirror's solid is a box, its frame a hand's breadth).</summary>
        private static bool Seen(Vector3 p)
        {
            if (_seen == null) { _seen = new List<(MeshFilter, Bounds)>(); foreach (MeshFilter f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (f.sharedMesh != null && f.TryGetComponent(out MeshRenderer r) && r.enabled) { Bounds b = r.bounds; b.Expand(1.6f); _seen.Add((f, b)); } }
            foreach ((MeshFilter f, Bounds b) in _seen)
            {
                if (f == null || !b.Contains(p)) continue;
                var a = new object[] { new Ray(p + Vector3.up * 0.9f, Vector3.down), f.sharedMesh, f.transform.localToWorldMatrix, null };
                if ((bool)RayMesh.Invoke(null, a) && ((RaycastHit)a[3]).point.y > p.y - 0.9f) return true;
            }
            return false;
        }

        /// <summary>The rod a ring hangs on: from the ring to where the thing itself begins.</summary>
        private static void Eye(Transform p, Vector3 ring, Vector3 land, Vector3 d)
        {
            Vector3 from = ring + Vector3.up * 0.9f, to = V(land.x, from.y, land.z); float far = V(to.x - from.x, 0f, to.z - from.z).magnitude;
            for (float t = 0.3f; t < far; t += 0.2f) { Vector3 q = from - d * t; if (Seen(V(q.x, land.y, q.z))) { to = V(q.x, land.y + 0.1f, q.z) - d * 0.5f; break; } }
            Rod(p, "Eye", from, to, 0.24f, _iron);
        }

        /// <summary>Something to stand on all round it, not the round end of a roof one slides off.</summary>
        private static bool Firm(Vector3 p, Vector3 d) { foreach (Vector3 o in new[] { d, -d, V(d.z, 0f, -d.x), V(-d.z, 0f, d.x) }) if (!Down(p + o * 0.6f + Vector3.up * 0.7f, 1.4f, out RaycastHit h) || Mathf.Abs(h.point.y - p.y) > 0.42f) return false; return true; }
        private static bool Springy(Vector3 feet) => Physics.OverlapSphere(feet + Vector3.up * 0.6f, 1.2f, ~0, QueryTriggerInteraction.Collide).Any(c => c.GetComponentInParent<LaunchPad>() != null);
        private static bool Down(Vector3 from, float far, out RaycastHit h) => Physics.Raycast(from, Vector3.down, out h, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        private static bool Room(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * 0.55f, feet + Vector3.up * 1.5f, 0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        private static bool Clear(Vector3 a, Vector3 b, out string by) { Vector3 d = b - a; bool hit = Physics.SphereCast(a, 0.45f, d.normalized, out RaycastHit h, d.magnitude - 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); by = hit ? h.collider.name : null; return !hit; }

        /// <summary>What the hook itself asks before it offers a place (Grapple.Made and Passes): the line to the ring is free, and a body gets through to just outside the edge it climbs over.</summary>
        private static bool Offered(Vector3 feet, Vector3 ring, Vector3 edge, Vector3 d, out string by)
        {
            by = null; Vector3 chest = feet + Vector3.up * 1.2f, to = ring - chest;
            if (Physics.Raycast(chest, to.normalized, out RaycastHit h, to.magnitude - 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { by = "line: " + h.collider.name; return false; }
            Vector3 way = edge + d * 0.65f + Vector3.up * 0.05f - chest;
            if (Physics.SphereCast(chest, 0.31f, way.normalized, out h, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { by = "body: " + h.collider.name; return false; }
            return true;
        }

        /// <summary>The floors: basement, downstairs and garden, street, upstairs, attic.</summary>
        private static readonly float[] Levels = { -272f, -160f, -146.9f, 0f, 116f };
        private static float Storey(float top) => Levels.Where(v => v < top - 10f).Max();
        /// <summary>Not the floor of the room but something that stands on it.</summary>
        private static bool OnSomething(Vector3 feet) => Levels.All(v => Mathf.Abs(feet.y - v) > 2.6f);

        [MenuItem("Shift Jam/House/Hook Places/High Finds, Lay Them Again (D-0600)")]
        public static void Land()
        {
            var l = new MiniGameLanding("HighFinds"); if (!l.Open(RootName)) return; Begin(l, Trail); int laid = 0; _seen = null;
            foreach (Find f in Finds)
            {
                Transform p = new GameObject(f.name).transform; p.SetParent(l.Root, false);
                Vector3 above = V(f.top.x, float.IsNaN(f.top.y) ? 60f : f.top.y + 2.5f, f.top.z); if (!Down(above, float.IsNaN(f.top.y) ? 260f : 9f, out RaycastHit h) || h.normal.y < 0.8f) { l.Say($"LOOK: no top at {f.name}"); Object.DestroyImmediate(p.gameObject); continue; }
                if (!Seen(h.point)) { l.Say($"LOOK: the top of {f.name} is not to be seen ({h.point:F0}): its solid is bigger than it looks"); Object.DestroyImmediate(p.gameObject); continue; }
                p.position = h.point;
                if (!Best(f, h.point, out Vector3 stand, out Vector3 ring, out Vector3 land, out Vector3 lip, out Vector3 d)) { l.Say($"LOOK: nowhere to stand for {f.name} ({h.point:F0}): {_why}"); Object.DestroyImmediate(p.gameObject); continue; }
                Ring(p, ring, 1.05f, d); Eye(p, ring, land, d);
                float far = (ring - stand).magnitude; HookSpot spot = Up(p, "High find " + f.name, ring, land, Mathf.Max(70f, far * 1.3f));
                Transform edge = spot.transform.Find("Edge"); if (edge == null) { edge = new GameObject("Edge").transform; edge.SetParent(spot.transform, true); l.Set(spot, ("edge", edge)); } edge.position = lip;   // the very end of the top, past a sill's nose or down a roof's slope
                Vector3 from = stand + Vector3.up * 1.3f; foreach (float t in new[] { 0.22f, 0.5f, 0.78f }) Coins(p, Vector3.Lerp(from, ring, t));
                List<Vector3> up = Top(land, h.point, f.coins + f.dangers * (f.danger != null ? 1 : 0) + (f.star != null ? 1 : 0)); int n = 0;
                if (f.star != null && up.Count > 0) { Vector3 far_ = up.OrderByDescending(q => (q - land).sqrMagnitude).First(); up.Remove(far_); Star(p, f.star, far_ + Vector3.up * 2.4f); }
                if (f.danger != null) for (int i = 0; i < f.dangers && up.Count > f.coins; i++) { Vector3 q = up.OrderByDescending(x => Mathf.Min((x - land).magnitude, 14f) + (i + 1) * 0.37f % 1f).First(); up.Remove(q); Trap(p, f.danger, q, 40f + i * 110f); }
                foreach (Vector3 q in up.Take(f.coins)) { Coins(p, q + Vector3.up * 1.3f); n++; }
                laid++; l.Say($"{f.name}: {h.point.y - stand.y:F0} up, from {stand.x:F1},{stand.y:F1},{stand.z:F1}, {far:F0} away at {Mathf.Atan2(ring.y - from.y, new Vector2(ring.x - from.x, ring.z - from.z).magnitude) * Mathf.Rad2Deg:F0} degrees, {n} coins on top");
            }
            laid += OnVan(l) ? 1 : 0;
            l.Star("high-wardrobe", "On top of the wardrobe", "Playroom"); l.Star("high-van", "Extra sprinkles", "Cul-de-sac");
            var far2 = l.Root.gameObject.AddComponent<MiniGameFar>(); l.Set(far2, ("most", 700f));
            l.Check(laid >= Finds.Length, $"{laid} of {Finds.Length + 1} finds laid, {CoinsLaid} coins"); l.Finish();
        }

        /// <summary>
        /// The ice-cream van drives round and round (D-0583), and its roof is worth the ride: a star behind the big cone, coins along the sides, a ring
        /// at the back and one on either side. Whoever stands up there goes along (RoofRide). Its one tall box becomes the roof, the bonnet, the hatch
        /// and the cone. Everything in the van's own space.
        /// </summary>
        internal static bool OnVan(MiniGameLanding l)
        {
            const string own = "High find: the roof"; GameObject van = GameObject.Find("The ice-cream van"); if (van == null || !van.TryGetComponent(out BoxCollider body)) { l.Say("LOOK: no ice-cream van"); return false; }
            Transform t = van.transform, old = t.Find(own); if (old != null) Object.DestroyImmediate(old.gameObject);
            var p = new GameObject(own).transform; p.SetParent(t, false); const float roof = 94f, back = -92.8f, front = 43.8f, side = 37.1f;
            void Fit(BoxCollider b, Vector3 min, Vector3 max) { b.center = (min + max) * 0.5f; b.size = max - min; }
            Fit(body, V(-side, 12f, back), V(side, roof, front)); body.isTrigger = false;
            foreach ((string name, Vector3 min, Vector3 max) in new[] { ("Bonnet", V(-side, 12f, front), V(side, 48.1f, 74.3f)), ("Hatch", V(-13.5f, roof - 1f, -69.5f), V(13.5f, 100.8f, -25f)) }) { var g = new GameObject(name); g.transform.SetParent(p, false); Fit(g.AddComponent<BoxCollider>(), min, max); }
            var cone = new GameObject("Cone"); cone.transform.SetParent(p, false); var c = cone.AddComponent<CapsuleCollider>(); c.center = V(0f, 120.8f, 18.3f); c.radius = 8f; c.height = 58f; Physics.SyncTransforms();
            int n = 0; foreach ((string name, Vector3 edge, Vector3 d) in new[] { ("", V(0f, roof, back), Vector3.back), (" left", V(-side, roof, -8f), Vector3.left), (" right", V(side, roof, -8f), Vector3.right) })
            {
                Vector3 e = t.TransformPoint(edge), way = t.TransformDirection(d), ring = e + way * 0.75f + Vector3.down, land = e - way * 3.4f; Ring(p, ring, 1.05f, way); Rod(p, "Eye", ring + Vector3.up * 0.9f, e - way * 0.6f + Vector3.up * 0.1f, 0.24f, _iron);
                HookSpot spot = Up(p, "High find Ice-cream van" + name, ring, land, 180f); Transform lip = spot.transform.Find("Edge"); if (lip != null) lip.position = e + way * 0.1f; else l.Fail("no edge on the van" + name); n++;
            }
            foreach (float x in new[] { -26f, 26f }) foreach (float z in new[] { -62f, -22f, 18f }) Coins(p, t.TransformPoint(V(x, roof + 1.3f, z)));
            Star(p, "high-van", t.TransformPoint(V(0f, roof + 2.4f, 35f))); Transform star = p.Cast<Transform>().First(q => q.name.StartsWith("Star")); Rigidbody apart = star.gameObject.AddComponent<Rigidbody>(); apart.isKinematic = true; apart.useGravity = false;   // else touching it counts as touching the van
            if (!van.TryGetComponent(out RoofRide ride)) ride = van.AddComponent<RoofRide>(); l.Set(ride, ("roof", body)); l.Say($"Ice-cream van: {n} rings, 6 coins and a star on its roof"); return true;
        }

        /// <summary>The edge of the top, a place to land behind it, a ring over it, and the best place to stand: seen at about 50 degrees, the way free.</summary>
        private static string _why;
        private static bool Best(Find f, Vector3 top, out Vector3 stand, out Vector3 ring, out Vector3 land, out Vector3 lip, out Vector3 way)
        {
            stand = ring = land = lip = way = default; float best = float.MaxValue; int small = 0, inside = 0, floors = 0, steep = 0; var blocks = new Dictionary<string, int>();
            for (int k = 0; k <= 12; k++)
            {
                float yaw = f.yaw + (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 12.5f; Vector3 d = Dir(yaw), edge = top;
                for (float t = 0.2f; t < 70f; t += 0.2f) { Vector3 q = edge; Vector3 at = top + d * t; at.y = q.y; if (!Down(at + Vector3.up * 1.2f, 1.9f, out RaycastHit h) || h.normal.y < 0.7f) break; edge = h.point; }
                Vector3 r = edge + d * 0.75f + Vector3.down * 1f, l = default; bool lands = false; for (float t = 0.9f; t < 9f && !lands; t += 0.3f) { Vector3 at = edge - d * t; if (Down(at + Vector3.up * 1.2f, 2.2f, out RaycastHit h) && h.normal.y > 0.8f && Room(h.point) && Firm(h.point, d) && Seen(h.point)) { l = h.point; lands = true; } }
                if (!lands) { small++; continue; } Vector3 rim = V(edge.x, Mathf.Max(edge.y, l.y), edge.z) + d * 0.1f; for (int o = 0; o < 6 && Physics.CheckSphere(r, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); o++) r += d * 0.5f; if (Physics.CheckSphere(r, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { inside++; continue; }
                for (float run = 9f; run < 130f; run += 3f)
                {
                    if (!Down(r + d * run + Vector3.up * 0.5f, 260f, out RaycastHit g) || g.normal.y < 0.9f || r.y - g.point.y < 13f || !Room(g.point) || g.collider.GetComponentInParent<Rigidbody>() != null || Springy(g.point) || g.point.y < Storey(top.y) - 16f) continue; floors++;
                    float angle = Mathf.Atan2(r.y - g.point.y - 1.3f, run) * Mathf.Rad2Deg; if (angle < 34f || angle > 58f) { steep++; continue; } Vector3 to = r; string by = null; bool free = false; for (int o = 0; o < 5 && !free; o++) { to = r + d * (o * 0.8f); free = Clear(g.point + Vector3.up * 1.3f, to, out by) && Offered(g.point, to, rim, d, out by); }   // a sill's nose, a cornice: the ring hangs a little further out
                    if (!free) { blocks[by] = blocks.TryGetValue(by, out int was) ? was + 1 : 1; continue; }
                    float worth = Mathf.Abs(angle - 49f) + k * 1.4f + (to - r).magnitude * 2f + (OnSomething(g.point) ? 16f : 0f); if (worth >= best) continue; best = worth; stand = g.point; ring = to; land = l; lip = rim; way = d;
                }
            }
            _why = $"{small} ways too small to land, {inside} no room for the ring, {floors} floors seen, {steep} too steep or flat, in the way: {string.Join(", ", blocks.OrderByDescending(b => b.Value).Take(4).Select(b => b.Key + " " + b.Value))}"; return best < float.MaxValue;
        }

        /// <summary>Places on the top round where one lands, at least 2.6 apart, nearest first.</summary>
        private static List<Vector3> Top(Vector3 land, Vector3 mid, int many)
        {
            var all = new List<Vector3>(); for (float x = -40f; x <= 40f; x += 1.3f) for (float z = -40f; z <= 40f; z += 1.3f) { Vector3 at = V(mid.x + x, land.y, mid.z + z); if (Down(at + Vector3.up * 5f, 9f, out RaycastHit h) && h.normal.y > 0.85f && Mathf.Abs(h.point.y - land.y) < Mathf.Max(0.9f, 0.45f * new Vector2(at.x - land.x, at.z - land.z).magnitude) && Mathf.Abs(h.point.y - land.y) < 4f && Room(h.point)) all.Add(h.point); }
            int seen = 0;
            var got = new List<Vector3>(); foreach (Vector3 q in all.OrderBy(q => Mathf.Abs((q - land).magnitude - 3.4f))) { if (got.Count >= many) break; if (got.All(o => (o - q).sqrMagnitude > 2.6f * 2.6f) && (q - land).sqrMagnitude > 1.6f * 1.6f && seen++ < many * 6 && Seen(q)) got.Add(q); }
            if (got.Count == 0) got.Add(land); return got;
        }
    }
}
#endif
