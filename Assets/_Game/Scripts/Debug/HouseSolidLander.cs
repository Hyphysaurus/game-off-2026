#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0565, his "explore other collision layout issues, especially in the house and upper floor" (22 Dec): the edge of the
    /// stairwell beside the playroom's door, the landing's walls, what stood in something else (the garage's tyre and box, the games
    /// room's shelf, the hall's rug), the raceway's sign, and two seats that something stood in front of (the puck table's, the tug of
    /// war's). Then the player's own controller walks the house, up and down the stairs and through every room, at life size, and a
    /// toy is let loose at the stairwell. Re-run safe.</summary>
    public static class HouseSolidLander
    {
        [MenuItem("Shift Jam/House/Nothing Stands in the Way (D-0565)")]
        public static void Land()
        {
            var l = new MiniGameLanding("HouseSolid"); if (!l.Open("House Solid (made and gone)")) return;
            GameObject Root(string start) => l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith(start));
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); Transform up = Root(CourseBuilder.UpstairsRoot)?.transform, garage = Root("House Garage")?.transform;
            if (!l.Check(u != null && up != null && garage != null, "the upstairs and the garage stand")) { l.Finish(); return; }
            Transform shell = up.Find("Shell"), dress = up.Find("Dressing");

            // ---- upstairs
            CourseBuilder.Doorstep(up.Find("Floors"), u); CourseBuilder.WellEdge(shell, u); CourseBuilder.HallRug(dress, u); GameObject shelf = CourseBuilder.GamesShelf(dress, u);
            int rings = 0; float north = u.landing.yMax + 1f, east = u.landing.xMax + 1f;
            foreach (Transform t in shell.Cast<Transform>().Where(t => t.name == "Veranda roof" || t.name == "Veranda ceiling").ToList())
            {
                Bounds b = t.GetComponent<Renderer>().bounds; Vector3 lo = b.min, hi = b.max; if (hi.x <= u.landing.xMax && lo.z < u.landing.yMax - 1f) continue;   // the whole piece west of the opening
                if (Mathf.Abs(lo.z - u.landing.yMax) < 0.01f) lo.z = north; else if (Mathf.Abs(lo.x - u.landing.xMax) < 0.01f) { lo.x = east; if (Mathf.Abs(hi.z - u.landing.yMax) < 0.01f) hi.z = north; } else continue;
                t.position = (lo + hi) * 0.5f; t.localScale = hi - lo; rings++;
            }
            l.Say($"{rings} pieces of the veranda's roof and ceiling drawn back to the outside of the landing's walls");
            Transform landing = up.Find("Floors")?.Find("Landing"), turn = l.Find("Step_" + u.turnStep); if (l.Check(turn != null, "the step one turns off at")) CourseBuilder.LandingEdge(up.Find("Floors"), u, turn.GetComponent<Renderer>().bounds.min.x);
            if (l.Check(landing != null, "the stairs' landing")) foreach (Transform cut in up.Cast<Transform>().Where(t => t.name.StartsWith("Cut Wall_North")).SelectMany(t => t.Cast<Transform>()).ToList())
                if (cut.TryGetComponent(out Renderer top) && Mathf.Abs(top.bounds.max.y - landing.GetComponent<Renderer>().bounds.max.y) < 0.05f) { cut.position += Vector3.down * 0.4f; l.Say("the house's north wall ends under the landing's boards, not level with them"); }
            CourseBuilder.GarageTidy(garage.Find("Dressing"), -160f);

            // ---- the raceway's sign is a board one could walk through
            Transform sign = l.All.FirstOrDefault(t => t != null && t.name == "Sign board" && t.parent != null && t.parent.name == "Raceway Instructions");
            if (l.Check(sign != null, "the raceway's sign") && !sign.TryGetComponent(out BoxCollider _)) sign.gameObject.AddComponent<BoxCollider>();

            // ---- the standing fans' blades spun as solid as a wall, 14 out from the middle: the playroom's desk fan shut the way in from
            // the hall for a life-size body, and a toy off a trampoline struck them on its way up to the wind. The fans' feet and heads stay solid.
            int blades = 0; foreach (Transform blade in l.All.Where(t => t != null && t.name == "Fan_Cap_01_Propeller" && !t.GetComponentsInParent<Transform>(true).Any(p => p.name == "BrokenFan"))) if (blade.TryGetComponent(out MeshCollider solid)) { solid.enabled = false; blades++; }
            l.Check(blades == 3, $"the three standing fans' blades are seen, not felt ({blades})");

            // ---- seats with something in front of them
            GameObject puck = Root("Puck Table (D-"); if (l.Check(puck != null, "the puck table") && !GameHomes.Has(puck.name, out _)) puck.transform.rotation = Quaternion.Euler(0f, HockeyLander.Turn, 0f); Physics.SyncTransforms();   // its seat looked past a leg of the blanket fort's chair
            foreach (string game in new[] { "Puck Table", "Tug Of War", "Bell Duel", "Ring Toss" })
            {
                GameObject g = Root(game + " (D-"); Transform seat = g != null ? MiniGameLanding.Seat(g.transform) : null; if (!l.Check(seat != null, game + "'s seat")) continue;
                Bounds all = MiniGameLanding.Box(g.transform); var hidden = new HashSet<string>(); int rays = 0, cut = 0;
                for (int x = -4; x <= 4; x++) for (int y = -1; y <= 1; y++) for (int z = -4; z <= 4; z++) { rays++; Vector3 to = all.center + Vector3.Scale(all.extents, new Vector3(x / 4.2f, y / 1.5f, z / 4.2f)); if (Physics.Linecast(seat.position, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(g.transform) && !(hit.collider is TerrainCollider)) { cut++; hidden.Add(hit.collider.name); } }
                l.Check(cut * 50 <= rays, $"{game} is seen from its seat ({cut} of {rays} lines cut{(hidden.Count > 0 ? ": " + string.Join(", ", hidden.Take(4)) : "")})");
            }

            // ---- nothing in something else
            Bounds Of(Transform t) => MiniGameLanding.Box(t); Transform garageDress = garage.Find("Dressing"), tyre = garageDress.Find("Tire"); GameObject skip = Root("Skip Bar (D-");
            if (skip != null) l.Check(!Of(tyre).Intersects(MiniGameLanding.Box(skip.transform)), "the tyre is off the skip bar's mat");
            foreach (Transform box in garageDress.Cast<Transform>().Where(t => t.name == "Box")) { Bounds b = Of(box); b.Expand(-1f); l.Check(b.min.x > -128f && b.max.x < 24f && b.min.z > -128f && b.max.z < 128f, $"a box at {b.center:F0} is inside the garage"); }
            if (shelf != null) { Bounds b = Of(shelf.transform); l.Check(b.max.x <= u.games.xMax - 1f && b.max.z <= u.games.yMax - 1f, $"the games room's shelf stands clear of both walls ({b.max.x:F1}, {b.max.z:F1})"); l.Check(dress.Cast<Transform>().Count(t => t.name.StartsWith("On the shelf")) >= 9, "things on it"); }
            Transform rug = dress.Find("Carpet_001"); GameObject board = Root("Reversi (D-"); if (l.Check(rug != null && board != null, "the rug and the board on it")) { Bounds r = Of(rug), b = MiniGameLanding.Box(board.transform); l.Check(b.min.x > r.min.x && b.max.x < r.max.x && b.min.z > r.min.z && b.max.z < r.max.z, $"the board lies whole on the rug (rug {r.min:F0} to {r.max:F0})"); l.Check(r.max.z < u.hall.yMax - 1f && r.min.z > u.hall.yMin, "the rug is inside the hall"); }

            // ---- walked
            var w = new HouseWalker(l); w.Doors(false);
            try
            {
                float lane = u.stairsNorth - 13f, landX = (u.landing.xMin + u.landing.xMax) * 0.5f + 2f, landZ = u.FlightZ, turn_ = 88f, top = u.hall.xMax - 30f, door = (u.playroomDoor.x + u.playroomDoor.y) * 0.5f, archX = (u.arch.x + u.arch.y) * 0.5f, bed = (u.bedroomDoor.x + u.bedroomDoor.y) * 0.5f;
                Vector2 V(float x, float z) => new Vector2(x, z);
                w.Life("up the stairs to the hall, without a jump", new Vector3(240f, -160f, lane), V(300f, lane), V(landX, lane), V(landX, landZ), V(top, landZ), V(200f, 92f));
                w.Life("down them again", new Vector3(200f, 0f, 92f), V(top, 108f), V(top, landZ), V(landX, landZ), V(landX, lane), V(300f, lane), V(240f, lane));
                float wall = u.stairsNorth - 10.6f, track = u.stairsNorth - 13.7f;   // as far to either side as its width lets it: the wall, the toy's track up the stairs
                w.Life("up with its shoulder on the wall", new Vector3(240f, -160f, lane), V(300f, wall), V(landX + 8f, wall), V(landX + 8f, turn_)); w.Life("up along the toy's track", new Vector3(240f, -160f, lane), V(300f, track), V(landX + 8f, track), V(landX + 8f, turn_));
                w.Life("down with its shoulder on the wall", new Vector3(landX + 8f, landing.position.y + 1f, turn_), V(landX + 8f, wall), V(240f, wall)); w.Life("down along the toy's track", new Vector3(landX + 8f, landing.position.y + 1f, turn_), V(landX + 8f, track), V(240f, track));
                w.Life("the hall to the playroom", new Vector3(200f, 0f, 92f), V(330f, 84f), V(door - 16f, 62f), V(door - 13f, 46f), V(door, 26f), V(door, 12f), V(430f, 0f), V(430f, -30f)); l.Check(w.High < 4f, $"with its feet on the floor ({w.High:F1})");
                w.Life("and back", new Vector3(430f, 0f, -30f), V(door, 26f), V(door - 13f, 46f), V(door - 16f, 62f), V(330f, 84f), V(200f, 92f)); l.Check(w.High < 4f, $"with its feet on the floor ({w.High:F1})");
                w.Life("the hall to the bedroom", new Vector3(200f, 0f, 92f), V(150f, bed), V(100f, bed)); w.Life("the hall to the games room, over its boards", new Vector3(archX, 0f, 76f), V(archX, 40f), V(archX, 0f), V(227f, -30f), V(227f, -60f), V(227f, -30f), V(archX, 0f), V(archX, 40f));
                w.Life("the living room to the garage and out to the drive", new Vector3(100f, -160f, -20f), V(40f, -20f), V(0f, -20f), V(-100f, 0f), V(-200f, 0f));
                // a toy at the stairwell: pushed at its edge from every side it can stand on, walking and jumping
                int fell = 0, tries = 0; for (float z = u.bridge.yMin + 3f; z < u.stairsNorth - 1f; z += 2f) foreach (bool jump in new[] { false, true }) { tries++; if (w.Falls(new Vector3(u.bridgeEnd - 3f, 0f, z), z > u.bridge.yMin + u.doorstep - 1f ? Vector3.right : new Vector3(1f, 0f, 0.2f), jump)) fell++; }
                for (float x = u.bridgeEnd + 1.5f; x < u.bridge.xMax - 1.5f; x += 2f) foreach (bool jump in new[] { false, true }) foreach (Vector3 way in new[] { Vector3.forward, new Vector3(1f, 0f, 0.6f) }) { tries++; if (w.Falls(new Vector3(x, 0f, u.bridge.yMin + 4f), way, jump)) fell++; }
                l.Check(fell == 0, $"a toy does not fall down the stairwell beside the playroom's door ({fell} of {tries} tries)");
            }
            finally { w.Doors(true); }
            l.Picture("solid-well", new Vector3(352f, 52f, 57f), new Vector3(408f, 0f, 36f), 60f); l.Picture("solid-well-toy", new Vector3(388f, 1.7f, 50f), new Vector3(404f, 1f, 30f), 70f); l.Picture("solid-shelf", new Vector3(200f, 45f, -10f), new Vector3(268f, 24f, 28f), 45f); l.Picture("solid-hall", new Vector3(240f, 66f, 70f), new Vector3(240f, 0f, 140f), 66f); l.Picture("solid-garage", new Vector3(-50f, -85f, 0f), new Vector3(5f, -150f, -98f), 60f); l.Picture("solid-box", new Vector3(-40f, -115f, 70f), new Vector3(12f, -135f, 108f), 55f);
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
