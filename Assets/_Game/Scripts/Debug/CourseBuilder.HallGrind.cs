#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0647, scene two of act one: the flat hallway is where a toy learns to grind. A first rail down from the last rope, side-on; then two rails over
    /// the floor with a hop from one to the other; then the same hop in the dark over the big gap, in place of the pencils, with a net under it. Darts, skittles
    /// and the soldier stand at the playroom's fort now, the Colour Belt in the basement. Numbers: HallGrindLayout. New parts are under the scene's root
    /// "House Hall Grind"; old ones are switched off or moved, not deleted. It can be run again.</summary>
    public static partial class CourseBuilder
    {
        internal const string HallGrindRoot = "House Hall Grind", HallZone = "Environment/Zones/R2_FlatzoneHallway", FortGroup = "Practice (D-0647)";

        [MenuItem("Shift Jam/House/Hall Grind: Land (D-0647)")] public static void LandHallGrindMenu() => Debug.Log(LandHallGrind());

        public static string LandHallGrind()
        {
            var l = new MiniGameLanding("HallGrind"); if (!l.Open(HallGrindRoot)) return l.Log.ToString();
            var s = AssetDatabase.LoadAssetAtPath<HallGrindLayout>(HallGrindLayout.Path); if (s == null) { s = ScriptableObject.CreateInstance<HallGrindLayout>(); AssetDatabase.CreateAsset(s, HallGrindLayout.Path); }
            Log.Clear(); DownMats.Load(); var made = new HallGrindMaker(l, s); made.Make(); if (l.Ok) made.Checks(); if (l.Ok) DropCheck.Report(l);
            foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { made.Words(); EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[HallGrind] LANDED and saved." : "[HallGrind] FAILED, the scene was not saved.");
        }

        private sealed class HallGrindMaker
        {
            private readonly MiniGameLanding l; private readonly HallGrindLayout s; private readonly Transform root, hall, fort; private readonly Carpentry look, over; private Material bar, wood, rope, glow, panel, knob;
            private GrindRail flat, first, second, third, fourth; private Collider net; private int coins;

            internal HallGrindMaker(MiniGameLanding landing, HallGrindLayout layout)
            {
                l = landing; s = layout; root = l.Root; hall = Objectives.Resolve(l.Scene, HallZone); fort = Objectives.Resolve(l.Scene, "Environment/Zones/R3_Playroom"); l.Check(hall != null && fort != null, "the hallway and the playroom");
                look = new Carpentry(Child(root, "Brackets"), "HallGrind"); over = new Carpentry(Child(root, "Lights on edges"), "HallGrindGo");
            }

            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            private Material Mat(string name) { var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/" + name + ".mat"); l.Check(m != null, "the material " + name); return m; }
            private Transform Part(string name) { Transform t = hall.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name); l.Check(t != null, "in the hallway: " + name); return t; }

            internal void Make()
            {
                if (!l.Ok) return; bar = Mat("Way_Copper"); glow = Mat("Travel_Glow"); panel = Mat("Wardrobe_Lid"); knob = Mat("Wool_Cream"); rope = Mat("Wardrobe_Scrape"); wood = DownMats.Stair; if (!l.Ok) return;
                for (int i = 0; i < 5; i++) Part("Pencil_" + i)?.gameObject.SetActive(false);
                foreach (string n in new[] { "PistolStand", "HallAmmo" }) Part(n)?.gameObject.SetActive(false);
                foreach (Collectible c in Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name.StartsWith("Coin hallway_run") && s.gap.Contains(new Vector2(c.transform.position.x + 1.5f, c.transform.position.z))) c.gameObject.SetActive(false);   // they hung over the pencils
                if (!l.Ok) return; Rails(); Net(); Slimes(); Fort(); Belt(); look.Lay(); over.Lay(false); Physics.SyncTransforms(); l.Say($"{coins} coins");
            }

            // ---------- the rails ----------

            private void Rails()
            {
                flat = Rail("1 Down from the rope", s.flat, -140f); first = Rail("2 Over the floor", s.first, -160f); second = Rail("3 And the one beside it", s.second, -140f); third = Rail("4 Over the gap", s.third, -140f); fourth = Rail("5 And across", s.fourth, -160f);
                foreach (GrindRail r in new[] { first, third }) { Vector3 p = r.Point(0f, out Vector3 to); to.y = 0f; to.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, to); for (int i = 0; i < (r == first ? 3 : 1); i++) { Vector3 tip = V(p.x, 0.03f, p.z) - to * (0.9f + i * 1.6f); foreach (int k in new[] { -1, 1 }) over.Beam(glow, tip, tip - to * 0.9f + side * (k * 0.9f), 0.3f, 0.05f); } }
                Transform sign = Part("Sign2_Soldier"); if (sign == null) return; sign.position = s.sign; l.Set(sign.GetComponentInChildren<Lettering>(true), ("words", s.signWords));
            }

            /// <summary>A copper bar on brackets from the wall (its z), with lights running along it, a lamp and coins over it.</summary>
            private GrindRail Rail(string name, Vector3[] at, float wall)
            {
                Transform on = Child(root, name), t = Child(on, "Rail"); for (int i = 0; i < at.Length; i++) { var g = new GameObject("Point " + i); g.transform.SetParent(t, false); g.transform.position = at[i]; }
                var r = t.gameObject.AddComponent<GrindRail>(); t.GetComponent<MeshRenderer>().sharedMaterial = bar; r.Set(false, false, s.thick);
                foreach (Vector3 p in at) { Vector3 under = p + Vector3.down * (s.thick + 0.12f), foot = V(p.x, Mathf.Max(0.3f, p.y - 1.6f), wall + Mathf.Sign(p.z - wall) * 0.15f); if (p.x > s.gap.xMin && p.x < s.gap.xMax) foot.y = p.y - 1.6f; look.Beam(wood, under, foot, 0.3f, 0.3f); look.Box(wood, foot - V(0.5f, 0.5f, 0.15f), foot + V(0.5f, 0.5f, 0.15f)); }
                Light lamp = PointLight("Lamp", on, r.Point(r.Length * 0.5f, out _) + Vector3.up * 2.6f, 18f, 60f, new Color(0.45f, 0.95f, 0.92f)); l.Set(t.gameObject.AddComponent<TravelCue>(), ("rail", r), ("over", s.thick + 0.05f), ("lamps", new Object[] { lamp }));
                for (float d = 4f; d < r.Length - 2f; d += 5f) { int i = coins++; var g = new GameObject($"Coin hall-rails {i:00}") { layer = 2 }; g.transform.SetParent(on, false); g.transform.position = r.Point(d, out _) + Vector3.up * (s.thick + 1.15f); g.AddComponent<Collectible>().Setup("hall-rails", i, s.coin); }
                l.Say($"{name}: {r.Length:F0} long"); return r;
            }

            // ---------- the net under the gap ----------

            private void Net()
            {
                Transform on = Child(root, "6 The net"), slides = Child(on, "Net"); Rect g = s.gap; float y = s.net; var weave = new Carpentry(Child(slides, "Ropes"), "HallNet");
                for (float x = g.xMin + 0.4f; x < g.xMax; x += s.mesh) weave.Beam(rope, V(x, y - 0.1f, g.yMin), V(x, y - 0.1f, g.yMax), 0.16f, 0.16f); for (float z = g.yMin + 0.4f; z < g.yMax; z += s.mesh) weave.Beam(rope, V(g.xMin, y - 0.1f, z), V(g.xMax, y - 0.1f, z), 0.16f, 0.16f); weave.Lay(false);
                Transform solid = l.Child("Solid", slides, V(g.center.x, y - 0.25f, g.center.y), Quaternion.identity); var box = solid.gameObject.AddComponent<BoxCollider>(); box.size = V(g.width, 0.5f, g.height); net = box;
                Transform gate = l.Child("Gate", on, V(g.center.x, y + 1.2f, g.center.y), Quaternion.identity); gate.gameObject.layer = 2; var near = gate.gameObject.AddComponent<BoxCollider>(); near.isTrigger = true; near.size = V(g.width - 1f, 2f, g.height - 1f); Transform note = Part("GapNote"); if (note == null) return;
                l.Set(gate.gameObject.AddComponent<RoadGate>(), ("unseenRoom", s.openedBy), ("unseenWords", s.shutWords), ("slide", slides), ("slideBy", V(0f, 0f, g.height)), ("seconds", 1.2f), ("blocks", new Object[] { net }), ("showsOpen", new Object[] { note.gameObject }));
                Transform soft = l.Child("Soft: net", on, V(g.center.x, y + 1f, g.center.y), Quaternion.identity); soft.gameObject.layer = 2; var lands = soft.gameObject.AddComponent<BoxCollider>(); lands.isTrigger = true; lands.size = V(g.width, 2f, g.height); soft.gameObject.AddComponent<SoftFall>();
                Holds(on, g.xMin, 1f); Holds(on, g.xMax, -1f);   // back up, at either end
            }

            /// <summary>Buttons to climb by, from the net up to the floor's edge at <paramref name="x"/>.</summary>
            private void Holds(Transform on, float x, float way)
            {
                Transform own = Child(on, "Buttons to climb by"); own.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Holds); float z0 = -155f, z1 = -145f, face = x + way * 0.2f; Carpentry.Slab(own, "Panel", V(Mathf.Min(x - way * 0.05f, face), s.net, z0), V(Mathf.Max(x - way * 0.05f, face), -0.02f, z1), panel);
                over.Box(glow, V(Mathf.Min(face, face + way * 0.1f), -0.4f, z0 + 0.4f), V(Mathf.Max(face, face + way * 0.1f), -0.24f, z1 - 0.4f)); int n = 0;
                for (float y = s.net + 0.9f; y < -0.6f; y += 0.9f, n++) for (float z = z0 + (n % 2 == 0 ? 0.9f : 1.75f); z < z1 - 0.6f; z += 1.7f) look.Box(knob, V(Mathf.Min(face, face + way * 0.3f), y - 0.22f, z - 0.24f), V(Mathf.Max(face, face + way * 0.3f), y + 0.22f, z + 0.24f));
                var e = new GameObject("Grip").AddComponent<GripEdge>(); e.transform.SetParent(own, false); e.Shape(V(face, 0f, z0), V(face, 0f, z1), Vector3.right * way, GripEdge.Sizes.Toy);
            }

            // ---------- what stands elsewhere now ----------

            private void Slimes()
            {
                DarkMonster[] two = Object.FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.name.StartsWith("Flat_Slime (D-0374)")).OrderBy(m => m.name).ToArray(); if (!l.Check(two.Length == s.slimes.Length, $"{two.Length} slimes of the hallway")) return;
                for (int i = 0; i < two.Length; i++)
                {
                    Transform t = two[i].transform; t.position = V(s.slimes[i].x, t.position.y, s.slimes[i].y); var so = new SerializedObject(two[i]); so.FindProperty("cave").boundsValue = new Bounds(V(s.slimes[i].x, 4f, s.slimes[i].y), s.patch * 2f);
                    foreach (string f in new[] { "caveBack", "laneFrom", "laneTo" }) so.FindProperty(f).vector3Value = t.position; so.ApplyModifiedPropertiesWithoutUndo();   // their patch was still the first slime's, at x 52
                }
            }

            private Transform Move(Transform group, string name, Vector3 to, float? yaw = null)
            {
                Transform t = group.Find(name); if (t == null) t = Part(name); if (t == null) return null; t.SetParent(group, true); t.position = to; if (yaw.HasValue) t.rotation = Quaternion.Euler(0f, yaw.Value, 0f); return t;
            }

            private void Fort()
            {
                Transform group = fort.Find(FortGroup); if (group == null) group = Child(fort, FortGroup); for (int i = 0; i < s.skittles.Length; i++) Move(group, "Skittle_" + (i + 1), s.skittles[i]);
                Move(group, "Cover", s.cover); Move(group, "HallSoldier", s.soldier, s.soldierYaw); Transform sign = Move(group, "Sign2_Darts", s.dartSign, s.dartSignYaw); if (sign != null) l.Set(sign.GetComponentInChildren<Lettering>(true), ("words", s.dartWords));
                Transform rifle = Objectives.Resolve(l.Scene, "World Pass (D-0307)/Route (D-0307)/Hall_DartRifle"); if (l.Check(rifle != null, "the dart rifle")) rifle.position = s.rifle;
            }

            private void Belt()
            {
                if (l.Check(GameHomesLander.Find("Colour Belt", out Transform game, out Component spot), "the Colour Belt")) GameHomesLander.Pose(game, spot, s.belt, V(0f, 90f, 0f));
            }

            // ---------- the assets that name these things; only once everything stands ----------

            internal void Words()
            {
                var set = Resources.Load<ObjectiveSet>("ObjectiveSet"); ObjectiveStar star = set.stars.First(x => x.id == "skittles"); star.room = "Playroom"; star.doneWhen[0].objects = Enumerable.Range(1, 3).Select(i => $"Environment/Zones/R3_Playroom/{FortGroup}/Skittle_{i}").ToArray();
                ObjectiveStep tall = set.steps.First(x => x.id == "tall-end"); foreach (string cp in new[] { "Environment/Zones/R3_Playroom/SavePoint", "Environment/Zones/R3_Playroom/CP_table" }) if (Objectives.Resolve(l.Scene, cp) == null) l.Say("LOOK: no " + cp); else if (!tall.doneWhen.Any(r => r.objects.Contains(cp))) tall.doneWhen = tall.doneWhen.Append(new ObjectiveRule { when = ObjectiveEvent.CheckpointClaimed, objects = new[] { cp }, scene = "Greybox", needed = 1 }).ToArray(); EditorUtility.SetDirty(set);
                var pass = AssetDatabase.LoadAssetAtPath<WorldPassSettings>("Assets/_Game/Resources/WorldPassSettings.asset"); var so = new SerializedObject(pass); SerializedProperty all = so.FindProperty("weapons");
                for (int i = 0; i < all.arraySize; i++) { SerializedProperty w = all.GetArrayElementAtIndex(i); if (w.FindPropertyRelative("label").stringValue != "Hall_DartRifle") continue; w.FindPropertyRelative("at").vector3Value = s.rifle; w.FindPropertyRelative("why").stringValue = "by the skittles before the playroom's fort (D-0647): a longer reach for the soldiers in it"; } so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pass);
                GameHomes homes = GameHomes.Load(); GameHomes.Player who = homes.homes.First(h => h.game == "Colour Belt").player; GameHomesLander.Name("Colour Belt", "Basement", s.beltWhat, who); l.Say(GameHomesLander.KeepAll().Trim());
            }

            // ---------- is it all as it should be ----------

            private static bool Free(Vector3 feet, float wide = 0.34f) => !Physics.CheckCapsule(feet + Vector3.up * (wide + 0.05f), feet + Vector3.up * (1.8f - wide), wide, ~0, QueryTriggerInteraction.Ignore);
            private static string In(Vector3 feet) => string.Join(", ", Physics.OverlapCapsule(feet + Vector3.up * 0.39f, feet + Vector3.up * 1.46f, 0.34f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct());
            private const float G = 25f;

            /// <summary>Somebody flying from <paramref name="feet"/> with <paramref name="go"/>: on what he comes down.</summary>
            private static string Lands(Vector3 feet, Vector3 go, out Vector3 at)
            {
                for (float t = 0f; t < 6f; t += 0.02f)
                {
                    Vector3 step = go * 0.02f; if (Physics.SphereCast(feet + Vector3.up * 0.4f, 0.33f, step.normalized, out RaycastHit hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore)) { if (hit.normal.y > 0.6f) { at = hit.point; return hit.collider.name; } go.x = Mathf.Abs(hit.normal.x) > 0.5f ? 0f : go.x; go.z = Mathf.Abs(hit.normal.z) > 0.5f ? 0f : go.z; step = go * 0.02f; }
                    feet += step; go.y -= G * 0.02f;
                }
                at = feet; return "nothing";
            }

            /// <summary>Flying from <paramref name="feet"/>: does this rail catch him, and where.</summary>
            private static bool Caught(GrindSettings grind, GrindRail r, Vector3 feet, Vector3 go, bool hop, out float along)
            {
                along = 0f; for (float t = 0f; t < 3f; t += 1f / 60f)
                {
                    if (go.y <= 1.5f) { along = r.Nearest(feet, out Vector3 p); Vector3 off = feet - p; float high = off.y - r.Thick; off.y = 0f; if (along > 0f && along < r.Length && off.magnitude <= (hop ? grind.catchWideHop : grind.catchWide) && high <= grind.catchAbove + Mathf.Max(0f, -go.y) / 60f && high >= -grind.catchBelow) return true; }
                    feet += go / 60f; go.y -= G / 60f;
                }
                return false;
            }

            private static float Speed(GrindSettings grind, GrindRail r, float from, float to, bool sprint)
            {
                float at = from, v = 8f, sign = Mathf.Sign(to - from), cruise = sprint ? grind.sprint : grind.cruise; for (int i = 0; i < 3000 && (to - at) * sign > 0f; i++) { const float dt = 1f / 60f; r.Point(at, out Vector3 way); v -= way.y * sign * grind.slope * dt; v = Mathf.MoveTowards(v, cruise, (v < cruise ? grind.gathers : grind.loses) * dt); v = Mathf.Clamp(v, grind.slowest, grind.fastest); at += sign * v * dt; } return v;
            }

            private void Hop(GrindSettings grind, string what, GrindRail a, GrindRail b, bool back)
            {
                float up = Mathf.Sqrt(2f * G * grind.jumpHeight), least = float.MaxValue, most = 0f; string hit = "";
                foreach (bool sprint in new[] { false, true })
                {
                    int fits = 0, tried = 0; for (float d = 1f; d < a.Length - 1f; d += 0.5f)
                    {
                        float from = back ? a.Length : 0f, at = back ? a.Length - d : d, v = Speed(grind, a, from, at, sprint); Vector3 p = a.Point(at, out Vector3 way) + Vector3.up * (a.Thick + 0.02f); way *= back ? -1f : 1f; Vector3 ahead = V(way.x, 0f, way.z) * v, side = Vector3.Cross(Vector3.up, V(way.x, 0f, way.z).normalized); float t = 2f * up / G, toB = Mathf.Sign(Vector3.Dot(b.Point(b.Length * 0.5f, out _) - p, side)); Vector3 need = Vector3.zero; bool ok = false;
                        for (int i = 0; i < 4; i++) { float along = b.Nearest(p + ahead * t + side * (toB * 2f), out Vector3 q); float drop = q.y + b.Thick - p.y, under = up * up - 2f * G * drop; if (under < 0f) { ok = false; break; } t = (up + Mathf.Sqrt(under)) / G; Vector3 off = q - (p + ahead * t); off.y = 0f; float over = Vector3.Dot(off, side); need = side * (over / t); ok = along > 0.5f && along < b.Length - 0.5f && over * toB > 0.6f && Mathf.Abs(over / t) <= grind.aims && (off - side * over).magnitude < 1.5f; }
                        tried++; Vector3 go = ahead + need + Vector3.up * (up + Mathf.Max(0f, way.y * v) * 0.5f); if (!ok || !Caught(grind, b, p, go, true, out _)) continue; fits++; least = Mathf.Min(least, d / a.Length); most = Mathf.Max(most, d / a.Length);
                        for (float k = 0.05f; k < t; k += 0.05f) { Vector3 f = p + go * k + Vector3.down * (0.5f * G * k * k); if (!Free(f)) hit = In(f); }
                    }
                    l.Check(fits >= 8 && hit == "", $"{what}{(sprint ? ", sprinting" : "")}: a hop catches the other rail from {fits} of {tried} places ({least:P0} to {most:P0} of the way) {hit}");
                }
            }

            internal void Checks()
            {
                var grind = AssetDatabase.LoadAssetAtPath<GrindSettings>("Assets/_Game/Resources/Grind.asset"); GrindRail[] all = { flat, first, second, third, fourth };
                foreach (GrindRail r in all) { string hit = ""; for (float d = 0.1f; d < r.Length; d += 0.3f) { Vector3 f = r.Point(d, out _) + Vector3.up * (r.Thick + 0.02f); if (!Free(f)) hit = $"{d:F0} along: {In(f)}"; } l.Check(hit == "", $"{r.transform.parent.name}: room to stand all along {hit}"); }
                // side-on: the zone pulls along its lane only, so the rail must lie on it
                float astray = 0f; for (float d = 0f; d <= flat.Length; d += 0.2f) { Vector3 p = flat.Point(d, out Vector3 way); astray = Mathf.Max(astray, Mathf.Abs(p.z + 150f) + Mathf.Abs(way.z)); } l.Check(astray < 0.01f, $"the side-on rail lies on the lane ({astray:F3} off it)");
                foreach (float v in new[] { 6f, 9f, 12f }) l.Check(Caught(grind, flat, V(43f, 8.6f, -150f), V(v, 3f, 0f), false, out float where), $"let go of the last rope at {v:F0}: the rail catches at {where:F0} of {flat.Length:F0}");
                // on from the floor, with a jump from a run
                foreach (var (r, back) in new[] { (flat, true), (first, false), (second, true), (third, false), (fourth, true) })
                {
                    Vector3 p = r.Point(back ? r.Length : 0f, out Vector3 way); way = V(way.x, 0f, way.z).normalized * (back ? -1f : 1f); int ok = 0; string from = ""; foreach (float v in new[] { 7.75f, 12.2f }) for (float run = 1f; run < 9f; run += 0.5f) { Vector3 f = V(p.x, 0f, p.z) - way * run; if (!Physics.Raycast(f + Vector3.up, Vector3.down, 1.3f, ~0, QueryTriggerInteraction.Ignore)) continue; if (Caught(grind, r, f, way * v + Vector3.up * Mathf.Sqrt(2f * G * 2f), false, out _)) { ok++; from += $" {run:F1}"; } }
                    l.Check(ok >= 4, $"{r.transform.parent.name}, {(back ? "its far end" : "its start")}: a jump from a run gets on, from{from} away");
                }
                // off the ends
                foreach (var (r, back, x0, x1) in new[] { (flat, false, 60f, 67.4f), (first, false, 130f, 158f), (second, false, 154f, 171f), (second, true, 82f, 120f), (third, false, 172f, 213f), (fourth, false, 206f, 225f), (fourth, true, 150f, 206f), (third, true, 150f, 170f), (first, true, 82f, 99f) }) foreach (bool sprint in new[] { false, true })
                {
                    float v = Speed(grind, r, back ? r.Length : 0f, back ? 0f : r.Length, sprint); Vector3 p = r.Point(back ? 0f : r.Length, out Vector3 way) + Vector3.up * (r.Thick + 0.02f); way *= back ? -1f : 1f; string on = Lands(p, way * v + Vector3.up * grind.endLift, out Vector3 at);
                    l.Check(at.x >= x0 && at.x <= x1 && at.y > s.net - 0.6f && on != "nothing", $"{r.transform.parent.name}{(back ? ", back" : "")}{(sprint ? ", sprinting" : "")}: off its end at {v:F0} on to {on} at {at:F0}");
                }
                Hop(grind, "over the floor", first, second, false); Hop(grind, "over the floor, back", second, first, true); Hop(grind, "over the gap", third, fourth, false); Hop(grind, "over the gap, back", fourth, third, true);
                // the net: under all of it, and up again at both ends
                bool under = true; for (float x = s.gap.xMin + 0.5f; x < s.gap.xMax; x += 1f) for (float z = s.gap.yMin + 0.5f; z < s.gap.yMax; z += 1f) under &= Physics.Raycast(V(x, s.net + 1f, z), Vector3.down, out RaycastHit h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && (h.collider == net || h.collider.name == "Panel"); l.Check(under, "the net is under all of the gap");
                foreach (float x in new[] { s.gap.xMin + 1.2f, s.gap.xMax - 1.2f }) l.Check(Free(V(x, s.net + 0.05f, -150f)), $"room to stand on the net at {x:F0} {In(V(x, s.net + 0.05f, -150f))}"); foreach (float x in new[] { s.gap.xMin - 1f, s.gap.xMax + 1f }) l.Check(Free(V(x, 0.05f, -150f)), $"and on the floor over it at {x:F0} {In(V(x, 0.05f, -150f))}");
                l.Check(Object.FindObjectsByType<MapRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(m => new SerializedObject(m).FindProperty("id").stringValue == s.openedBy), "the room that takes the net away is on the map");
                // what was moved
                Transform group = fort.Find(FortGroup); foreach (string n in new[] { "Skittle_1", "Skittle_2", "Skittle_3", "HallSoldier", "Cover" })
                {
                    Transform t = group.Find(n); if (!l.Check(t != null, n + " is at the fort")) continue; Collider own = t.GetComponent<Collider>(); Bounds b = own.bounds; string hit = string.Join(", ", Physics.OverlapBox(b.center + Vector3.up * 0.15f, b.extents - V(0.05f, 0.1f, 0.05f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(t)).Select(c => c.name).Distinct()); bool floor = Physics.Raycast(V(b.center.x, b.min.y + 0.3f, b.center.z), Vector3.down, out RaycastHit f, 1f, ~0, QueryTriggerInteraction.Ignore);
                    l.Check(hit == "" && t.gameObject.activeInHierarchy, $"{n} stands free {hit}{(floor ? "" : " (nothing under its middle)")}");
                }
                Renderer Tape(Transform t) => t.GetComponentsInChildren<Renderer>().First(r => r.name == "Tape"); Bounds mine = Tape(Part("Sign2_Soldier")).bounds; foreach (string n in new[] { "Sign2_Light", "Sign3_Charge", "Sign1_Sprint" }) l.Check(!mine.Intersects(Tape(Part(n)).bounds), "the rails' sign is clear of " + n);
                Bounds board = Tape(group.Find("Sign2_Darts")).bounds; string by = string.Join(", ", Physics.OverlapBox(board.center + Vector3.up * 0.2f, board.extents - V(0f, 0.15f, 0f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct()); Vector3 eye = V(578f, 3f, -84f); string before = string.Join(", ", Physics.RaycastAll(eye, board.center - eye, (board.center - eye).magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore).Select(h => h.collider.name).Distinct()); l.Check(by == "" && before == "", $"the darts' sign stands free and is seen on the way in {by} {before}");
                l.Check(MiniGameLanding.RoomAt(s.belt + Vector3.up * 0.9f) == "Basement", "the Colour Belt is in the basement"); GameHomesLander.Find("Colour Belt", out Transform game, out Component spot); Bounds body = GameHomesLander.Body(game, out Vector3 mid); string inIt = string.Join(", ", Physics.OverlapBox(mid + Vector3.up * 2f, V(body.extents.z + 0.5f, 1.4f, body.extents.x + 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(game)).Select(c => c.name).Distinct()); l.Check(inIt == "", "nothing stands in it " + inIt); l.Check(GameStops.Stand(spot, ShiftSize.Toy, 1f, game, out _, out _), "a toy can stand at it");
            }
        }
    }
}
#endif
