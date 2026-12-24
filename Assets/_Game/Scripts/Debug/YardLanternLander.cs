#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0564: cores out in the garden (GroundsLanterns) on the grounds as they stand, the words a refused shift says about each, the same
    /// for two old cores that had none (by the veranda, by the living room's cushion: a toy outside was sent to "the little door"), and
    /// pickets round the pen past the gate. Finds each lantern a free, level place beside a path near where it is wanted the first time;
    /// after that the places are the layout's (GroundsLayout > Lanterns), his to move. Re-run safe.</summary>
    public static class YardLanternLander
    {
        private static readonly (string core, Vector2 near, string where)[] Wanted =
        {
            ("CoreY_Woods", new Vector2(-255f, -1040f), "by the lantern in the woods"), ("CoreY_Meadow", new Vector2(610f, -1030f), "by the lantern in the far meadow"), ("CoreY_Stones", new Vector2(-272f, -165f), "by the lantern at the stepping stones"),
            ("CoreY_Pond", new Vector2(290f, 520f), "by the lantern behind the pond"), ("CoreY_Gate", new Vector2(1235f, 340f), "by the lantern at the garden gate"), ("CoreY_Swings", new Vector2(40f, -640f), "by the lantern at the swings"), ("CoreY_Picnic", new Vector2(860f, -610f), "by the lantern past the picnic tables"),
            ("CoreY_Fair", new Vector2(862f, 118f), "by the lantern at the fair"),   // D-0568: on the pitch he was refused three times, and sent to the gate
        };
        private static readonly (string core, string where)[] Unnamed = { ("Core_Garden", "on the lawn by the veranda"), ("Core_Landing", "by the big cushion in the living room") };

        [MenuItem("Shift Jam/House/Lanterns In The Garden (D-0564)")]
        public static void Land()
        {
            var l = new MiniGameLanding("YardLantern"); if (!l.Open("Yard Lanterns (made and gone)")) return;
            GroundsBuilder.Kit(); GroundsKit k = GroundsBuilder.Standing(l.Scene); if (!l.Check(k != null, "the grounds stand")) { l.Finish(); return; }
            Rect plot = GroundsShape.Bounds(k.layout.Fence); var landing = new Vector3(k.layout.landing.x, k.G, k.layout.landing.y); Transform old = k.root.Find(GroundsLanterns.Area); if (old != null) Object.DestroyImmediate(old.gameObject); Physics.SyncTransforms();
            List<(string name, Vector3 at, ShiftSize size)> places = YardSolidLander.Places(YardSolidLander.House); bool[] was = YardSolidLander.Reached(places, landing, plot, out string first); l.Say("before: " + first);

            // ---- where they stand
            List<GroundsLayout.Lantern> have = (k.layout.lanterns ?? new GroundsLayout.Lantern[0]).Where(n => n != null).ToList(); Rect[] games = Games(l);
            foreach (var want in Wanted)
            {
                if (have.Any(n => n.core == want.core)) continue;
                Vector2 at = want.near; float post = 0f; if (!new[] { GroundsLanterns.Room, 31f, 25f }.Any(room => Spot(k, games, have, want.near, room, out at, out post))) { l.Fail("no free place for " + want.core + " near " + want.near); continue; }
                have.Add(new GroundsLayout.Lantern { core = want.core, at = at, post = post, where = want.where }); l.Say($"{want.core} at ({at.x:F0}, {at.y:F0}), {Vector2.Distance(at, want.near):F0} from where it was wanted");
            }
            k.layout.lanterns = have.ToArray(); EditorUtility.SetDirty(k.layout); GroundsLanterns.Build(k);
            int hidden = 0; foreach (Renderer r in k.root.GetComponentsInChildren<Renderer>()) { if (!(r.name.Contains("Grass") || r.name.Contains("Flower_Patch") || r.name.Contains("Reed"))) continue; Vector3 c = r.bounds.center; if (!have.Any(n => Vector2.Distance(n.at, new Vector2(c.x, c.z)) < 32f)) continue; GameObject whole = PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject); if (whole != null && whole.activeSelf) { whole.SetActive(false); hidden++; } }
            l.Say(hidden + " tufts of grass and flowers in their places are switched off");

            // ---- the gate's pen
            GroundsFence.Gate gate = GroundsFence.GateOf(k.layout); GroundsFence.Pen(k, gate); Transform seals = k.root.Find("Seals"); if (seals != null) Object.DestroyImmediate(seals.gameObject); l.Check(GroundsFence.Seals(k.Group("Seals"), k.layout, gate, k.G) > 50, "the fence's invisible walls");
            for (float d = 84f; d < 130f; d += 5f) { Vector2 p = gate.centre + gate.outward * d; if (k.GroundAt(p.x, p.y) > k.G + 3f) { l.Say($"the bank past the pen starts {d:F0} out"); l.Check(d > 92f, "the pickets stand in front of it"); break; } }

            // ---- the words
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset"); if (l.Check(set != null, "the objective set"))
            {
                List<CorePlace> words = (set.corePlaces ?? new CorePlace[0]).ToList(); int added = 0; foreach (var (core, where) in have.Select(n => (n.core, n.where)).Concat(Unnamed)) if (!words.Any(w => w != null && w.core == core)) { words.Add(new CorePlace { core = core, where = where }); added++; }
                set.corePlaces = words.ToArray(); EditorUtility.SetDirty(set); l.Say(added + " place words added");
            }
            foreach (var (name, _) in Unnamed) { ShiftSource core = Object.FindObjectsByType<ShiftSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(s => s.name == name); if (!l.Check(core != null, name)) continue; CoreMarker m = core.TryGetComponent(out CoreMarker has) ? has : core.gameObject.AddComponent<CoreMarker>(); m.Setup(name, true, true); EditorUtility.SetDirty(m); }

            // ---- checks: each core within reach of a toy and a kid, with room beside it to grow; nothing lost
            Physics.SyncTransforms(); places = YardSolidLander.Places(YardSolidLander.House); bool[] now = YardSolidLander.Reached(places, landing, plot, out string then); l.Say("after: " + then);
            foreach (GroundsLayout.Lantern n in have)
            {
                foreach (ShiftSize size in new[] { ShiftSize.Toy, ShiftSize.Kid }) { int i = places.FindIndex(p => p.name == "ShiftSource " + n.core && p.size == size); l.Check(i >= 0 && now[i], $"a {size} gets to {n.core} on foot"); }
                // beside it, not on it: the stone, the core and the ground under a kid's feet do not count
                float turn = n.post * Mathf.Deg2Rad; var to = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)); var hits = new List<string>(); foreach (float a in new[] { 180f, 225f, 135f, 270f, 90f }) { Vector2 at = n.at + (Vector2)(Quaternion.Euler(0f, 0f, a) * to) * 5f; Vector3 feet = On(k, at) + Vector3.up * 2.5f; hits.AddRange(Physics.OverlapCapsule(feet + Vector3.up * 10.5f, feet + Vector3.up * 60f, 10.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => !(c is TerrainCollider) && c.name != n.core && c.name != "Stone").Select(c => c.name)); }
                l.Check(hits.Count == 0, $"room for a kid on every open side of {n.core}" + (hits.Count > 0 ? ": " + string.Join(", ", hits.Distinct()) : ""));
            }
            foreach (var (name, at, size) in places.Where((p, i) => !now[i])) l.Say($"not on foot: {name} ({size}) at {at:F0}"); int gone = was.Count(w => w) + have.Count * 4 - now.Count(w => w); l.Check(gone <= 0, "no place lost (" + -gone + ")");
            foreach (string line in k.log.ToString().Split('\n')) if (line.Trim().Length > 0) l.Say(line.Trim());
            AssetDatabase.SaveAssets(); Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }

        private static Rect[] Games(MiniGameLanding l) => l.Scene.GetRootGameObjects().Where(g => MiniGameLanding.IsGame(g.name)).SelectMany(g => g.GetComponentsInChildren<Renderer>()).Where(r => r.enabled && !(r is ParticleSystemRenderer) && r.bounds.size.x < 120f && r.bounds.size.z < 120f && r.bounds.min.y < -120f).Select(r => Rect.MinMaxRect(r.bounds.min.x - 34f, r.bounds.min.z - 34f, r.bounds.max.x + 34f, r.bounds.max.z + 34f)).ToArray();

        private static Vector3 On(GroundsKit k, Vector2 p) => new Vector3(p.x, k.GroundAt(p.x, p.y), p.y);

        /// <summary>The nearest free, level place beside a path; the post on the side away from it.</summary>
        private static bool Spot(GroundsKit k, Rect[] games, List<GroundsLayout.Lantern> have, Vector2 want, float room, out Vector2 at, out float post)
        {
            Vector2[] fence = k.layout.Fence; Rect house = YardSolidLander.House;
            for (float r = 0f; r <= 260f; r += 6f)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(r * 0.8f)); for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n; Vector2 p = want + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (GroundsShape.SignedDistance(fence, p) > -52f || p.x > house.xMin - 50f && p.x < house.xMax + 50f && p.y > house.yMin - 210f && p.y < house.yMax + 110f || have.Any(h => Vector2.Distance(h.at, p) < 200f) || games.Any(g => g.Contains(p)) || k.layout.ponds.Any(w => GroundsShape.SignedDistance(w.outline, p) < w.bank + room)) continue;
                    float near = float.MaxValue; Vector2 from = p; foreach (GroundsLayout.Path way in k.layout.paths) for (int s = 0; s + 1 < way.points.Length; s++) { Vector2 u = way.points[s], v = way.points[s + 1] - u, on = u + v * Mathf.Clamp01(Vector2.Dot(p - u, v) / Mathf.Max(v.sqrMagnitude, 1e-4f)); float d = Vector2.Distance(p, on) - way.width * 0.5f; if (d < near) { near = d; from = on; } } if (near < 17f || near > 70f) continue;
                    float low = float.MaxValue, high = float.MinValue; for (int s = 0; s < 12; s++) { Vector2 q = p + new Vector2(Mathf.Cos(s * 0.5236f), Mathf.Sin(s * 0.5236f)) * (s % 2 == 0 ? 14f : 27f); float y = k.GroundAt(q.x, q.y); low = Mathf.Min(low, y); high = Mathf.Max(high, y); } if (high - low > 2.4f) continue;
                    Vector3 foot = On(k, p); bool Taken(Collider[] hits) => hits.Any(c => !(c is TerrainCollider) && !(c.isTrigger && c.bounds.size.magnitude > 90f)); if (Taken(Physics.OverlapCapsule(foot + Vector3.up * (room + 1f), foot + Vector3.up * 105f, room, ~0, QueryTriggerInteraction.Collide)) || Taken(Physics.OverlapBox(foot + Vector3.up * 8f, new Vector3(room, 8f, room), Quaternion.identity, ~0, QueryTriggerInteraction.Collide))) continue;
                    at = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)); Vector2 away = p - from; float turn = Mathf.Round(Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg);
                    foreach (float by in new[] { 0f, 30f, -30f, 60f, -60f, 85f, -85f })
                    {
                        (Vector2 stands, Vector2 hangs) = GroundsLanterns.Post(at, post = turn + by); if (!Taken(Physics.OverlapCapsule(On(k, stands) + Vector3.up * 7f, On(k, stands) + Vector3.up * 100f, 6f, ~0, QueryTriggerInteraction.Collide)) && !Taken(Physics.OverlapCapsule(On(k, hangs) + Vector3.up * 70f, On(k, hangs) + Vector3.up * 95f, 9f, ~0, QueryTriggerInteraction.Collide))) return true;
                    }
                }
            }
            at = want; post = 0f; return false;
        }
    }
}
#endif
