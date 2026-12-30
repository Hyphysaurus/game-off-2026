#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0655, three places out of his notes of 29 Dec, all with moves the wardrobe asks for.
    /// Bedroom: a knitted throw hangs down the bed, a scarf up the headboard; from there the paper plane goes down to the little door.
    /// Garden: the washing lines are rails, with a slack stretch, hangers in a gap, sheets to bounce on and a basket that throws one up.
    /// Clubhouse: the deck carries only where a board is, so a toy falls between them, into a net with a way back up.
    /// Roofs (D-0656, CourseBuilder.Roofs.cs): what waits outside the wardrobe's window.
    /// Everything new is under "Climbs and lines (D-0655)". Run it again after the Treehouse, the Grounds or the bed were laid anew.</summary>
    public static partial class CourseBuilder
    {
        internal const string ClimbsRoot = "Climbs and lines (D-0655)";

        [MenuItem("Shift Jam/House/Climbs And Lines: Land (D-0655)")]
        public static void LandClimbs()
        {
            var l = new MiniGameLanding("Climbs"); if (!l.Open(ClimbsRoot)) return; Log.Clear(); DownMats.Load();
            var made = new ClimbsMaker(l); if (l.Ok) made.Make(); if (l.Ok) made.Checks(); l.Finish();
        }

        private sealed partial class ClimbsMaker
        {
            private const string Data = "Assets/_Game/Data/", House = Data + "House/", Basket = "Assets/ithappy/Christmas_Pack_FREE/Prefabs/";
            private readonly MiniGameLanding l; private readonly Transform root; private readonly Carpentry look, over; private readonly Material[] wool; private readonly Material glow, wood, rope, hanger, paper, tape; private int coins;
            private readonly List<(Trellis t, Vector3 into, string onto)> scarves = new List<(Trellis, Vector3, string)>(); private readonly List<GrindRail> rails = new List<GrindRail>(); private MonkeyBars bars;
            private const float RopeY = -71.6f, Thick = 0.4f, One = -708f, Two = -741f, Slack = 3.8f, Ground = -160.9f, CoinSize = 1.05f;

            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            private Material Mat(string path) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); l.Check(m != null, path); return m; }

            internal ClimbsMaker(MiniGameLanding landing, string asset = "Climbs")
            {
                l = landing; root = l.Root; look = new Carpentry(Child(root, "Wool, cloth and rope"), asset); over = new Carpentry(Child(root, "Lights on edges"), asset + "Go");
                wool = new[] { "Red", "Cream", "Green", "Blue", "Plum" }.Select(n => Mat(House + "Wool_" + n + ".mat")).ToArray(); glow = Mat(House + "Travel_Glow.mat"); hanger = Mat(House + "Wardrobe_Hanger.mat"); paper = Mat(Data + "PaperSheet.mat"); tape = Mat(Data + "PackingTape.mat"); wood = DownMats.Stair;
                Transform line = Objectives.Resolve(l.Scene, Yard + "Clothesline 1/Rope"); l.Check(line != null, "the first washing line's rope"); rope = line != null ? line.GetComponent<Renderer>().sharedMaterial : null;
            }

            private const string Yard = "Environment/Zones/R0_Outside/Grounds (D-0280)/";

            internal void Make() { Bed(); Washing(); Club(); Roofs(); look.Lay(); over.Lay(false); Physics.SyncTransforms(); l.Say($"{coins} coins"); }

            // ---------- the bed ----------

            private void Bed()
            {
                Transform on = Child(root, "1 The bed"); const float z = 38f;
                Scarf(on, "Knitted throw", V(66.1f, 1.1f, z), 90f, new[] { V(66.1f, 1.1f, z), V(66.1f, 11f, z), V(66.1f, 21.3f, z) }, 6.6f, Vector3.right, "Fold", new TrellisShape.Hole { at = new Vector2(8f, 1.2f), size = new Vector2(3f, 2.4f) }, new TrellisShape.Hole { at = new Vector2(14.5f, -1.2f), size = new Vector2(3f, 2.4f) });
                Carpentry.Slab(on, "Fold of the throw", V(66.5f, 21.2f, z - 3.5f), V(74f, 21.9f, z + 3.5f), wool[1]); Stripes(V(66.5f, 21.9f, z - 3.5f), V(74f, 21.9f, z + 3.5f));
                // the headboard, from the pillow's end
                const float x = 77.8f, face = -50.16f; Scarf(on, "Scarf on the headboard", V(x, 20.5f, face + 0.45f), 180f, new[] { V(x, 20.5f, face + 0.45f), V(x, 26f, face + 0.45f), V(x, 31.8f, face + 0.45f) }, 5.4f, Vector3.back, "Scarf's end");
                Carpentry.Slab(on, "Scarf's end over the headboard", V(x - 2.9f, 30.3f, -54.4f), V(x + 3.2f, 32.1f, face + 0.1f), wool[0]); Stripes(V(x - 2.9f, 32.1f, -54.4f), V(x + 3.2f, 32.1f, face + 0.1f));

                Line(on, "Way", new[] { V(64.5f, 1.2f, z), V(65.2f, 11f, z), V(65.2f, 22f, z), V(70f, 23.4f, z), V(76f, 23.2f, 20f), V(78f, 23.2f, -4f), V(79f, 22f, -30f), V(x, 21.6f, face + 1.4f), V(x, 32f, face + 1.4f), V(x, 33.3f, -52.4f) }, Lamp(on, V(58f, 16f, z + 2f), 26f, 90f), Lamp(on, V(x, 30f, -42f), 26f, 90f, true));
                foreach (float y in new[] { 6f, 11.5f, 17f }) Coin(on, "bed-climb", V(65.1f, y, z)); foreach (float at in new[] { 24f, -8f, -34f }) Coin(on, "bed-climb", V(78f, at > -20f ? 23.3f : 21.4f, at)); foreach (float y in new[] { 24f, 29f }) Coin(on, "bed-climb", V(x, y, face + 1.4f));
                // where the plane goes: down to the little door
                Vector3 a = V(x - 2f, 33.3f, -55.5f), door = V(-15f, 0f, -127f), way = door - a; way.y = 0f; float far = way.magnitude; way /= far; for (int i = 1; i <= 8; i++) Coin(on, "bed-glide", a + way * (far * 0.105f * i) + Vector3.down * (far * 0.105f * i * 0.205f));
                Note(on, V(59.5f, 8.5f, 24.22f), 180f, "The wool holds!\nPush into it to climb.", new Vector2(9f, 5f));
            }

            // ---------- the washing lines ----------

            /// <summary>How far the second line hangs down at x, where it is slack.</summary>
            private static float Sag(float x) => x >= 470f ? Slack * Mathf.Pow(Mathf.Clamp01((642f - x) / 172f), 1.6f) : x <= 402f ? Slack * Mathf.Pow(Mathf.Clamp01((x - 297f) / 105f), 1.6f) : 0f;

            private void Washing()
            {
                Transform on = Child(root, "2 The washing lines"); foreach (string n in new[] { "Clothesline 1", "Clothesline 2" }) { Transform area = Objectives.Resolve(l.Scene, Yard + n), was = area != null ? area.Find("Rope") : null; if (!l.Check(was != null, n)) return; was.GetComponent<Renderer>().enabled = n.EndsWith("2"); if (n.EndsWith("2")) Hang(area, was); }
                Rail(on, "First line", new[] { V(646f, RopeY, One), V(474f, RopeY, One), V(302f, RopeY, One) }, "washing-one", 12);
                Rail(on, "Slack line", Curve(642f, 470f), "washing-two", 6); Rail(on, "Slack line, the other end", Curve(401f, 297f), "washing-three", 4);
                // hangers where the line is taut: the rail ends lower, so they are at the height of a jump
                var at = new List<Vector3>(); for (float x = 468.4f; x > 403.4f; x -= 1.95f) at.Add(V(x, RopeY - 0.85f, Two)); Transform row = Child(on, "Hangers on the line"); for (int i = 0; i < at.Count; i++) Point(row, i, at[i]); row.gameObject.AddComponent<MeshFilter>(); row.gameObject.AddComponent<MeshRenderer>().sharedMaterial = hanger; bars = row.gameObject.AddComponent<MonkeyBars>(); bars.Set(0f, 5f, 0.13f, false);
                for (int i = 0; i < bars.Count; i++) { Vector3 half = bars.Across(i) * 2.5f, neck = V(at[i].x, RopeY - 0.1f, Two); look.Beam(hanger, at[i] - half, neck, 0.22f, 0.22f); look.Beam(hanger, at[i] + half, neck, 0.22f, 0.22f); }
                for (int i = 6; i < at.Count; i += 9) Coin(on, "washing-hangers", at[i] + Vector3.down * 1.7f);

                Sheet(on, "Sheet to bounce on", 573f, 600f, -85.5f, 17.5f, wool[1], wool[3]); Sheet(on, "Second sheet to bounce on", 345f, 373f, -81f, 13f, wool[1], wool[0]);
                // the basket under them: what is in it throws a toy up on to the first sheet
                Transform b = Child(on, "Washing basket"); Vector3 c = V(613f, Ground, -724.5f); const float r = 5.5f; for (int i = 0; i < 12; i++) { float t = i * Mathf.PI / 6f, u = (i + 1) * Mathf.PI / 6f; Vector3 p = c + V(Mathf.Cos(t) * r, 0f, Mathf.Sin(t) * r), q = c + V(Mathf.Cos(u) * r, 0f, Mathf.Sin(u) * r); foreach (float y in new[] { 0.75f, 2.1f }) look.Beam(i % 2 == 0 ? hanger : wood, p + Vector3.up * y, q + Vector3.up * y, 0.35f, 1.2f); }
                Carpentry.Slab(b, "Washing", c + V(-4.2f, 0f, -4.2f), c + V(4.2f, 1.9f, 4.2f), wool[3]); GameObject top = Cube("Shirt on top", b, c + V(0f, 2.2f, 0f), V(7.6f, 0.7f, 7.6f), wool[0]); Carpentry.Slab(b, "Folded shirt", c + V(4.2f, 0f, -2.5f), c + V(8.6f, 1.1f, 2.5f), wool[2]); Pad(b, "Throws one up", c + V(0f, 3.3f, 0f), V(7f, 1.6f, 7f), 80f, top.transform);
                Mark(on, Ground, V(626f, 0f, -724.5f), V(9f, 6f, 9f), -90f); Line(on, "Way up", new[] { V(626f, Ground + 1f, -724.5f), V(613f, Ground + 5f, -724.5f), V(612f, -110f, -724.5f), V(606f, -84f, -724.5f), V(596f, -82f, -724.5f) }); for (int i = 0; i < 5; i++) Coin(on, "washing-up", V(612.5f, -146f + i * 13f, -724.5f));

                l.Star("washing-line", "Hung out to dry", "Garden"); Transform goal = Child(on, "Goal"); var gold = Mat("Assets/_Game/Art/Garden/Materials/Yard_Gold.mat"); YardQuestLander.Star(goal, "washing-line", V(309f, RopeY - Sag(309f) + 2f, Two), YardQuestLander.StarMesh(), gold);
            }

            private Vector3[] Curve(float from, float to) { var p = new List<Vector3>(); int n = Mathf.CeilToInt(Mathf.Abs(from - to) / 14f); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(from, to, i / (float)n); p.Add(V(x, RopeY - Sag(x), Two)); } return p.ToArray(); }

            /// <summary>What hangs on the second line goes down with it where it is slack; the old straight rope is left only over the hangers.</summary>
            private void Hang(Transform area, Transform was)
            {
                was.position = V((470f + 401f) * 0.5f, RopeY, Two); was.localScale = V(0.8f, (470f - 401f) * 0.5f + 0.4f, 0.8f); EditorUtility.SetDirty(was);
                foreach (Transform t in area.Cast<Transform>())
                {
                    bool peg = t.name == "Peg"; if (!peg && !t.name.StartsWith("Laundry")) continue; Vector3 p = t.position; float y = peg ? RopeY - 0.6f : RopeY - (t.localScale.y * 0.5f - 0.3f); bool among = p.x > 403f - (peg ? 0f : 12f) && p.x < 470f + (peg ? 0f : 12f);
                    t.gameObject.SetActive(!among); t.position = V(p.x, y - Sag(p.x), p.z); EditorUtility.SetDirty(t);
                }
            }

            private void Rail(Transform on, string name, Vector3[] at, string trail, int every)
            {
                Transform t = Child(on, name); for (int i = 0; i < at.Length; i++) Point(t, i, at[i]); var r = t.gameObject.AddComponent<GrindRail>(); t.GetComponent<MeshRenderer>().sharedMaterial = rope; r.Set(false, false, Thick); l.Set(t.gameObject.AddComponent<TravelCue>(), ("rail", r), ("over", Thick + 0.05f)); rails.Add(r);
                for (int i = 1; i <= every; i++) Coin(on, trail, r.Point(r.Length * i / (every + 1f), out _) + Vector3.up * (Thick + 1.15f)); l.Say($"{name}: {r.Length:F0} long");
            }

            /// <summary>A bed sheet tied by its corners between the two lines.</summary>
            private void Sheet(Transform on, string name, float x0, float x1, float y, float throws, Material cloth, Material stripe)
            {
                Transform t = Child(on, name); const float z0 = Two + 4.5f, z1 = One - 4.5f; GameObject g = Cube("Cloth", t, V((x0 + x1) * 0.5f, y - 0.2f, (z0 + z1) * 0.5f), V(x1 - x0, 0.4f, z1 - z0), cloth);
                foreach (float x in new[] { x0, x1 }) { look.Beam(rope, V(x, y, z0), V(x, RopeY - Sag(x), Two), 0.3f, 0.3f); look.Beam(rope, V(x, y, z1), V(x, RopeY, One), 0.3f, 0.3f); foreach (float z in new[] { z0, z1 }) look.Box(stripe, V(x - 0.7f, y - 0.5f, z - 0.7f), V(x + 0.7f, y + 0.25f, z + 0.7f)); }
                foreach (float x in new[] { x0 + 3f, x1 - 4.4f }) look.Box(stripe, V(x, y - 0.42f, z0 + 0.1f), V(x + 1.4f, y + 0.03f, z1 - 0.1f)); Pad(t, "Bounce", V((x0 + x1) * 0.5f, y + 0.7f, (z0 + z1) * 0.5f), V(x1 - x0 - 1f, 1.4f, z1 - z0 - 1f), throws, g.transform);
            }

            private void Pad(Transform on, string name, Vector3 at, Vector3 size, float high, Transform squashes)
            {
                Transform t = l.Child(name, on, at, Quaternion.identity); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = size; l.Set(t.gameObject.AddComponent<LaunchPad>(), ("height", high), ("softLanding", true), ("visual", squashes), ("squash", 0.6f));
            }

            // ---------- the clubhouse ----------

            private void Club()
            {
                Transform on = Child(root, "3 The clubhouse"), deck = Objectives.Resolve(l.Scene, "Treehouse (D-0581)/Deck"); if (!l.Check(deck != null, "the treehouse's deck")) return; int off = 0;
                // it carried everywhere, also between the boards: from now on one stands on what one sees. Every gap is wide enough to fall through, none so narrow that a toy sticks in it
                foreach (BoxCollider c in deck.GetComponentsInChildren<BoxCollider>(true))
                {
                    if (c.name != "Boards to stand on" || c.isTrigger || c.size.y * c.transform.lossyScale.y > 3.2f) continue; Vector3 at = c.transform.TransformPoint(c.center); int i = Mathf.RoundToInt((at.x - 1044.3f) / 12.6f); if (i > 8) { c.enabled = true; continue; }
                    (float x0, float x1) = Span(i); float s = c.transform.lossyScale.x; c.center = c.transform.InverseTransformPoint(V((x0 + x1) * 0.5f, at.y, at.z)); c.size = V((x1 - x0) / s, c.size.y, c.size.z); c.enabled = !Hangs.Contains(i); EditorUtility.SetDirty(c); off++;
                }
                l.Check(off > 8, $"{off} slabs of the deck as wide as their boards");
                foreach (MeshCollider m in deck.GetComponentsInChildren<MeshCollider>()) if (m.name.StartsWith("Boards")) Object.DestroyImmediate(m); Transform before = deck.Find("Boards laid again"); if (before != null) Object.DestroyImmediate(before.gameObject); Loose(on, deck);
                // clear of the old way up (its last boards hang at x 1133 and beyond) and of the rope ladder; the boards over there carry as before
                const float top = -44f; NetPiece(on, top, 1031.5f, 1131f, 368f, 492f); NetPiece(on, top, 1131f, 1152f, 368f, 406f); NetPiece(on, top, 1131f, 1152f, 464f, 492f);
                foreach (Vector3 q in new[] { V(1031.5f, top, 368f), V(1152f, top, 368f), V(1031.5f, top, 492f), V(1152f, top, 492f), V(1031.5f, top, 430f), V(1090f, top, 368f), V(1090f, top, 492f) }) look.Beam(rope, q, V(Mathf.Clamp(q.x, 1040f, 1148f), -21f, Mathf.Clamp(q.z, 371f, 486f)), 0.5f, 0.5f);
                const float edge = 1038.6f, zs = 379f; Scarf(on, "Scarf back up", V(edge, top + 0.6f, zs), 90f, new[] { V(edge, top + 0.6f, zs), V(edge, -31f, zs), V(edge, -18.8f, zs) }, 5.4f, Vector3.right, "", new TrellisShape.Hole { at = new Vector2(12f, 0.9f), size = new Vector2(3f, 2.4f) });
                Carpentry.Slab(on, "Scarf's end on the deck", V(edge + 0.2f, -20.2f, zs - 3.2f), V(edge + 6f, -18.4f, zs + 3.2f), wool[0]); Stripes(V(edge + 0.2f, -18.4f, zs - 3.2f), V(edge + 6f, -18.4f, zs + 3.2f));
                Line(on, "Way back up", new[] { V(1056f, top + 0.8f, 400f), V(1042f, top + 0.8f, 383f), V(edge - 1f, top + 2f, zs), V(edge - 1f, -18f, zs), V(edge + 3f, -17f, zs) }, Lamp(on, V(1033f, -34f, zs), 30f, 160f)); for (int i = 0; i < 4; i++) Coin(on, "club-net", V(1062f + i * 17f, top + 1.2f, 420f + (i % 2) * 26f)); foreach (float y in new[] { -37f, -27f }) Coin(on, "club-net", V(edge - 1f, y, zs));
            }

            /// <summary>The middle of the gap after each board, as the boards lie; and the boards that hang on by a nail.</summary>
            private static readonly float[] Gaps = { 1051.9f, 1064.6f, 1077.2f, 1089.8f, 1102.1f, 1114.6f, 1127.6f, 1140f, 1152.5f }; private static readonly int[] Hangs = { 2, 4, 6 }; private const float Gap = 1.3f;
            private static (float, float) Span(int i) => (i == 0 ? 1039.3f : Gaps[i - 1] + Gap * 0.5f, Gaps[i] - Gap * 0.5f);

            /// <summary>Three boards of the walk before the clubhouse hang on by their nails at one end, turn about at the wall and at the rail: under a toy
            /// they creak, shake and swing down, and come back up. The deck is one mesh, so these three are taken out of a copy of it and laid again in pieces.</summary>
            private void Loose(Transform on, Transform deck)
            {
                MeshFilter all = deck.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == "Boards"); var whole = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPile.Folder + "Treehouse/Deck.asset"); Transform old = Objectives.Resolve(l.Scene, "Treehouse (D-0581)/Old way up/Board 7/Swings/Plank"); if (!l.Check(all != null && whole != null && old != null, "the deck's mesh and an old board")) return;
                float[] mid = Hangs.Select(h => (Span(h).Item1 + Span(h).Item2) * 0.5f).ToArray(), wide = Hangs.Select(h => Span(h).Item2 - Span(h).Item1).ToArray(); Vector3[] at = whole.vertices; int[] tri = whole.triangles; Vector3 zero = all.transform.position;
                // what hangs together is one piece of wood
                var same = new Dictionary<Vector3Int, int>(); var up = new int[at.Length]; for (int i = 0; i < at.Length; i++) { var key = Vector3Int.RoundToInt(at[i] * 50f); if (!same.TryGetValue(key, out int first)) same[key] = first = i; up[i] = first; }
                int Top(int i) { while (up[i] != i) { up[i] = up[up[i]]; i = up[i]; } return i; } for (int i = 0; i < tri.Length; i += 3) { up[Top(tri[i])] = Top(tri[i + 1]); up[Top(tri[i + 1])] = Top(tri[i + 2]); }
                var box = new Dictionary<int, Bounds>(); for (int i = 0; i < at.Length; i++) { int k = Top(i); Vector3 p = at[i] + zero; if (box.TryGetValue(k, out Bounds b)) { b.Encapsulate(p); box[k] = b; } else box[k] = new Bounds(p, Vector3.zero); }
                var gone = new HashSet<int>(box.Where(b => b.Value.size.x < 14f && b.Value.size.y < 4f && Mathf.Abs(b.Value.center.y + 20.15f) < 1f && mid.Any(m => Mathf.Abs(m - b.Value.center.x) < 2.5f)).Select(b => b.Key)); l.Check(gone.Count >= 3 && gone.Count <= 12, $"{gone.Count} pieces of wood of three boards, out of {box.Count}");
                var left = new List<int>(); for (int i = 0; i < tri.Length; i += 3) if (!gone.Contains(Top(tri[i]))) { left.Add(tri[i]); left.Add(tri[i + 1]); left.Add(tri[i + 2]); }
                var copy = Object.Instantiate(whole); copy.SetTriangles(left, 0); copy.RecalculateBounds(); all.sharedMesh = MeshPile.Save(copy, "Treehouse/DeckLoose"); EditorUtility.SetDirty(all);

                GameObject[] plank = { MeshPile.Prefab("TAI_Plank_01A"), MeshPile.Prefab("TAI_Plank_02A") }; Material sound = all.GetComponent<Renderer>().sharedMaterial, worn = old.GetComponent<Renderer>().sharedMaterial; const float y = -20.15f; var fast = new MeshPile(_ => sound);
                void Piece(MeshPile to, int k, int i, float z0, float z1, bool carries = false) { to.Fit(plank[k % 2], V(mid[i], y, (z0 + z1) * 0.5f), Quaternion.identity, V(wide[i], 2.8f, z1 - z0)); if (carries) l.Child("Board to stand on", on, V(mid[i], y + 0.05f, (z0 + z1) * 0.5f), Quaternion.identity).gameObject.AddComponent<BoxCollider>().size = V(wide[i], 2.8f, z1 - z0); }
                for (int i = 0; i < mid.Length; i++)
                {
                    bool byWall = i % 2 == 0; float z0 = byWall ? 392.2f : 373.6f, z1 = byWall ? 402.6f : 384f, nail = byWall ? z1 : z0; Piece(fast, i, i, 370f, z0 - 0.35f, true); Piece(fast, i + 1, i, z1 + 0.35f, 488f, true);
                    Transform b = Child(on, "Loose board " + (i + 1)), swings = l.Child("Swings", b, V(mid[i], y, nail), Quaternion.identity); var one = new MeshPile(_ => worn); Piece(one, i, i, z0, z1); one.Make(swings, "Plank", "Treehouse/Loose " + (i + 1), swings.position); var solid = l.Child("Top", swings, V(mid[i], y, (z0 + z1) * 0.5f), Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = V(wide[i], 2.8f, z1 - z0);
                    Transform feet = l.Child("Under a toy's feet", b, V(mid[i], y + 2.1f, (z0 + z1) * 0.5f), Quaternion.identity); feet.gameObject.layer = 2; var touch = feet.gameObject.AddComponent<BoxCollider>(); touch.isTrigger = true; touch.size = V(wide[i] - 0.4f, 1.5f, z1 - z0 - 0.6f);
                    l.Set(feet.gameObject.AddComponent<LooseBoard>(), ("board", swings), ("axle", V(byWall ? -1f : 1f, 0f, 0f)), ("holds", 1.1f), ("creak", HookPlacesLander.Sound("Hook_Rope_Creak_03")), ("gives", HookPlacesLander.Sound("Hook_Thud_03"))); Coin(on, "club-loose", V(mid[i], -17.2f, (z0 + z1) * 0.5f));
                }
                fast.Make(deck, "Boards laid again", "Treehouse/DeckAgain", deck.position);
            }

            /// <summary>A square of net: its cords drawn, a plain slab to stand on, and a fall into it is soft.</summary>
            private void NetPiece(Transform on, float top, float x0, float x1, float z0, float z1)
            {
                GameObject net = Cube("Net", on, V((x0 + x1) * 0.5f, top - 0.3f, (z0 + z1) * 0.5f), V(x1 - x0, 0.6f, z1 - z0), rope); net.GetComponent<Renderer>().enabled = false; int n = Mathf.RoundToInt((x1 - x0) / 4.1f), m = Mathf.RoundToInt((z1 - z0) / 4.1f);
                for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0, x1, i / (float)n); look.Beam(rope, V(x, top - 0.15f, z0), V(x, top - 0.15f, z1), 0.28f, 0.28f); } for (int i = 0; i <= m; i++) { float z = Mathf.Lerp(z0, z1, i / (float)m); look.Beam(rope, V(x0, top - 0.15f, z), V(x1, top - 0.15f, z), 0.28f, 0.28f); }
                Transform soft = l.Child("Soft: net", on, V((x0 + x1) * 0.5f, top + 4f, (z0 + z1) * 0.5f), Quaternion.identity); soft.gameObject.layer = 2; var falls = soft.gameObject.AddComponent<BoxCollider>(); falls.isTrigger = true; falls.size = V(x1 - x0, 8f, z1 - z0); soft.gameObject.AddComponent<SoftFall>();
            }

            // ---------- parts ----------

            private void Scarf(Transform on, string name, Vector3 foot, float yaw, Vector3[] way, float wide, Vector3 into, string onto, params TrellisShape.Hole[] holes)
            {
                Transform t = l.Child(name, on, foot, Quaternion.Euler(0f, yaw, 0f)); t.gameObject.AddComponent<MeshFilter>(); t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = wool[1]; t.gameObject.AddComponent<MeshCollider>(); t.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); for (int i = 0; i < way.Length; i++) Point(t, i, way[i]);
                const float half = 0.06f; var made = t.gameObject.AddComponent<Trellis>(); made.Set(wide, 0.6f, half, holes); TrellisShape p = made.Shape; if (!l.Check(p != null, name + " has a shape")) return; Vector3 P(int i, int j) => p.CrossingAt(i, j) - p.Out(i * p.CellAlong) * (half * 1.4f);
                for (int i = 0; i < p.Along; i++) for (int j = 0; j < p.Aside; j++)
                {
                    if (!p.Cell(i, j)) continue; int to = j; while (to + 1 < p.Aside && p.Cell(i, to + 1)) to++; Material m = wool[(i / 5) % 2 == 0 ? 0 : 2]; Vector3 n = p.Out((i + 0.5f) * p.CellAlong);
                    look.Face(m, n, P(i, j), P(i + 1, j), P(i + 1, to + 1), P(i, to + 1)); look.Face(m, -n, P(i, j), P(i + 1, j), P(i + 1, to + 1), P(i, to + 1)); j = to;
                }
                Vector3 up = p.On(0f); for (int j = 0; j <= p.Aside; j++) look.Beam(wool[j % 2], p.CrossingAt(0, j), p.CrossingAt(0, j) - up * 0.75f, 0.14f, 0.14f); scarves.Add((made, into, onto));
            }

            private void Stripes(Vector3 a, Vector3 b) { bool alongX = b.x - a.x > b.z - a.z; float from = alongX ? a.x : a.z, to = alongX ? b.x : b.z; int n = 0; for (float d = from + 0.6f; d < to - 0.9f; d += 1.5f, n++) if (alongX) look.Box(wool[n % 2 == 0 ? 0 : 2], V(d, a.y - 0.72f, a.z - 0.03f), V(d + 0.7f, a.y + 0.03f, b.z + 0.03f)); else look.Box(wool[n % 2 == 0 ? 2 : 1], V(a.x - 0.03f, a.y - 0.72f, d), V(b.x + 0.03f, a.y + 0.03f, d + 0.7f)); }

            /// <summary>A sheet of paper with two bits of tape, as in the hallway; read from its -Z side.</summary>
            private void Note(Transform on, Vector3 at, float yaw, string words, Vector2 size)
            {
                Transform t = l.Child("Note", on, at, Quaternion.Euler(0f, yaw, 0f)); void Bit(string n, Vector3 p, float turn, Vector3 s, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(t, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(0f, 0f, turn); g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = m; }
                Bit("Tape", V(0f, 0f, 0.06f), 2f, V(size.x, size.y, 0.05f), paper); foreach (float side in new[] { -1f, 1f }) Bit("Strip", V(side * (size.x * 0.5f - 0.3f), size.y * 0.5f - 0.2f, 0.02f), side * -42f, V(1.9f, 0.6f, 0.05f), tape);
                Letters(t, "Lettering", V(0f, -0.2f, -0.02f), words, size.x * 0.84f, MarkerFont, Ink(Data + "MarkerInk.mat", new Color(0.09f, 0.09f, 0.12f)), Lettering.Reveal.WhenNear, 0.12f, size.y * 0.62f);
            }

            private static void Point(Transform on, int i, Vector3 at) { var g = new GameObject("Point " + i); g.transform.SetParent(on, false); g.transform.position = at; }
            private Light Lamp(Transform on, Vector3 at, float range, float bright, bool cool = false) => PointLight("Lamp", on, at, range, bright, cool ? new Color(0.45f, 0.95f, 0.92f) : new Color(1f, 0.84f, 0.62f));
            private void Line(Transform on, string name, Vector3[] at, params Light[] lamps) { Transform t = Child(on, name); for (int i = 0; i < at.Length; i++) Point(t, i, at[i]); l.Set(t.gameObject.AddComponent<TravelCue>(), ("over", 0f), ("lamps", lamps.Cast<Object>().ToArray())); }
            private void Coin(Transform on, string trail, Vector3 at) { int i = coins++; var g = new GameObject($"Coin {trail} {i:00}") { layer = 2 }; Transform all = on.Find("Coins"); if (all == null) all = Child(on, "Coins"); g.transform.SetParent(all, false); g.transform.position = at; g.AddComponent<Collectible>().Setup(trail, i, CoinSize); }

            private void Mark(Transform on, float top, Vector3 at, Vector3 size, float yaw)
            {
                Transform t = l.Child("Checkpoint", on, V(at.x, top + 0.1f, at.z), Quaternion.Euler(0f, yaw, 0f)); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * (size.y * 0.5f); box.size = size; l.Set(t.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true));
            }

            // ---------- is it as it should be ----------

            private static bool Free(Vector3 feet, float wide = 0.34f) => !Physics.CheckCapsule(feet + Vector3.up * (wide + 0.05f), feet + Vector3.up * (1.8f - wide), wide, ~0, QueryTriggerInteraction.Ignore);
            private static string In(Vector3 feet) => string.Join(", ", Physics.OverlapCapsule(feet + Vector3.up * 0.39f, feet + Vector3.up * 1.46f, 0.34f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct());

            internal void Checks()
            {
                TrellisSettings net = TrellisSettings.Load(); var hold = AssetDatabase.LoadAssetAtPath<BarSettings>("Assets/_Game/Resources/Bars.asset");
                foreach (var (t, into, onto) in scarves)
                {
                    var way = new TrellisMotion(net.moves); TrellisShape p = t.Shape; string hit = ""; MeshCollider own = t.GetComponent<MeshCollider>(); own.enabled = false; Physics.SyncTransforms(); for (float a = 0.9f; a < p.Length - net.moves.edge; a += 0.4f) foreach (float u in new[] { -p.Wide * 0.5f + 0.7f, 0f, p.Wide * 0.5f - 0.7f }) { Vector3 f = way.Feet(p, a, u); if (!Free(f, 0.3f)) hit = $"{a:F0} up: {In(f)}"; } own.enabled = true; Physics.SyncTransforms(); l.Check(hit == "", $"{t.name}: {p.Length:F0} long, room all along {hit}");
                    Vector3 end = way.Feet(p, p.Length - net.moves.edge, 0f), high = end + into * 1.2f + Vector3.up * 2.44f; bool lip = Physics.Raycast(high, Vector3.down, out RaycastHit under, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); l.Check(lip && under.normal.y > 0.7f && Free(under.point + Vector3.up * 0.03f), $"{t.name}: over its end on to {(lip ? under.collider.name + $" at {under.point.y:F1} {In(under.point + Vector3.up * 0.03f)}" : "nothing")}, his feet at {end.y:F1} before");
                }
                foreach (GrindRail q in rails) { var hits = new List<string>(); for (float d = 0.2f; d < q.Length; d += 0.5f) { Vector3 feet = q.Point(d, out _) + Vector3.up * (q.Thick + 0.02f); if (!Free(feet)) hits.Add($"{d:F0}: {In(feet)}"); } l.Check(hits.Count == 0, $"{q.name}: clear all the way {string.Join("; ", hits.Take(4))}"); }
                float widest = 0f; string touch = ""; for (int i = 0; i < bars.Count; i++) { if (i > 0) widest = Mathf.Max(widest, (bars.At(i) - bars.At(i - 1)).magnitude); Vector3 f = bars.At(i) + Vector3.down * hold.hang; if (!Free(f)) touch = $"at {f:F0}: {In(f)}"; } float all = (bars.At(0) - bars.At(bars.Count - 1)).magnitude; l.Check(touch == "" && widest <= hold.least * hold.reachPlain - 0.05f && all / hold.cruise * hold.drain < 70f, $"{bars.Count} hangers, widest gap {widest:F1}, {all / hold.cruise * hold.drain:F0} of 100 stamina {touch}");
                RoofChecks(); float step = bars.At(0).y - (rails[1].Point(rails[1].Length, out _).y + Thick); l.Check(step > 2f && step < 2.9f, $"the hangers are {step:F1} over the end of the slack line (the wardrobe's: 2.6)");
                l.Check(Physics.Raycast(V(1114.7f, -10f, 471f), Vector3.down, out RaycastHit fell, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && fell.point.y < -20f, $"between two boards one looks down on {(fell.collider != null ? fell.collider.name + $" at {fell.point.y:F0}" : "nothing")}"); l.Check(Physics.Raycast(V(1108f, -10f, 440f), Vector3.down, out fell, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && fell.point.y > -19.5f, "and a board carries"); foreach (float z in new[] { 398f, 378f, 440f }) foreach (float x in new[] { 1069.5f, 1094.7f, 1119.9f }) l.Check(Physics.Raycast(V(x, -14f, z), Vector3.down, out fell, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(fell.point.y + 18.75f) < 0.6f, $"a relaid board carries at {x:F0}, {z:F0}: {(fell.collider != null ? fell.collider.name + $" {fell.point.y:F1}" : "nothing")}");
            }
        }
    }
}
#endif
