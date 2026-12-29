#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0644, his notes of 29 Dec ("we're back to two staircases that are definitely in the way", "this part needs to be inaccessible as an
    /// adult", "need more spacing between couch and stairs"): the great hall has the stairs of the house, so the old ones are the toys' alone. The block
    /// of steps downstairs is gone; the race road stands on trestles in its place, with a toy's railing; three of its steps stay as a platform hung
    /// beside it (the fairy lights end there, and one steps off it on to the landing). The floor upstairs is closed over the landing and the upper flight,
    /// so the hall reaches to the windows, and the landing under it is a place between the floors with a toy's door to the deck. Numbers:
    /// UpstairsLayout. New parts are under the scene's root "House Toy Stairs"; what they replace is switched off, not deleted. Run it again after
    /// Upstairs, Stairs or Safe Edges.</summary>
    public static partial class CourseBuilder
    {
        internal const string ToyStairsRoot = "House Toy Stairs";

        [MenuItem("Shift Jam/House/Toy Stairs: The Old Stairs For Toys Only (D-0644)")] public static void ToyStairsMenu() => Debug.Log(ToyStairs());

        public static string ToyStairs()
        {
            var l = new MiniGameLanding("ToyStairs"); if (!l.Open(ToyStairsRoot)) return l.Log.ToString();
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); if (u == null) { l.Fail("no " + UpstairsLayout.Path); return l.Log.ToString(); }
            Log.Clear(); DownMats.Load(); var made = new ToyStairsMaker(l, u); made.Downstairs(); if (l.Ok) made.Upstairs(); if (l.Ok) made.ToyDoor(); if (l.Ok) made.Lay();
            if (l.Ok) l.Say(HouseShellBuilder.Land(l.Scene)); if (l.Ok) DropCheck.Report(l);
            foreach (string line in Log.ToString().Split('\n').Where(s => s.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[ToyStairs] LANDED and saved." : "[ToyStairs] FAILED, the scene was not saved.");
        }

        private sealed class ToyStairsMaker
        {
            private readonly MiniGameLanding l; private readonly UpstairsLayout u; private readonly Transform up, down, open, safe; private readonly Carpentry boards; private readonly Material wood, trim, paint;
            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            internal ToyStairsMaker(MiniGameLanding landing, UpstairsLayout layout)
            {
                l = landing; u = layout; up = Objectives.Resolve(l.Scene, UpstairsRoot); down = Objectives.Resolve(l.Scene, u.downstairs); open = Objectives.Resolve(l.Scene, StairsRoot); safe = Objectives.Resolve(l.Scene, SafeEdgesRoot);
                l.Check(up != null && down != null && open != null && safe != null, "the upstairs, the downstairs, the opened stairs and the safe edges"); boards = new Carpentry(Child(l.Root, "Boards"), "ToyStairs"); wood = DownMats.Stair; trim = DownMats.Trim; paint = DownMats.Paint;
            }

            internal void Lay() { boards.Lay(); Physics.SyncTransforms(); }

            private void Off(Transform on, params string[] names) { foreach (string n in names) { List<Transform> all = on == null ? new List<Transform>() : on.Cast<Transform>().Where(t => t.name == n).ToList(); if (l.Check(all.Count > 0, $"out of the way: {n} ({all.Count})")) foreach (Transform t in all) t.gameObject.SetActive(false); } }

            // ---------- downstairs: the block of steps gone, the road on trestles ----------

            internal void Downstairs()
            {
                Transform steps = down.Find(u.stairs), track = down.Find(u.track); if (!l.Check(steps != null && track != null, "the old stairs and the road over them")) return;
                foreach (Transform t in steps.Cast<Transform>().Where(t => t.name.StartsWith("Step_"))) t.gameObject.SetActive(true); Physics.SyncTransforms();
                List<Bounds> kept = u.toySteps.Select(i => B(steps.Find("Step_" + i).gameObject)).ToList(); float from = B(steps.Find("Step_1").gameObject).min.x, floor = B(steps.Find("Step_1").gameObject).min.y, to = steps.Cast<Transform>().Where(t => t.name.StartsWith("Step_")).Max(t => B(t.gameObject).max.x);
                foreach (Transform t in steps.Cast<Transform>().Where(t => t.name.StartsWith("Step_") || t.name == "Post" || t.name == "Banister" || t.name == "BabyGate")) t.gameObject.SetActive(false); Physics.SyncTransforms();

                // the platform: the treads the fairy lights and the landing need, hung on posts
                Transform on = Child(l.Root, "Platform"); const float Thick = 3f;
                foreach (Bounds b in kept) { Carpentry.Slab(on, "Tread", V(b.min.x, b.max.y - Thick, b.min.z), V(b.max.x, b.max.y, b.max.z), wood); }
                for (int i = 1; i < kept.Count; i++) Carpentry.Slab(on, "Riser", V(kept[i].min.x, kept[i - 1].max.y - Thick, kept[i].min.z), V(kept[i].min.x + 1f, kept[i].max.y - Thick, kept[i].max.z), wood);
                Bounds first = kept[0], last = kept[kept.Count - 1];

                // the road as it is: its top and underside along the way, and how wide it is
                var road = new List<(float x, float top, float under)>(); float z = u.toyRoadZ, half = 0f;
                for (float x = from; x <= to; x += 5f)
                {
                    RaycastHit[] hits = Physics.RaycastAll(V(x, -9f, z), Vector3.down, 151f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider.transform.IsChildOf(track) && h.collider.gameObject.layer != Layers.CarGuard).ToArray(); if (hits.Length == 0) continue;
                    float top = hits.Max(h => h.point.y), under = Physics.RaycastAll(V(x, floor + 0.1f, z), Vector3.up, 151f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider.transform.IsChildOf(track)).Select(h => h.point.y).DefaultIfEmpty(top - 1.2f).Min(); road.Add((x, top, Mathf.Min(under, top - 0.2f)));
                    for (float d = 1f; d < 14f; d += 0.25f) if (Physics.RaycastAll(V(x, top + 6f, z + d), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider.transform.IsChildOf(track))) half = Mathf.Max(half, d); else break;
                }
                if (!l.Check(road.Count > 30 && half > 2f, $"the road measured at {road.Count} places, {half * 2f:F1} wide, top {road.FirstOrDefault().top:F1}..{road.LastOrDefault().top:F1}")) return;
                float At(float x) { var near = road.OrderBy(r => Mathf.Abs(r.x - x)).First(); return near.top; }

                // trestles: two legs, a sill at the floor, a cap under the road and a cross between
                int made = 0; Transform solid = Child(l.Root, "Trestles");
                foreach (var r in road.Where((r, i) => i % u.trestleEvery == 0))
                {
                    float cap = r.under - 0.3f; if (cap - floor < 6f || r.x > first.min.x - 4f && r.x < last.max.x + 4f) continue; made++;
                    foreach (float side in new[] { -1f, 1f }) { Vector3 foot = V(r.x, floor, z + side * (half + 1.5f)), head = V(r.x, cap - 1f, z + side * (half - 1f)); boards.Beam(wood, foot, head, 1.8f, 1.8f); boards.Box(trim, foot + V(-1.8f, 0f, -1.8f), foot + V(1.8f, 1.6f, 1.8f)); }
                    boards.Box(wood, V(r.x - 1.1f, cap - 1.8f, z - half - 0.4f), V(r.x + 1.1f, cap, z + half + 0.4f)); if (cap - floor > 30f) { boards.Beam(wood, V(r.x, floor + 4f, z - half - 1.3f), V(r.x, cap - 4f, z + half - 1f), 1f, 1f); boards.Beam(wood, V(r.x, floor + 4f, z + half + 1.3f), V(r.x, cap - 4f, z - half + 1f), 1f, 1f); }
                    var leg = new GameObject("Trestle"); leg.transform.SetParent(solid, false); leg.transform.position = V(r.x, (floor + cap) * 0.5f, z); leg.AddComponent<BoxCollider>().size = V(2.2f, cap - floor, half * 2f + 2f);
                }
                foreach (float x in new[] { first.min.x + 1.5f, last.max.x - 1.5f }) foreach (float pz in new[] { first.min.z + 1.5f, first.max.z - 1.5f }) { float top = (x < last.min.x ? first.max.y : last.max.y) - Thick; Carpentry.Slab(on, "Post", V(x - 1.4f, floor, pz - 1.4f), V(x + 1.4f, top, pz + 1.4f), wood); boards.Box(trim, V(x - 2.2f, floor, pz - 2.2f), V(x + 2.2f, floor + 4f, pz + 2.2f)); }
                l.Say($"{made} trestles carry the road, 4 posts the platform");

                // the wall behind the old block of steps: its skirting, panelling and rail, as along the rest of it
                Transform wall = Child(l.Root, "North wall"); foreach (var (name, y0, y1, deep, m) in new[] { ("Skirting", 0f, 7f, 1.6f, trim), ("Wainscot", 7f, 46f, 0.8f, DownMats.Wainscot), ("Rail", 46f, 49f, 1.6f, trim) }) Carpentry.Slab(wall, name, V(u.wallGap.x, floor + y0, 60f - deep), V(u.wallGap.y, floor + y1, 60f), m);

                // the block of steps was the wall on the north side of the basement's stairs: a railing there now, like the two that stand
                Rect open = BasementWell; boards.Rail(V(open.xMin, GroundY, open.yMax + 1f), V(open.xMax + 1f, GroundY, open.yMax + 1f));

                // the headroom cut for a life-size body on those steps: ceiling again, up to where the road comes through, and plaster over the brick beside the road
                Transform ceiling = down.Find("Shell/Ceiling Stairs"), above = Child(l.Root, "Ceiling"); if (!l.Check(ceiling != null, "the ceiling over the stairs")) return; Bounds lid = B(ceiling.gameObject); Rect well = u.oldHeadroom;
                Carpentry.Slab(above, "Ceiling", V(well.xMin, lid.min.y, well.yMin), V(well.xMax, lid.max.y, well.yMax), ceiling.GetComponentInChildren<Renderer>().sharedMaterial); Carpentry.Slab(above, "Beside the road", V(u.brickBesideRoad.x, lid.min.y, well.yMax - 0.5f), V(u.brickBesideRoad.y, -8f, well.yMax), paint);

                // a toy's railing: along the road where it is high up, and round the platform (open where the fairy lights come in and where the road goes over)
                float edge = half + 0.9f; List<(float x, float top, float under)> high = road.Where(r => r.top - floor > u.toyRailFrom).ToList();
                void Along(float a, float b) { foreach (float side in new[] { -1f, 1f }) for (float x = a; x < b - 1f; x += 20f) { float e = Mathf.Min(b, x + 20f); ToyRail(V(x, At(x), z + side * edge), V(e, At(e), z + side * edge)); } }
                Along(high[0].x, first.min.x); Along(last.max.x, to - 1f);
                foreach (float x in new[] { first.min.x + 0.5f, last.max.x - 0.5f }) { float y = x < last.min.x ? first.max.y : last.max.y; ToyRail(V(x, y, first.min.z + 0.5f), V(x, y, z - edge)); ToyRail(V(x, y, z + edge), V(x, y, first.max.z - 0.5f)); }
                foreach (Bounds b in kept) { float a = Mathf.Max(b.min.x, u.fairyGap.y); if (b.max.x - a > 1f) ToyRail(V(a, b.max.y, b.min.z + 0.5f), V(b.max.x, b.max.y, b.min.z + 0.5f)); if (b.max.x < last.min.x + 0.1f) ToyRail(V(b.min.x, b.max.y, b.max.z - 0.5f), V(b.max.x, b.max.y, b.max.z - 0.5f)); }
                // the landing's edge over the living room, open where the last tread meets it
                float land = B(up.Find("Floors/Landing").gameObject).max.y; ToyRail(V(u.landing.xMin + 0.5f, land, u.stairsNorth + 0.5f), V(last.min.x, land, u.stairsNorth + 0.5f)); ToyRail(V(last.max.x, land, u.stairsNorth + 0.5f), V(u.landing.xMax, land, u.stairsNorth + 0.5f));
            }

            /// <summary>A railing a toy cannot walk or jump over, thin and open; the camera looks through it.</summary>
            private void ToyRail(Vector3 a, Vector3 b)
            {
                Vector3 flat = b - a; flat.y = 0f; float length = flat.magnitude; if (length < 1f) return; Vector3 way = flat / length; float tall = u.toyRail; int n = Mathf.Max(1, Mathf.RoundToInt(length / 5f));
                for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n); boards.Box(trim, p + V(-0.3f, -0.6f, -0.3f), p + V(0.3f, tall, 0.3f)); } foreach (float h in new[] { tall * 0.5f, tall }) boards.Beam(wood, a + Vector3.up * h, b + Vector3.up * h, 0.7f, 0.5f);
                var block = new GameObject("Toy railing solid") { layer = 2 }; block.transform.SetParent(Child2("Toy railings"), false); block.transform.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * tall * 0.5f, Quaternion.LookRotation(b - a)); block.AddComponent<BoxCollider>().size = V(0.8f, tall + 1f, (b - a).magnitude);
            }

            private Transform Child2(string name) { Transform t = l.Root.Find(name); return t != null ? t : Child(l.Root, name); }

            // ---------- upstairs: the floor closed, the hall out to its windows ----------

            internal void Upstairs()
            {
                Transform floors = up.Find("Floors"), shell = up.Find("Shell"), dress = up.Find("Dressing"); float west = u.landing.xMin - u.steps * u.run, east = u.landing.xMax, north = u.landing.yMax, shaft = u.landing.xMin - 2f, under = u.flight.x - 2f;
                Off(up, "Railings"); Off(safe, "Railings"); Off(floors, "Step", "Bridge edge"); Off(shell, "Flight edge", "Shaft edge", "Well edge foot of the railing", "Beside the flight"); Off(safe.Find("Stairwell"), "Foot of the railing");
                Transform on = Child(l.Root, "Hall floor");
                foreach (Rect r in new[] { Rect.MinMaxRect(u.bridgeEnd, u.bridge.yMin, east, u.stairsNorth + 2f), Rect.MinMaxRect(shaft, u.stairsNorth + 2f, east, north), Rect.MinMaxRect(west, under, shaft, north) })
                { Floorboards(on, r); Carpentry.Slab(on, "Under the floor", V(r.xMin, -2.4f, r.yMin), V(r.xMax, -1.2f, r.yMax), paint); }
                // under the hall: the way to where the upper flight was is closed off beside the landing
                float low = B(floors.Find("Landing").gameObject).max.y; Carpentry.Slab(on, "Beside the landing", V(u.landing.xMin - 1f, low - 2f, u.flight.x), V(u.landing.xMin, -2.4f, north), paint);

                // the cornices were laid with the old railings: again, as they were
                void Cornice(Vector3 a, Vector3 c, Vector3 way) => boards.Beam(trim, a + way * 0.9f + Vector3.up * (u.tall - 2f), c + way * 0.9f + Vector3.up * (u.tall - 2f), 1.8f, 4f); const float T = WallThick;
                Cornice(V(u.hall.xMin + T, 0f, u.hall.yMax - T), V(east, 0f, u.hall.yMax - T), Vector3.back); Cornice(V(east, 0f, u.stairsSouth), V(east, 0f, u.hall.yMax - T), Vector3.left); Cornice(V(u.bridge.xMin, 0f, u.stairsSouth), V(east, 0f, u.stairsSouth), Vector3.forward); Cornice(V(u.hall.xMin + T, 0f, u.hall.yMin), V(u.bridge.xMin, 0f, u.hall.yMin), Vector3.forward);
                foreach (var (x0, x1, z0, z1) in new[] { (west, east, north - 0.7f, north), (east - 0.7f, east, u.stairsSouth, north - 0.7f) }) Carpentry.Slab(on, "Skirting", V(x0, 0f, z0), V(x1, 6f, z1), trim);

                // the windows stood down with the stairs, half of them would be under the floor now
                List<GameObject> panes = Standing(dress, "Window", b => b.min.y < 25f && b.max.x > 330f); foreach (GameObject g in panes) g.SetActive(false); l.Check(panes.Count >= 4, $"{panes.Count} windows of the stairs are taken out");
                Transform frames = Child(l.Root, "Windows"); foreach (float x in new[] { 370f, 428f }) { Pane(frames, V(x, 32f, north), Vector3.forward, 58f, 0.4f); Pane(frames, V(x, 32f, north + T + 0.15f), Vector3.back, 58f, 0.22f); }
                foreach (float z in new[] { 92f, 138f }) { Pane(frames, V(east, 32f, z), Vector3.right, 58f, 0.4f); Pane(frames, V(east + T + 0.15f, 32f, z), Vector3.left, 58f, 0.22f); }

                // the plant stood in the corner of the two railings, in the middle of the room now: to the corner by the windows
                GameObject old = dress.Cast<Transform>().Where(t => t.name == "Plants_15").Select(t => t.gameObject).FirstOrDefault(); if (l.Check(old != null, "the hall's plant")) old.SetActive(false); GameObject plant = Furniture(Child(l.Root, "Dressing"), "Plants_15", V(east - 14f, 0f, north - 14f), 0f, 52f); if (plant != null) { Flush(plant, Vector3.right, east - 1.6f); Flush(plant, Vector3.forward, north - 1.6f); }
                PointLight("Between the floors", Child(l.Root, "Lights"), V(428f, -12f, 104f), 95f, 420f, new Color(1f, 0.86f, 0.66f)); l.Say("the hall's floor is closed over the landing and the upper flight");
            }

            private static void Floorboards(Transform on, Rect r)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt(r.width / Tile)), nz = Mathf.Max(1, Mathf.RoundToInt(r.height / Tile)); float w = r.width / nx, d = r.height / nz;
                for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
                {
                    float x = r.xMin + (i + 0.5f) * w, z = r.yMin + (k + 0.5f) * d; GameObject g = Spawn("Floor_01", "Floor_01", on, V(x, 0f, z), Vector3.zero, 1f); Bounds b = B(g);
                    g.transform.localScale = V(w / b.size.x, 1f, d / b.size.z); b = B(g); g.transform.position += V(x - b.center.x, -b.max.y, z - b.center.z); Paint(g, DownMats.Planks);
                }
            }

            // ---------- the way out to the deck: a toy's door ----------

            internal void ToyDoor()
            {
                Transform deck = open.Find("Deck"); Vector2 way = u.deckDoor, door = u.toyDoor; float wall = u.landing.xMax, t1 = wall + WallThick, top = B(up.Find("Floors/Landing").gameObject).max.y, head = top + u.toyDoorHigh; Off(deck, "Frame");
                Transform on = Child(l.Root, "Toy door"); void Slab(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Carpentry.Slab(on, name, V(x0, y0, z0), V(x1, y1, z1), m);
                Slab("Wall", wall, t1, top, u.deckDoorHigh, way.x, door.x, paint); Slab("Wall", wall, t1, top, u.deckDoorHigh, door.y, way.y, paint); Slab("Wall", wall, t1, head, u.deckDoorHigh, door.x, door.y, paint);
                const float Wide = 1.6f; Slab("Frame", wall - 0.6f, t1 + 0.9f, top, head + Wide, door.x - Wide, door.x, trim); Slab("Frame", wall - 0.6f, t1 + 0.9f, top, head + Wide, door.y, door.y + Wide, trim); Slab("Frame", wall - 0.6f, t1 + 0.9f, head, head + Wide, door.x, door.y, trim);
                // brick outside, where the tall opening was
                var look = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(look != null, "the house shell's settings")) return; var quads = new List<Vector3[]>(); float f = t1 + 0.15f;
                void Face(float y0, float y1, float z0, float z1) => quads.Add(new[] { V(f, y0, z0), V(f, y1, z0), V(f, y1, z1), V(f, y0, z1) });
                Face(top, u.deckDoorHigh, way.x, door.x); Face(top, u.deckDoorHigh, door.y, way.y); Face(head, u.deckDoorHigh, door.x, door.y); Skin(Child(l.Root, "Outside"), "ToyDoorBrick", quads, look.skirt, look.textureTile, true);
                l.Say($"the landing's opening is a toy's door now, {door.y - door.x:F0} wide and {u.toyDoorHigh:F0} high");
            }
        }
    }
}
#endif
