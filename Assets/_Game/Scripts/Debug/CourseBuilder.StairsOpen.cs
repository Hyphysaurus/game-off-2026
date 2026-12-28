#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0635, the first step of the stairs as a place of their own ("the whole point is to make the house and its environs feel like a world
    /// or city itself"): the lower flight open to the living room over its whole width and up to the hall's own floor, and the landing let out through
    /// a tall opening on to a deck where the veranda's flat roof was. The deck lies under the playroom's window: whoever glides out of that lands on it
    /// or goes on through the gap in its railing, as far as before. Numbers: UpstairsLayout. Everything new is under the scene's root "House Stairs";
    /// what it replaces is switched off, not deleted. It can be run again.</summary>
    public static partial class CourseBuilder
    {
        internal const string StairsRoot = "House Stairs";

        [MenuItem("Shift Jam/House/Stairs: Open Them Up (D-0635)")] public static void OpenStairsMenu() => Debug.Log(OpenStairs());

        public static string OpenStairs()
        {
            var l = new MiniGameLanding("Stairs"); if (!l.Open(StairsRoot)) return l.Log.ToString();
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); if (u == null) { l.Fail("no " + UpstairsLayout.Path); return l.Log.ToString(); }
            Log.Clear(); DownMats.Load(); OpenLowerFlight(l, u); if (l.Ok) LandingDeck(l, u); if (l.Ok) l.Say(HouseShellBuilder.Land(l.Scene));   // last: the brick and the roofs are read from the tiles as they stand now
            foreach (string line in Log.ToString().Split('\n').Where(s => s.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[Stairs] LANDED and saved." : "[Stairs] FAILED, the scene was not saved.");
        }

        /// <summary>The parts of that name under <paramref name="on"/>, switched on to be measured, that <paramref name="here"/> says yes to.</summary>
        private static List<GameObject> Standing(Transform on, string name, System.Func<Bounds, bool> here)
        {
            var found = new List<GameObject>(); if (on == null) return found;
            foreach (Transform t in on.Cast<Transform>().Where(t => t.name == name)) { bool was = t.gameObject.activeSelf; t.gameObject.SetActive(true); Physics.SyncTransforms(); if (here(B(t.gameObject))) found.Add(t.gameObject); else t.gameObject.SetActive(was); }
            return found;
        }

        /// <summary>The thick floor over the lower steps made as thin as it is over the upper ones: 28 more over one's head from the foot of the stairs on.</summary>
        private static void OpenLowerFlight(MiniGameLanding l, UpstairsLayout u)
        {
            Transform down = Objectives.Resolve(l.Scene, u.downstairs), up = Objectives.Resolve(l.Scene, UpstairsRoot), tile = down != null ? down.Find(u.ceilingWest) : null, shell = up != null ? up.Find("Shell") : null;
            if (tile == null || shell == null) { l.Fail("the ceiling over the lower steps or the upstairs is missing"); return; }
            tile.gameObject.SetActive(true); Bounds c = B(tile.gameObject); Material look = tile.GetComponentInChildren<Renderer>().sharedMaterial, paint = DownMats.Paint; tile.gameObject.SetActive(false);
            foreach (Transform old in tile.parent.Cast<Transform>().Where(t => t.name == "Ceiling Stairs W").ToList()) Object.DestroyImmediate(old.gameObject);
            float x0 = c.min.x, x1 = u.openFrom, low = c.min.y; Transform on = Child(l.Root, "Over the lower flight");
            Carpentry.Slab(tile.parent, "Ceiling Stairs W", new Vector3(x0, low, c.min.z), new Vector3(x1, low + 1f, u.stairsSouth), look);
            Carpentry.Slab(on, "Under the bridge", new Vector3(x0, -2.4f, u.stairsSouth), new Vector3(x1 - WallThick, -1.4f, u.stairsNorth), paint);
            Carpentry.Slab(on, "South", new Vector3(x0, low, u.stairsSouth - WallThick), new Vector3(x1, 0f, u.stairsSouth), paint); Carpentry.Slab(on, "West", new Vector3(x0 - WallThick, low, u.stairsSouth), new Vector3(x0, -1.4f, u.stairsNorth), paint);
            Carpentry.Slab(on, "North", new Vector3(x0 - WallThick, low, u.stairsNorth), new Vector3(x1 - WallThick, 0f, u.hall.yMin), paint);
            float brick = B(Objectives.Resolve(l.Scene, u.playroomWalls).Cast<Transform>().First(t => t.name == u.playroomWall).gameObject).min.z; Carpentry.Slab(on, "South, over the top steps", new Vector3(u.landing.xMin, low, brick - 0.4f), new Vector3(u.landing.xMax, -0.1f, brick + 0.1f), paint);   // the shell's brick between the floors, seen from the landing
            List<GameObject> across = Standing(shell, "Stairs W", b => true); if (l.Check(across.Count > 0, "the beam across the stairs is taken away")) foreach (GameObject g in across) g.SetActive(false);
        }

        private static void LandingDeck(MiniGameLanding l, UpstairsLayout u)
        {
            Transform up = Objectives.Resolve(l.Scene, UpstairsRoot), shell = up.Find("Shell"), porch = Objectives.Resolve(l.Scene, u.porch)?.parent, landing = up.Find("Floors/Landing"); if (porch == null || landing == null) { l.Fail("the veranda or the landing is missing"); return; }
            Rect d = u.deck; Vector2 way = u.deckDoor; float top = B(landing.gameObject).max.y, under = top - 3f, wall = u.landing.xMax, foot = u.stairsNorth + 5f;   // the ground floor's north wall is 5 thick
            Transform on = Child(l.Root, "Deck"); Material wood = DownMats.Stair, trim = DownMats.Trim, paint = DownMats.Paint;
            void Slab(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Carpentry.Slab(on, name, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), m);

            // ---- the flat roof goes, the deck's floor lies level with the landing
            bool East(Bounds b) => b.center.x > d.xMin; Material board = null, below = null;
            foreach (string part in new[] { "Veranda roof", "Veranda ceiling", "Fascia" })
            {
                List<GameObject> old = Standing(shell, part, East); if (!l.Check(old.Count > 0, $"{old.Count} x {part} makes room for the deck")) return;
                Material m = old[0].GetComponentInChildren<Renderer>().sharedMaterial; if (part == "Fascia") board = m; else if (part == "Veranda ceiling") below = m; foreach (GameObject g in old) g.SetActive(false);
            }
            foreach (GameObject g in Standing(porch, "Fascia E", East)) g.SetActive(false);
            Slab("Floor", d.xMin, d.xMax, top - 2f, top, foot, d.yMax, wood); Slab("Under the floor", d.xMin, d.xMax, under, top - 2f, foot, d.yMax, below);
            Slab("Edge", d.xMin, d.xMax + 0.7f, under - 3f, top + 0.1f, d.yMax, d.yMax + 0.7f, board); Slab("Edge", d.xMax, d.xMax + 0.7f, under - 3f, top + 0.1f, foot, d.yMax, board);
            // the wall behind it, from the ground floor's to the roof that is left under the playroom's window
            float roof = u.deckRoof, high = B(Objectives.Resolve(l.Scene, u.downstairs).Find(u.northWallEast).gameObject).max.y; Slab("Wall", d.xMin, d.xMax, high, roof, u.stairsNorth, foot, trim); Slab("Coping", d.xMin, d.xMax, roof, roof + 0.3f, u.stairsNorth, foot + 0.8f, board);
            // what stood up to the old roof ends under the deck
            int cut = 0; void Shorten(Transform t, Bounds b) { if (b.max.y <= under + 0.05f || b.min.y >= under - 1f) return; Vector3 s = t.localScale; s.y *= (under - b.min.y) / b.size.y; t.localScale = s; Physics.SyncTransforms(); Bounds now = t.TryGetComponent(out Collider c) ? c.bounds : B(t.gameObject); t.position += Vector3.up * (b.min.y - now.min.y); cut++; }
            bool Under(Bounds b) => b.max.x > wall - 5f && b.max.x < d.xMax + 1f && b.min.z > foot && b.max.z < d.yMax + 1f;
            foreach (Transform t in porch.parent.GetComponentsInChildren<Transform>().Concat(l.All.Where(t => t != null && t.name == "Rope" && t.parent != null && t.parent.name == "Porch lamp")).ToList())
            { if (t.name == "Post Block" && t.TryGetComponent(out BoxCollider box)) { if (Under(box.bounds)) Shorten(t, box.bounds); } else if ((t.name.StartsWith("TSP_House_Pole") || t.name == "Rope") && t.GetComponentInChildren<Renderer>() != null && Under(B(t.gameObject))) Shorten(t, B(t.gameObject)); }
            l.Say($"{cut} post(s), block(s) and rope(s) end under the deck now");

            // ---- the way out: a tall opening in the landing's east wall, where a window was
            List<GameObject> east = Standing(shell, "Landing E", b => true); if (!l.Check(east.Count > 0, $"the landing's east wall, {east.Count} piece(s), is opened")) return;
            float z0 = east.Min(g => B(g).min.z), z1 = east.Max(g => B(g).max.z), y0 = east.Min(g => B(g).min.y), y1 = east.Max(g => B(g).max.y), t1 = wall + WallThick, head = u.deckDoorHigh; foreach (GameObject g in east) g.SetActive(false);
            Slab("Landing E", wall, t1, y0, y1, z0, way.x, paint); Slab("Landing E", wall, t1, y0, y1, way.y, z1, paint); Slab("Landing E", wall, t1, head, y1, way.x, way.y, paint); Slab("Sill", wall, t1, y0, top, way.x, way.y, wood);
            const float Wide = 4f, In = 0.8f, Out = 1.2f; Slab("Frame", wall - In, t1 + Out, top, head + Wide, way.x - Wide, way.x, trim); Slab("Frame", wall - In, t1 + Out, top, head + Wide, way.y, way.y + Wide, trim); Slab("Frame", wall - In, t1 + Out, head, head + Wide, way.x, way.y, trim);
            List<GameObject> panes = Standing(up.Find("Dressing"), "Window", b => b.min.x > wall - 10f && b.center.z > way.x && b.center.z < way.y); foreach (GameObject g in panes) g.SetActive(false); l.Say($"{panes.Count} window(s) gave way to it");
            Transform skin = up.Find("Outside/Brick"); var hole = new Bounds(); hole.SetMinMax(new Vector3(wall, top, way.x), new Vector3(t1 + 1f, head, way.y));
            if (skin == null || !skin.TryGetComponent(out MeshFilter brick)) { l.Fail("no brick outside the landing"); return; }
            Vector3[] v = brick.sharedMesh.vertices; var quads = new List<Vector3[]>(); for (int i = 0; i + 3 < v.Length; i += 4) quads.Add(new[] { v[i], v[i + 1], v[i + 2], v[i + 3] });
            int cuts = HouseShellBuilder.Open(new[] { hole }, quads); if (cuts > 0) { var shellLook = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); Transform outside = skin.parent; Object.DestroyImmediate(skin.gameObject); Skin(outside, "Brick", quads, shellLook.skirt, shellLook.textureTile, true); } l.Say($"{cuts} brick face(s) cut round the opening");

            // ---- the railing, open where the window's glide goes over, and a plank there to jump from
            var rails = new Carpentry(Child(l.Root, "Railings"), "StairsDeck"); float n = d.yMax - 1.4f, e = d.xMax - 1.4f; Vector3 P(float x, float z) => new Vector3(x, top, z);
            rails.Rail(P(t1 + Out + 1.4f, n), P(u.deckGap.x, n)); rails.Rail(P(u.deckGap.y, n), P(e, n)); rails.Rail(P(e, n), P(e, foot + 1.4f), false, true); rails.Lay();
            float mid = (u.deckGap.x + u.deckGap.y) * 0.5f; Slab("Plank", mid - 5f, mid + 5f, top - 0.9f, top + 0.2f, d.yMax - 8f, d.yMax + 14f, wood);
        }
    }
}
#endif
