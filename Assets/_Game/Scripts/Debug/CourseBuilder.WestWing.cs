#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0567, his "we need to expand the house with new rooms significantly": the west wing, three rooms one over the other in the
    /// corner between the garage and the living room. The Tool Room at the garden's level (a way in from the garage, a door to the living room
    /// that opens from this side only), the Study over it and over the living room's end (open to the playroom through a wide arch), the Attic
    /// under the wing's own roof. A closed staircase goes from the garage up to the Study, its door opens from the garage only: like the
    /// garage's own door a short way back, never a way ahead. A draught on the stairs carries a toy up them (the blue runner). Everything is under the
    /// scene's root "House West Wing"; what it replaces is switched off, not deleted. Its outside is HouseOutsideLander's.</summary>
    public static partial class CourseBuilder
    {
        internal const string WingRoot = "House West Wing";
        internal static readonly Rect ToolRoom = Rect.MinMaxRect(-92f, -330f, 24f, -131f), StairWell = Rect.MinMaxRect(-128f, -330f, -94f, -131f), Study = Rect.MinMaxRect(-130f, -330f, 279f, -202f);
        internal const float ToolY = -160f, ToolTop = -31f, StudyTop = 110f, AtticY = 116f, AtticKnee = 174f, AtticRidge = 220f;
        internal static readonly Vector2 StudyArch = new Vector2(-252f, -206f);   // z, in the playroom's west wall
        internal static readonly Vector2 ToolDoor = new Vector2(-312f, -272f);    // z, in the living room's west wall
        internal static readonly Vector2 ToolWay = new Vector2(-90f, -62f), StairDoor = new Vector2(-126f, -96f);   // x, in the garage's south wall
        internal const float StudyArchHigh = 100f, ToolDoorHigh = 100f, ToolWayHigh = 66.5f, StairDoorHigh = 84f;
        internal const float LowFoot = -141f, Run = 10f, LowRise = 160f / 17f; internal const int LowSteps = 17;          // garage to Study: the foot's z, going south
        internal const float HighFoot = -60f, HighRise = 116f / 12f; internal const int HighSteps = 12;                 // Study to Attic: the foot's x, going east
        internal static readonly Vector2 HighFlight = new Vector2(-234f, -202f); internal const float HighWellFrom = -43f;   // was -34: life size had to duck under the well's edge on the fourth step (D-0568)

        internal static float LowTop => LowFoot - (LowSteps - 1) * Run;     // z where the Study's floor begins
        internal static float HighTop => HighFoot + (HighSteps - 1) * Run;  // x where the Attic's floor begins

        internal static void BuildWestWing(MiniGameLanding l)
        {
            Log.Clear(); DownMats.Load(); Transform root = l.Root, shell = Child(root, "Shell"), floors = Child(root, "Floors"), dress = Child(root, "Dressing"), lights = Child(root, "Lights");
            GameObject Solid(Transform on, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => x1 - x0 < 0.05f || y1 - y0 < 0.05f || z1 - z0 < 0.05f ? null : Cube(name, on, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
            Material trim = DownMats.Trim, wood = DownMats.Stair, plain = Bright(l.Paint("WingCeiling", new Color(0.95f, 0.93f, 0.88f), 0.1f), 0.13f), study = Bright(l.Paint("StudyWall", new Color(0.46f, 0.57f, 0.52f), 0.12f), 0.12f), tool = Bright(l.Paint("ToolWall", new Color(0.86f, 0.8f, 0.68f), 0.1f), 0.06f), band = l.Paint("ToolBand", new Color(0.8f, 0.42f, 0.2f), 0.2f), concrete = l.Paint("GarageFloor", new Color(0.55f, 0.56f, 0.58f), 0.35f), runner = l.Paint("DraughtRunner", new Color(0.2f, 0.45f, 0.86f), 0.15f);
            Material boards = BoardsPaint(); var work = new Carpentry(Child(root, "Boards"), "WestWing"); Transform down = Objectives.Resolve(l.Scene, "Environment/Zones/Downstairs"), play = Objectives.Resolve(l.Scene, "Environment/Zones/R3_Playroom"); if (down == null || play == null) { l.Fail("no downstairs or no playroom"); return; }
            Rect t = ToolRoom, w = StairWell, s = Study; const float Y = ToolY, T = ToolTop;

            // ---- the ways in: the living room's wall and its boards, the playroom's west wall and its clock
            foreach (string part in new[] { "Shell/Wall_West_0", "Dressing/Wainscot_W", "Dressing/Skirting_W", "Dressing/Rail_W" })
            {
                Transform wall = down.Find(part); if (wall == null) { l.Fail("no " + part); return; } wall.gameObject.SetActive(true); Physics.SyncTransforms(); CutWall(root, wall.gameObject, ToolDoor, part.StartsWith("Shell") ? Y + ToolDoorHigh : float.MaxValue, false);
            }
            foreach (string part in new[] { "Dressing/Window_6", "Dressing/Curtain_Window_6 (D-0233)" }) { Transform was = down.Find(part); if (was == null) l.Fail("no " + part); else was.gameObject.SetActive(false); }
            void Put(Transform what, float x, float z) { if (what == null) { l.Fail("something of the living room's is missing"); return; } Bounds b = B(what.gameObject); what.position += new Vector3(x - b.center.x, 0f, z - b.center.z); EditorUtility.SetDirty(what); }
            Put(down.Find("Furniture/Light_001"), 107f, -316f); Put(down.Find("Furniture/Armchair_18"), 107f, -263f);
            CutWalls(root, play, "Wall_W", StudyArch, StudyArchHigh);
            Transform clock = play.Find("Clock_01"); if (clock == null) l.Fail("no playroom clock"); else { Bounds b = B(clock.gameObject); clock.position += new Vector3(0f, 129f - b.max.y, (StudyArch.x + StudyArch.y) * 0.5f - b.center.z); EditorUtility.SetDirty(clock); }

            // ---- the Tool Room and the closed stairs beside it
            Solid(floors, "Tool room floor", w.xMin - 2f, 30.4f, Y - 2f, Y, t.yMin - 1.4f, -128f, concrete);
            void Wall(float x0, float x1, float z0, float z1, float from, float to, Material m) => Carpentry.Slab(shell, "Wall", new Vector3(x0, from, z0), new Vector3(x1, to, z1), m);
            Wall(w.xMin - 1f, t.xMax + 1f, t.yMin - 1f, t.yMin, Y, T, tool); Wall(w.xMin - 1f, w.xMin, t.yMin, t.yMax + 1f, Y, 0f, tool); Wall(t.xMax, t.xMax + 1f, t.yMin, ToolDoor.x, Y, T, tool); Wall(t.xMax, t.xMax + 1f, ToolDoor.y, t.yMax + 1f, Y, T, tool); Wall(t.xMax, t.xMax + 1f, ToolDoor.x, ToolDoor.y, Y + ToolDoorHigh, T, tool);
            foreach (var (x0, x1, from) in new[] { (w.xMin, StairDoor.x, Y), (StairDoor.x, StairDoor.y, Y + StairDoorHigh), (StairDoor.y, ToolWay.x, Y), (ToolWay.x, ToolWay.y, Y + ToolWayHigh), (ToolWay.y, t.xMax, Y) }) Wall(x0, x1, t.yMax, t.yMax + 1f, from, T, tool);
            Wall(w.xMax, t.xMin, t.yMin, t.yMax, Y, T, tool); Wall(w.xMax, t.xMin, LowTop, w.yMax - 49f, T, -1f, tool);   // the stairs' own wall, and on up through the floor
            foreach (float x in new[] { ToolWay.x, ToolWay.y }) Solid(shell, "Jamb", x - 0.5f, x + 0.5f, Y, Y + ToolWayHigh, -130f, -128f, trim); Solid(shell, "Jamb", ToolWay.x, ToolWay.y, Y + ToolWayHigh - 0.5f, Y + ToolWayHigh + 0.5f, -130f, -128f, trim);
            foreach (float z in new[] { t.yMax - 0.8f, -128f }) { Solid(shell, "Frame", ToolWay.x - 3f, ToolWay.x, Y, Y + ToolWayHigh + 3f, z, z + 0.8f, trim); Solid(shell, "Frame", ToolWay.y, ToolWay.y + 3f, Y, Y + ToolWayHigh + 3f, z, z + 0.8f, trim); Solid(shell, "Frame", ToolWay.x, ToolWay.y, Y + ToolWayHigh, Y + ToolWayHigh + 3f, z, z + 0.8f, trim); }
            // a painted band round the Tool Room, as in the garage
            const float D = 0.25f, High = 40f; work.Box(band, new Vector3(t.xMin, Y, t.yMin), new Vector3(t.xMax, Y + High, t.yMin + D)); work.Box(band, new Vector3(t.xMin, Y, t.yMin), new Vector3(t.xMin + D, Y + High, t.yMax)); work.Box(band, new Vector3(t.xMax - D, Y, t.yMin), new Vector3(t.xMax, Y + High, ToolDoor.x)); work.Box(band, new Vector3(t.xMax - D, Y, ToolDoor.y), new Vector3(t.xMax, Y + High, t.yMax)); work.Box(band, new Vector3(ToolWay.y + 3f, Y, t.yMax - D), new Vector3(t.xMax, Y + High, t.yMax));
            // ceilings; over the stairs' foot it goes up a little, for the head of whoever climbs them
            void Top(string name, float x0, float x1, float z0, float z1, float y) => Carpentry.Slab(shell, name, new Vector3(x0, y, z0), new Vector3(x1, y + 1f, z1), plain);
            Top("Ceiling", w.xMax, t.xMax + 1f, t.yMin - 1f, t.yMax + 1f, T); Top("Ceiling", w.xMin - 1f, w.xMax, w.yMin - 1f, LowTop, T); Top("Ceiling", w.xMin - 1f, w.xMax, -180f, w.yMax + 1f, T); Top("Ceiling", w.xMin - 1f, w.xMax, s.yMax, -179f, -16f); Wall(w.xMin, w.xMax, -180f, -179f, T, -15f, tool); Wall(w.xMin, w.xMax, LowTop - 1f, LowTop, T, -0.2f, tool);

            // the flight, a tread at a time and whole down to the floor; the runner on it
            for (int i = 1; i < LowSteps; i++) { float z1 = LowFoot - (i - 1) * Run, z0 = z1 - Run, y = Y + i * LowRise; Solid(floors, "Step", w.xMin, w.xMax, Y, y, z0, z1, wood); Runner(work, runner, new Vector3(w.center.x - 7f, y, z0), new Vector3(w.center.x + 7f, y, z1), Vector3.back, LowRise); }
            Draught(l, root, "Draught to the study", new Vector3(w.center.x, Y + LowRise, LowFoot - Run * 0.5f), new Vector3(w.center.x, 0f, LowTop - Run * 0.5f), w.width - 0.6f);

            // ---- the Study
            LayTiles(floors, "Floor_01", Rect.MinMaxRect(s.xMin, s.yMin, w.xMax, LowTop), 0f, DownMats.Planks); LayTiles(floors, "Floor_01", Rect.MinMaxRect(w.xMax, s.yMin, s.xMax, s.yMax), 0f, DownMats.Planks); LayTiles(floors, "Floor_01", Rect.MinMaxRect(s.xMax, StudyArch.x, PlayroomWall, StudyArch.y), 0f, DownMats.Planks);
            Solid(floors, "Ledge", s.xMin, w.xMin, -1f, 4f, LowTop, s.yMax, trim);   // too high for a toy to walk along
            Wall(s.xMin - 1f, s.xMin, s.yMin - 1f, s.yMax + 1f, 0f, AtticKnee, study); Wall(s.xMin, s.xMax + 0.6f, s.yMin - 1f, s.yMin, 0f, StudyTop, study); Wall(s.xMin, w.xMax + 2f, s.yMax, s.yMax + 1f, -16f, StudyTop, study); Wall(w.xMax + 2f, s.xMax + 0.6f, s.yMax, s.yMax + 1f, 0f, StudyTop, study);
            Wall(s.xMax, s.xMax + 0.6f, s.yMin, StudyArch.x, 0f, StudyTop, study); Wall(s.xMax, s.xMax + 0.6f, StudyArch.y, s.yMax, 0f, StudyTop, study); Wall(s.xMax, s.xMax + 0.6f, StudyArch.x, StudyArch.y, StudyArchHigh, StudyTop, study);
            foreach (float z in new[] { StudyArch.x, StudyArch.y }) Solid(shell, "Jamb", s.xMax, PlayroomWall, 0f, StudyArchHigh, z - 0.5f, z + 0.5f, trim); Solid(shell, "Jamb", s.xMax, PlayroomWall, StudyArchHigh - 0.5f, StudyArchHigh + 0.5f, StudyArch.x, StudyArch.y, trim);
            foreach (float x in new[] { s.xMax - 0.8f, PlayroomWall }) { Solid(shell, "Frame", x, x + 0.8f, 0f, StudyArchHigh + 4f, StudyArch.x - 4f, StudyArch.x, trim); Solid(shell, "Frame", x, x + 0.8f, 0f, StudyArchHigh + 4f, StudyArch.y, StudyArch.y + (x < s.xMax ? 3.8f : 4f), trim); Solid(shell, "Frame", x, x + 0.8f, StudyArchHigh, StudyArchHigh + 4f, StudyArch.x, StudyArch.y, trim); }
            // wainscot and its rail along the walls that are free, a cornice
            void Panel(Vector3 a, Vector3 b, Vector3 way, float high = 34f)
            {
                Vector3 along = (b - a).normalized; float length = (b - a).magnitude; Vector3 out1 = way * 0.5f; work.Box(wood, a, b + out1 + Vector3.up * high); work.Box(trim, a + Vector3.up * high, b + way * 1.3f + Vector3.up * (high + 2f)); work.Box(trim, a, b + way * 1.1f + Vector3.up * 5f);
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 18f)); for (int i = 0; i <= n; i++) { Vector3 at = a + along * (length * i / n); work.Box(wood, at - along * 0.9f, at + along * 0.9f + way * 0.95f + Vector3.up * high); }
            }
            Panel(new Vector3(s.xMin, 0f, s.yMin), new Vector3(s.xMax, 0f, s.yMin), Vector3.forward); Panel(new Vector3(HighTop + 2f, 0f, s.yMax), new Vector3(s.xMax, 0f, s.yMax), Vector3.back); Panel(new Vector3(s.xMax, 0f, s.yMin), new Vector3(s.xMax, 0f, StudyArch.x - 4f), Vector3.left); Panel(new Vector3(s.xMin, 0f, s.yMin), new Vector3(s.xMin, 0f, LowTop), Vector3.right);
            foreach (var (a, b, way) in new[] { (new Vector3(s.xMin, 0f, s.yMin), new Vector3(s.xMax, 0f, s.yMin), Vector3.forward), (new Vector3(HighTop, 0f, s.yMax), new Vector3(s.xMax, 0f, s.yMax), Vector3.back), (new Vector3(s.xMin, 0f, s.yMax), new Vector3(HighWellFrom, 0f, s.yMax), Vector3.back), (new Vector3(s.xMin, 0f, s.yMin), new Vector3(s.xMin, 0f, s.yMax), Vector3.right), (new Vector3(s.xMax, 0f, s.yMin), new Vector3(s.xMax, 0f, s.yMax), Vector3.left) }) work.Beam(trim, a + way * 0.9f + Vector3.up * (StudyTop - 2f), b + way * 0.9f + Vector3.up * (StudyTop - 2f), 1.8f, 4f);
            // round the stairwell in its floor
            work.Rail(new Vector3(w.xMax + 1f, 0f, LowTop + 1.4f), new Vector3(w.xMax + 1f, 0f, s.yMax - 0.2f), true, false); Solid(floors, "Well edge", w.xMax - 0.6f, w.xMax, -1.4f, 0.1f, LowTop, s.yMax, trim); Solid(floors, "Well edge", w.xMin, w.xMax, -1.4f, 0.06f, LowTop - 0.6f, LowTop, trim);

            // ---- up to the Attic
            for (int i = 1; i < HighSteps; i++) { float x0 = HighFoot + (i - 1) * Run, x1 = x0 + Run, y = i * HighRise; Solid(floors, "Step", x0, x1, 0f, y, HighFlight.x, HighFlight.y, wood); Runner(work, runner, new Vector3(x0, y, HighFlight.y - 14f), new Vector3(x1, y, HighFlight.y - 2f), Vector3.right, HighRise); }
            Draught(l, root, "Draught to the attic", new Vector3(HighFoot + Run * 0.5f, HighRise, HighFlight.y - 8f), new Vector3(HighTop + Run * 0.5f, AtticY, HighFlight.y - 8f), 15f);
            work.Rail(new Vector3(HighFoot + 3f, HighRise, HighFlight.x + 1.4f), new Vector3(HighTop - 1.4f, AtticY, HighFlight.x + 1.4f));
            Top("Study ceiling", s.xMin, s.xMax + 0.6f, s.yMin, HighFlight.x, StudyTop); Top("Study ceiling", s.xMin, HighWellFrom, HighFlight.x, s.yMax, StudyTop); Top("Study ceiling", HighTop, s.xMax + 0.6f, HighFlight.x, s.yMax, StudyTop);
            Wall(HighWellFrom - 1f, HighTop + 1f, HighFlight.x - 1f, HighFlight.x, StudyTop, AtticY - 0.1f, study); Wall(HighWellFrom - 1f, HighWellFrom, HighFlight.x, s.yMax, StudyTop, AtticY - 0.1f, study); Wall(HighTop, HighTop + 1f, HighFlight.x, s.yMax, AtticY - HighRise - 0.6f, AtticY - 0.1f, study);   // down to the last step: a toy went out between the two (D-0568)
            foreach (Rect r in new[] { Rect.MinMaxRect(s.xMin, s.yMin, s.xMax, HighFlight.x), Rect.MinMaxRect(s.xMin, HighFlight.x, HighWellFrom, s.yMax), Rect.MinMaxRect(HighTop, HighFlight.x, s.xMax, s.yMax) }) LayTiles(floors, "Floor_01", r, AtticY, boards);
            work.Rail(new Vector3(HighWellFrom - 1f, AtticY, HighFlight.x - 1f), new Vector3(HighTop - 0.4f, AtticY, HighFlight.x - 1f)); work.Rail(new Vector3(HighWellFrom - 1f, AtticY, HighFlight.x - 1f), new Vector3(HighWellFrom - 1f, AtticY, s.yMax - 0.2f), false, false);

            // ---- the Attic: knee walls, the roof's own slopes, its beams
            Wall(s.xMin, s.xMax + 0.6f, s.yMin - 1f, s.yMin, StudyTop, AtticKnee, boards); Wall(s.xMin, s.xMax + 0.6f, s.yMax, s.yMax + 1f, StudyTop, AtticKnee, boards); Wall(s.xMin, s.xMin + 0.3f, s.yMin, s.yMax, AtticY, AtticKnee, boards); Wall(s.xMax, s.xMax + 0.6f, s.yMin, s.yMax, StudyTop, AtticKnee, boards);
            float mid = s.center.y, half = s.height * 0.5f, rise = AtticRidge - AtticKnee; Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            foreach (float side in new[] { -1f, 1f })
            {
                float eave = mid + side * half; Vector3 inward = new Vector3(0f, -half, -side * rise).normalized; for (int i = 0; i < 6; i++) { float x0 = Mathf.Lerp(s.xMin, s.xMax + 0.6f, i / 6f), x1 = Mathf.Lerp(s.xMin, s.xMax + 0.6f, (i + 1f) / 6f); work.Face(boards, inward, V(x0, AtticKnee, eave), V(x1, AtticKnee, eave), V(x1, AtticRidge, mid), V(x0, AtticRidge, mid)); }
                var g = new GameObject("Slope"); g.transform.SetParent(shell, false); g.transform.SetPositionAndRotation(V(s.center.x, (AtticKnee + AtticRidge) * 0.5f, mid + side * half * 0.5f) - inward * 0.5f, Quaternion.LookRotation(V(0f, rise, -side * half), -inward)); g.AddComponent<BoxCollider>().size = V(s.width + 2f, 1f, Mathf.Sqrt(half * half + rise * rise) + 1f);
                for (float x = s.xMin + 2f; x <= s.xMax; x += 45.2f) work.Beam(wood, V(x, AtticKnee - 1.5f, eave - side * 0.5f), V(x, AtticRidge - 2.4f, mid), side > 0f ? 3f : 2.88f, 4f);
                work.Beam(wood, V(s.xMin, AtticKnee - 1f, eave - side * 1f), V(s.xMax, AtticKnee - 1f, eave - side * 1f), 2f, 3f);
            }
            work.Beam(wood, V(s.xMin, AtticRidge - 3f, mid), V(s.xMax + 0.6f, AtticRidge - 3f, mid), 4f, 6f); for (float x = s.xMin + 2f; x <= s.xMax; x += 45.2f) { float down1 = 17f, out1 = down1 / rise * half; work.Beam(wood, V(x, AtticRidge - down1, mid - out1), V(x, AtticRidge - down1, mid + out1), 2.4f, 4f); }
            foreach (float x in new[] { s.xMin + 0.3f, s.xMax }) { work.Face(boards, x < 0f ? Vector3.right : Vector3.left, V(x, AtticKnee, s.yMin), V(x, AtticKnee, s.yMax), V(x, AtticRidge, mid)); var g = new GameObject("Gable"); g.transform.SetParent(shell, false); g.transform.position = V(x + (x < 0f ? -0.8f : 0.8f), (AtticKnee + AtticRidge) * 0.5f, mid); g.AddComponent<BoxCollider>().size = V(1.6f, rise + 2f, s.height); }

            // ---- windows, inside (HouseOutsideLander has the same ones outside)
            foreach (float x in StudyWindows) Pane(dress, V(x, 38f, s.yMin), Vector3.back, 58f, 0.4f); foreach (float x in AtticWindows) Pane(dress, V(x, AtticY + 10f, s.yMin), Vector3.back, 36f, 0.4f); Pane(dress, V(ToolWindow, Y + 44f, t.yMin), Vector3.back, 58f, 0.4f); Pane(dress, V(s.xMin + 0.3f, AtticY + 14f, mid), Vector3.left, 40f, 0.4f); Pane(dress, V(s.xMin, 38f, -316f), Vector3.left, 50f, 0.4f);

            // ---- the doors
            Door(l, root, "Tool Room Door", "tool-room", new Vector3(27.5f, Y, (ToolDoor.x + ToolDoor.y) / 2f), Vector3.right, ToolDoor.y - ToolDoor.x, ToolDoorHigh, 6f, false); Door(l, root, "Study Stairs Door", "study-stairs", new Vector3((StairDoor.x + StairDoor.y) / 2f, Y, -129.5f), Vector3.back, StairDoor.y - StairDoor.x, StairDoorHigh, 3f, false);
            foreach (string name in new[] { "Tool Room Door", "Study Stairs Door" }) { Transform d = root.Find(name); if (d == null) { l.Fail("no " + name); continue; } l.Set(d.GetComponent<HouseDoor>(), ("onlyFrom", l.Child("From here", d, d.position, Quaternion.LookRotation(-d.forward)))); }   // from the room it swings into

            DressWing(l, dress, work, trim, wood);
            // ---- lamps
            var warm = new Color(1f, 0.89f, 0.74f); foreach (float x in new[] { -78f, 26f, 128f, 226f }) DownLamp(lights, work, V(x, StudyTop - 20f, -262f), StudyTop, 180f, 1700f, warm, x == 128f); foreach (float x in new[] { -80f, 75f, 220f }) DownLamp(lights, work, V(x, AtticRidge - 24f, mid), AtticRidge - 6f, 160f, 1200f, warm, false);
            DownLamp(lights, work, V(w.center.x, T - 14f, -156f), T, 130f, 700f, warm, false); foreach (float z in new[] { -180f, -276f }) { Solid(lights, "Tube", -36f, -33f, T - 3f, T - 1f, z - 22f, z + 22f, DownMats.LampGlow); DownLamp(lights, work, V(-34f, T - 12f, z), T, 175f, 1500f, new Color(1f, 0.95f, 0.86f), false); }
            work.Lay(); foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
        }

        internal static readonly float[] StudyWindows = { -50f, 40f, 130f, 220f }, AtticWindows = { -50f, 40f, 130f, 220f }; internal const float ToolWindow = -50f;

        /// <summary>The attic's bare boards: the stairs' wood, paler.</summary>
        private static Material BoardsPaint()
        {
            const string At = "Assets/_Game/Data/House/AtticBoards.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(At); if (m != null) return m;
            m = new Material(DownMats.Stair) { name = "AtticBoards" }; m.SetColor("_BaseColor", new Color(0.93f, 0.82f, 0.66f)); m.SetFloat("_Smoothness", 0.12f); AssetDatabase.CreateAsset(m, At); return m;
        }

        /// <summary>One step's length of the blue runner: on the tread, and down the riser in front of it.</summary>
        private static void Runner(Carpentry work, Material m, Vector3 a, Vector3 b, Vector3 up, float rise)
        {
            const float Thick = 0.12f; Vector3 lo = Vector3.Min(a, b), hi = Vector3.Max(a, b); work.Box(m, lo, hi + Vector3.up * Thick);
            Vector3 front = Vector3.Dot(up, Vector3.one) > 0f ? lo : hi; bool alongX = up.x != 0f; Vector3 c = alongX ? new Vector3(front.x, lo.y - rise, lo.z) : new Vector3(lo.x, lo.y - rise, front.z), d = alongX ? new Vector3(front.x - up.x * Thick, lo.y + Thick, hi.z) : new Vector3(hi.x, lo.y + Thick, front.z - up.z * Thick); work.Box(m, c, d);
        }

        /// <summary>A draught up a flight of steps: a toy that steps on the runner is blown up it (an Updraft lying on the slope). Life size feels nothing.</summary>
        internal static Updraft Draught(MiniGameLanding l, Transform root, string name, Vector3 foot, Vector3 top, float wide)
        {
            Vector3 along = (top - foot).normalized, side = Vector3.Cross(Vector3.up, along).normalized, normal = Vector3.Cross(along, side).normalized; const float Before = 17f, After = 7f; float length = (top - foot).magnitude + Before + After;   // from the floor in front of the first step to past the last
            Transform t = l.Child(name, root, (foot + top + along * (After - Before)) * 0.5f + normal * 1.5f, Quaternion.LookRotation(normal, along)); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(wide, length, 17f);
            var up = t.gameObject.AddComponent<Updraft>(); l.Set(up, ("windSpeed", 28f), ("windAcceleration", 90f), ("anySize", false), ("requiredSize", ShiftSize.Toy)); return up;
        }

        /// <summary>Floor or other tiles of the pack over a rectangle, stretched to fit it whole.</summary>
        internal static void LayTiles(Transform on, string prefab, Rect r, float y, Material m)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(r.width / Tile)), nz = Mathf.Max(1, Mathf.RoundToInt(r.height / Tile)); float w = r.width / nx, d = r.height / nz;
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
            {
                GameObject g = Spawn(prefab, prefab, on, new Vector3(r.xMin + (i + 0.5f) * w, y, r.yMin + (k + 0.5f) * d), Vector3.zero, 1f); Bounds b = B(g);
                g.transform.localScale = new Vector3(w / b.size.x, 1f, d / b.size.z); b = B(g); g.transform.position += new Vector3(r.xMin + (i + 0.5f) * w - b.center.x, y - b.max.y, r.yMin + (k + 0.5f) * d - b.center.z); if (m != null) Paint(g, m);
            }
        }

        /// <summary>A piece from any pack, turned, so long, its middle on a place, one side flush with a wall; solid, and nothing on it runs.</summary>
        internal static GameObject StandAt(MiniGameLanding l, Transform on, string path, string name, Vector3 at, float yaw, float longest, Vector3 way, float edge)
        {
            GameObject g = l.Place(path, on, name); if (g == null) return null; foreach (MonoBehaviour m in g.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m); foreach (Rigidbody r in g.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(r);
            g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); Vector3 size = B(g).size; g.transform.localScale *= longest / Mathf.Max(size.x, Mathf.Max(size.y, size.z)); Bounds b = B(g); g.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z); if (way != Vector3.zero) Flush(g, way, edge);
            if (g.GetComponentInChildren<Collider>() == null) foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; return g;
        }

        private static void DressWing(MiniGameLanding l, Transform on, Carpentry work, Material trim, Material wood)
        {
            const string P = "Assets/_Imports/ithappy/Playroom/Prefabs/", F = "Assets/ithappy/Cute_Furniture_Free/Prefabs/", Farm = "Assets/Toon Series/Toon Farm Pack/Prefabs/"; Rect t = ToolRoom, s = Study; const float Y = ToolY;
            GameObject Put(string path, string name, float x, float y, float z, float yaw, float longest, Vector3 way = default, float edge = 0f) => StandAt(l, on, path, name, new Vector3(x, y, z), yaw, longest, way, edge);
            float TopOf(GameObject g) => g != null ? B(g).max.y : 0f;
            float BoardOf(GameObject g, float x, float z) { Physics.SyncTransforms(); float top = B(g).max.y; return Physics.RaycastAll(new Vector3(x, top + 1f, z), Vector3.down, B(g).size.y + 1f).Where(h => h.collider.transform.IsChildOf(g.transform)).Select(h => h.point.y).DefaultIfEmpty(top).Max(); }   // its top board, not the knobs over it
            void Hang(string poster, Vector3 at, Vector3 way) { GameObject g = Spawn(poster, "Picture", on, at, Quaternion.LookRotation(way).eulerAngles, 1f); Bounds b = B(g); g.transform.position += Vector3.up * (at.y - b.center.y); Flush(g, -way, Vector3.Dot(at, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))) + Vector3.Dot(way, Vector3.one) * 0.1f); }

            // ---- Tool Room: the bench under the window, the rack over the stairs' wall, a shelf of boxes. What belongs to the games is in Data/GameHomes (D-0568)
            GameObject bench = Put(P + "Furniture/Table_01.prefab", "Workbench", -54f, Y, -314f, 0f, 74f); if (bench != null) { Vector3 k = bench.transform.localScale; bench.transform.localScale = new Vector3(k.x, k.y * 1.1f, k.z * 0.62f); RestOn(bench, Y); Flush(bench, Vector3.back, t.yMin + 0.8f); }
            float top = TopOf(bench);
            Put(Farm + "Props/Tools/TFP_Tool_Rack_13A.prefab", "Tool rack", t.xMin + 3f, Y + 46f, -262f, 0f, 86f, Vector3.left, t.xMin + 0.4f);
            GameObject shelf = Put(P + "Furniture/Shelf_01.prefab", "Shelf", 12f, Y, -190f, -90f, 74f, Vector3.right, t.xMax - 0.6f); GameObject low = Put(P + "Boxes/Cardboard_Box_01.prefab", "Box", 11f, Y, -142f, -14f, 20f); Put(P + "Boxes/Cardboard_Box_06.prefab", "Box", 11f, TopOf(low), -142f, 20f, 13f); if (shelf != null) Put(P + "Boxes/Cardboard_Box_02.prefab", "Box", 12f, BoardOf(shelf, 12f, -200f), -200f, 84f, 26f);   // the wall between it and the door is the open door's
            Hang("Poster_03", new Vector3(t.xMax, Y + 74f, -166f), Vector3.left); Hang("Poster_12", new Vector3(t.xMin, Y + 76f, -176f), Vector3.right);

            // ---- Study: books on the north wall, the desk and its computer under the windows, a corner to read in
            float from = HighTop + 4f; foreach (string book in new[] { "TFP_Bookshelf_01A", "TFP_Bookshelf_02A", "TFP_Bookshelf_01B" }) { GameObject b = Put(Farm + "Props/Furniture & Interior Props/" + book + ".prefab", "Bookcase", 90f, 0f, -212f, 0f, 92f); if (b == null) continue; Turned(b); Flush(b, Vector3.forward, s.yMax - 1.4f); Flush(b, Vector3.left, from); from = B(b).max.x + 1f; foreach (Collider c in b.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (MeshFilter f in b.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }   // solid board by board: games stand on its shelves
            const float Desk = 130f; GameObject desk = Put(F + "Furniture/Work_Table_06.prefab", "Desk", Desk, 0f, -308f, 0f, 72f); Flush(desk, Vector3.back, s.yMin + 2f); float d = TopOf(desk); GameObject pc = Put(F + "Decorations/Computer_01.prefab", "Computer", Desk, d, -316f, 0f, 36f); if (pc != null) foreach (Transform part in pc.GetComponentsInChildren<Transform>()) if (part.name.StartsWith("Keyboard") || part.name.StartsWith("Mouse")) part.gameObject.SetActive(false);   // its keyboard is the game Keyboard Run
            Put(F + "Furniture/Chair_PC_04.prefab", "Desk chair", Desk, 0f, -285f, 180f, 54f);
            Put(F + "Furniture/Armchair_02.prefab", "Reading chair", 252f, 0f, -302f, -45f, 48f); Put(F + "Decorations/Light_05.prefab", "Reading lamp", 268f, 0f, -276f, 0f, 74f);
            Hang("Poster_02", new Vector3(s.xMax, 66f, -292f), Vector3.left); Hang("Poster_07", new Vector3(s.xMin, 66f, -266f), Vector3.right);

            // ---- Attic: what a house puts away
            const float A = AtticY; int n = 0; foreach (var (box, x, z, yaw, size) in new[] { ("04", -112f, -314f, 12f, 34f), ("03", 262f, -218f, 10f, 34f), ("04", 226f, -216f, -16f, 32f), ("05", 268f, -242f, 40f, 15f), ("06", -86f, -318f, 30f, 15f) }) { GameObject b = Put(P + "Boxes/Cardboard_Box_" + box + ".prefab", "Box " + ++n, x, A, z, yaw, size); if (n == 1) Put(P + "Boxes/Cardboard_Box_05.prefab", "Box", x + 2f, TopOf(b), z + 2f, -20f, 16f); }
            Put(P + "Furniture/Scratching_Post_01.prefab", "Scratching post", 264f, A, -316f, 0f, 50f); Put(F + "Decorations/ExerciseBike_01.prefab", "Exercise bike", 200f, A, -316.5f, 12f, 46f); Put(P + "Furniture/Chair_01.prefab", "Chair", -60f, A, -216f, 130f, 26f);
            foreach (var (present, x, z) in new[] { ("001", 178f, -218f), ("003", 192f, -222f), ("005", 184f, -230f) }) Put("Assets/ithappy/Christmas_Pack_FREE/Prefabs/Present_" + present + ".prefab", "Present", x, A, z, x, present == "001" ? 14f : 9f);
        }

        /// <summary>A piece turned so that its broad side runs west to east.</summary>
        private static void Turned(GameObject g)
        {
            if (g == null) return; Bounds b = B(g); if (b.size.x < b.size.z) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * g.transform.rotation; Bounds n = B(g); g.transform.position += new Vector3(b.center.x - n.center.x, b.min.y - n.min.y, b.center.z - n.center.z);
        }
    }
}
#endif
