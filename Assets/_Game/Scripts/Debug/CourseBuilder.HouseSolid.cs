#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0565: parts of the house that the upstairs' builder and HouseSolidLander both make, so that either one run again
    /// leaves the same: the edge round the stairwell beside the playroom's door, the hall's rug, the games room's shelf.</summary>
    public static partial class CourseBuilder
    {
        /// <summary>The stairwell opens right beside the playroom's door, and nothing stood at its edge: a toy on its way through the
        /// door fell 70 down it. A half wall like the one along the steps where a life-size body has the width for it, and a board
        /// too high for a toy to walk or jump over, and low enough for life size to step on, along the doorstep.</summary>
        internal static void WellEdge(Transform shell, UpstairsLayout u)
        {
            foreach (Transform t in shell.Cast<Transform>().Where(t => t.name.StartsWith("Well edge")).ToList()) Object.DestroyImmediate(t.gameObject);
            DownMats.Load(); const float Foot = -2.4f, Board = 1f;
            void Slab(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Cube("Well edge " + name, shell, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
            float west = u.bridgeEnd, east = u.bridge.xMax, north = u.stairsNorth, south = u.bridge.yMin + u.doorstep, half = north - u.wellWall;
            Slab("foot of the railing", west, west + Board, Foot, 0.1f, half, north, DownMats.Trim);   // D-0567: an open railing stands on it (it was a half wall); the upstairs' builder makes that
            const float Out = 0.6f;   // the doorstep's own edge sticks out so far; the board no farther
            Slab("board west", west, west + Board, Foot, u.wellBoard, south + Out, half, DownMats.Trim); Slab("board south", west, east, Foot, u.wellBoard, south + Out - Board, south + Out, DownMats.Trim); Slab("board east", east - Board, east, Foot, u.wellBoard, u.bridge.yMin, south + Out - Board, DownMats.Trim);
            // the old stairs' top step ended 3.5 before the well's wall: a slit beside the toy's track, 130 over the living room (D-0568)
            GameObject step = GameObject.Find("Environment/Zones/Downstairs/Dressing/Stairs/Step_21"), wall = GameObject.Find("Environment/Zones/Downstairs/StairwayRun (D-0265)/MouseHole/WellE_S");
            if (step == null || wall == null) { Log.AppendLine("MISSING the old stairs' top step or the well's wall"); return; }
            Bounds top = B(step), end = B(wall); Slab("sill at the top step", top.max.x, end.min.x + 0.2f, top.max.y - 1f, top.max.y, top.min.z, top.max.z, step.GetComponentInChildren<Renderer>().sharedMaterial);
        }

        /// <summary>The floor before the playroom's door, over the stairs, as deep as the layout says. (It hung a little farther out
        /// than the toy's track under it: a life-size body that came up along the track struck it with its head.)</summary>
        internal static void Doorstep(Transform floors, UpstairsLayout u)
        {
            float from = u.bridge.yMin, to = from + u.doorstep;
            foreach (Transform t in floors)
            {
                if (!t.TryGetComponent(out Renderer r)) continue; Bounds b = r.bounds; float z0, z1;
                if (t.name == "Under the doorstep" || (t.name == "Floor_01" && Mathf.Abs(b.min.x - u.bridgeEnd) < 0.1f && Mathf.Abs(b.max.x - u.bridge.xMax) < 0.1f && Mathf.Abs(b.min.z - from) < 0.1f)) { z0 = from; z1 = to; }
                else if (t.name == "Doorstep edge") { z0 = to; z1 = to + 0.6f; } else if (t.name == "Bridge edge") { z0 = to; z1 = u.stairsNorth; } else continue;
                Vector3 size = t.localScale; size.z *= (z1 - z0) / b.size.z; t.localScale = size; t.position += Vector3.forward * ((z0 + z1) / 2f - b.center.z);
            }
        }

        /// <summary>The landing at the stairs' turn reached 1 out of the wall over the two steps before it, higher than a step: it
        /// caught the shoulder of a life-size body that went up along the wall. Flush with the wall there; out to the stairs only
        /// from the step one turns off at (<paramref name="turn"/> = where that step begins).</summary>
        internal static void LandingEdge(Transform floors, UpstairsLayout u, float turn)
        {
            foreach (Transform t in floors.Cast<Transform>().Where(t => t.name == "Landing sill").ToList()) Object.DestroyImmediate(t.gameObject);
            Transform landing = floors.Find("Landing"); if (landing == null) { Log.AppendLine("MISSING the stairs' landing"); return; }
            Bounds b = landing.GetComponent<Renderer>().bounds; GameObject sill = Object.Instantiate(landing.gameObject, floors); sill.name = "Landing sill";
            void Lay(Transform t, float x0, float z0, float z1) { t.position = new Vector3((x0 + b.max.x) / 2f, b.center.y, (z0 + z1) / 2f); t.localScale = new Vector3(b.max.x - x0, b.size.y, z1 - z0); }
            Lay(landing, b.min.x, u.stairsNorth, b.max.z); Lay(sill.transform, turn, u.stairsNorth - 1f, u.stairsNorth);
        }

        /// <summary>The hall's rug, under the whole of the board game by the middle window: it lay half beside it.</summary>
        internal static GameObject HallRug(Transform dress, UpstairsLayout u)
        {
            Transform old = dress.Find("Carpet_001"); if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject rug = Furniture(dress, "Carpet_001", new Vector3(u.rug.x, 0.05f, u.rug.y), 0f); if (rug != null) Shrink(rug, Mathf.Min(1f, 46f / B(rug).size.x)); return rug;
        }

        /// <summary>The games room's shelf in its corner: it reached into the wall behind it, and it was empty.</summary>
        internal static GameObject GamesShelf(Transform dress, UpstairsLayout u)
        {
            foreach (Transform t in dress.Cast<Transform>().Where(t => t.name == "Shelf" || t.name.StartsWith("On the shelf")).ToList()) Object.DestroyImmediate(t.gameObject);
            GameHomes homes = GameHomes.Load(); if (homes != null && homes.pieces.Any(p => p.room == "Games Room" && p.name == "School desk")) return null;   // the old school desk has its corner now (D-0568)
            float wall = u.games.xMax - WallThick, end = u.games.yMax - WallThick; GameObject shelf = Spawn("Shelf_01", "Shelf", dress, new Vector3(wall - 10f, 0f, 30f), new Vector3(0f, -90f, 0f), 1f); RestOn(shelf, 0f); Flush(shelf, Vector3.right, wall - 0.8f); Flush(shelf, Vector3.forward, end - 0.6f);
            Physics.SyncTransforms(); Bounds b = B(shelf); List<float> boards = Boards(shelf); if (boards.Count < 3) { Log.AppendLine("MISSING boards on the games room's shelf: " + boards.Count); return shelf; }
            // from the top down: books and a globe, boxes of games, a stack of books and skittles
            float far = b.max.z, near = b.min.z, mid = b.center.x; int n = 0;
            float On(string prefab, float z, float y, float yaw, float scale = 1f) { GameObject g = Spawn(prefab, "On the shelf " + ++n, dress, new Vector3(mid, y, z), new Vector3(0f, yaw, 0f), scale); RestOn(g, y); foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (Rigidbody r in g.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(r); foreach (MonoBehaviour m in g.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m); Bounds k = B(g); g.transform.position += new Vector3(mid - k.center.x, 0f, z - k.center.z); return B(g).max.y; }
            void Stack(float z, float y, params (string book, float yaw)[] books) { foreach ((string book, float yaw) in books) y = On(book, z, y, yaw); }
            Stack(far - 14f, boards[0], ("Book_02", 84f), ("Book_07", 96f), ("Book_10", 88f)); On("Globe_01", near + 15f, boards[0], 30f, 0.8f);
            On("Cardboard_Box_01", far - 15f, boards[1], 6f, Fits("Cardboard_Box_01", b.size.x - 6f, boards[0] - boards[1] - 5f)); Stack(near + 14f, boards[1], ("Book_04", 92f), ("Book_08", 86f));
            Stack(far - 14f, boards[2], ("Book_11", 95f), ("Book_01", 85f)); foreach (float z in new[] { 10f, 16f, 22f }) On("Wooden_Skittle_01", near + z, boards[2], z * 7f, Fits("Wooden_Skittle_01", 5f, boards[1] - boards[2] - 5f));
            return shelf;
        }

        /// <summary>The scale at which a prefab is no wider and no higher than this.</summary>
        static float Fits(string prefab, float wide, float high)
        {
            GameObject g = Spawn(prefab, "Measured", null, Vector3.zero, Vector3.zero, 1f); Vector3 s = B(g).size; Object.DestroyImmediate(g);
            return Mathf.Min(1f, wide / Mathf.Max(0.01f, Mathf.Max(s.x, s.z)), high / Mathf.Max(0.01f, s.y));
        }

        /// <summary>The tops of a shelf's boards, the highest first.</summary>
        internal static List<float> Boards(GameObject shelf)
        {
            Bounds b = B(shelf); var tops = new List<float>(); Collider[] mine = shelf.GetComponentsInChildren<Collider>(); float from = b.max.y + 1f;
            for (int guard = 0; guard < 12; guard++)
            {
                float best = float.MinValue; foreach (Collider c in mine) if (c.Raycast(new Ray(new Vector3(b.center.x, from, b.center.z), Vector3.down), out RaycastHit hit, from - b.min.y)) best = Mathf.Max(best, hit.point.y);
                if (best == float.MinValue) break; if (tops.Count == 0 || tops[tops.Count - 1] - best > 5f) tops.Add(best); from = best - 4f;
            }
            return tops;
        }

        /// <summary>The garage's tyre and first box: the tyre lay on the skip bar's mat (it is kept under the workbench now) and the box
        /// was pushed halfway through the shelf's lowest board (it stands on it).</summary>
        internal static void GarageTidy(Transform dress, float floor)
        {
            void To(Transform t, Vector3 at) { Bounds b = B(t.gameObject); t.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z); Physics.SyncTransforms(); }
            Transform tyre = dress.Find("Tire"), bench = dress.Find("Workbench"), shelf = dress.Find("Shelf"); if (tyre == null || bench == null || shelf == null) { Log.AppendLine("MISSING the garage's tyre, workbench or shelf"); return; }
            Bounds under = B(bench.gameObject); To(tyre, new Vector3(under.center.x, floor, under.center.z));
            Bounds s = B(shelf.gameObject); if (s.max.z > 127.5f) shelf.position += Vector3.forward * (127.5f - s.max.z); Physics.SyncTransforms(); s = B(shelf.gameObject); List<float> boards = Boards(shelf.gameObject);
            Transform box = dress.Cast<Transform>().Where(t => t.name == "Box" && Mathf.Abs(B(t.gameObject).center.x - s.center.x) < 25f && B(t.gameObject).center.z > 90f).OrderByDescending(t => B(t.gameObject).center.x).FirstOrDefault();
            if (box == null || boards.Count < 2) { Log.AppendLine("MISSING the garage shelf's box or boards"); return; }
            box.rotation = Quaternion.Euler(0f, 90f, 0f); To(box, new Vector3(s.center.x, boards[boards.Count - 1], s.max.z - 18f));
        }
    }
}
#endif
