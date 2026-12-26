#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sides = ShiftJam.GroundsLayout.Sides;

namespace ShiftJam
{
    /// <summary>
    /// The porches and the climb home (D-0281), from GroundsLayout > Porches And The Climb Home with the kit's porch
    /// pieces (GaiaYardSettings > Porch). A porch: a roof slab on posts against the house (solid only on its top and
    /// underside, so what runs inside it, the Stairway Run's tunnel, keeps its way), a deck under it, rails round its top
    /// when it is a balcony, a bench and pots. The climb: the kit's trampoline with a kid-size LaunchPad that throws the kid
    /// onto the balcony; a Toggle shift core by the landing so the toy that glides in can become the kid; the bedroom
    /// window's WindowLatch (shut until a player stands outside it) and its sill as the game's last Goal (either size,
    /// calling GameFlow.End). The gate's old Goal becomes the checkpoint CP_gate (the back fence's star). The porches and
    /// the trampoline are remade with the grounds; the latch, the Goal and the core live in Garden Gameplay and are kept,
    /// moved and set again each run.
    /// </summary>
    public static class GroundsPorch
    {
        private const string Tag = "[Grounds]";
        private const float PlateThick = 0.6f;   // a slab's top and underside are plates this thick
        private const int ModeVoid = 1, RuntimeOnly = 2;   // UnityEvent persistent call: no argument, at play only

        /// <summary>The scattered greenery stays off the porches, the trampoline and the core.</summary>
        public static void KeepOut(GroundsKit k)
        {
            GroundsLayout L = k.layout;
            foreach (GroundsLayout.Porch p in L.porches) k.KeepOut(Footprint(p), 12f);
            if (L.climb == null) return;
            k.KeepOut(L.climb.trampoline, L.climb.trampolineWidth * 0.5f + 15f);
            k.KeepOut(L.climb.core, 25f);
        }

        // ------------------------------------------------------------------ a porch

        public static void Build(GroundsKit k, GroundsLayout.Porch p, int index)
        {
            Transform root = k.Group($"Porch {index + 1} ({p.name})");
            Rect f = Footprint(p);
            Material top = p.floorOnTop ? k.Plain("Porch_Deck", k.kit.porchDeck) : Roof(k);
            Material under = k.Plain("Porch_Ceiling", k.kit.porchCeiling), side = k.Plain("Porch_Fascia", k.kit.porchFascia);
            Slab(root, f, p.underside, p.top, top, side, under, p.back);

            float ground = Highest(k, f), floor = ground;
            if (p.deck > 0f)
            {
                floor = ground + p.deck;
                Plate("Deck", root, new Vector3(f.center.x, (ground - 3f + floor) * 0.5f, f.center.y), new Vector3(f.width, floor - ground + 3f, f.height), k.Plain("Porch_Deck", k.kit.porchDeck), true);
                Steps(k, root, p);
            }

            int posts = 0;
            foreach (Vector2 at in PostSpots(p, f, k.kit.porchPostWidth)) if (Post(k, root, at, floor, p.underside)) posts++;
            int rails = Rails(k, root, p, f);
            string dressed = p.dressing && p.deck > 0f ? Dress(k, root, p, f, floor) : "";
            k.log.AppendLine($"{Tag} PORCH {p.name}: x {f.xMin:F0}..{f.xMax:F0} z {f.yMin:F0}..{f.yMax:F0}, its {(p.floorOnTop ? "floor" : "roof")} at {p.top:F0} (underside {p.underside:F0}); {posts} posts{(p.deck > 0f ? $" on a deck at {floor:F1}" : " on the lawn")}; {rails} rail piece(s){dressed}.");
        }

        private static Rect Footprint(GroundsLayout.Porch p) =>
            Rect.MinMaxRect(Mathf.Min(p.min.x, p.max.x), Mathf.Min(p.min.y, p.max.y), Mathf.Max(p.min.x, p.max.x), Mathf.Max(p.min.y, p.max.y));

