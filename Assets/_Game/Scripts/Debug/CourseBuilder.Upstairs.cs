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
    /// D-0567, his "still feels a bit cramped upstairs": the stairs, the hall and the bridge are one open room with a ceiling 120 high
    /// (it was 96, and 36 over the turn), open railings stand where walls did, a gallery runs along the windows past the steps, and a
    /// wide arch leads from the games room into the playroom, so nobody has to squeeze past the stairwell.
    /// D-0594, his "some upper floor areas, especially around the doors and stairs, are very cramped, lets widen those spaces out": the Stairway Run's tunnel
    /// is out of the veranda's roof (D-0593), and the upper floor stands 38 out over the veranda. The landing is a shaft along the east wall, 56 wide, the
    /// flight goes up along the windows, 49 wide (both were 30), the hall is 100 deep (62), and the floor before the playroom's door 82 (34).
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
            // D-0594: the shaft along the east wall, the flight along the windows' wall: laid round both, from the outside of their walls
            float bay = west - WallThick, shaft = u.landing.xMin - 2f, under_ = u.flight.x - 2f, far = u.landing.yMax + WallThick, right = u.landing.xMax + WallThick;
            void Sheet(string name, Bounds b, Material m) { Solid(shell, name, b.min.x, bay, b.min.y, b.max.y, b.min.z, b.max.z, m); Solid(shell, name, bay, shaft, b.min.y, b.max.y, b.min.z, under_, m); Solid(shell, name, right, b.max.x, b.min.y, b.max.y, b.min.z, b.max.z, m); }
            Sheet("Veranda roof", roof, roofMat); Sheet("Veranda ceiling", ground, underMat);
            Solid(shell, "Over the veranda's edge", roof.min.x, bay, roof.min.y, roof.max.y, roof.max.z, far, underMat);   // the hall's floor from below, where it stands out
            Transform board = porch.transform.parent.Find("Fascia N"); if (board != null) { Bounds f = B(Off(board.gameObject)); Material look = board.GetComponent<Renderer>().sharedMaterial; board.gameObject.SetActive(false); Solid(shell, "Fascia", f.min.x, bay, f.min.y, f.max.y, f.min.z, f.max.z, look); Solid(shell, "Fascia", right, f.max.x, f.min.y, f.max.y, f.min.z, f.max.z, look); }   // the board along the veranda's edge ran right across the landing
            GameObject north = down.Find(u.northWall)?.gameObject; if (north == null) { l.Fail("no " + u.northWall); return; } Off(north); CutWall(root, north, new Vector2(u.landing.xMin, u.landing.xMax), float.MaxValue, true, stairsTop - 0.4f);   // under the landing's boards, not level with them (D-0565)
            // the wall beside it, where the landing reaches over it (it was cut lower for the old flight: whole again)
            GameObject beside = down.Find(u.northWallWest)?.gameObject; if (beside == null) { l.Fail("no " + u.northWallWest); return; } CutWall(root, Off(beside), new Vector2(u.landing.xMin, u.landing.xMax), float.MaxValue, true, stairsTop - 0.4f);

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
            Rect wide = Rect.MinMaxRect(u.games.xMax, u.wideArch.x, PlayroomWall, u.wideArch.y);
            foreach (Rect r in new[] { u.hall, u.gallery, whole, step, u.games, doorstep, wide }) Tiles(floors, "Floor_01", r, 0f, DownMats.Planks);
            Solid(floors, "Under the bridge", u.openFrom - 1f, u.bridgeEnd, -2.4f, -1.4f, u.bridge.yMin, u.stairsNorth, paint); Solid(floors, "Under the doorstep", u.bridgeEnd, u.bridge.xMax, -2.4f, -1.4f, u.bridge.yMin, step.yMax, paint);
            Solid(floors, "Bridge edge", u.bridgeEnd, u.bridgeEnd + 0.6f, -2.4f, 0.1f, step.yMax, u.stairsNorth, trim); Solid(floors, "Doorstep edge", u.bridgeEnd, u.bridge.xMax, -2.4f, 0.1f, step.yMax, step.yMax + 0.6f, trim);
            WellEdge(shell, u);
            // the bedroom's and the playroom's walls stand between the floors: a sill under each door
            Bounds bw = B(Off(bedWall)), pw = B(Off(playWall));
            Solid(floors, "Bedroom sill", bw.min.x - 0.4f, u.hall.xMin, -1f, 0.02f, u.bedroomDoor.x, u.bedroomDoor.y, trim); Solid(floors, "Playroom sill", u.playroomDoor.x, u.playroomDoor.y, -1f, 0.02f, pw.min.z - 0.4f, u.bridge.yMin, trim);
            Solid(floors, "Landing", u.landing.xMin, u.landing.xMax, stairsTop - 2f, stairsTop, u.stairsNorth, u.landing.yMax, wood); LandingEdge(floors, u, turnAt.min.x); float rise = -stairsTop / u.steps;
            for (int i = 1; i <= u.steps; i++) { float x0 = u.landing.xMin - i * u.run; Solid(floors, "Step", x0, x0 + u.run, x0 + u.run > u.hangsFrom ? stairsTop - 2f : ground.min.y, stairsTop + i * rise, u.flight.x, u.landing.yMax, wood); }
            Solid(floors, "Under the landing", bay, shaft, stairsTop - 3f, stairsTop - 2f, under_, far, underMat); Solid(floors, "Under the landing", shaft, right, stairsTop - 3f, stairsTop - 2f, u.hall.yMin, far, underMat);

            // ---- walls, inside
            float t1 = WallThick, east = u.landing.xMax;
            void AlongX(string name, float x0, float x1, float z, float y0, float y1, Vector2 gap, float high) { void Solid(Transform on, string what, float a, float b, float c, float d, float e, float f, Material m) => Carpentry.Slab(on, what, new Vector3(a, c, e), new Vector3(b, d, f), m); if (gap.y <= gap.x) { Solid(shell, name, x0, x1, y0, y1, z, z + t1, paint); return; } Solid(shell, name, x0, gap.x, y0, y1, z, z + t1, paint); Solid(shell, name, gap.y, x1, y0, y1, z, z + t1, paint); Solid(shell, name, gap.x, gap.y, high, y1, z, z + t1, paint); }
            void AlongZ(string name, float z0, float z1, float x, float y0, float y1, Vector2 gap, float high) { void Solid(Transform on, string what, float a, float b, float c, float d, float e, float f, Material m) => Carpentry.Slab(on, what, new Vector3(a, c, e), new Vector3(b, d, f), m); if (gap.y <= gap.x) { Solid(shell, name, x, x + t1, y0, y1, z0, z1, paint); return; } Solid(shell, name, x, x + t1, y0, y1, z0, gap.x, paint); Solid(shell, name, x, x + t1, y0, y1, gap.y, z1, paint); Solid(shell, name, x, x + t1, high, y1, gap.x, gap.y, paint); }
            Vector2 none = Vector2.zero; float bot = stairsTop - 2f;
            AlongX("Hall N", u.hall.xMin, east, u.hall.yMax - t1, 0f, u.tall, none, 0f); AlongZ("Hall W", u.hall.yMin, u.hall.yMax, u.hall.xMin, 0f, u.tall, u.bedroomDoor, u.bedroomHigh);
            AlongX("Hall S", u.hall.xMin, u.bridge.xMin, u.hall.yMin - t1, 0f, u.tall, u.arch, u.archHigh); AlongZ("Bridge W", u.bridge.yMin, u.bridge.yMax, u.bridge.xMin - t1, 0f, u.tall, none, 0f); AlongX("Bridge S", u.bridge.xMin, u.bridge.xMax, u.bridge.yMin - t1, 0f, u.tall, u.playroomDoor, u.playroomHigh);
            AlongX("Games N", u.games.xMin, u.games.xMax, u.games.yMax - t1, 0f, u.tall, u.arch, u.archHigh); AlongX("Games S", u.games.xMin, u.games.xMax, u.games.yMin, 0f, u.tall, none, 0f); AlongZ("Games W", u.games.yMin, u.games.yMax, u.games.xMin, 0f, u.tall, none, 0f); AlongZ("Games E", u.games.yMin, u.games.yMax, u.games.xMax - t1, 0f, u.tall, u.wideArch, u.wideHigh);
            // the turn: south and east over the old well's lid, up to the hall's own ceiling; under the gallery the upper flight's north side
            AlongX("Stairs S", u.bridge.xMax, east, u.stairsSouth - t1, -8f, u.tall, none, 0f); AlongX("Stairs S low", u.openFrom, u.landing.xMin, u.stairsSouth - t1, tile.min.y, 0f, none, 0f); AlongZ("Stairs W", u.stairsSouth, u.stairsNorth, u.openFrom - t1, tile.min.y, -1f, none, 0f);
            AlongZ("Stairs E", u.stairsSouth, u.stairsNorth, east, -8f, u.tall, none, 0f); AlongZ("Landing E", u.stairsNorth, u.landing.yMax, east, bot, u.tall, none, 0f); AlongZ("Gallery E", u.landing.yMax, u.hall.yMax, east, bot, u.tall, none, 0f);
            AlongX("Landing N", bay, east, u.landing.yMax, bot, 0f, none, 0f); AlongZ("Landing W", under_, u.landing.yMax, bay, bot, 0f, none, 0f);   // the second under the floor's edge at the top step
            // under the floor: the stairwell's north side, the shaft's west side, the flight's south side; on each a cap and an open railing
            const float Cap = 0.3f; Solid(shell, "Between the flights", u.openFrom - 1f, shaft, tile.min.y, 0f, u.stairsNorth, u.hall.yMin, paint); Solid(shell, "Shaft", shaft, u.landing.xMin + 0.1f, bot, 0f, u.stairsNorth, u.flight.x, paint); Solid(shell, "Beside the flight", bay, shaft, bot, 0f, under_, u.flight.x, paint);
            Solid(shell, "Flight edge", west - Cap, u.landing.xMin + 0.1f + Cap, -1.6f, 0.1f, under_ - Cap, u.flight.x + Cap, trim); Solid(shell, "Shaft edge", shaft - Cap, u.landing.xMin + 0.1f + Cap, -1.6f, 0.1f, u.stairsNorth, under_ - Cap, trim);
            var rails = new Carpentry(Child(root, "Railings"), "Upstairs"); float along = under_ + 1f, corner = shaft + 1f, half = u.stairsNorth - u.wellWall;
            rails.Rail(new Vector3(west + 1.4f, 0f, along), new Vector3(corner, 0f, along)); rails.Rail(new Vector3(corner, 0f, along), new Vector3(corner, 0f, half), false, true);
            // a picture rail and a cornice: a wall 120 high wants something on it
            void Cornice(Vector3 a, Vector3 c, Vector3 way) { rails.Beam(trim, a + way * 0.9f + Vector3.up * (u.tall - 2f), c + way * 0.9f + Vector3.up * (u.tall - 2f), 1.8f, 4f); }
            Cornice(new Vector3(u.hall.xMin + t1, 0f, u.hall.yMax - t1), new Vector3(east, 0f, u.hall.yMax - t1), Vector3.back); Cornice(new Vector3(east, 0f, u.stairsSouth), new Vector3(east, 0f, u.hall.yMax - t1), Vector3.left); Cornice(new Vector3(u.bridge.xMin, 0f, u.stairsSouth), new Vector3(east, 0f, u.stairsSouth), Vector3.forward); Cornice(new Vector3(u.hall.xMin + t1, 0f, u.hall.yMin), new Vector3(u.bridge.xMin, 0f, u.hall.yMin), Vector3.forward);
            // ---- ceilings
            void Top(string name, Rect r, float y) => Carpentry.Slab(tops, name, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y + 1f, r.yMax), tileMat);
            foreach (Rect r in new[] { Rect.MinMaxRect(u.hall.xMin, u.hall.yMin, east + t1, u.hall.yMax), Rect.MinMaxRect(u.bridge.xMin - t1, u.stairsSouth - t1, east + t1, u.hall.yMin), u.games, doorstep }) Top("Ceiling", r, u.tall);

            // ---- outside: brick and slate as the house shell's, no colliders (the walls inside are solid)
            var shellSettings = AssetDatabase.LoadAssetAtPath<HouseShellSettings>("Assets/_Game/Data/House/HouseShellSettings.asset"); if (shellSettings == null) { l.Fail("no house shell settings"); return; }
            var brick = new List<Vector3[]>(); var slate = new List<Vector3[]>(); const float Out = 0.15f;
            void Face(Vector3 a, Vector3 b, float y0, float y1, Vector3 way) { a += way * Out; b += way * Out; if (Vector3.Dot(Vector3.Cross(Vector3.up, b - a), way) < 0f) (a, b) = (b, a); brick.Add(new[] { new Vector3(a.x, y0, a.z), new Vector3(a.x, y1, a.z), new Vector3(b.x, y1, b.z), new Vector3(b.x, y0, b.z) }); }
            float side = PlayroomSide(u);   // D-0560: not the door's own wall piece, which starts 65 further in
            Vector3 V(float x, float z) => new Vector3(x, 0f, z); float eave = u.tall + 1.2f, foot = roof.max.y, n = u.landing.yMax + t1, e = east + t1;
            float hang = stairsTop - 3f, edge = roof.min.y; Face(V(bw.max.x, u.hall.yMax), V(bay, u.hall.yMax), edge, eave, Vector3.forward); Face(V(bay, u.hall.yMax), V(e, u.hall.yMax), hang, eave, Vector3.forward); Face(V(bw.max.x, roof.max.z), V(bw.max.x, u.hall.yMax), edge, eave, Vector3.left);
            Face(V(e, pw.max.z), V(e, u.hall.yMax), -8f, eave, Vector3.right); Face(V(bw.max.x, u.games.yMin), V(side, u.games.yMin), -28f, eave, Vector3.back);
            // the stairs where they hang under the veranda's ceiling and out past it
            Face(V(e, u.hall.yMin), V(e, n), hang, -8f, Vector3.right); Face(V(bay, under_), V(bay, n), hang, edge, Vector3.left); Face(V(bay, under_), V(shaft, under_), hang, ground.max.y, Vector3.back); Face(V(shaft, u.hall.yMin), V(shaft, under_), hang, ground.max.y, Vector3.left);
            void Slate(float x0, float x1, float z0, float z1, float y) => slate.Add(new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) });
            Slate(bw.max.x, side, u.games.yMin, u.hall.yMin, eave); Slate(bw.max.x, e, u.hall.yMin, u.hall.yMax, eave); Slate(side, e, pw.max.z, u.hall.yMin, eave); Slate(e, 487f, pw.max.z, u.landing.yMin, foot + 0.1f);
            outside.gameObject.AddComponent<MapPiece>().Show = MapPiece.Showing.Hide;   // D-0554: on the map it lay over the games room as a brown box
            Skin(outside, "Brick", brick, shellSettings.skirt, shellSettings.textureTile, true); Skin(outside, "Slate", slate, shellSettings.roof, shellSettings.textureTile, false);

            // ---- the two doors
            CutWall(root, bedWall, u.bedroomDoor, u.bedroomHigh, false); CutWall(root, playWall, u.playroomDoor, u.playroomHigh, true);
            Door(l, root, "Bedroom Door", "bedroom", new Vector3((bw.min.x + u.hall.xMin + t1) / 2f, 0f, (u.bedroomDoor.x + u.bedroomDoor.y) / 2f), Vector3.right, u.bedroomDoor.y - u.bedroomDoor.x, u.bedroomHigh, u.hall.xMin + t1 - bw.min.x, true);
            Door(l, root, "Playroom Door", "playroom", new Vector3((u.playroomDoor.x + u.playroomDoor.y) / 2f, 0f, (pw.min.z + u.bridge.yMin) / 2f), Vector3.forward, u.playroomDoor.y - u.playroomDoor.x, u.playroomHigh, u.bridge.yMin - pw.min.z, false);
            WideArch(l, root, u, paint, trim);
            Transform sign = Objectives.Resolve(l.Scene, u.deskSign); if (sign != null) { Bounds b = B(sign.gameObject); if (b.max.x > u.playroomDoor.x - 2f) { sign.position += Vector3.right * (u.deskSignX - b.center.x); l.Say("the desk's sign moved off the new door, to x " + u.deskSignX); } }
            Transform onWall = Objectives.Resolve(l.Scene, u.poster); if (onWall != null) onWall.position += Vector3.right * (u.posterX - B(onWall.gameObject).center.x); FanOffDoor(l, u);

            // ---- dressing: trim, windows over the veranda, a few pieces against the walls (the floor is for games)
            void Foot(string name, float x0, float x1, float z0, float z1) => Solid(dress, name, x0, x1, 0f, 6f, z0, z1, trim);
            Foot("Trim", u.hall.xMin + t1, west, u.hall.yMax - t1 - 0.7f, u.hall.yMax - t1); Foot("Trim", east - 0.7f, east, u.landing.yMax + 2f, u.hall.yMax - t1 - 0.7f); Foot("Trim", u.hall.xMin + t1, u.arch.x, u.hall.yMin, u.hall.yMin + 0.7f); Foot("Trim", u.arch.y, u.bridge.xMin, u.hall.yMin, u.hall.yMin + 0.7f);
            Foot("Trim", u.games.xMin + t1, u.games.xMax - t1, u.games.yMin + t1, u.games.yMin + t1 + 0.7f); Foot("Trim", u.games.xMin + t1, u.games.xMin + t1 + 0.7f, u.games.yMin + t1, u.games.yMax - t1); Foot("Trim", u.games.xMax - t1 - 0.7f, u.games.xMax - t1, u.games.yMin + t1, u.wideArch.x); Foot("Trim", u.games.xMax - t1 - 0.7f, u.games.xMax - t1, u.wideArch.y, u.games.yMax - t1);
            // the windows: along the hall and the gallery, and one at the stairs' turn that looks east
            foreach (var (x, y) in new[] { (170f, 32f), (240f, 32f), (306f, 32f), (370f, 12f), (428f, -14f) }) { Pane(dress, new Vector3(x, y, u.hall.yMax - t1), Vector3.forward, 58f, 0.4f); Pane(dress, new Vector3(x, y, u.hall.yMax + Out), Vector3.back, 58f, 0.22f); }   // down with the stairs
            foreach (var (z, y) in new[] { (88f, 32f), (142f, -14f) }) { Pane(dress, new Vector3(east, y, z), Vector3.right, 58f, 0.4f); Pane(dress, new Vector3(east + t1 + Out, y, z), Vector3.left, 58f, 0.22f); }
            GameObject plant = Furniture(dress, "Plants_15", new Vector3(384f, 0f, 98f), 0f, 52f); if (plant != null) { Flush(plant, Vector3.right, shaft - 1.6f); Flush(plant, Vector3.forward, under_ - 1.6f); }   // in the corner of the two railings
            void Against(GameObject g, Vector3 way, float at) { if (g != null) Flush(g, way, at); }
            float gw = u.games.xMin + t1, ge = u.games.xMax - t1, gs = u.games.yMin + t1;
            GameObject couch = Furniture(dress, "Couch_08", new Vector3(208f, 0f, gs + 14f), 0f); Against(couch, Vector3.back, gs + 0.5f); Against(couch, Vector3.left, gw + 1.2f);   // clear of the wide arch (D-0567) HallRug(dress, u); GamesShelf(dress, u);
            int p0 = 0; foreach ((string poster, Vector3 at, Vector3 way) in new[] { ("Poster_11", new Vector3(gw, 60f, -70f), Vector3.right), ("Poster_14", new Vector3(gw, 60f, 10f), Vector3.right), ("Poster_08", new Vector3(ge, 62f, -23f), Vector3.left), ("Painting_01", new Vector3(208f, 62f, gs), Vector3.forward), ("Painting_02", new Vector3(332f, 58f, u.bridge.yMin), Vector3.forward) })
            { GameObject g = Spawn(poster, "Picture " + ++p0, dress, at, Quaternion.LookRotation(way).eulerAngles, 1f); Bounds b = B(g); g.transform.position += Vector3.up * (at.y - b.center.y); Flush(g, -way, Vector3.Dot(at, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))) + Vector3.Dot(way, Vector3.one) * 0.1f); }
            Transform lights = Child(root, "Lights"); var warm = new Color(1f, 0.88f, 0.72f);
            PointLight("Hall W", lights, new Vector3(192f, u.tall - 20f, 112f), 210f, 1500f, warm); PointLight("Hall E", lights, new Vector3(334f, u.tall - 20f, 78f), 210f, 1500f, warm); PointLight("Gallery", lights, new Vector3(424f, u.tall - 24f, 108f), 210f, 1500f, warm); PointLight("Games N", lights, new Vector3(208f, u.tall - 18f, 12f), 220f, 1700f, warm, true); PointLight("Games S", lights, new Vector3(208f, u.tall - 18f, -74f), 220f, 1700f, warm);
            foreach (Light lamp in lights.GetComponentsInChildren<Light>()) { var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere); globe.name = "Globe"; Object.DestroyImmediate(globe.GetComponent<Collider>()); globe.transform.SetParent(lights, false); globe.transform.position = lamp.transform.position + Vector3.up * 5f; globe.transform.localScale = Vector3.one * 11f; var look = globe.GetComponent<Renderer>(); look.sharedMaterial = DownMats.LampGlow; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Vector3 at = globe.transform.position; rails.Box(trim, new Vector3(at.x - 0.4f, at.y + 5f, at.z - 0.4f), new Vector3(at.x + 0.4f, u.tall, at.z + 0.4f)); rails.Box(trim, new Vector3(at.x - 4f, u.tall - 1.4f, at.z - 4f), new Vector3(at.x + 4f, u.tall, at.z + 4f)); }
            PointLight("Landing", lights, new Vector3(436f, 18f, 60f), 130f, 560f, warm);
            rails.Lay();
            foreach (string line in Log.ToString().Split('\n').Where(s => s.Contains("MISSING"))) l.Fail(line.Trim());
        }

        /// <summary>D-0560: where the upstairs' brick and roof meet the playroom: in the middle of its west wall.</summary>
        internal static float PlayroomSide(UpstairsLayout u) => u.bridge.xMin - 2.5f;

        /// <summary>An opening through a wall that runs south to north and is made of several of the pack's pieces, all with one name: cut are those
        /// it goes through; the others are left as they are (one that another opening has replaced stays off).</summary>
        private static void CutWalls(Transform root, Transform room, string name, Vector2 gap, float high)
        {
            foreach (Transform w in room.Cast<Transform>().Where(t => t.name == name).ToList())
            {
                bool was = w.gameObject.activeSelf; w.gameObject.SetActive(true); Physics.SyncTransforms(); Bounds b = B(w.gameObject);
                if (b.max.z > gap.x && b.min.z < gap.y) CutWall(root, w.gameObject, gap, high, false); else w.gameObject.SetActive(was);
            }
        }

        internal const float PlayroomWall = 285f;   // the inside of the playroom's west wall

        /// <summary>D-0567: the wide way from the games room into the playroom, where the playroom's bookshelf stood; that stands
        /// along the south wall now, turned, with all that is on it.</summary>
        private static void WideArch(MiniGameLanding l, Transform root, UpstairsLayout u, Material paint, Material trim)
        {
            Transform room = Objectives.Resolve(l.Scene, u.playroomWalls), shelf = room != null ? room.Find(u.shelf) : null; if (shelf == null) { l.Fail("no playroom shelf"); return; }
            Bounds at = B(shelf.gameObject);
            if (at.center.x < PlayroomWall + 40f && at.center.z > -140f)
            {
                Bounds near = at; near.Expand(new Vector3(6f, 24f, 6f)); Vector3 pivot = new Vector3(at.center.x, 0f, at.center.z); var with = l.Scene.GetRootGameObjects().Concat(room.Cast<Transform>().Select(t => t.gameObject)).Where(g => g != room.gameObject && g.GetComponentInChildren<Renderer>() != null).Where(g => { Bounds b = B(g); return near.Contains(b.min) && near.Contains(b.max); }).Select(g => g.transform).Append(shelf).Distinct().ToList();
                foreach (Transform t in with) { t.RotateAround(pivot, Vector3.up, -90f); } Bounds now = B(shelf.gameObject); Vector3 by = new Vector3(u.shelfX - now.center.x, 0f, -302.2f - now.min.z); foreach (Transform t in with) { t.position += by; EditorUtility.SetDirty(t); }
                l.Say($"the playroom's bookshelf along its south wall, with {with.Count - 1} things on it: {string.Join(", ", with.Where(t => t != shelf).Select(t => t.name))}");
            }
            CutWalls(root, room, u.playroomWest, u.wideArch, u.wideHigh);
            // the passage through both walls: its sides, its top, a frame on the playroom's side
            Transform on = Child(root, "Wide arch"); float a = u.games.xMax - WallThick, b2 = PlayroomWall, z0 = u.wideArch.x, z1 = u.wideArch.y, y = u.wideHigh;
            void Solid(string name, float x0, float x1, float y0, float y1, float za, float zb, Material m) => Cube(name, on, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (za + zb) / 2f), new Vector3(x1 - x0, y1 - y0, zb - za), m);
            Solid("Jamb", a, b2, 0f, y, z0 - 0.5f, z0 + 0.5f, paint); Solid("Jamb", a, b2, 0f, y, z1 - 0.5f, z1 + 0.5f, paint); Solid("Head", a, b2, y - 0.5f, y + 0.5f, z0, z1, paint);
            foreach (float side in new[] { a - 0.8f, b2 }) { Solid("Frame", side, side + 0.8f, 0f, y + 4f, z0 - 4f, z0 + 0.5f, trim); Solid("Frame", side, side + 0.8f, 0f, y + 4f, z1 - 0.5f, z1 + 4f, trim); Solid("Frame", side, side + 0.8f, y - 0.5f, y + 4f, z0 + 0.5f, z1 - 0.5f, trim); }
        }

        /// <summary>One of the pack's windows on a wall's face, <paramref name="way"/> pointing into the wall, with daylight behind its panes. It is
        /// made for a wall 5 thick and stands 13 out of a thin one: <paramref name="deep"/> is the share of that kept.</summary>
        internal static GameObject Pane(Transform on, Vector3 foot, Vector3 way, float high, float deep)
        {
            GameObject w = Spawn("Window_01", "Window", on, foot, Quaternion.LookRotation(-way).eulerAngles, 1f); w.transform.localScale = Vector3.Scale(w.transform.localScale * (high / B(w).size.y), new Vector3(1f, 1f, deep)); Flush(w, way, Vector3.Dot(foot, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))) + 0.4f * (way.x + way.z)); w.transform.position += Vector3.up * (foot.y - B(w).min.y);
            Bounds g = B(w); bool alongX = way.z != 0f; Vector3 at = g.center; if (alongX) at.z = foot.z - way.z * 0.1f; else at.x = foot.x - way.x * 0.1f;
            Quad("Daylight", w.transform, at, Quaternion.LookRotation(way).eulerAngles, Vector3.one, DownMats.Daylight); Transform q = w.transform.Find("Daylight"); Vector3 ls = w.transform.lossyScale; q.localScale = new Vector3((alongX ? g.size.x : g.size.z) * 0.7f / ls.x, g.size.y * 0.72f / ls.y, 1f); q.gameObject.AddComponent<MapPiece>().Show = MapPiece.Showing.Hide; return w;
        }

        /// <summary>A pack wall with a doorway cut: the wall itself switched off, in its place what is left of it on either side and over
        /// the door. D-0567: its own mesh clipped, so the wallpaper runs on over an opening (they were copies of the whole wall squeezed
        /// into the gap, clouds and all).</summary>
        private static void CutWall(Transform root, GameObject wall, Vector2 gap, float high, bool alongX, float sill = float.MinValue)
        {
            Bounds b = B(wall); Transform on = Child(root, "Cut " + wall.name); int k = alongX ? 0 : 2, n = 0; float from = b.min[k], to = b.max[k];
            void Copy(float a, float z, float y0, float y1)
            {
                if (z - a < 0.5f || y1 - y0 < 0.5f) return; Vector3 lo = b.min - Vector3.one, hi = b.max + Vector3.one; if (a > from + 0.01f) lo[k] = a; if (z < to - 0.01f) hi[k] = z; if (y0 > b.min.y + 0.01f) lo.y = y0; if (y1 < b.max.y - 0.01f) hi.y = y1; var keep = new Bounds(); keep.SetMinMax(lo, hi);
                foreach (MeshFilter f in wall.GetComponentsInChildren<MeshFilter>())
                {
                    if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer look)) continue; UnityEngine.Mesh made = Clipped(f.sharedMesh, f.transform.localToWorldMatrix, keep, b, $"{wall.name}_{Mathf.RoundToInt(b.center.x)}_{Mathf.RoundToInt(b.center.y)}_{Mathf.RoundToInt(b.center.z)}_{++n}"); if (made == null) continue;
                    var g = new GameObject(wall.name + " part") { isStatic = wall.isStatic, layer = wall.layer }; g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = made; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = look.sharedMaterials; r.shadowCastingMode = look.shadowCastingMode; g.AddComponent<MeshCollider>().sharedMesh = made;
                }
            }
            Copy(from, gap.x, b.min.y, b.max.y); Copy(gap.y, to, b.min.y, b.max.y); if (high < b.max.y) Copy(Mathf.Max(from, gap.x), Mathf.Min(to, gap.y), high, b.max.y); if (sill > b.min.y) Copy(Mathf.Max(from, gap.x), Mathf.Min(to, gap.y), b.min.y, sill); wall.SetActive(false);
        }

        /// <summary>What is left of a mesh inside a box of the world, its cut ends closed; kept as an asset under Data/House/Cuts.</summary>
        private static UnityEngine.Mesh Clipped(UnityEngine.Mesh mesh, Matrix4x4 world, Bounds keep, Bounds whole, string name)
        {
            Vector3[] v = mesh.vertices, nor = mesh.normals; Vector2[] uv = mesh.uv; var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var tris = new List<int>[mesh.subMeshCount]; Matrix4x4 turn = world.inverse.transpose; bool mirrored = world.determinant < 0f;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                tris[sub] = new List<int>(); int[] t = mesh.GetTriangles(sub);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    var poly = new List<(Vector3 p, Vector3 n, Vector2 u)>(); foreach (int j in new[] { t[i], t[i + 1], t[i + 2] }) poly.Add((world.MultiplyPoint3x4(v[j]), nor.Length > j ? turn.MultiplyVector(nor[j]).normalized : Vector3.up, uv.Length > j ? uv[j] : Vector2.zero));
                    for (int axis = 0; axis < 3 && poly.Count > 2; axis++) foreach (float side in new[] { 1f, -1f })
                    {
                        float at = side > 0f ? keep.min[axis] : -keep.max[axis]; var next = new List<(Vector3 p, Vector3 n, Vector2 u)>();
                        for (int c = 0; c < poly.Count; c++) { var one = poly[c]; var two = poly[(c + 1) % poly.Count]; float d0 = one.p[axis] * side - at, d1 = two.p[axis] * side - at; if (d0 >= 0f) next.Add(one); if (d0 >= 0f != d1 >= 0f) { float k = d0 / (d0 - d1); next.Add((Vector3.Lerp(one.p, two.p, k), Vector3.Slerp(one.n, two.n, k), Vector2.Lerp(one.u, two.u, k))); } } poly = next;
                    }
                    if (poly.Count < 3) continue; int first = V.Count; foreach (var c in poly) { V.Add(c.p); N.Add(c.n); U.Add(c.u); } for (int c = 1; c + 1 < poly.Count; c++) tris[sub].AddRange(mirrored ? new[] { first, first + c + 1, first + c } : new[] { first, first + c, first + c + 1 });
                }
            }
            if (V.Count == 0) return null;
            Vector2 plain = U[0]; for (int axis = 0; axis < 3; axis++) foreach (float side in new[] { 1f, -1f })
            {
                float at = side > 0f ? keep.max[axis] : keep.min[axis]; if (at <= whole.min[axis] + 0.01f || at >= whole.max[axis] - 0.01f) continue; int a = (axis + 1) % 3, c = (axis + 2) % 3; float a0 = Mathf.Max(keep.min[a], whole.min[a]), a1 = Mathf.Min(keep.max[a], whole.max[a]), c0 = Mathf.Max(keep.min[c], whole.min[c]), c1 = Mathf.Min(keep.max[c], whole.max[c]); if (a1 - a0 < 0.02f || c1 - c0 < 0.02f) continue;
                int first = V.Count; foreach (var (x, y) in new[] { (a0, c0), (a1, c0), (a1, c1), (a0, c1) }) { Vector3 p = Vector3.zero; p[axis] = at; p[a] = x; p[c] = y; Vector3 n = Vector3.zero; n[axis] = side; V.Add(p); N.Add(n); U.Add(plain); } tris[0].AddRange(side > 0f ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 } : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/House/Cuts")) AssetDatabase.CreateFolder("Assets/_Game/Data/House", "Cuts"); string path = "Assets/_Game/Data/House/Cuts/" + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path); bool made = m == null; if (made) m = new UnityEngine.Mesh { name = name }; else m.Clear();
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = tris.Length; for (int sub = 0; sub < tris.Length; sub++) m.SetTriangles(tris[sub], sub); m.RecalculateTangents(); m.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
        }

        /// <summary>A door of the house in an opening; <paramref name="way"/> points from the room into the hall. How it hangs: Hang.</summary>
        private static void Door(MiniGameLanding l, Transform root, string name, string id, Vector3 foot, Vector3 way, float wide, float high, float deep, bool onlyFromHall)
        {
            Transform on = l.Child(name, root, foot, Quaternion.LookRotation(way));
            var box = on.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 25f; box.size = new Vector3(wide, 50f, deep + DoorReach);
            var door = on.gameObject.AddComponent<HouseDoor>(); Transform side = onlyFromHall ? l.Child("From here", on, foot, Quaternion.LookRotation(way)) : null;
            l.Set(door, ("id", id), ("onlyFrom", side)); Hang(l, door, wide, high, deep); l.Cue(door, "sound", "Assets/Procedural Worlds/Packages - Install/Book of The Dead/Audio/FX/FX_woodscreak/woodscreak_a2.wav");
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
