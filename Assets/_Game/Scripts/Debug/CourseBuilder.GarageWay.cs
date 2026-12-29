#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0641, the first way through the house that is moved along: up pegboards from the garage into the bedroom's corner, down a copper pipe under
    /// the bedroom, along the boards inside the walls, down another pipe under the playroom and up out beside its fan. It goes both ways. Numbers:
    /// GarageWayLayout. Everything new is under the scene's root "Garage to Playroom Way", but for the tiles that were cut: those stand beside the ones they
    /// replace, which are switched off. It can be run again; run it after the garage's own lander, which makes that ceiling anew.</summary>
    public static partial class CourseBuilder
    {
        internal const string GarageWayRoot = "Garage to Playroom Way";

        [MenuItem("Shift Jam/House/Garage to Playroom Way: Land (D-0641)")] public static void LandGarageWayMenu() => Debug.Log(LandGarageWay());

        public static string LandGarageWay()
        {
            var l = new MiniGameLanding("GarageWay"); if (!l.Open(GarageWayRoot)) return l.Log.ToString();
            var s = AssetDatabase.LoadAssetAtPath<GarageWayLayout>(GarageWayLayout.Path);
            if (s == null) { s = ScriptableObject.CreateInstance<GarageWayLayout>(); AssetDatabase.CreateAsset(s, GarageWayLayout.Path); }
            Log.Clear(); DownMats.Load(); var way = new GarageWayMaker(l, s); way.Make();
            if (l.Ok) { l.Say(HouseShellBuilder.Land(l.Scene)); l.Say(HouseNetsBuilder.Land(l.Scene)); }
            if (l.Ok) { way.Inside(); way.Checks(); }
            foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[GarageWay] LANDED and saved." : "[GarageWay] FAILED, the scene was not saved.");
        }

        private sealed class GarageWayMaker
        {
            private const string Bedroom = "Environment/Zones/R1_Bedroom", Playroom = "Environment/Zones/R3_Playroom", Ring = "Assets/_Game/Prefabs/Pieces/Traversal/BoostRing.prefab", FanPrefab = "Assets/_Game/Prefabs/Pieces/Traversal/UpdraftFan.prefab";
            private const string Drone = "Assets/Procedural Worlds/Packages - Install/Book of The Dead/Audio/FX/Forest_PIPEDRONE/Forest_PIPEDRONE_02.wav", Air = "Assets/Procedural Worlds/Ambient Sounds/Audio/Sounds/Ambient/sfx-ambient-wind_0-0_lp.wav";

            private readonly MiniGameLanding l; private readonly GarageWayLayout s; private readonly Transform root;
            private Material wood, board, peg, copper, teal, dark, glow; private Carpentry look, over; private GrindRail first, second; private Updraft wind; private TravelSettings travel; private int coins;

            internal GarageWayMaker(MiniGameLanding landing, GarageWayLayout layout) { l = landing; s = layout; root = l.Root; }

            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            internal void Make()
            {
                wood = Look("Way_Wood", new Color(0.62f, 0.44f, 0.28f), 0.2f, 0f); board = Look("Way_Board", new Color(0.86f, 0.72f, 0.5f), 0.15f, 0f); peg = Look("Way_Peg", new Color(0.9f, 0.36f, 0.26f), 0.35f, 0f);
                copper = Look("Way_Copper", new Color(0.85f, 0.45f, 0.22f), 0.72f, 0.75f); teal = Look("Way_Teal", new Color(0.13f, 0.5f, 0.54f), 0.35f, 0f); dark = Look("Way_Dark", new Color(0.33f, 0.25f, 0.2f), 0.1f, 0f);
                glow = Glow(); travel = Feel(); look = new Carpentry(Child(root, "Boards"), "GarageWay"); over = new Carpentry(Child(root, "Lights"), "GarageWayGo");
                Cuts(); if (!l.Ok) return;
                Climb(); first = Pipe("Pipe under the bedroom", s.bedroomPipe, s.bedroomRings, -29.5f); Lane(); second = Pipe("Pipe under the playroom", s.playroomPipe, s.playroomRings, -29.5f); Fan();
                Hatch("Hatch in the bedroom", s.bedroomHole, false); Hatch("Hatch in the playroom", s.playroomHole, true);
                over.Lay(false); l.Say($"{coins} coins on the way");
            }

            // ---------- materials and settings ----------

            private static Material Look(string name, Color c, float smooth, float metal)
            {
                string at = "Assets/_Game/Data/House/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m != null) return m;
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); AssetDatabase.CreateAsset(m, at); return m;
            }

            private static Material Glow()
            {
                const string at = "Assets/_Game/Data/House/Travel_Glow.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m != null) return m;
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Travel_Glow" }; m.SetColor("_BaseColor", new Color(0.22f, 1.35f, 1.2f)); AssetDatabase.CreateAsset(m, at); return m;
            }

            /// <summary>Resources/Travel, with what is still empty filled in.</summary>
            private TravelSettings Feel()
            {
                var t = l.Settings<TravelSettings>("Travel"); var grind = AssetDatabase.LoadAssetAtPath<GrindSettings>("Assets/_Game/Resources/Grind.asset");
                T Clip<T>(T have, string path) where T : Object { if (have != null) return have; var got = AssetDatabase.LoadAssetAtPath<T>(path); if (got == null) l.Fail("nothing at " + path); return got; }
                if (t.pulse == null) t.pulse = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); if (t.pulseLook == null) t.pulseLook = glow; if (t.burst == null && grind != null) t.burst = grind.sparks;
                t.boost = Clip(t.boost, "Assets/_Game/Audio/Hookshot/Hook_Swing_Whoosh_05.wav"); t.note = Clip(t.note, "Assets/_Game/Resources/GeneratedAudio/Chime.wav"); t.chime = Clip(t.chime, "Assets/_Game/Resources/GeneratedAudio/Chime.wav"); EditorUtility.SetDirty(t); return t;
            }

            // ---------- the house's own floors, ceiling, walls and nets ----------

            private void Cuts()
            {
                Transform garage = Objectives.Resolve(l.Scene, GarageRoot + "/Shell"), bed = Objectives.Resolve(l.Scene, Bedroom + "/Furniture") ?? Objectives.Resolve(l.Scene, Bedroom), play = Objectives.Resolve(l.Scene, Playroom);
                if (garage == null || bed == null || play == null) { l.Fail("no garage, bedroom or playroom"); return; }
                Hole(garage, "Ceiling", "Ceiling_GarageWay", s.ceilingHole); Hole(bed, "Floor_", "Floor_GarageWay", s.bedroomHole); Hole(play, "Floor", "Floor_GarageWay_Fan", s.playroomHole); if (!l.Ok) return;
                var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(shell != null, "the house shell's settings")) return;
                foreach (float x in s.through)
                {
                    var way = new Bounds(); way.SetMinMax(V(x - 1.6f, s.deckTop, s.laneZ - s.doorHalf), V(x + 1.6f, s.deckTop + s.doorHigh, s.laneZ + s.doorHalf));
                    if (!shell.openings.Any(o => (o.center - way.center).sqrMagnitude < 0.01f && (o.size - way.size).sqrMagnitude < 0.01f)) shell.openings = shell.openings.Append(way).ToArray();
                }
                // the shell hangs its bricks from every edge of a floor, by its grid of 13, and an opening has edges too: none round these two
                const float Grid = 13f; foreach (Rect h in new[] { s.bedroomHole, s.playroomHole })
                {
                    var way = new Bounds(); way.SetMinMax(V(h.xMin - 1.6f, -161f, Mathf.Max(h.yMin - 8f, Mathf.Floor(h.yMin / Grid) * Grid + 0.6f)), V(h.xMax + 1.6f, 0.5f, Mathf.Ceil(h.yMax / Grid) * Grid + 0.6f));
                    shell.openings = shell.openings.Where(o => !(Mathf.Abs(o.center.x - way.center.x) < 1f && Mathf.Abs(o.center.z - way.center.z) < 7f)).Append(way).ToArray();
                }
                if (!shell.noNets.Contains("R1_Bedroom")) shell.noNets = shell.noNets.Append("R1_Bedroom").ToArray(); EditorUtility.SetDirty(shell);
            }

            /// <summary>The one tile that holds the whole hole, cut round it. While it is cut it wears <paramref name="cutName"/>, so that its pieces and their
            /// meshes are not mixed up with those of another tile of the same name.</summary>
            private void Hole(Transform on, string name, string cutName, Rect hole)
            {
                foreach (Transform cut in on.Cast<Transform>().Where(t => t.name == "Cut " + cutName).ToList()) Object.DestroyImmediate(cut.gameObject);
                var found = new List<GameObject>();
                foreach (Transform t in on.Cast<Transform>().Where(t => name.EndsWith("_") ? t.name.StartsWith(name) : t.name == name).ToList())
                {
                    bool was = t.gameObject.activeSelf; t.gameObject.SetActive(true); Bounds b = B(t.gameObject);
                    if (b.min.x <= hole.xMin + 0.01f && b.max.x >= hole.xMax - 0.01f && b.min.z <= hole.yMin + 0.01f && b.max.z >= hole.yMax - 0.01f) found.Add(t.gameObject); else t.gameObject.SetActive(was);
                }
                if (found.Count != 1) { l.Fail($"{found.Count} x {name} under {on.name} hold the opening {hole}, not one"); return; }
                string own = found[0].name; found[0].name = cutName; CutFloor(on, found[0], hole); found[0].name = own;
            }

            // ---------- the climb ----------

            private void Climb()
            {
                Transform on = Child(root, "Climb"); float z0 = s.lockers.x, z1 = s.lockers.y, mid = (z0 + z1) * 0.5f; Carpentry.Slab(on, "Plank", V(s.plank.x, s.plankTop - 0.8f, z0), V(s.plank.y, s.plankTop, z0 + 7f), wood);
                Transform line = Child(on, "Way"); int k = 0; void At(Vector3 p) { Point(line, k++, p); }
                At(V(s.steps[0].face + 1.2f, s.plankTop + 0.6f, mid));
                for (int i = 0; i < s.steps.Length; i++)
                {
                    GarageWayLayout.Step t = s.steps[i]; bool crate = t.name.StartsWith("Crate"); Transform own = Child(on, t.name); float stand = i == 0 ? s.plankTop : s.steps[i - 1].top;
                    Carpentry.Slab(own, "Body", V(s.back, t.foot, z0), V(t.face, t.top, z1), crate ? wood : teal); own.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Holds); Grip(own, V(t.face, t.top, z0), V(t.face, t.top, z1), Vector3.right);
                    // the pegboard on its face, a frame round it, and pegs over all of it: whoever climbs has hold of one anywhere on the board (his note, 29 Dec)
                    look.Box(board, V(t.face, stand + 0.5f, z0 + 0.5f), V(t.face + 0.06f, t.top - 0.5f, z1 - 0.5f)); look.Box(dark, V(t.face, t.top - 0.45f, z0), V(t.face + 0.12f, t.top, z1)); over.Box(glow, V(t.face + 0.02f, t.top - 0.3f, z0 + 0.3f), V(t.face + 0.17f, t.top - 0.14f, z1 - 0.3f));
                    for (float y = stand + 1.2f, n = 0; y < t.top - 0.9f; y += 1.05f, n++) for (float at = z0 + (n % 2 == 0 ? 0.9f : 1.75f); at < z1 - 0.7f; at += 1.7f) { float z = at + Mathf.Sin(n * 2.4f + at * 5f) * 0.25f; look.Box(peg, V(t.face, y, z - 0.17f), V(t.face + 0.34f, y + 0.24f, z + 0.17f)); }
                    if (t.bright > 0f) Hold(own, V(t.face + 0.2f, Mathf.Lerp(stand, t.top, t.bright), mid));
                    At(V(t.face + 0.9f, stand + 0.8f, mid)); At(V(t.face + 0.9f, t.top + 0.6f, mid)); if (i % 2 == 0) Coin(on, "way-climb", V(t.face + 0.9f, t.top - 2.6f, mid + 1.8f));
                }
                Mark(on, s.steps[3].top, V((s.steps[3].face + s.steps[4].face) * 0.5f, 0f, mid), V(3.2f, 3f, z1 - z0), 90f);
                Cue(on, "Climb", null, line, null, 0f, Lamp(on, V(-90f, -44f, mid + 12f), 52f, 340f), Lamp(on, V(-100f, -20f, mid + 13f), 46f, 300f));
            }

            /// <summary>A bright hold: breath back and a quick pull up.</summary>
            private void Hold(Transform on, Vector3 at)
            {
                GameObject g = Cube("Bright hold", on, at, V(0.45f, 0.4f, 2.6f), glow); Object.DestroyImmediate(g.GetComponent<Collider>()); Transform t = l.Child("Boost", on, at, Quaternion.identity); t.gameObject.layer = 2;
                var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = V(0.5f, 0f, 0f); box.size = V(1.4f, 0.5f, 8f); l.Set(t.gameObject.AddComponent<BoostPad>(), ("glow", new Object[] { g.GetComponent<Renderer>() }), ("cooldown", 3f), ("flashColour", travel.colour));
            }

            // ---------- the pipes ----------

            private GrindRail Pipe(string name, Vector3[] points, float[] rings, float floor)
            {
                Transform on = Child(root, name); Transform t = Child(on, "Pipe"); for (int i = 0; i < points.Length; i++) Point(t, i, points[i]);
                var rail = t.gameObject.AddComponent<GrindRail>(); t.GetComponent<MeshRenderer>().sharedMaterial = copper; rail.Set(false, false, s.pipe); float all = rail.Length;
                // it stands on posts, with a collar at each; near its ends the collars glow
                for (float d = 3f; d < all; d += (all - 6f) / Mathf.Round((all - 6f) / 19f))
                {
                    Vector3 p = rail.Point(d, out Vector3 to); bool end = d < 8f || d > all - 8f; look.Box(dark, V(p.x - 0.35f, floor, p.z - 0.35f), V(p.x + 0.35f, p.y - s.pipe * 0.6f, p.z + 0.35f)); look.Box(dark, V(p.x - 1f, floor, p.z - 1f), V(p.x + 1f, floor + 0.5f, p.z + 1f));
                    (end ? over : look).Beam(end ? glow : copper, p - to * 0.35f, p + to * 0.35f, s.pipe * 2f + 0.22f, s.pipe * 2f + 0.12f);
                }
                foreach (float share in rings) { Vector3 p = rail.Point(all * share, out Vector3 to); Boost(on, p + Vector3.up * (s.pipe + 0.95f), to); }
                int group = 0; for (float d = 20f; d < all - 24f; d += s.coinGroups, group++) for (int i = 0; i < s.coinGroup; i++) { Vector3 p = rail.Point(d + i * s.coinEvery, out _); float arc = group % 3 == 2 ? Mathf.Sin((i + 0.5f) / s.coinGroup * Mathf.PI) * 2.1f : 0f; Coin(on, "way-" + (points == s.bedroomPipe ? "bedroom" : "playroom"), p + Vector3.up * (s.pipe + 1.15f + arc)); }
                var lamps = new List<Light>(); for (int i = 0; i < 5; i++) { Vector3 p = rail.Point(all * (0.06f + 0.22f * i), out Vector3 to); lamps.Add(Lamp(on, p + Vector3.up * 5f + Vector3.Cross(Vector3.up, to) * 4f, 48f, 380f, i % 2 == 1)); }
                Cue(on, "Pipe", rail, null, Drone, 1f, lamps.ToArray()); return rail;
            }

            /// <summary>The race track's boost ring, its middle at <paramref name="at"/>.</summary>
            private void Boost(Transform on, Vector3 at, Vector3 to, float size = 2.1f)
            {
                GameObject g = l.Place(Ring, on, "Boost ring"); if (g == null) return; g.transform.localScale = Vector3.one * size; g.transform.rotation = Quaternion.LookRotation(to); Transform pad = g.GetComponentInChildren<BoostPad>().transform; g.transform.position += at - pad.position;
                foreach (Collider c in g.GetComponentsInChildren<Collider>()) if (!c.isTrigger) c.enabled = false;
            }

            // ---------- in the walls ----------

            private float Face(int side) => s.laneZ + side * s.laneWide * 0.5f;
            private Vector2 Board(int i) => new Vector2(s.boardsFrom + i * s.boardEvery, s.boardsFrom + i * s.boardEvery + s.boardLong);
            private static int Side(int i) => i % 2 == 0 ? 1 : -1;

            private void Lane()
            {
                Transform on = Child(root, "In the walls"), solid = Child(on, "Passage"), decks = Child(on, "Decks"), walls = Child(on, "Walls to run on"); float zs = s.laneZ - s.passage, zn = s.laneZ + s.passage, xw = s.through[0] + 0.5f, xe = s.through[1] - 0.5f, dz = s.doorHalf - 0.2f;
                decks.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Holds);
                // a deck stands on this side of the house's wall and on that side of it; the inner part is as wide as the passage
                foreach (bool west in new[] { true, false })
                {
                    Vector2 d = west ? s.westDeck : s.eastDeck; float wall = west ? s.through[0] : s.through[1]; Vector2 inside = west ? new Vector2(wall, d.y) : new Vector2(d.x, wall), outside = west ? new Vector2(d.x, wall) : new Vector2(wall, d.y); string side = west ? "West" : "East";
                    Carpentry.Slab(decks, side + " deck", V(inside.x, s.laneFloor - 0.5f, zs), V(inside.y, s.deckTop, zn), wood); Carpentry.Slab(decks, side + " deck outside", V(outside.x, -30f, s.laneZ - dz), V(outside.y, s.deckTop, s.laneZ + dz), wood);
                    float edge = west ? d.y : d.x, end = west ? d.x : d.y; over.Box(glow, V(edge - 0.2f, s.deckTop, zs + 0.4f), V(edge + 0.2f, s.deckTop + 0.05f, zn - 0.4f)); over.Box(glow, V(end - 0.2f, s.deckTop, s.laneZ - dz + 0.2f), V(end + 0.2f, s.deckTop + 0.05f, s.laneZ + dz - 0.2f));
                    Grip(decks, V(edge, s.deckTop, zs), V(edge, s.deckTop, zn), west ? Vector3.right : Vector3.left); Grip(decks, V(end, s.deckTop, s.laneZ - dz), V(end, s.deckTop, s.laneZ + dz), west ? Vector3.left : Vector3.right);
                    Mark(on, s.deckTop, V(west ? 124f : 278f, 0f, s.laneZ), V(4f, 4f, dz * 2f), west ? 90f : -90f);
                    look.Box(dark, V(wall - 1.2f, s.deckTop, s.laneZ - s.doorHalf - 0.6f), V(wall + 1.2f, s.deckTop + s.doorHigh, s.laneZ - s.doorHalf)); look.Box(dark, V(wall - 1.2f, s.deckTop, s.laneZ + s.doorHalf), V(wall + 1.2f, s.deckTop + s.doorHigh, s.laneZ + s.doorHalf + 0.6f)); look.Box(dark, V(wall - 1.2f, s.deckTop + s.doorHigh, s.laneZ - s.doorHalf - 0.6f), V(wall + 1.2f, s.deckTop + s.doorHigh + 0.7f, s.laneZ + s.doorHalf + 0.6f));
                }
                // the passage: boards that catch a miss, sides, a lid, studs
                Carpentry.Slab(solid, "Floor", V(s.westDeck.y, s.laneFloor - 0.5f, zs), V(s.eastDeck.x, s.laneFloor, zn), dark); Carpentry.Slab(solid, "South side", V(xw, s.laneFloor - 0.5f, zs - 0.5f), V(xe, s.laneLid, zs), board); Carpentry.Slab(solid, "North side", V(xw, s.laneFloor - 0.5f, zn), V(xe, s.laneLid, zn + 0.5f), board); Carpentry.Slab(solid, "Lid", V(xw, s.laneLid, zs - 0.5f), V(xe, s.laneLid + 0.5f, zn + 0.5f), dark);
                for (float x = xw + 6f; x < xe; x += 12f) { look.Box(wood, V(x - 0.6f, s.laneFloor, zs), V(x + 0.6f, s.laneLid, zs + 0.5f)); look.Box(wood, V(x - 0.6f, s.laneFloor, zn - 0.5f), V(x + 0.6f, s.laneLid, zn)); look.Box(wood, V(x - 0.6f, s.laneLid - 0.9f, zs), V(x + 0.6f, s.laneLid, zn)); }
                Transform line = Child(on, "Way"); int k = 0; Point(line, k++, V(s.westDeck.x + 1f, s.deckTop + 0.8f, s.laneZ)); Point(line, k++, V(s.westDeck.y - 2f, s.deckTop + 0.8f, s.laneZ));
                for (int i = 0; i < s.boards; i++)
                {
                    int side = Side(i); Vector2 b = Board(i); float face = Face(side); GameObject w = Cube("Wall to run on", walls, V((b.x + b.y) * 0.5f, (s.boardHigh.x + s.boardHigh.y) * 0.5f, face + side * 0.5f), V(s.boardLong, s.boardHigh.y - s.boardHigh.x, 1f), teal);
                    w.AddComponent<RunWall>(); w.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not);
                    foreach (float y in new[] { -15.6f, -9.4f }) over.Box(glow, V(b.x + 0.6f, y - 0.14f, face), V(b.y - 0.6f, y + 0.14f, face - side * 0.05f)); foreach (float x in new[] { b.x, b.y }) look.Box(copper, V(x - 0.25f, s.boardHigh.x, face - side * 0.12f), V(x + 0.25f, s.boardHigh.y, face + side * 1.1f));
                    look.Box(wood, V(b.x + 1f, s.laneFloor, face + side * 0.2f), V(b.x + 2f, s.boardHigh.x, face + side * 0.9f)); look.Box(wood, V(b.y - 2f, s.laneFloor, face + side * 0.2f), V(b.y - 1f, s.boardHigh.x, face + side * 0.9f));
                    Point(line, k++, V(b.x + 5f, -12.5f, face - side * 0.8f)); Point(line, k++, V(b.y - 6f, -12.5f, face - side * 0.8f)); if (i > 0) Coin(on, "way-walls", V(b.x + 0.5f, -12.2f, s.laneZ));
                }
                Point(line, k++, V(s.eastDeck.x + 2f, s.deckTop + 0.8f, s.laneZ)); Point(line, k++, V(s.eastDeck.y - 1f, s.deckTop + 0.8f, s.laneZ));
                foreach (float x in s.laneRings) Boost(on, V(x, s.laneRingY, s.laneZ), Vector3.right, 2.1f);
                var lamps = new List<Light>(); for (int i = 0; i < 6; i++) lamps.Add(Lamp(on, V(Mathf.Lerp(136f, 280f, i / 5f), -6f, s.laneZ), 34f, i % 2 == 1 ? 90f : 170f, i % 2 == 1)); Cue(on, "Walls", null, line, Air, 1f, lamps.ToArray());
            }

            // ---------- out beside the fan ----------

            private void Fan()
            {
                Transform on = Child(root, "Fan"), decks = Child(on, "Decks"); Rect d = s.fanDeck, e = s.fanStep, h = s.playroomHole; decks.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Holds);
                Carpentry.Slab(decks, "Deck", V(d.xMin, -30f, d.yMin), V(d.xMax, s.fanDeckTop, d.yMax), wood); Carpentry.Slab(decks, "Step", V(e.xMin, -30f, e.yMin), V(e.xMax, s.fanStepTop, e.yMax), wood);
                Grip(decks, V(d.xMin, s.fanDeckTop, d.yMin), V(d.xMin, s.fanDeckTop, d.yMax), Vector3.left); Grip(decks, V(d.xMin, s.fanDeckTop, d.yMin), V(d.xMax, s.fanDeckTop, d.yMin), Vector3.back); Vector3 mid = V(h.center.x, s.fanDeckTop, h.center.y);
                over.Box(glow, V(d.xMin - 0.05f, s.fanDeckTop, d.yMin + 0.4f), V(d.xMin + 0.35f, s.fanDeckTop + 0.05f, d.yMax - 0.4f)); Mark(on, s.fanDeckTop, V(533.4f, 0f, -132f), V(3f, 3f, 8f), 0f);

                // the blades of the house's own fan, let into the deck; the wind has its own box: from the deck to just over the floor
                GameObject fan = l.Place(FanPrefab, on, "Fan"); if (fan == null) return; PrefabUtility.UnpackPrefabInstance(fan, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); Updraft old = fan.GetComponentInChildren<Updraft>(); Transform blades = new SerializedObject(old).FindProperty("blades").objectReferenceValue as Transform;
                foreach (Collider c in fan.GetComponentsInChildren<Collider>()) if (c.gameObject != old.gameObject) Object.DestroyImmediate(c); Object.DestroyImmediate(old.gameObject); Bounds b = B(fan); fan.transform.localScale *= (h.width - 1f) / Mathf.Max(b.size.x, b.size.z); Physics.SyncTransforms(); b = B(fan);
                Bounds turns = blades != null ? B(blades.gameObject) : b; fan.transform.position += mid - V(b.center.x, turns.max.y - 0.25f, b.center.z);
                Transform col = l.Child("Wind", on, V(mid.x, (s.fanDeckTop + s.windTop) * 0.5f, mid.z), Quaternion.identity); col.gameObject.layer = 2; var box = col.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = V(h.width - 0.6f, s.windTop - s.fanDeckTop, h.height - 0.6f);
                wind = col.gameObject.AddComponent<Updraft>(); Light sign = PointLight("On while it blows", on, V(mid.x, -2.5f, mid.z), 26f, 130f, travel.colour); l.Set(wind, ("blades", blades), ("blows", s.blows), ("rests", s.rests), ("sign", sign), ("air", Streaks(on, mid))); if (blades == null) l.Fail("the fan has no blades");

                Transform line = Child(on, "Way"); Point(line, 0, mid + Vector3.up * 0.8f); Point(line, 1, V(mid.x, 5f, mid.z)); for (int i = 0; i < 4; i++) Coin(on, "way-fan", V(mid.x + 2f, s.fanDeckTop + 3.2f + i * 3.4f, mid.z));
                Cue(on, "Fan", null, line, Air, 1.3f, Lamp(on, V(d.xMin + 2f, -4f, d.yMax + 5f), 36f, 240f));
            }

            private ParticleSystem Streaks(Transform on, Vector3 at)
            {
                var fx = AssetDatabase.LoadAssetAtPath<AirFxSettings>("Assets/_Game/Resources/AirFx.asset"); Transform t = l.Child("Air", on, at + Vector3.up * 0.3f, Quaternion.Euler(-90f, 0f, 0f)); var p = t.gameObject.AddComponent<ParticleSystem>(); var m = p.main; m.startSpeed = 13f; m.startLifetime = 1.05f; m.startSize = 0.16f; m.startColor = new Color(0.75f, 1f, 0.97f, 0.55f); m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = p.emission; e.rateOverTime = 26f; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = V(s.playroomHole.width - 1.5f, s.playroomHole.height - 1.5f, 0.1f); var r = t.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.11f; r.lengthScale = 1f; r.sharedMaterial = fx != null ? fx.ribbonMaterial : null; if (r.sharedMaterial == null) l.Fail("no look for the air"); return p;
            }

            // ---------- the hollows under the floors, seen from the inside ----------

            /// <summary>The floors are drawn from above and the bricks from outside only: from in here one looked through them into the rooms and the garden.
            /// So the floors over both pipes get an underside with joists, and the bricks a back.</summary>
            internal void Inside()
            {
                Transform on = Child(root, "Inside of the house"); var v = new List<Vector3>(); var u = new List<Vector2>(); var tri = new List<int>(); Material under = DownMats.Planks, brick = null; float every = s.joists;
                foreach (string room in new[] { Bedroom, Playroom })
                    foreach (MeshFilter f in Objectives.Resolve(l.Scene, room).GetComponentsInChildren<MeshFilter>())
                    {
                        if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer r) || !r.enabled || !FloorOf(f.transform)) continue; Bounds b = r.bounds; if (Mathf.Abs(b.max.y) > 0.5f) continue;
                        Vector3[] at = f.sharedMesh.vertices; int[] ts = f.sharedMesh.triangles;
                        for (int i = 0; i < ts.Length; i += 3) { Vector3 a = f.transform.TransformPoint(at[ts[i]]), c = f.transform.TransformPoint(at[ts[i + 1]]), d = f.transform.TransformPoint(at[ts[i + 2]]); if (Vector3.Cross(c - a, d - a).normalized.y < 0.7f) continue; foreach (Vector3 p in new[] { a, d, c }) { tri.Add(v.Count); v.Add(V(p.x, b.min.y - 0.06f, p.z)); u.Add(new Vector2(p.x, p.z) / 9f); } }
                        for (float x = Mathf.Ceil(b.min.x / every) * every; x < b.max.x; x += every) look.Box(dark, V(x - 0.7f, b.min.y - 2.2f, b.min.z), V(x + 0.7f, b.min.y - 0.05f, b.max.z));
                    }
                l.Check(v.Count > 0, $"undersides of the floors: {v.Count / 3} triangles"); Shown("Undersides", on, "Way_Undersides", v, u, tri, under);

                v.Clear(); u.Clear(); tri.Clear(); Transform skirts = l.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).First(t => t.name == HouseShellBuilder.RootName).Find("Skirts");
                foreach (MeshFilter f in skirts.GetComponentsInChildren<MeshFilter>())
                {
                    brick = f.GetComponent<MeshRenderer>().sharedMaterial; Vector3[] at = f.sharedMesh.vertices; Vector2[] uv = f.sharedMesh.uv; int[] ts = f.sharedMesh.triangles;
                    for (int i = 0; i < ts.Length; i += 3)
                    {
                        Vector3 a = f.transform.TransformPoint(at[ts[i]]), c = f.transform.TransformPoint(at[ts[i + 1]]), d = f.transform.TransformPoint(at[ts[i + 2]]), mid = (a + c + d) / 3f; if (!s.insideOf.Any(h => mid.x > h.min.x && mid.x < h.max.x && mid.z > h.min.z && mid.z < h.max.z && Mathf.Min(a.y, c.y, d.y) < h.max.y && Mathf.Max(a.y, c.y, d.y) > h.min.y)) continue; Vector3 back = Vector3.Cross(c - a, d - a).normalized * -1.02f;   // on the inner side of the solid wall
                        foreach (int k in new[] { ts[i], ts[i + 2], ts[i + 1] }) { tri.Add(v.Count); v.Add(f.transform.TransformPoint(at[k]) + back); u.Add(uv.Length > k ? uv[k] : Vector2.zero); }
                    }
                }
                l.Check(v.Count > 0, $"backs of the bricks: {v.Count / 3} triangles"); Shown("Backs of the bricks", on, "Way_BrickBacks", v, u, tri, brick); look.Lay();
            }

            private static bool FloorOf(Transform t) { for (int i = 0; i < 4 && t != null; i++, t = t.parent) if (t.name.StartsWith("Floor") || t.name.StartsWith("Cut Floor")) return true; return false; }

            private void Shown(string name, Transform on, string asset, List<Vector3> v, List<Vector2> u, List<int> tri, Material m)
            {
                string at = "Assets/_Game/Data/House/" + asset + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(at); if (mesh == null) { mesh = new Mesh { name = asset }; AssetDatabase.CreateAsset(mesh, at); }
                mesh.Clear(); mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16; mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // ---------- the openings from above ----------

            private void Hatch(string name, Rect h, bool allRound)
            {
                Transform on = Child(root, name); Vector3 mid = V(h.center.x, 0f, h.center.y); float w = s.rimWide, y = s.rim, west = allRound ? h.xMin - w : s.back + 0.1f;
                Carpentry.Slab(on, "Rim", V(west, 0f, h.yMin - w), V(h.xMax + w, y, h.yMin), copper); Carpentry.Slab(on, "Rim", V(west, 0f, h.yMax), V(h.xMax + w, y, h.yMax + w), copper); Carpentry.Slab(on, "Rim", V(h.xMax, 0f, h.yMin), V(h.xMax + w, y, h.yMax), copper); if (allRound) Carpentry.Slab(on, "Rim", V(h.xMin - w, 0f, h.yMin), V(h.xMin, y, h.yMax), copper);
                over.Box(glow, V(h.xMin, y, h.yMin - w * 0.65f), V(h.xMax, y + 0.05f, h.yMin - w * 0.35f)); over.Box(glow, V(h.xMin, y, h.yMax + w * 0.35f), V(h.xMax, y + 0.05f, h.yMax + w * 0.65f)); over.Box(glow, V(h.xMax + w * 0.35f, y, h.yMin), V(h.xMax + w * 0.65f, y + 0.05f, h.yMax));
                // the flap: it goes down and away under the floor's edge once the garage has been seen
                Transform t = l.Child("Flap", on, mid, Quaternion.identity); t.gameObject.layer = 2; var near = t.gameObject.AddComponent<BoxCollider>(); near.isTrigger = true; near.center = V(0f, 1.5f, 0f); near.size = V(h.width + 5f, 3f, h.height + 5f);
                Transform lid = Child(t, "Lid"); Cube("Lid", lid, mid + Vector3.up * 0.35f, V(h.width, 0.5f, h.height), dark); for (int i = 0; i < 3; i++) Object.DestroyImmediate(Cube("Slat", lid, V(h.center.x, 0.65f, Mathf.Lerp(h.yMin, h.yMax, (i + 0.5f) / 3f)), V(h.width - 0.8f, 0.12f, h.height / 3f - 0.5f), wood).GetComponent<Collider>());
                l.Set(t.gameObject.AddComponent<RoadGate>(), ("unseenRoom", s.openedBy), ("unseenWords", s.shutWords), ("slide", lid), ("slideBy", V(0f, -1.2f, 0f)), ("seconds", 0.7f), ("blocks", new Object[] { lid.GetComponentInChildren<Collider>() }));
            }

            // ---------- small things ----------

            private static void Point(Transform on, int i, Vector3 at) { var g = new GameObject("Point " + i); g.transform.SetParent(on, false); g.transform.position = at; }
            private static void Grip(Transform under, Vector3 a, Vector3 b, Vector3 outward) { var e = new GameObject("Grip").AddComponent<GripEdge>(); e.transform.SetParent(under, false); e.Shape(a, b, outward, GripEdge.Sizes.Toy); }
            private Light Lamp(Transform on, Vector3 at, float range, float bright, bool cool = false) => PointLight("Lamp", on, at, range, bright, cool ? new Color(0.45f, 0.95f, 0.92f) : new Color(1f, 0.84f, 0.62f));

            private void Coin(Transform on, string trail, Vector3 at)
            {
                int i = coins++; var g = new GameObject($"Coin {trail} {i:00}") { layer = 2 }; g.transform.SetParent(Child(on, "Coins"), false); g.transform.position = at; g.AddComponent<Collectible>().Setup(trail, i, s.coin);
            }

            /// <summary>Somebody who falls comes back here, looking the way it goes on.</summary>
            private void Mark(Transform on, float top, Vector3 at, Vector3 size, float yaw)
            {
                Transform t = l.Child("Checkpoint", on, V(at.x, top + 0.1f, at.z), Quaternion.Euler(0f, yaw, 0f)); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * (size.y * 0.5f); box.size = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f ? V(size.z, size.y, size.x) : size;
                l.Set(t.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true));
            }

            private void Cue(Transform on, string name, GrindRail rail, Transform line, string sound, float pitch, params Light[] lamps)
            {
                Transform t = line != null ? line : Child(on, "Lights along it"); var cue = t.gameObject.AddComponent<TravelCue>(); AudioClip clip = null; if (sound != null) { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(sound); if (clip == null) l.Fail("no sound at " + sound); }
                l.Set(cue, ("rail", rail), ("over", rail != null ? s.pipe + 0.05f : 0f), ("hum", clip), ("pitch", pitch <= 0f ? 1f : pitch), ("lamps", lamps.Cast<Object>().ToArray()));
            }

            // ---------- is it all as it should be ----------

            private static bool Free(Vector3 feet, float wide = 0.34f) => !Physics.CheckCapsule(feet + Vector3.up * (wide + 0.05f), feet + Vector3.up * (1.8f - wide), wide, ~0, QueryTriggerInteraction.Ignore);
            private static string In(Vector3 feet) => string.Join(", ", Physics.OverlapCapsule(feet + Vector3.up * 0.39f, feet + Vector3.up * 1.46f, 0.34f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct());

            internal void Checks()
            {
                Transform bricks = l.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).First(t => t.name == HouseShellBuilder.RootName).Find("Skirts"); int inWay = 0;
                foreach (MeshFilter f in bricks.GetComponentsInChildren<MeshFilter>()) foreach (Vector3 v in f.sharedMesh.vertices) foreach (Rect o in new[] { s.bedroomHole, s.playroomHole }) if (v.x > o.xMin - 1f && v.x < o.xMax + 1f && v.z > o.yMin - 2.8f && v.z < o.yMax + 3.9f) inWay++;
                l.Check(inWay == 0, "no bricks hang round the two openings");
                // the hatches as they are once open
                foreach (RoadGate g in root.GetComponentsInChildren<RoadGate>()) foreach (Collider c in g.GetComponentsInChildren<Collider>()) if (!c.isTrigger) c.enabled = false; Physics.SyncTransforms();
                var grind = AssetDatabase.LoadAssetAtPath<GrindSettings>("Assets/_Game/Resources/Grind.asset"); var run = AssetDatabase.LoadAssetAtPath<WallRunSettings>("Assets/_Game/Resources/WallRun.asset"); var climb = AssetDatabase.LoadAssetAtPath<ClimbSettings>("Assets/_Game/Resources/Climb.asset"); const float G = 25f;
                float stand = s.plankTop; foreach (GarageWayLayout.Step t in s.steps) { float high = t.top - stand, cost = high / climb.up * climb.drain; l.Check(high < 11.9f && cost < 80f, $"{t.name}: {high:F1} to climb, {cost:F0} of 100 stamina, no deadly fall"); stand = t.top; }
                foreach (var (x, y0, y1, z) in new[] { (s.steps[2].face + 1.5f, s.steps[1].top, s.steps[2].top, -123.5f), (s.steps[5].face + 1.2f, s.steps[4].top, 3f, -123.5f) }) { string hit = ""; for (float y = y0 + 0.05f; y < y1; y += 0.5f) if (!Free(V(x, y, z))) hit = $"{y:F0}: {In(V(x, y, z))}"; l.Check(hit == "", $"room to climb through at x {x:F0} {hit}"); }

                foreach (GrindRail r in new[] { first, second })
                {
                    string name = r.transform.parent.name; var hits = new List<string>(); float low = 99f, steep = 0f; for (float d = 0.2f; d < r.Length; d += 0.4f) { Vector3 p = r.Point(d, out Vector3 to), feet = p + Vector3.up * (r.Thick + 0.02f); steep = Mathf.Max(steep, Mathf.Abs(to.y)); if (!Free(feet)) hits.Add($"{d:F0}: {In(feet)}"); low = Mathf.Min(low, Physics.Raycast(p, Vector3.down, out RaycastHit under, 60f, ~0, QueryTriggerInteraction.Ignore) ? 99f : -1f); }
                    l.Check(hits.Count == 0, $"{name}: {r.Length:F0} long, clear all the way {string.Join("; ", hits.Take(4))}"); l.Check(low > 0f, name + ": a floor under all of it"); 
                    foreach (int sign in new[] { 1, -1 })
                    {
                        // ridden with no rings at all, and with every one: the slowest and the fastest it is, and where it lands
                        foreach (bool pushed in new[] { false, true })
                        {
                            float at = sign > 0 ? 0f : r.Length, v = 8f, slow = 99f, time = 0f; var left = new List<float>(pushed ? (r == first ? s.bedroomRings : s.playroomRings).Select(k => k * r.Length) : new float[0]);
                            while (at >= 0f && at <= r.Length && time < 90f) { const float dt = 1f / 60f; r.Point(at, out Vector3 to); v -= to.y * sign * grind.slope * dt; v = Mathf.MoveTowards(v, grind.cruise, (v < grind.cruise ? grind.gathers : grind.loses) * dt); v = Mathf.Clamp(v, grind.slowest, grind.fastest); at += sign * v * dt; time += dt; if (time > 1.5f) slow = Mathf.Min(slow, v); foreach (float ring in left.ToList()) if ((at - ring) * sign > 0f) { v = Mathf.Max(v, travel.railSpeed); left.Remove(ring); } }
                            Vector3 p = r.Point(sign > 0 ? r.Length : 0f, out Vector3 way) + Vector3.up * (r.Thick + 0.02f), go = way * (sign * v) + Vector3.up * grind.endLift; string on = "nothing"; for (float t = 0f; t < 3f; t += 0.02f) { Vector3 next = p + go * 0.02f; if (Physics.SphereCast(p + Vector3.up * 0.4f, 0.3f, next - p, out RaycastHit hit, (next - p).magnitude, ~0, QueryTriggerInteraction.Ignore)) { if (hit.normal.y > 0.7f) { on = $"{hit.collider.name} at {hit.point:F0}, {hit.point.y - (r.Point(sign > 0 ? r.Length : 0f, out _).y + r.Thick):F1} lower"; break; } go.x = go.z = 0f; next = p + Vector3.up * (go.y * 0.02f); } p = next; go.y -= G * 0.02f; }
                            l.Check(slow > 8f && on != "nothing" && !on.Contains("Roofs") && !on.Contains("Ceiling"), $"{name}, {(sign > 0 ? "there" : "back")}{(pushed ? " with the rings" : "")}: {time:F0} s, never under {slow:F0}, off its end at {v:F0} on to {on}");
                        }
                    }
                }

                // the walls, both ways, by somebody who kicks early, in between and late
                foreach (int sign in new[] { 1, -1 }) foreach (float kick in new[] { 0.35f, 0.65f, 1f }) foreach (bool ring in new[] { false, true })
                {
                    float x = sign > 0 ? s.westDeck.y - 1.5f : s.eastDeck.x + 1.5f, y = s.deckTop, z = s.laneZ, v = 12.2f, vy = Mathf.Sqrt(2f * G * 2f), vz = 3.6f * (sign > 0 ? Side(0) : Side(s.boards - 1)), t = 0f, low = 0f, top = -99f; int walls = 0, on = 0; bool wall = false, done = false; string end = "";
                    while (!done && t < 40f)
                    {
                        const float dt = 1f / 60f; t += dt; x += sign * v * dt; y += vy * dt; if (y + 1.8f > s.laneLid) { y = s.laneLid - 1.8f; vy = Mathf.Min(vy, 0f); } int here = -1; for (int i = 0; i < s.boards; i++) if (x >= Board(i).x && x <= Board(i).y && (on == 0 || Side(i) == on)) here = i;
                        if (!wall) { vy -= G * dt; z += vz * dt; float feel = s.laneWide * 0.5f - 0.35f; if (Mathf.Abs(z - s.laneZ) >= feel - run.reach * 0.6f && here >= 0 && on != 0 == (Side(here) == on) && y > s.boardHigh.x && y + 0.9f < s.boardHigh.y) { wall = true; walls++; on = Side(here); vy = Mathf.Max(run.startsUp, vy * run.keepsRise); low = 0f; } z = Mathf.Clamp(z, s.laneZ - s.passage + 0.4f, s.laneZ + s.passage - 0.4f); }
                        else { low += dt; vy -= run.sinks * dt; v = Mathf.MoveTowards(v, ring && walls >= 3 ? travel.wallSpeed : run.speed, run.gathers * dt); if (low >= kick || here < 0 || low >= run.seconds) { wall = false; vz = -on * run.jumpOut; on = -on; vy = Mathf.Sqrt(2f * G * run.jumpHeight); } }
                        top = Mathf.Max(top, y); if (sign > 0 ? x > s.eastDeck.x + 0.3f && y <= s.deckTop : x < s.westDeck.y - 0.3f && y <= s.deckTop) { done = true; end = "on the deck"; } else if (y <= s.laneFloor) { done = true; end = $"DOWN at x {x:F0} after {walls} walls"; }
                    }
                    l.Check(end == "on the deck", $"the walls, {(sign > 0 ? "there" : "back")}, a kick after {kick:F2} s{(ring ? ", with the rings" : "")}: {walls} walls, {t:F0} s, {end}, {top:F0} at most");
                }
                foreach (float x in s.through) { bool open = true; for (float dx = -3f; dx <= 3f; dx += 0.25f) for (float dz = -2.5f; dz <= 2.5f; dz += 1.25f) foreach (float up in new[] { 0.05f, 4f, 7.5f }) if (!Free(V(x + dx, s.deckTop + up, s.laneZ + dz))) { open = false; l.Say($"in the way at {x + dx:F1}: " + In(V(x + dx, s.deckTop + up, s.laneZ + dz))); } l.Check(open, $"open through the house's wall at x {x:F0}"); }

                string shut = ""; for (float x = 531.5f; x <= 540f; x += 0.25f) if (!Free(V(x, s.fanDeckTop + 0.05f, -132f))) shut = $"{x:F0}: {In(V(x, s.fanDeckTop + 0.05f, -132f))}"; l.Check(shut == "", "on foot from the pipe's end into the wind " + shut);
                // the way out: from the deck to well over the floor; and in again
                Rect h = s.playroomHole; string block = ""; for (float y = s.fanDeckTop + 0.4f; y < 30f; y += 0.6f) for (float dx = -3f; dx <= 3f; dx += 1.5f) for (float dz = -3f; dz <= 3f; dz += 1.5f) { Vector3 f = V(h.center.x + dx, y, h.center.y + dz); if (!Free(f)) block = $"{f:F0} {In(f)}"; }
                l.Check(block == "", "nothing over the fan up to 30: the raceway is clear " + block); l.Check(-s.fanDeckTop < 11.9f, "the drop in through the playroom's hatch hurts nobody");
                foreach (RoadGate g in root.GetComponentsInChildren<RoadGate>()) foreach (Collider c in g.GetComponentsInChildren<Collider>()) c.enabled = true; Physics.SyncTransforms(); DropCheck.Report(l);
            }
        }
    }
}
#endif