        /// <summary>The roof slab: solid plates for its top and underside, fascia faces round its sides (none on the
        /// back), nothing solid between, so whatever runs through the slab is left alone.</summary>
        private static void Slab(Transform parent, Rect f, float y0, float y1, Material top, Material side, Material under, Sides back)
        {
            var g = new GameObject("Roof").transform;
            g.SetParent(parent, false);
            Plate("Top", g, new Vector3(f.center.x, y1 - PlateThick * 0.5f, f.center.y), new Vector3(f.width, PlateThick, f.height), top, true);
            Plate("Underside", g, new Vector3(f.center.x, y0 + PlateThick * 0.5f, f.center.y), new Vector3(f.width, PlateThick, f.height), under, true);
            float h = Mathf.Max(0.1f, y1 - y0 - 2f * PlateThick), ym = (y0 + y1) * 0.5f;
            if ((back & Sides.North) == 0) Plate("Fascia N", g, new Vector3(f.center.x, ym, f.yMax - PlateThick * 0.5f), new Vector3(f.width, h, PlateThick), side, false);
            if ((back & Sides.South) == 0) Plate("Fascia S", g, new Vector3(f.center.x, ym, f.yMin + PlateThick * 0.5f), new Vector3(f.width, h, PlateThick), side, false);
            if ((back & Sides.East) == 0) Plate("Fascia E", g, new Vector3(f.xMax - PlateThick * 0.5f, ym, f.center.y), new Vector3(PlateThick, h, f.height), side, false);
            if ((back & Sides.West) == 0) Plate("Fascia W", g, new Vector3(f.xMin + PlateThick * 0.5f, ym, f.center.y), new Vector3(PlateThick, h, f.height), side, false);
        }

