#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The way upstairs at life size (D-0542), from UpstairsLayout: the ceiling over the old stairs opened, a landing and five more
    /// steps north of them, a hall along the veranda's roof to a door in the bedroom's east wall, a bridge to a door in the playroom's
    /// north wall, and the games room between them. The Stairway Run's road and its mouse hole are left alone. Everything made is
    /// under the scene's own root "House Upstairs"; what it replaces in the house is switched off, never deleted, and switched on
    /// again by the next run. The house shell is laid again after it (its roof follows the opened ceiling).
    /// </summary>
    public static partial class CourseBuilder
    {
        internal const string UpstairsRoot = "House Upstairs";
        private const float WallThick = 1f;

        internal static void BuildUpstairs(MiniGameLanding l, UpstairsLayout u)
        {
            Log.Clear(); DownMats.Load(); Transform root = l.Root;
            GameObject At(string path) { var t = Objectives.Resolve(l.Scene, path); if (t == null) { l.Fail("nothing at " + path); return null; } return t.gameObject; }
            Transform down = At(u.downstairs)?.transform, stairs = down != null ? down.Find(u.stairs) : null, ceiling = down != null ? down.Find(u.ceiling) : null; GameObject porch = At(u.porch), under = At(u.porchUnder), bedWall = At(u.bedroomWall);
            GameObject playWall = At(u.playroomWalls)?.transform.Cast<Transform>().Where(t => t.name == u.playroomWall).Select(t => t.gameObject).FirstOrDefault(g => { g.SetActive(true); Bounds b = B(g); return b.min.x <= u.playroomDoor.x && b.max.x >= u.playroomDoor.y - 1f; });
            if (stairs == null || ceiling == null || porch == null || under == null || bedWall == null || playWall == null) { l.Fail("a part of the house is missing: nothing made"); return; }
            foreach (Transform t in ceiling.parent.Cast<Transform>().Where(t => t.name == "Ceiling Stairs").ToList()) Object.DestroyImmediate(t.gameObject);

            GameObject Off(GameObject g) { g.SetActive(true); Physics.SyncTransforms(); return g; }
            Bounds roof = B(Off(porch)), tile = B(Off(ceiling.gameObject)); Material roofMat = porch.GetComponent<Renderer>().sharedMaterial, tileMat = ceiling.GetComponentInChildren<Renderer>().sharedMaterial;
            Transform shell = Child(root, "Shell"), floors = Child(root, "Floors"), tops = Child(root, "Ceilings"), outside = Child(root, "Outside"), dress = Child(root, "Dressing");
            GameObject Solid(Transform on, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => x1 - x0 < 0.05f || y1 - y0 < 0.05f || z1 - z0 < 0.05f ? null : Cube(name, on, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
            Material paint = DownMats.Paint, trim = DownMats.Trim, wood = DownMats.Stair;

            // ---- the house opened: the ceiling tile over the steps, the old well's lid and two of its sides, the veranda's roof
            var strip = Solid(ceiling.parent, "Ceiling Stairs", tile.min.x, tile.max.x, tile.min.y, tile.min.y + 1f, tile.min.z, u.stairsSouth, tileMat); if (strip == null) { l.Fail("no strip left of the ceiling tile"); return; }
            if (u.openFrom > tile.min.x + 0.1f) Solid(ceiling.parent, "Ceiling Stairs", tile.min.x, u.openFrom, tile.min.y, tile.min.y + 1f, u.stairsSouth, tile.max.z, tileMat);
            ceiling.gameObject.SetActive(false);
            foreach (string part in new[] { "WellLid", "WellW", "WellN" })
            {
                Transform t = stairs.Find(part); if (t == null) { l.Fail("no " + part); continue; }
                Bounds b = B(Off(t.gameObject)); Material m = t.GetComponent<Renderer>().sharedMaterial; t.gameObject.SetActive(false);
                if (part == "WellN") { Solid(shell, part, u.landing.xMax, b.max.x, b.min.y, b.max.y, b.min.z, b.max.z, m); continue; }
                Solid(shell, part, b.min.x, part == "WellW" ? b.max.x : u.landing.xMax, b.min.y, b.max.y, b.min.z, u.stairsSouth, m); if (part == "WellLid") Solid(shell, part, u.landing.xMax, b.max.x, b.min.y, b.max.y, b.min.z, b.max.z, m);
            }
            Bounds ground = B(Off(under)), turnAt = B(stairs.Find("Step_" + u.turnStep).gameObject); Material underMat = under.GetComponent<Renderer>().sharedMaterial; porch.SetActive(false); under.SetActive(false); float west = u.landing.xMin - u.steps * u.run, stairsTop = turnAt.max.y;
            void Ring(string name, Bounds b, float from, Material m) { Solid(shell, name, b.min.x, from, b.min.y, b.max.y, b.min.z, b.max.z, m); Solid(shell, name, from, b.max.x, b.min.y, b.max.y, u.landing.yMax, b.max.z, m); Solid(shell, name, u.landing.xMax, b.max.x, b.min.y, b.max.y, b.min.z, u.landing.yMax, m); }
            Ring("Veranda roof", roof, west, roofMat); Ring("Veranda ceiling", ground, u.hangsFrom, underMat);
            GameObject north = down.Find(u.northWall)?.gameObject; if (north == null) { l.Fail("no " + u.northWall); return; } Off(north); CutWall(root, north, new Vector2(u.landing.xMin, u.landing.xMax), float.MaxValue, true, stairsTop);

            // ---- floors, from the pack's tiles, boards as downstairs; the landing and its steps
            void Tiles(Transform on, string prefab, Rect r, float y, Material m)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt(r.width / Tile)), nz = Mathf.Max(1, Mathf.RoundToInt(r.height / Tile)); float w = r.width / nx, d = r.height / nz;
                for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
                {
                    GameObject g = Spawn(prefab, prefab, on, new Vector3(r.xMin + (i + 0.5f) * w, y, r.yMin + (k + 0.5f) * d), Vector3.zero, 1f); Bounds b = B(g);
                    g.transform.localScale = new Vector3(w / b.size.x, 1f, d / b.size.z); b = B(g); g.transform.position += new Vector3(r.xMin + (i + 0.5f) * w - b.center.x, prefab.StartsWith("Floor") ? y - b.max.y : y - b.min.y, r.yMin + (k + 0.5f) * d - b.center.z); if (m != null) Paint(g, m);
                }
            }
            Rect doorstep = Rect.MinMaxRect(u.arch.x, u.games.yMax, u.arch.y, u.hall.yMin);
            Rect whole = Rect.MinMaxRect(u.bridge.xMin, u.bridge.yMin, u.bridgeEnd, u.bridge.yMax), step = Rect.MinMaxRect(u.bridgeEnd, u.bridge.yMin, u.bridge.xMax, u.bridge.yMin + u.doorstep);
            foreach (Rect r in new[] { u.hall, whole, step, u.games, doorstep }) Tiles(floors, "Floor_01", r, 0f, DownMats.Planks);
            Solid(floors, "Under the bridge", u.openFrom - 1f, u.bridgeEnd, -2.4f, -1.4f, u.bridge.yMin, u.stairsNorth, paint); Solid(floors, "Under the doorstep", u.bridgeEnd, u.bridge.xMax, -2.4f, -1.4f, u.bridge.yMin, step.yMax, paint);
            Solid(floors, "Bridge edge", u.bridgeEnd, u.bridgeEnd + 0.6f, -2.4f, 0.1f, step.yMax, u.stairsNorth, trim); Solid(floors, "Doorstep edge", u.bridgeEnd, u.bridge.xMax, -2.4f, 0.1f, step.yMax, step.yMax + 0.6f, trim);
            // the bedroom's and the playroom's walls stand between the floors: a sill under each door
            Bounds bw = B(Off(bedWall)), pw = B(Off(playWall));
            Solid(floors, "Bedroom sill", bw.min.x - 0.4f, u.hall.xMin, -1f, 0.02f, u.bedroomDoor.x, u.bedroomDoor.y, trim); Solid(floors, "Playroom sill", u.playroomDoor.x, u.playroomDoor.y, -1f, 0.02f, pw.min.z - 0.4f, u.bridge.yMin, trim);
            Solid(floors, "Landing", u.landing.xMin, u.landing.xMax, stairsTop - 2f, stairsTop, u.stairsNorth - 1f, u.landing.yMax, wood); float rise = -stairsTop / u.steps;
            for (int i = 1; i <= u.steps; i++) { float x0 = u.landing.xMin - i * u.run; Solid(floors, "Step", x0, x0 + u.run, x0 + u.run > u.hangsFrom ? stairsTop - 2f : ground.min.y, stairsTop + i * rise, u.hall.yMin, u.landing.yMax, wood); }
            Solid(floors, "Under the landing", u.hangsFrom - 1f, u.landing.xMax + 1f, stairsTop - 3f, stairsTop - 2f, u.hall.yMin, u.landing.yMax + 1f, underMat);

            // ---- walls, inside
            float t1 = WallThick;
            void AlongX(string name, float x0, float x1, float z, float y0, float y1, Vector2 gap, float high) { if (gap.y <= gap.x) { Solid(shell, name, x0, x1, y0, y1, z, z + t1, paint); return; } Solid(shell, name, x0, gap.x, y0, y1, z, z + t1, paint); Solid(shell, name, gap.y, x1, y0, y1, z, z + t1, paint); Solid(shell, name, gap.x, gap.y, high, y1, z, z + t1, paint); }
            void AlongZ(string name, float z0, float z1, float x, float y0, float y1, Vector2 gap, float high) { if (gap.y <= gap.x) { Solid(shell, name, x, x + t1, y0, y1, z0, z1, paint); return; } Solid(shell, name, x, x + t1, y0, y1, z0, gap.x, paint); Solid(shell, name, x, x + t1, y0, y1, gap.y, z1, paint); Solid(shell, name, x, x + t1, high, y1, gap.x, gap.y, paint); }
            Vector2 none = Vector2.zero; float bot = stairsTop - 2f;
            AlongX("Hall N", u.hall.xMin, u.hall.xMax, u.hall.yMax - t1, 0f, u.tall, none, 0f); AlongZ("Hall W", u.hall.yMin, u.hall.yMax, u.hall.xMin, 0f, u.tall, u.bedroomDoor, u.bedroomHigh); AlongZ("Hall E", u.landing.yMax, u.hall.yMax, u.hall.xMax - t1, 0f, u.tall, none, 0f);
            AlongX("Hall S", u.hall.xMin, u.bridge.xMin, u.hall.yMin - t1, 0f, u.tall, u.arch, u.archHigh); AlongZ("Bridge W", u.bridge.yMin, u.bridge.yMax, u.bridge.xMin - t1, 0f, u.tall, none, 0f); AlongX("Bridge S", u.bridge.xMin, u.bridge.xMax, u.bridge.yMin - t1, 0f, u.tall, u.playroomDoor, u.playroomHigh);
            AlongX("Games N", u.games.xMin, u.games.xMax, u.games.yMax - t1, 0f, u.tall, u.arch, u.archHigh); AlongX("Games S", u.games.xMin, u.games.xMax, u.games.yMin, 0f, u.tall, none, 0f); AlongZ("Games W", u.games.yMin, u.games.yMax, u.games.xMin, 0f, u.tall, none, 0f); AlongZ("Games E", u.games.yMin, u.games.yMax, u.games.xMax - t1, 0f, u.tall, none, 0f);
            // the turn: south and east over the old well's lid, the landing's east and north, the steps' south side a rail along the bridge
            AlongX("Stairs S", u.bridge.xMax, u.landing.xMax, u.stairsSouth - t1, -8f, u.low, none, 0f); AlongX("Stairs S low", u.openFrom, u.landing.xMin, u.stairsSouth - t1, tile.min.y, 0f, none, 0f); AlongZ("Stairs W", u.stairsSouth, u.stairsNorth, u.openFrom - t1, tile.min.y, -1f, none, 0f);
            AlongZ("Stairs E", u.stairsSouth, u.stairsNorth, u.landing.xMax, -8f, u.low, none, 0f); AlongZ("Landing E", u.stairsNorth, u.landing.yMax, u.landing.xMax, bot, u.low, none, 0f);
            AlongX("Landing N", u.hangsFrom, u.landing.xMax, u.landing.yMax, bot, u.low, none, 0f); AlongX("Landing N", west, u.hangsFrom, u.landing.yMax, ground.min.y, u.low, none, 0f); AlongX("Landing N over", west, u.bridge.xMax, u.landing.yMax, u.low, u.tall, none, 0f);
            Solid(shell, "Rail", west, u.landing.xMin, tile.min.y, u.rail, u.stairsNorth, u.hall.yMin, paint); Solid(shell, "Rail top", west - 1f, u.landing.xMin, u.rail, u.rail + 1.6f, u.stairsNorth - 0.8f, u.hall.yMin + 0.8f, trim);
            AlongZ("Over the turn", u.bridge.yMin, u.landing.yMax, u.bridge.xMax, u.low, u.tall, none, 0f);
            // ---- ceilings
            void Top(string name, Rect r, float y) => Solid(tops, name, r.xMin, r.xMax, y, y + 1f, r.yMin, r.yMax, tileMat);
            Rect upper = Rect.MinMaxRect(u.hall.xMax, u.hall.yMin, u.bridge.xMax, u.landing.yMax), over = Rect.MinMaxRect(u.bridge.xMax, u.stairsSouth - t1, u.landing.xMax + t1, u.landing.yMax + t1);
            foreach (Rect r in new[] { u.hall, u.bridge, u.games, upper, doorstep }) Top("Ceiling", r, u.tall); Top("Low ceiling", over, u.low);

            // ---- outside: brick and slate as the house shell's, no colliders (the walls inside are solid)
            var shellSettings = AssetDatabase.LoadAssetAtPath<HouseShellSettings>("Assets/_Game/Data/House/HouseShellSettings.asset"); if (shellSettings == null) { l.Fail("no house shell settings"); return; }
            var brick = new List<Vector3[]>(); var slate = new List<Vector3[]>(); const float Out = 0.15f;
            void Face(Vector3 a, Vector3 b, float y0, float y1, Vector3 way) { a += way * Out; b += way * Out; if (Vector3.Dot(Vector3.Cross(Vector3.up, b - a), way) < 0f) (a, b) = (b, a); brick.Add(new[] { new Vector3(a.x, y0, a.z), new Vector3(a.x, y1, a.z), new Vector3(b.x, y1, b.z), new Vector3(b.x, y0, b.z) }); }
            Vector3 V(float x, float z) => new Vector3(x, 0f, z); float eave = u.tall + 1.2f, lowEave = u.low + 1.2f, foot = roof.max.y, n = u.landing.yMax + t1, e = u.landing.xMax + t1, mid = u.bridge.xMax + t1;
            Face(V(bw.max.x, u.hall.yMax), V(u.hall.xMax, u.hall.yMax), foot, eave, Vector3.forward); Face(V(u.hall.xMax, n), V(u.hall.xMax, u.hall.yMax), foot, eave, Vector3.right); Face(V(u.hall.xMax, n), V(mid, n), foot, eave, Vector3.forward); Face(V(mid, n), V(e, n), foot, lowEave, Vector3.forward);
            Face(V(e, pw.max.z), V(e, n), -8f, lowEave, Vector3.right); Face(V(mid, pw.max.z), V(mid, n), u.low, eave, Vector3.right); Face(V(bw.max.x, u.games.yMin), V(pw.min.x, u.games.yMin), -28f, eave, Vector3.back);
            // the landing where it hangs under the veranda's ceiling
            float hang = stairsTop - 3f; Face(V(u.hangsFrom - 1f, n), V(e, n), hang, ground.max.y, Vector3.forward); Face(V(e, u.hall.yMin), V(e, n), hang, ground.max.y, Vector3.right); Face(V(u.hangsFrom - 1f, u.hall.yMin), V(u.hangsFrom - 1f, n), hang, ground.max.y, Vector3.left);
            void Slate(float x0, float x1, float z0, float z1, float y) => slate.Add(new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) });
            Slate(bw.max.x, pw.min.x, u.games.yMin, u.hall.yMin, eave); Slate(bw.max.x, u.hall.xMax, u.hall.yMin, u.hall.yMax, eave); Slate(u.hall.xMax, mid, u.hall.yMin, n, eave); Slate(pw.min.x, mid, pw.max.z, u.hall.yMin, eave); Slate(mid, e, pw.max.z, n, lowEave); Slate(e, 487f, pw.max.z, u.landing.yMin, foot + 0.1f);
            Skin(outside, "Brick", brick, shellSettings.skirt, shellSettings.textureTile, true); Skin(outside, "Slate", slate, shellSettings.roof, shellSettings.textureTile, false);

            // ---- the two doors
            CutWall(root, bedWall, u.bedroomDoor, u.bedroomHigh, false); CutWall(root, playWall, u.playroomDoor, u.playroomHigh, true);
            Door(l, root, "Bedroom Door", "bedroom", new Vector3((bw.min.x + u.hall.xMin + t1) / 2f, 0f, (u.bedroomDoor.x + u.bedroomDoor.y) / 2f), Vector3.right, u.bedroomDoor.y - u.bedroomDoor.x, u.bedroomHigh, u.hall.xMin + t1 - bw.min.x, true);
            Door(l, root, "Playroom Door", "playroom", new Vector3((u.playroomDoor.x + u.playroomDoor.y) / 2f, 0f, (pw.min.z + u.bridge.yMin) / 2f), Vector3.forward, u.playroomDoor.y - u.playroomDoor.x, u.playroomHigh, u.bridge.yMin - pw.min.z, false);
            Transform sign = Objectives.Resolve(l.Scene, u.deskSign); if (sign != null) { Bounds b = B(sign.gameObject); if (b.max.x > u.playroomDoor.x - 2f) { sign.position += Vector3.right * (u.deskSignX - b.center.x); l.Say("the desk's sign moved off the new door, to x " + u.deskSignX); } }
            Transform onWall = Objectives.Resolve(l.Scene, u.poster); if (onWall != null) onWall.position += Vector3.right * (u.posterX - B(onWall.gameObject).center.x); foreach (string path in u.fan) { Transform f = Objectives.Resolve(l.Scene, path); if (l.Check(f != null, path + " moved out of the new door's way")) f.position = new Vector3(f.position.x, f.position.y, u.fanZ); }

            // ---- dressing: trim, windows over the veranda, a few pieces against the walls (the floor is for games)
            void Foot(string name, float x0, float x1, float z0, float z1) => Solid(dress, name, x0, x1, 0f, 6f, z0, z1, trim);
            Foot("Trim", u.hall.xMin + t1, u.hall.xMax - t1, u.hall.yMax - t1 - 0.7f, u.hall.yMax - t1); Foot("Trim", u.hall.xMin + t1, u.arch.x, u.hall.yMin, u.hall.yMin + 0.7f); Foot("Trim", u.arch.y, u.bridge.xMin, u.hall.yMin, u.hall.yMin + 0.7f);
            Foot("Trim", u.games.xMin + t1, u.games.xMax - t1, u.games.yMin + t1, u.games.yMin + t1 + 0.7f); Foot("Trim", u.games.xMin + t1, u.games.xMin + t1 + 0.7f, u.games.yMin + t1, u.games.yMax - t1); Foot("Trim", u.games.xMax - t1 - 0.7f, u.games.xMax - t1, u.games.yMin + t1, u.games.yMax - t1);
            foreach (float x in new[] { 170f, 240f, 310f })
            {
                foreach (Vector3 way in new[] { Vector3.forward, Vector3.back })
                {
                    float z = way.z > 0f ? u.hall.yMax - t1 : u.hall.yMax + Out; GameObject w = Spawn("Window_01", "Window", dress, new Vector3(x, 30f, z), Quaternion.LookRotation(-way).eulerAngles, 1f); w.transform.localScale *= 46f / B(w).size.y; Flush(w, way, way.z > 0f ? u.hall.yMax - t1 + 0.4f : u.hall.yMax + Out - 0.4f); w.transform.position += Vector3.up * (30f - B(w).min.y);
                    Bounds g = B(w); Quad("Daylight", w.transform, new Vector3(g.center.x, g.center.y, (way.z > 0f ? u.hall.yMax - t1 - 0.1f : u.hall.yMax + Out + 0.1f)), Quaternion.LookRotation(way).eulerAngles, new Vector3(g.size.x * 0.7f, g.size.y * 0.72f, 1f), DownMats.Daylight); foreach (Transform q in w.GetComponentsInChildren<Transform>()) if (q.name == "Daylight") { Vector3 ls = q.parent.lossyScale; q.localScale = new Vector3(g.size.x * 0.7f / ls.x, g.size.y * 0.72f / ls.y, 1f); }
                }
            }
            void Against(GameObject g, Vector3 way, float at) { if (g != null) Flush(g, way, at); }
            float gw = u.games.xMin + t1, ge = u.games.xMax - t1, gs = u.games.yMin + t1;
            Against(Furniture(dress, "Couch_08", new Vector3(208f, 0f, gs + 14f), 0f), Vector3.back, gs + 0.5f); GameObject rug = Furniture(dress, "Carpet_001", new Vector3(245f, 0.05f, 92f), 90f); if (rug != null) Shrink(rug, Mathf.Min(1f, 46f / B(rug).size.z));
            GameObject shelf = Spawn("Shelf_01", "Shelf", dress, new Vector3(ge - 10f, 0f, 30f), new Vector3(0f, -90f, 0f), 1f); RestOn(shelf, 0f); Flush(shelf, Vector3.right, ge - 0.5f);
            int p0 = 0; foreach ((string poster, Vector3 at, Vector3 way) in new[] { ("Poster_11", new Vector3(gw, 60f, -70f), Vector3.right), ("Poster_14", new Vector3(gw, 60f, 10f), Vector3.right), ("Poster_08", new Vector3(ge, 60f, -50f), Vector3.left), ("Painting_01", new Vector3(208f, 62f, gs), Vector3.forward), ("Painting_02", new Vector3(332f, 58f, u.bridge.yMin), Vector3.forward) })
            { GameObject g = Spawn(poster, "Picture " + ++p0, dress, at, Quaternion.LookRotation(way).eulerAngles, 1f); Bounds b = B(g); g.transform.position += Vector3.up * (at.y - b.center.y); Flush(g, -way, Vector3.Dot(at, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))) + Vector3.Dot(way, Vector3.one) * 0.1f); }
            Transform lights = Child(root, "Lights"); var warm = new Color(1f, 0.88f, 0.72f);
            PointLight("Hall W", lights, new Vector3(190f, u.tall - 16f, 92f), 190f, 1100f, warm); PointLight("Hall E", lights, new Vector3(335f, u.tall - 16f, 70f), 190f, 1100f, warm); PointLight("Games N", lights, new Vector3(208f, u.tall - 14f, 12f), 210f, 1500f, warm, true); PointLight("Games S", lights, new Vector3(208f, u.tall - 14f, -74f), 210f, 1500f, warm); PointLight("Landing", lights, new Vector3(436f, u.low - 7f, 62f), 120f, 480f, warm);
            foreach (string line in Log.ToString().Split('\n').Where(s => s.Contains("MISSING"))) l.Fail(line.Trim());
        }

        /// <summary>A pack wall with a doorway cut: the wall itself switched off, in its place copies of it narrowed to either side
        /// and lowered to the piece over the door.</summary>
        private static void CutWall(Transform root, GameObject wall, Vector2 gap, float high, bool alongX, float sill = float.MinValue)
        {
            Bounds b = B(wall); Transform on = Child(root, "Cut " + wall.name); Vector3 axis = alongX ? Vector3.right : Vector3.forward; float from = Vector3.Dot(b.min, axis), to = Vector3.Dot(b.max, axis);
            void Copy(float a, float z, float y0, float y1)
            {
                if (z - a < 0.5f) return; GameObject c = Object.Instantiate(wall, on); c.name = wall.name + " part"; c.SetActive(true); c.transform.SetPositionAndRotation(wall.transform.position, wall.transform.rotation); Vector3 s = wall.transform.lossyScale; c.transform.localScale = new Vector3(s.x * (z - a) / (to - from), s.y * (y1 - y0) / b.size.y, s.z);
                Bounds n = B(c); c.transform.position += axis * (a - Vector3.Dot(n.min, axis)) + Vector3.up * (y0 - n.min.y);
            }
            Copy(from, gap.x, b.min.y, b.max.y); Copy(gap.y, to, b.min.y, b.max.y); if (high < b.max.y) Copy(Mathf.Max(from, gap.x), Mathf.Min(to, gap.y), high, b.max.y); if (sill > b.min.y) Copy(Mathf.Max(from, gap.x), Mathf.Min(to, gap.y), b.min.y, sill); wall.SetActive(false);
        }

        /// <summary>The pack's doorway and door in an opening; <paramref name="way"/> points from the room into the hall.</summary>
        private static void Door(MiniGameLanding l, Transform root, string name, string id, Vector3 foot, Vector3 way, float wide, float high, float deep, bool onlyFromHall)
        {
            Transform on = l.Child(name, root, foot, Quaternion.LookRotation(way)); const string Pack = "Assets/_Imports/ithappy/Playroom/Prefabs/Room_Modules/";
            // the door first, as it is in the pack: its own pivot is its hinge
            GameObject leafLook = l.Place(Pack + "Door_01.prefab", on), frame = l.Place(Pack + "Doorway_01.prefab", on); if (leafLook == null || frame == null) return;
            foreach (Collider c in on.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            void Size(Transform t, float w, float h, float d) { t.localRotation = Quaternion.identity; Bounds b = B(t.gameObject); Vector3 local = on.InverseTransformVector(b.size); local = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z)); bool turned = local.z > local.x; if (turned) { t.localRotation = Quaternion.Euler(0f, 90f, 0f); local = new Vector3(local.z, local.y, local.x); } Vector3 s = t.localScale; t.localScale = turned ? new Vector3(s.x * d / local.z, s.y * h / local.y, s.z * w / local.x) : new Vector3(s.x * w / local.x, s.y * h / local.y, s.z * d / local.z); b = B(t.gameObject); t.position += foot + Vector3.up * (h * 0.5f) - b.center; }
            Size(frame.transform, wide + 2f, high + 1f, deep + 1.6f); Size(leafLook.transform, wide - 4f, high - 3f, 2.2f);
            Transform hinge = l.Child("Hinge", on, foot - on.right * (wide * 0.5f - 2f), on.rotation); leafLook.transform.SetParent(hinge, true);
            var solid = new GameObject("Shut").AddComponent<BoxCollider>(); solid.transform.SetParent(on, false); solid.center = Vector3.up * (high * 0.5f); solid.size = new Vector3(wide, high, 2.5f);
            var box = on.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 25f; box.size = new Vector3(wide, 50f, deep + 44f);
            var door = on.gameObject.AddComponent<HouseDoor>(); Transform side = onlyFromHall ? l.Child("From here", on, foot, Quaternion.LookRotation(way)) : null;
            l.Set(door, ("id", id), ("leaf", hinge), ("shut", solid), ("onlyFrom", side), ("openAngle", -105f)); l.Cue(door, "sound", "Assets/Procedural Worlds/Packages - Install/Book of The Dead/Audio/FX/FX_woodscreak/woodscreak_a2.wav");
        }

        private static void Skin(Transform on, string name, List<Vector3[]> quads, Material m, float tile, bool upright)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            foreach (Vector3[] q in quads) { int i = v.Count; bool alongX = Mathf.Abs(q[3].x - q[0].x) >= Mathf.Abs(q[3].z - q[0].z); foreach (Vector3 p in q) { v.Add(p); uv.Add(upright ? new Vector2((alongX ? p.x : p.z) / tile, p.y / tile) : new Vector2(p.x / tile, p.z / tile)); } tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            string path = "Assets/_Game/Data/House/Upstairs_" + name + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path); bool made = mesh == null; if (made) mesh = new UnityEngine.Mesh { name = "Upstairs_" + name }; else mesh.Clear();
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        }
    }
}
#endif
