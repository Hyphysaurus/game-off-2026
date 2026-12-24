#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The garage (D-0555), in the empty space under the bedroom: a room of its own at the garden's level. Its big door to the west
    /// stands open to the lawn; the old front door in the downstairs' west wall leads into it and opens from the garage's side only (a short
    /// way back, never a way ahead). Everything is under the scene's root "House Garage"; what it replaces is switched off, not deleted.</summary>
    public static partial class CourseBuilder
    {
        internal const string GarageRoot = "House Garage";
        internal static readonly Rect GarageFloor = Rect.MinMaxRect(-128f, -128f, 24f, 128f);
        internal const float GarageY = -160f, GarageTop = -31f, GarageGateHalf = 52f, GarageGateTop = -70f;
        internal static readonly Vector2 GarageDoor = new Vector2(-48f, 8f);   // z, in the west wall of the downstairs

        internal static void BuildGarage(MiniGameLanding l)
        {
            Log.Clear(); DownMats.Load(); Transform root = l.Root; Rect f = GarageFloor; const float Y = GarageY, T = GarageTop, G = GarageGateHalf, High = 108f;
            Transform shell = Child(root, "Shell"), dress = Child(root, "Dressing"), lights = Child(root, "Lights");
            GameObject Solid(Transform on, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Cube(name, on, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
            Material wall = l.Paint("GarageWall", new Color(0.8f, 0.84f, 0.86f), 0.1f), low = l.Paint("GarageLow", new Color(0.32f, 0.47f, 0.58f), 0.2f), floor = l.Paint("GarageFloor", new Color(0.55f, 0.56f, 0.58f), 0.35f), line = l.Paint("GarageLine", new Color(0.97f, 0.78f, 0.22f), 0.2f), trim = DownMats.Trim, paint = DownMats.Paint;

            // ---- the way in from the downstairs: the wall behind the old front door cut
            Transform down = Objectives.Resolve(l.Scene, "Environment/Zones/Downstairs"); if (down == null) { l.Fail("no downstairs"); return; }
            Transform old = down.Find("Dressing/FrontDoor"); if (old == null) { l.Fail("no front door"); return; } old.gameObject.SetActive(false);
            foreach (string n in new[] { "Shell/Wall_West_4", "Shell/Wall_West_5" }) { Transform w = down.Find(n); if (w == null) { l.Fail("no " + n); return; } w.gameObject.SetActive(true); Physics.SyncTransforms(); CutWall(root, w.gameObject, GarageDoor, Y + High, false); }

            // ---- floor, walls (a darker band below), ceiling
            Solid(shell, "Floor", f.xMin - 1.8f, f.xMax + 6.4f, Y - 2f, Y, f.yMin, f.yMax, floor); Solid(shell, "Drive", f.xMin - 62f, f.xMin - 1.8f, Y - 3f, Y - 0.05f, -G, G, floor);
            void Wall(float x0, float x1, float z0, float z1, float from)
            {
                Solid(shell, "Wall", x0, x1, from, T, z0, z1, wall); if (from > Y) return; const float D = 0.25f;
                if (x1 - x0 > z1 - z0) { bool north = z0 > 0f; Solid(shell, "Band", x0, x1, Y, Y + 40f, north ? z0 - D : z1, north ? z0 : z1 + D, low); } else { bool east = x0 > 0f; Solid(shell, "Band", east ? x0 - D : x1, east ? x0 : x1 + D, Y, Y + 40f, z0, z1, low); }
            }
            Wall(f.xMin, f.xMax, f.yMax, f.yMax + 1f, Y);
            // D-0567: in its south wall the door to the stairs up to the Study, and under the climb's planks the way into the Tool Room
            foreach (var (x0, x1, from) in new[] { (f.xMin, StairDoor.x, Y), (StairDoor.x, StairDoor.y, Y + StairDoorHigh), (StairDoor.y, ToolWay.x, Y), (ToolWay.x, ToolWay.y, Y + ToolWayHigh), (ToolWay.y, f.xMax, Y) }) Wall(x0, x1, f.yMin - 1f, f.yMin, from);
            Wall(f.xMin - 1f, f.xMin, f.yMin - 1f, -G, Y); Wall(f.xMin - 1f, f.xMin, G, f.yMax + 1f, Y); Wall(f.xMin - 1f, f.xMin, -G, G, GarageGateTop);
            Wall(f.xMax, f.xMax + 1f, f.yMin - 1f, GarageDoor.x, Y); Wall(f.xMax, f.xMax + 1f, GarageDoor.y, f.yMax + 1f, Y); Wall(f.xMax, f.xMax + 1f, GarageDoor.x, GarageDoor.y, Y + High);
            Solid(shell, "Ceiling", f.xMin - 1f, f.xMax + 1f, T, T + 1f, f.yMin - 1f, f.yMax + 1f, paint);
            // the big door's frame, and the door itself rolled up under the ceiling on its rails
            foreach (float s in new[] { -1f, 1f }) { float a = s * G, b = s * (G + 5f); Solid(shell, "Gate post", f.xMin - 4f, f.xMin + 0.6f, Y, GarageGateTop + 5f, Mathf.Min(a, b), Mathf.Max(a, b), trim); Solid(shell, "Rail", f.xMin, f.xMin + 88f, GarageGateTop + 6f, GarageGateTop + 8f, s * G - 1f, s * G + 1f, low); }
            Solid(shell, "Gate top", f.xMin - 4f, f.xMin + 0.6f, GarageGateTop, GarageGateTop + 5f, -G - 5f, G + 5f, trim);
            for (int i = 0; i < 5; i++) Solid(shell, "Gate panel", f.xMin + 3f + i * 17f, f.xMin + 19f + i * 17f, GarageGateTop + 8f, GarageGateTop + 10f, -G, G, trim);
            Door(l, root, "Garage Door", "garage", new Vector3(f.xMax + 3f, Y, (GarageDoor.x + GarageDoor.y) / 2f), Vector3.left, GarageDoor.y - GarageDoor.x, High, 6f, true);
            // painted lines: a lane from the big door to the inner one
            foreach (float z in new[] { -36f, -4f }) Solid(shell, "Line", f.xMin + 4f, f.xMax - 6f, Y - 0.5f, Y + 0.04f, z - 0.7f, z + 0.7f, line);

            // ---- dressing against the walls (the floor is for games)
            void Stand(string path, string name, Vector3 at, float yaw, float longest, Vector3 way, float edge)
            {
                GameObject g = l.Place(path, dress, name); if (g == null) return; foreach (MonoBehaviour m in g.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m); foreach (Rigidbody r in g.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(r);
                g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); Vector3 size = B(g).size; g.transform.localScale *= longest / Mathf.Max(size.x, Mathf.Max(size.y, size.z)); Bounds b = B(g); g.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z); if (way != Vector3.zero) Flush(g, way, edge);
                if (g.GetComponentInChildren<Collider>() == null) foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            const string P = "Assets/_Imports/ithappy/Playroom/Prefabs/", Farm = "Assets/Toon Series/Toon Farm Pack/Prefabs/";
            Stand(P + "Furniture/Shelf_01.prefab", "Shelf", new Vector3(10f, Y, 92f), -90f, 74f, Vector3.right, f.xMax - 0.4f);
            Stand(P + "Furniture/Table_01.prefab", "Workbench", new Vector3(8f, Y, -98f), 90f, 48f, Vector3.right, f.xMax - 0.4f);
            Stand(P + "Boxes/Cardboard_Box_01.prefab", "Box", new Vector3(4f, Y, 118f), 12f, 18f, Vector3.zero, 0f); Stand(P + "Boxes/Cardboard_Box_03.prefab", "Box", new Vector3(-20f, Y, 118f), -8f, 16f, Vector3.zero, 0f);
            Stand(P + "Other/Skateboard_01.prefab", "Skateboard", new Vector3(-46f, Y, 121f), 90f, 26f, Vector3.zero, 0f); Stand(P + "Decor/Basketball_Hoop_01.prefab", "Hoop", new Vector3(20f, Y + 72f, 48f), -90f, 34f, Vector3.right, f.xMax - 0.2f);
            Stand(Farm + "Vehicles/Broken/TFP_Tire_01A.prefab", "Tire", new Vector3(8f, Y, -98f), 0f, 20f, Vector3.zero, 0f); GarageTidy(dress, Y); Stand(Farm + "Props/Tools/TFP_Tool_Rack_01A.prefab", "Tool rack", new Vector3(-52f, Y + 44f, 120f), 90f, 60f, Vector3.forward, f.yMax - 0.2f);
            int p0 = 0; foreach ((string poster, Vector3 at, Vector3 way) in new[] { ("Poster_06", new Vector3(-20f, -92f, f.yMin), Vector3.forward), ("Poster_09", new Vector3(f.xMin, -96f, 88f), Vector3.right) })
            { GameObject g = Spawn(poster, "Picture " + ++p0, dress, at, Quaternion.LookRotation(way).eulerAngles, 1f); Bounds b = B(g); g.transform.position += Vector3.up * (at.y - b.center.y); Flush(g, -way, Vector3.Dot(at, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))) + Vector3.Dot(way, Vector3.one) * 0.1f); }

            var white = new Color(1f, 0.95f, 0.86f); var glow = DownMats.LampGlow;
            foreach (Vector3 at in new[] { new Vector3(-30f, 0f, 76f), new Vector3(-30f, 0f, -76f), new Vector3(-96f, 0f, 82f), new Vector3(-96f, 0f, -84f) }) { Solid(lights, "Tube", at.x - 1.5f, at.x + 1.5f, T - 3f, T - 1f, at.z - 22f, at.z + 22f, glow); PointLight("Lamp", lights, new Vector3(at.x, T - 14f, at.z), 200f, 1000f, white); }
            foreach (string line2 in Log.ToString().Split('\n').Where(s => s.Contains("MISSING"))) l.Fail(line2.Trim());
        }
    }
}
#endif