        /// <summary>A box (a cube primitive) at a world centre and size; its collider kept only when solid.</summary>
        private static GameObject Plate(string name, Transform parent, Vector3 centre, Vector3 size, Material m, bool solid)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(centre, Quaternion.identity);
            Vector3 s = parent.lossyScale;
            g.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, size.z / s.z);
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        /// <summary>A step along a deck's open sides, half as high as the deck (D-0561): a toy jumps 2, and the decks stand 2 and over from the
        /// lawn: it could not get up on the bedroom's porch at all.</summary>
        public static int Steps(GroundsKit k, Transform area, GroundsLayout.Porch p)
        {
            for (int i = area.childCount - 1; i >= 0; i--) if (area.GetChild(i).name == "Deck Step") Object.DestroyImmediate(area.GetChild(i).gameObject);
            Transform deck = area.Find("Deck"); if (deck == null) return 0; Bounds d = GroundsKit.BoundsOf(deck.gameObject); Material m = deck.GetComponent<Renderer>().sharedMaterial; const float Deep = 3.5f; int made = 0;
            void Step(Sides side, Vector3 a, Vector3 b, Vector3 outward)
            {
                if ((p.back & side) != 0) return; float low = float.MaxValue; for (int i = 0; i <= 8; i++) { Vector3 q = Vector3.Lerp(a, b, i / 8f) + outward * Deep; low = Mathf.Min(low, k.GroundAt(q.x, q.z)); }
                float top = (d.max.y + low) * 0.5f, foot = low - 1f, length = Vector3.Distance(a, b); Vector3 along = (b - a) / length; Physics.SyncTransforms();
                // not through a mini game that stands at the deck's edge: a step on either side of it
                bool Taken(float at) { Vector3 c = a + along * at + outward * (Deep * 0.5f); c.y = top + 1f; foreach (Collider hit in Physics.OverlapBox(c, new Vector3(1.6f, 1.6f, 1.6f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) if (MiniGameLanding.IsGame(hit.transform.root.name) && hit.bounds.size.magnitude < 60f) return true; return false; }
                float from = 0f; for (float at = 0f; at <= length + 0.01f; at += 1f)
                {
                    bool end = at > length - 0.5f; if (!end && !Taken(at)) continue; float to = end && !Taken(at) ? length : at - 1.6f;
                    if (to - from > 6f) { Vector3 mid = a + along * ((from + to) * 0.5f) + outward * (Deep * 0.5f), size = new Vector3(Mathf.Abs(along.x) * (to - from) + Mathf.Abs(outward.x) * Deep, top - foot, Mathf.Abs(along.z) * (to - from) + Mathf.Abs(outward.z) * Deep); Plate("Deck Step", area, new Vector3(mid.x, (top + foot) * 0.5f, mid.z), size, m, true); made++; }
                    from = at + 1.6f;
                }
            }
            Vector3 nw = new Vector3(d.min.x, 0f, d.max.z), ne = new Vector3(d.max.x, 0f, d.max.z), sw = new Vector3(d.min.x, 0f, d.min.z), se = new Vector3(d.max.x, 0f, d.min.z);
            Step(Sides.North, nw, ne, Vector3.forward); Step(Sides.South, sw, se, Vector3.back); Step(Sides.East, se, ne, Vector3.right); Step(Sides.West, sw, nw, Vector3.left); return made;
        }

        /// <summary>The highest ground under a footprint (a 5 x 5 look), so a deck never sinks into a bump.</summary>
        private static float Highest(GroundsKit k, Rect f)
        {
            float best = float.MinValue;
            for (int i = 0; i <= 4; i++)
                for (int j = 0; j <= 4; j++)
                    best = Mathf.Max(best, k.GroundAt(Mathf.Lerp(f.xMin, f.xMax, i / 4f), Mathf.Lerp(f.yMin, f.yMax, j / 4f)));
            return best;
        }

        private static IEnumerable<Vector2> PostSpots(GroundsLayout.Porch p, Rect f, float width)
        {
            float inset = width * 0.5f + 1f;
            Rect r = Rect.MinMaxRect(f.xMin + inset, f.yMin + inset, f.xMax - inset, f.yMax - inset);
            var seen = new HashSet<Vector2Int>();
            foreach ((Sides side, Vector2 a, Vector2 b) in Edges(r))
            {
                if ((p.posts & side) == 0 || (p.back & side) != 0) continue;
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / p.postSpacing));
                for (int i = 0; i <= n; i++)
                {
                    Vector2 at = Vector2.Lerp(a, b, i / (float)n);
                    if (seen.Add(new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y)))) yield return at;
                }
            }
        }

        private static IEnumerable<(Sides, Vector2, Vector2)> Edges(Rect r)
        {
            yield return (Sides.North, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax));
            yield return (Sides.South, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin));
            yield return (Sides.East, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax));
            yield return (Sides.West, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax));
        }

        /// <summary>A post from the deck to the underside: the kit's post stretched to that height and Porch Post Width
        /// thick, with a plain box collider of its own (the pack's colliders are taken off: scaled this unevenly they would
        /// not fit).</summary>
        private static bool Post(GroundsKit k, Transform parent, Vector2 at, float bottom, float top)
        {
            GameObject pf = k.Pick(k.kit.porchPost);
            if (pf == null) return false;
            float h = top - bottom, w = k.kit.porchPostWidth;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            g.transform.localScale = Vector3.one;
            Bounds b = GroundsKit.BoundsOf(g);
            g.transform.localScale = new Vector3(w / Mathf.Max(0.001f, b.size.x), h / Mathf.Max(0.001f, b.size.y), w / Mathf.Max(0.001f, b.size.z));
            foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            k.Seat(g, at.x, at.y, 0f, bottom);
            var block = new GameObject("Post Block").AddComponent<BoxCollider>();
            block.transform.SetParent(parent, false);
            block.transform.SetPositionAndRotation(new Vector3(at.x, (bottom + top) * 0.5f, at.y), Quaternion.identity);
            block.size = new Vector3(w, h, w);
            return true;
        }

        /// <summary>Rails round a balcony's top along its Rails sides (not its back), broken at the Rail Gaps: the kit's
        /// rail stretched to each run (pieces no longer than the pack's own, so the bars keep their spacing), and a plain
        /// box collider along each run.</summary>
        private static int Rails(GroundsKit k, Transform parent, GroundsLayout.Porch p, Rect f)
        {
            GameObject pf = k.Pick(k.kit.porchRail);
            if (pf == null || p.rails == Sides.None) return 0;
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Bounds pb = GroundsKit.BoundsOf(probe);
            Object.DestroyImmediate(probe);
            bool longZ = pb.size.z >= pb.size.x;
            float natural = Mathf.Max(pb.size.x, pb.size.z), unit = k.kit.porchRailHeight / Mathf.Max(0.001f, pb.size.y), pieceLength = natural * unit;
            Rect r = Rect.MinMaxRect(f.xMin + 2f, f.yMin + 2f, f.xMax - 2f, f.yMax - 2f);
            int count = 0;
            foreach ((Sides side, Vector2 a, Vector2 b) in Edges(r))
            {
                if ((p.rails & side) == 0 || (p.back & side) != 0) continue;
                bool alongX = side == Sides.North || side == Sides.South;
                float s0 = alongX ? a.x : a.y, s1 = alongX ? b.x : b.y, line = alongX ? a.y : a.x;
                foreach (Vector2 run in Runs(s0, s1, p.railGaps))
                {
                    float len = run.y - run.x;
                    if (len < 4f) continue;
                    int pieces = Mathf.Max(1, Mathf.CeilToInt(len / pieceLength));
                    for (int i = 0; i < pieces; i++)
                    {
                        float c0 = run.x + len * i / pieces, c1 = run.x + len * (i + 1) / pieces, mid = (c0 + c1) * 0.5f;
                        var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
                        g.name = $"Rail {side}";
                        bool turn = alongX == longZ;   // its long side along the run
                        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, turn ? 90f : 0f, 0f));
                        float stretch = (c1 - c0) / Mathf.Max(0.001f, natural);
                        g.transform.localScale = longZ ? new Vector3(unit, unit, stretch) : new Vector3(stretch, unit, unit);
                        foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                        k.Seat(g, alongX ? mid : line, alongX ? line : mid, 0f, p.top);
                        count++;
                    }
                    var block = new GameObject($"Rail Block {side}").AddComponent<BoxCollider>();
                    block.transform.SetParent(parent, false);
                    float rm = (run.x + run.y) * 0.5f, height = k.kit.porchRailHeight;
                    block.transform.SetPositionAndRotation(new Vector3(alongX ? rm : line, p.top + height * 0.5f, alongX ? line : rm), Quaternion.identity);
                    block.size = alongX ? new Vector3(len, height, 3f) : new Vector3(3f, height, len);
                }
            }
            return count;
        }

        /// <summary>[from, to] less the gaps, as runs (x = start, y = end).</summary>
        private static List<Vector2> Runs(float from, float to, Vector2[] gaps)
        {
            var runs = new List<Vector2> { new Vector2(Mathf.Min(from, to), Mathf.Max(from, to)) };
            if (gaps == null) return runs;
            foreach (Vector2 gap in gaps)
            {
                float g0 = Mathf.Min(gap.x, gap.y), g1 = Mathf.Max(gap.x, gap.y);
                var next = new List<Vector2>();
                foreach (Vector2 r in runs)
                {
                    if (g1 <= r.x || g0 >= r.y) { next.Add(r); continue; }
                    if (g0 > r.x) next.Add(new Vector2(r.x, g0));
                    if (g1 < r.y) next.Add(new Vector2(g1, r.y));
                }
                runs = next;
            }
            return runs;
        }

        /// <summary>A bench against the back, facing out, a third of the way along; a pot inside each front corner.</summary>
        private static string Dress(GroundsKit k, Transform parent, GroundsLayout.Porch p, Rect f, float floor)
        {
            Sides back = p.back;
            Vector2 outward = Outward(back);
            // The pack's bench seats face its +x (its back leans to -x): turned so +x points out of the porch.
            float yaw = outward == Vector2.up ? -90f : outward == Vector2.down ? 90f : outward == Vector2.right ? 0f : 180f;
            bool alongX = outward.y != 0f;
            Vector2 benchAt = alongX
                ? new Vector2(Mathf.Lerp(f.xMin, f.xMax, 0.33f), (outward.y > 0f ? f.yMin : f.yMax) + outward.y * 22f)
                : new Vector2((outward.x > 0f ? f.xMin : f.xMax) + outward.x * 22f, Mathf.Lerp(f.yMin, f.yMax, 0.33f));
            GameObject bench = k.Put(k.kit.porchBench, parent, benchAt.x, benchAt.y, 0f, yaw, 0f, floor);
            int pots = 0;
            foreach (int corner in new[] { 0, 1 })
            {
                // Placed first, then measured and moved: how far in it stands depends on its own size (30 Nov: a fixed
                // inset stood the wider pots into the corner posts). Turned square to the porch (a quarter turn picked
                // at random): a square planter turned 45 degrees stands half as wide again.
                float potYaw = Mathf.Min(3f, Mathf.Floor(k.Range(0f, 4f))) * 90f;
                GameObject g = k.Put(k.kit.porchPot, parent, f.center.x, f.center.y, 0f, potYaw, k.kit.porchPotWidth, floor);
                if (g == null) continue;
                Vector2 at = PotSpot(p, k.kit.porchPostWidth, PotRadius(g), k.kit.porchPotClearance, corner);
                k.Seat(g, at.x, at.y, 0f, floor); ClearOfBench(bench, g);
                pots++;
            }
            return $", {(bench != null ? "a bench" : "no bench (kit > Porch Bench is empty)")}, {pots} pot(s)";
        }

        /// <summary>D-0561: a pot never stands in the bench; it moves out to its own side of the porch until it is clear.</summary>
        public static void ClearOfBench(GameObject bench, GameObject pot)
        {
            if (bench == null || pot == null) return; Bounds a = GroundsKit.BoundsOf(bench), b = GroundsKit.BoundsOf(pot); a.Expand(1.5f); if (!a.Intersects(b)) return;
            int axis = a.size.x >= a.size.z ? 0 : 2; Vector3 p = pot.transform.position; p[axis] += b.center[axis] > a.center[axis] ? a.max[axis] - b.min[axis] : a.min[axis] - b.max[axis]; pot.transform.position = p;
        }

        /// <summary>The way a porch faces, away from its back: the house side (south or north) counts first, so a porch
        /// whose back is two sides (the veranda: South and West, its west end against the bedroom's overhang) still faces
        /// north. 30 Nov: compared as one side only, South | West read as East and the veranda's pots and bench faced west.</summary>
        private static Vector2 Outward(Sides back) =>
            (back & Sides.South) != 0 ? Vector2.up : (back & Sides.North) != 0 ? Vector2.down : (back & Sides.West) != 0 ? Vector2.right : Vector2.left;

        /// <summary>Half a pot's widest side across the ground (flowers and leaves included).</summary>
        public static float PotRadius(GameObject pot)
        {
            Bounds b = GroundsKit.BoundsOf(pot);
            return Mathf.Max(b.extents.x, b.extents.z);
        }

        /// <summary>Where a porch's pot stands (corner 0: the low end of its front, 1: the high end): in from the front
        /// edge and the side edge by the posts' depth (they stand Post Width + 1 in), its own radius and the clearance, so
        /// it clears every post whatever its size. On a porch too shallow for that it stays clear of the house wall at
        /// its back first (halfway back at the least).</summary>
        public static Vector2 PotSpot(GroundsLayout.Porch p, float postWidth, float radius, float clearance, int corner)
        {
            Rect f = Footprint(p);
            Sides back = p.back;
            Vector2 outward = Outward(back);
            bool alongX = outward.y != 0f;
            float inset = postWidth + 1f + radius + clearance;
            float depth = alongX ? f.height : f.width, length = alongX ? f.width : f.height;
            float fromFront = Mathf.Min(inset, Mathf.Max(depth - radius - clearance, depth * 0.5f));
            float fromSide = Mathf.Min(inset, length * 0.5f);
            float along = corner == 0 ? (alongX ? f.xMin : f.yMin) + fromSide : (alongX ? f.xMax : f.yMax) - fromSide;
            return alongX
                ? new Vector2(along, outward.y > 0f ? f.yMax - fromFront : f.yMin + fromFront)
                : new Vector2(outward.x > 0f ? f.xMax - fromFront : f.xMin + fromFront, along);
        }

        private static Material Roof(GroundsKit k)
        {
            var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            return shell != null && shell.roof != null ? shell.roof : k.Plain("Porch_Roof", new Color(0.33f, 0.35f, 0.4f));
        }

        // ------------------------------------------------------------------ the climb home

        /// <summary>The trampoline (remade with the grounds), and in Garden Gameplay the core, the window's latch and its
        /// Goal (kept, moved and set each run), and the gate's old Goal made the checkpoint CP_gate.</summary>
        public static void Climb(GroundsKit k, Transform gameplay, Scene scene)
        {
            GroundsLayout.Climb c = k.layout.climb;
            if (c == null) return;
            var parts = new List<string>();

            // The trampoline: the kit's, with a pad on its bed that throws a kid on to the balcony, and one that lets a toy hop (D-0598).
            GameObject tramp = k.Put(k.kit.trampoline, k.Group("Climb"), c.trampoline.x, c.trampoline.y, 0f, 0f, c.trampolineWidth);
            if (tramp != null)
            {
                Bounds tb = GroundsKit.BoundsOf(tramp);
                var bed = new GameObject("Bounce");
                bed.transform.SetParent(tramp.transform.parent, false);
                bed.transform.SetPositionAndRotation(new Vector3(tb.center.x, tb.max.y + 2f, tb.center.z), Quaternion.identity);
                var trigger = bed.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(tb.size.x * 0.72f, 8f, tb.size.z * 0.72f);
                var pad = bed.AddComponent<LaunchPad>();
                var so = new SerializedObject(pad);
                so.FindProperty("anySize").boolValue = false;
                so.FindProperty("requiredSize").intValue = (int)ShiftSize.Kid;
                so.FindProperty("height").floatValue = c.launchHeight;
                so.FindProperty("visual").objectReferenceValue = tramp.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                ToyHopLander.ForToys(bed.transform);   // D-0598
                parts.Add($"a trampoline {tb.size.x:F0} wide at ({c.trampoline.x:F0}, {c.trampoline.y:F0}) throwing a kid {c.launchHeight} of its units ({c.launchHeight * 35f:F0})");
            }
            else parts.Add("NO trampoline (kit > Trampoline is empty)");
            if (gameplay == null) { k.log.AppendLine($"{Tag} CLIMB: {string.Join("; ", parts)}; no Garden Gameplay: no core, latch or Goal."); return; }

            // The core by the landing: the toy that glides in becomes the kid here (and back again).
            float coreY = k.GroundAt(c.core.x, c.core.y) + c.coreHeight;
            Transform core = gameplay.Find("Core_Garden");
            if (core == null)
            {
                var coreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ShiftCore.mat");
                core = CourseBuilder.Core("Core_Garden", gameplay, new Vector3(c.core.x, coreY, c.core.y), ShiftSource.Mode.Toggle, coreMat, false).transform;
            }
            core.position = new Vector3(c.core.x, coreY, c.core.y);
            parts.Add($"Core_Garden (Toggle) at ({c.core.x:F0}, {coreY:F1}, {c.core.y:F0})");

            // The window and its latch.
            Transform window = Objectives.Resolve(scene, c.window);
            Vector3 latchCentre = (c.latchMin + c.latchMax) * 0.5f;
            if (window == null) parts.Add($"NO window at {c.window}: no latch");
            else
            {
                Transform latch = Kept(gameplay, "Window Latch");
                Box(latch, c.latchMin, c.latchMax);
                Bounds wb = GroundsKit.BoundsOf(window.gameObject);
                float outward = Mathf.Sign(latchCentre.z - wb.center.z);
                var hinge = new Vector3(wb.max.x, wb.center.y, outward > 0f ? wb.max.z : wb.min.z);
                if (!latch.TryGetComponent(out WindowLatch wl)) wl = latch.gameObject.AddComponent<WindowLatch>();
                wl.Configure(window, window.GetComponentsInChildren<Collider>(true), hinge, Vector3.up, c.openAngle * outward);
                EditorUtility.SetDirty(wl);
                parts.Add($"{window.name} shut until a player stands in the latch box, then swinging {c.openAngle:F0} outward on its east side");
            }

            // The sill: the game's last Goal.
            Transform goalAt = Kept(gameplay, "Window Goal");
            Box(goalAt, c.goalMin, c.goalMax);
            if (!goalAt.TryGetComponent(out Goal goal)) goal = goalAt.gameObject.AddComponent<Goal>();
            var gso = new SerializedObject(goal);
            gso.FindProperty("anySize").boolValue = true;
            GameFlow flow = null;
            foreach (GameFlow g in Object.FindObjectsByType<GameFlow>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.gameObject.scene == scene) { flow = g; break; }
            SerializedProperty calls = gso.FindProperty("onReached.m_PersistentCalls.m_Calls");
            calls.arraySize = flow != null ? 1 : 0;
            if (flow != null) Listener(calls.GetArrayElementAtIndex(0), flow, typeof(GameFlow).AssemblyQualifiedName, nameof(GameFlow.End));
            gso.ApplyModifiedPropertiesWithoutUndo();
            parts.Add($"Window Goal (either size) {(flow != null ? "calling GameFlow.End" : "with NO GameFlow in the scene: no end card")}");

            // The gate's old Goal ends nothing now: it becomes the back fence's checkpoint.
            Transform old = gameplay.Find("Goal");
            if (old != null && gameplay.Find("CP_gate") == null && old.TryGetComponent(out Goal oldGoal) && !PrefabUtility.IsPartOfPrefabInstance(oldGoal))
            {
                Object.DestroyImmediate(oldGoal);
                old.name = "CP_gate";
                var cp = old.gameObject.AddComponent<Checkpoint>();
                var cso = new SerializedObject(cp);
                cso.FindProperty("anySize").boolValue = true;
                cso.ApplyModifiedPropertiesWithoutUndo();
                parts.Add("the gate's Goal is now the checkpoint CP_gate");
            }
            k.log.AppendLine($"{Tag} CLIMB: {string.Join("; ", parts)}.");
        }

        /// <summary>A child of Garden Gameplay, kept between runs (made the first time).</summary>
        private static Transform Kept(Transform gameplay, string name)
        {
            Transform t = gameplay.Find(name);
            if (t != null) return t;
            t = new GameObject(name).transform;
            t.SetParent(gameplay, false);
            return t;
        }

        /// <summary>The object stands at the box's middle, unturned, with a trigger box of the box's size.</summary>
        private static void Box(Transform t, Vector3 min, Vector3 max)
        {
            Vector3 a = Vector3.Min(min, max), b = Vector3.Max(min, max), s = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.SetPositionAndRotation((a + b) * 0.5f, Quaternion.identity);
            t.localScale = Vector3.one;
            if (!t.TryGetComponent(out BoxCollider box)) box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3((b.x - a.x) / s.x, (b.y - a.y) / s.y, (b.z - a.z) / s.z);
        }

        private static void Listener(SerializedProperty call, Object target, string typeName, string method)
        {
            call.FindPropertyRelative("m_Target").objectReferenceValue = target;
            call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = typeName;
            call.FindPropertyRelative("m_MethodName").stringValue = method;
            call.FindPropertyRelative("m_Mode").intValue = ModeVoid;
            call.FindPropertyRelative("m_CallState").intValue = RuntimeOnly;
            SerializedProperty args = call.FindPropertyRelative("m_Arguments");
            args.FindPropertyRelative("m_ObjectArgument").objectReferenceValue = null;
            args.FindPropertyRelative("m_ObjectArgumentAssemblyTypeName").stringValue = "";
            args.FindPropertyRelative("m_IntArgument").intValue = 0;
            args.FindPropertyRelative("m_FloatArgument").floatValue = 0f;
            args.FindPropertyRelative("m_StringArgument").stringValue = "";
            args.FindPropertyRelative("m_BoolArgument").boolValue = false;
        }
    }
}
#endif
