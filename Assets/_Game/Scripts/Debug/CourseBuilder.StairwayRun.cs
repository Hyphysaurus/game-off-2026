#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Stairway Run (D-0265), made in the open Greybox (it never opens or saves a scene). His play: he missed the
    /// hallway's sprint gap (x 68..73.5), opened the paper plane and glided down into the living room; he wants that
    /// mistake as the route. Built, all under Room/StairwayRun (D-0265), replaced whole on every run:
    /// - a cushion where the glide comes down (by the coffee table) with a checkpoint, and baby gates closing off the
    ///   kitchen and dining nook (x 485) and the front-door hall (x 30..140, z -60), so the open floor is the couch, the
    ///   stairs and the car;
    /// - a car parked on the track's start by the couch, and the playroom's orange toy track (the Expressway's pieces)
    ///   from there up the 21 stairs on one steady grade (eased in and out), to a landing halfway up; boost arrows on the
    ///   steep part, repair hearts along the road, checkpoints at the start and the landing;
    /// - a lit mouse hole in the stairs' north wall at the landing, and a tunnel through the ground and the gap under the
    ///   hallway floor that climbs and comes out through the tall end's west wall, onto the tall end's floor (grow, the
    ///   shelf, the exit door as before);
    /// - a second car parked at the tall end, locked (StairwayCarLock) until the run up has been done once on this save
    ///   (StairwayClimbed at the tunnel's top: "stairway:climbed"), then the ride back down;
    /// - Roam monsters (the Monsters prefabs) round the couch, on the road, on the landing, in the hallway and in its
    ///   Flat Zone (kept on the lane's line by a thin cave strip).
    /// Things it changes outside its root (each written in the report, each put back by the next run before it builds):
    /// the stairs' baby gate swung open, steps under the landing lowered (hidden, a lower block in their place), the north
    /// wall's modules round the hole and the tall end's west wall swapped for copies with a hole, furniture standing in
    /// the road hidden. Settings: Resources/StairwayRun (StairwaySettings). Menu: Shift Jam / House / Land Stairway Run.
    /// </summary>
    public static partial class CourseBuilder
    {
        const string StairRoot = "StairwayRun (D-0265)";
        const string StairSettingsPath = "Assets/_Game/Resources/StairwayRun.asset";
        const string MonsterPieces = "Assets/_Game/Prefabs/Monsters/";
        const float VoidRoad = -26f;          // the tunnel's road under the house: over the downstairs ceiling (-30), under the floors (0)
        const float TunnelHigh = 9f;          // clear height inside the tunnel (a toy car is about 1.5 tall)
        const float EaseLength = 8f;          // each of the two pieces that ease a climb in and out
        static readonly List<string> SRep = new List<string>();   // the report's "NOT" lines, gathered for the end

        sealed class StairPath
        {
            public XwKit Kit; public Transform Parent;
            public Vector3 At, Heading;
            public bool Tunnel, Sticky;
            public readonly List<XwPiece> All = new List<XwPiece>();
            public readonly List<XwPiece> Enclosed = new List<XwPiece>();
            public float Length;
            int _n;

            public XwPiece Straight(float length, float pitch, string label = null)
            {
                Quaternion turn = Quaternion.LookRotation(Heading) * Quaternion.Euler(pitch, 0f, 0f);
                var p = XwStraight(Kit, Parent, (label ?? "Piece") + "_" + (_n++), At, Heading, pitch, length, true, true, true, true, false);
                if (Sticky) p.Go.AddComponent<StickyTrack>();
                All.Add(p); if (Tunnel) Enclosed.Add(p);
                At += turn * Vector3.forward * length; Length += length;
                return p;
            }

            /// <summary>A long flat run cut into pieces of at most 30.</summary>
            public void Run(float length, string label)
            {
                if (length < 0.5f) return;
                int n = Mathf.CeilToInt(length / 30f);
                for (int i = 0; i < n; i++) Straight(length / n, 0f, label);
            }

            /// <summary>A 90 degree flat turn (two of the Expressway's 45 degree corners).</summary>
            public void Turn(bool left, string label)
            {
                for (int i = 0; i < 2; i++)
                {
                    var p = XwCurve(Kit, Parent, label + "_" + (_n++), ref At, ref Heading, !left);
                    All.Add(p); if (Tunnel) Enclosed.Add(p);
                    Length += XwRadius * 45f * Mathf.Deg2Rad;
                }
            }

            /// <summary>Climbs <paramref name="rise"/> at <paramref name="degrees"/>: two easing pieces in (a third and two
            /// thirds of the grade), the steady part, two easing pieces out. Returns the steady part's pieces.</summary>
            public List<XwPiece> Climb(float rise, float degrees, string label)
            {
                float a = degrees * Mathf.Deg2Rad;
                float eased = 2f * EaseLength * (Mathf.Sin(a / 3f) + Mathf.Sin(2f * a / 3f));
                float steady = Mathf.Max(0f, (rise - eased) / Mathf.Sin(a));
                Straight(EaseLength, -degrees / 3f, label + "In"); Straight(EaseLength, -degrees * 2f / 3f, label + "In");
                var mid = new List<XwPiece>();
                int n = Mathf.Max(1, Mathf.CeilToInt(steady / 30f));
                for (int i = 0; i < n; i++) mid.Add(Straight(steady / n, -degrees, label));
                Straight(EaseLength, -degrees * 2f / 3f, label + "Out"); Straight(EaseLength, -degrees / 3f, label + "Out");
                return mid;
            }
        }

        [MenuItem("Shift Jam/House/Land Stairway Run (D-0265)")]
        public static void LandStairwayRun()
        {
            Log.Clear(); SRep.Clear();
            var s = StairSettingsAsset();
            var roomGo = GameObject.Find("Room");
            var course = roomGo != null ? roomGo.transform.Find("Course") : null;
            var down = course != null ? course.Find("Downstairs") : null;
            var r3 = course != null ? course.Find("R3_SkirtingRun") : null;
            if (down == null || r3 == null) { Debug.LogError("[Stairway D-0265] NOT built: no Room/Course/Downstairs or R3_SkirtingRun in the open scene (open Greybox; Land Downstairs first)."); return; }
            var room = roomGo.transform;

            // ---- put back what the last run changed outside its root, then take the last run away ----
            var old = room.Find(StairRoot);
            int restored = 0;
            if (old != null)
            {
                var hidden = old.Find("Hidden");
                if (hidden != null)
                    foreach (Transform h in hidden) { var t = ByIndexPath(h.name); if (t != null && !t.gameObject.activeSelf) { t.gameObject.SetActive(true); restored++; } }
                Object.DestroyImmediate(old.gameObject);
            }
            var stairs = down.Find("Dressing/Stairs");
            var gate = stairs != null ? stairs.Find("BabyGate") : null;
            if (gate != null) { gate.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var gb = gate.Find("GateBlock"); if (gb != null) gb.GetComponent<Collider>().enabled = true; }
            Log.AppendLine($"put back from the last run: {restored} hidden objects shown again, the baby gate shut");
            EditorSceneManager.MarkSceneDirty(roomGo.scene);
            if (!s.on) { Debug.Log("[Stairway D-0265] switched off (StairwayRun > On): nothing built, the last run taken away.\n" + Log); return; }

            var root = Child(room, StairRoot);
            var hiddenList = Child(root, "Hidden");
            void Hide(GameObject go, string why)
            {
                if (go == null || !go.activeSelf) return;
                Child(hiddenList, IndexPath(go.transform)).gameObject.SetActive(false);
                go.SetActive(false);
                Log.AppendLine($"  hid {PathOf(go.transform)} ({why})");
            }
            DownMats.Load();
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/Greybox_Dark.mat");
            float rise = (DownCeiling - DownFloor) / StairSteps;
            float stairDeg = Mathf.Atan2(rise, StairRun) * Mathf.Rad2Deg;

            // ---- 1. where the glide comes down: a cushion by the coffee table and a checkpoint on it ----
            if (s.landing)
            {
                var land = Child(root, "Landing");
                var cushion = Cushion(land, new Vector3(232f, DownFloor, -228f));
                var cb = cushion != null ? B(cushion) : new Bounds(new Vector3(232f, DownFloor, -228f), new Vector3(16f, 2f, 16f));
                Checkpoint("CP_Landing", land, new Vector3(cb.center.x, cb.max.y + 3f, cb.center.z), new Vector3(cb.size.x + 4f, 6f, cb.size.z + 4f));
                Log.AppendLine($"1. landing: cushion at {cb.center} ({cb.size.x:F0} x {cb.size.z:F0}, top {cb.max.y:F1}), CP_Landing on it. His glide (15:30 play) touched down near (186..215, -158, -231) after jumping from the sprint gap at x 72");
            }
            if (s.blockers)
            {
                var g = Child(root, "Blockers");
                BabyGateLine(g, "Gate_Kitchen", new Vector3(485f, DownFloor, DownZ0 + 0.5f), new Vector3(485f, DownFloor, DownZ1 - 0.5f));
                BabyGateLine(g, "Gate_EntryS", new Vector3(DownX0 + 0.5f, DownFloor, -60f), new Vector3(140f, DownFloor, -60f));
                BabyGateLine(g, "Gate_EntryE", new Vector3(140f, DownFloor, -60f), new Vector3(140f, DownFloor, DownZ1 - 0.5f));
                Log.AppendLine("1. blockers: baby gates (40 high, a clear wall to the ceiling) at x 485 (kitchen, dining nook, z -330..60), z -60 (x 30..140) and x 140 (z -60..60) round the front-door hall");
                OverlapReport(g, root, "blocker");
            }

            // ---- 2/3. the track: the couch to the stairs, up them, the landing, the hole, the tunnel, the tall end ----
            XwKit kit = null; float deck = 0f;
            Vector3 hole = Vector3.zero; float landingY = 0f, holeX0 = 0f, holeX1 = 0f;
            Vector3 bottomCarAt = new Vector3(190f, DownFloor, -100f);
            var repairSpots = new List<(Vector3 at, Vector3 dir)>(); var boostSpots = new List<(Vector3 at, Quaternion turn)>();
            var roadMonsters = new List<(string piece, string name, Vector3 at, Bounds cave)>();
            if (s.track && (kit = XwMakeKit()) != null)
            {
                deck = kit.Shape.Depth * XwScale;
                var trackRoot = Child(root, "Track");
                var path = new StairPath { Kit = kit, Parent = trackRoot };
                float roadF = DownFloor + deck + 0.02f, z = s.stairLaneZ;
                // the baby gate swings open about its south post, along the banister's foot (its clear wall off)
                if (gate != null)
                {
                    Vector3 pivot = new Vector3(StairX0 - 4f, DownFloor, StairZ0 + 1f); Quaternion q = Quaternion.Euler(0f, -90f, 0f);
                    gate.SetPositionAndRotation(pivot - q * pivot, q);
                    var gb = gate.Find("GateBlock"); if (gb != null) gb.GetComponent<Collider>().enabled = false;
                    Log.AppendLine($"2. the stairs' baby gate swung open about its south post ({pivot.x}, {pivot.z}): it now lies west along z {pivot.z}");
                }
                else SRep.Add("NOT swung open: no Downstairs/Dressing/Stairs/BabyGate (its clear wall would block the track)");

                // a: on the floor, north from just past the couch, a right turn onto the stairs' line, east to the foot
                float zStart = -112f, ramp = 6f;
                path.At = new Vector3(190f, DownFloor + 0.01f, zStart - ramp); path.Heading = Vector3.forward;
                path.Straight(ramp, -Mathf.Asin(Mathf.Clamp01((roadF - DownFloor) / ramp)) * Mathf.Rad2Deg, "OnRamp");
                bottomCarAt = new Vector3(190f, roadF + 0.02f, zStart + 10f);
                path.Run((z - XwRadius) - path.At.z, "Floor");
                repairSpots.Add((new Vector3(190f, roadF, (zStart + z - XwRadius) * 0.5f + 15f), Vector3.forward));
                roadMonsters.Add(("SlimeMonster", "Road_Slime", new Vector3(190f, roadF, -40f), StripAlong(new Vector3(190f, roadF, -70f), new Vector3(190f, roadF, -15f), 4f)));
                path.Turn(false, "FloorTurn");
                // b: up the stairs. The steady part's underside runs over the steps' front edges plus Stair Clear
                float a = stairDeg * Mathf.Deg2Rad, tan = Mathf.Tan(a);
                float easeRise = EaseLength * (Mathf.Sin(a / 3f) + Mathf.Sin(2f * a / 3f)), easeRun = EaseLength * (Mathf.Cos(a / 3f) + Mathf.Cos(2f * a / 3f));
                float footX = StairX0 - StairRun;   // the line through the steps' front edges meets the floor here
                float steadyFrom = footX + (easeRise - s.stairClear + (roadF - DownFloor - deck)) / tan;
                path.Run(steadyFrom - easeRun - path.At.x, "Foot");
                landingY = DownFloor + 74f;   // halfway up the stairs' 130, about the step 11 the hole is cut beside
                path.Sticky = true;
                var steady = path.Climb(landingY - path.At.y, stairDeg, "Stairs");
                path.Sticky = false;
                landingY = path.At.y;
                foreach (var f in new[] { 0.3f, 0.7f })
                {
                    float total = steady.Sum(p => p.Boxes[0].half.z * 2f), want = total * f; XwPiece on = steady[0]; float into = want;
                    foreach (var p in steady) { float len = p.Boxes[0].half.z * 2f; if (into <= len) { on = p; break; } into -= len; }
                    var bx = on.Boxes[0]; Vector3 start = bx.centre - bx.turn * new Vector3(0f, bx.half.y - (kit.Shape.Depth * XwScale - 0.15f), bx.half.z);
                    boostSpots.Add((start + bx.turn * Vector3.forward * into, bx.turn));
                }
                float xb = path.At.x;
                Checkpoint("CP_Halfway", root, new Vector3(xb + 4f, landingY + 2f, z), new Vector3(8f, 4f, 12f));
                path.Straight(10f, 0f, "Landing");
                float xt = path.At.x;
                repairSpots.Add((new Vector3(xb + 5f, landingY, z + 3f), Vector3.right));
                roadMonsters.Add(("BeholderMonster", "Landing_Beholder", new Vector3(xt + 12f, landingY, z + 14f), BoxXZ(xb + 2f, xt + 30f, z - 4f, DownZ1 - 4f, landingY)));
                Log.AppendLine($"2. track: on the floor from (190, {zStart}) north, turned onto z {z}, the steady grade {stairDeg:F1} deg (the stairs' own: rise {rise:F2} a step over {StairRun}) from x {steadyFrom:F1}, eased in and out over {EaseLength} pieces, sticky (StickyTrack); the landing at y {landingY:F1}, x {xb:F1}..{xt + 41f:F1}");
                // c: on the landing a left turn north through the wall; the hole is where the turn crosses the wall's face
                holeX0 = xt + XwRadius - kit.Half - 6f; holeX1 = xt + XwRadius + kit.Half + 3f;
                path.Turn(true, "HoleTurn");
                hole = new Vector3((holeX0 + holeX1) * 0.5f, landingY, DownZ1);
                // d: the tunnel. Round to the west behind the wall, climbing west under the garden to the void under the
                // floors, south under the bedroom and the hallway (clear of its pits), east and up to the tall end's west wall
                path.Tunnel = true;
                path.Turn(true, "Tunnel");
                path.Sticky = true;
                var climbW = path.Climb(VoidRoad - path.At.y, s.tunnelClimb, "TunnelClimb");
                path.Sticky = false;
                if (climbW.Count > 0) { var bx = climbW[climbW.Count / 2].Boxes[0]; boostSpots.Add((bx.centre - bx.turn * new Vector3(0f, bx.half.y - (kit.Shape.Depth * XwScale - 0.15f), 0f), bx.turn)); }
                float westFrom = path.At.x;
                path.Run(path.At.x - (20f + XwRadius), "TunnelWest");
                repairSpots.Add((new Vector3((westFrom + 55f) * 0.5f, VoidRoad, path.At.z - 3f), Vector3.left));
                roadMonsters.Add(("SlimeMonster", "Tunnel_Slime", new Vector3((westFrom + 55f) * 0.5f - 20f, VoidRoad, path.At.z), StripAlong(new Vector3(westFrom - 10f, VoidRoad, path.At.z), new Vector3(70f, VoidRoad, path.At.z), 3.5f)));
                path.Turn(true, "TunnelTurnS");
                float southFrom = path.At.z;
                path.Run(path.At.z - (-145f), "TunnelSouth");
                repairSpots.Add((new Vector3(path.At.x + 3f, VoidRoad, (southFrom - 145f) * 0.5f + 40f), Vector3.back));
                repairSpots.Add((new Vector3(path.At.x - 3f, VoidRoad, (southFrom - 145f) * 0.5f - 40f), Vector3.back));
                roadMonsters.Add(("TurtleShellMonster", "Tunnel_Turtle", new Vector3(path.At.x, VoidRoad, -60f), StripAlong(new Vector3(path.At.x, VoidRoad, -110f), new Vector3(path.At.x, VoidRoad, 0f), 3.5f)));
                path.Turn(true, "TunnelTurnE");
                float hallRoad = deck + 0.02f;
                path.Sticky = true;
                path.Climb(hallRoad - path.At.y, Mathf.Min(s.tunnelClimb, 20f), "TunnelUp");
                path.Sticky = false;
                float wallX = HallTall0 - 0.5f;
                path.Run(wallX - 1f - path.At.x, "TunnelEnd");
                repairSpots.Add((new Vector3(wallX - 14f, hallRoad, path.At.z + 3f), Vector3.right));
                path.Tunnel = false;
                float exitZ = path.At.z;
                path.Straight(5f, 0f, "Mouth");
                path.Straight(ramp, Mathf.Asin(Mathf.Clamp01((hallRoad - 0.01f) / ramp)) * Mathf.Rad2Deg, "OffRamp");
                Log.AppendLine($"3. tunnel: {path.Enclosed.Count} pieces enclosed; {path.Length:F0} of road in all. Its way: the hole (x {holeX0:F0}..{holeX1:F0}, y {landingY:F1}, z {DownZ1}) -> round behind the wall to z {DownZ1 + 2f * XwRadius:F0} -> climbing west at {s.tunnelClimb} deg to y {VoidRoad} (by x {westFrom:F0}) -> west along z {DownZ1 + 2f * XwRadius:F0} to x 55 -> south along x 20 (under the bedroom, the hallway at x 20, clear of its pits at x -32..-28.5 and 68..73.5) to z -145 -> east along z {exitZ:F0}, climbing to the hallway's floor by x ~{wallX - 60f:F0} -> through the tall end's west wall (x {wallX}) onto its floor at (240, 0, {exitZ:F0}). Under the house it keeps between y {VoidRoad - deck:F1} and {VoidRoad + TunnelHigh + 1f:F1}: over the downstairs ceiling (-30), under the floors (0)");

                // the tunnel's walls and roof, its lamps
                var tun = Child(root, "TunnelShell");
                float dep = kit.Shape.Depth * XwScale - 0.15f; int lamps = 0; float sinceLamp = 99f;
                foreach (var p in path.Enclosed)
                    foreach (var bx in p.Boxes)
                    {
                        Vector3 road = bx.centre - bx.turn * new Vector3(0f, bx.half.y - dep, 0f); float len = bx.half.z * 2f + 0.6f;
                        foreach (float side in new[] { -1f, 1f })
                            Cube("Wall", tun, road + bx.turn * new Vector3(side * (bx.half.x + 0.5f), TunnelHigh / 2f - dep / 2f, 0f), new Vector3(1f, TunnelHigh + dep + 1f, len), dark).transform.rotation = bx.turn;
                        Cube("Roof", tun, road + bx.turn * new Vector3(0f, TunnelHigh + 0.5f, 0f), new Vector3(bx.half.x * 2f + 2f, 1f, len), dark).transform.rotation = bx.turn;
                        sinceLamp += len;
                        if (sinceLamp > 32f) { PointLight("TunnelLamp", tun, road + bx.turn * Vector3.up * (TunnelHigh - 1.5f), 24f, 2.2f, new Color(1f, 0.82f, 0.55f)); lamps++; sinceLamp = 0f; }
                    }
                Log.AppendLine($"3. tunnel shell: walls and roof round {path.Enclosed.Count} pieces, {lamps} lamps");

                // the steps under the landing (and the easing out of the climb) come down to the road's underside
                Physics.SyncTransforms();
                int lowered = 0;
                if (stairs != null)
                    for (int i = 0; i < StairSteps; i++)
                    {
                        var step = stairs.Find("Step_" + (i + 1)); if (step == null || !step.gameObject.activeSelf) continue;
                        float x0 = StairX0 + i * StairRun, x1 = x0 + StairRun, top = DownFloor + rise * (i + 1), under = float.MaxValue;
                        for (float sx = x0 + 0.5f; sx < x1; sx += 4.5f)
                            for (float sz = StairZ0 + 1f; sz < DownZ1; sz += 3f)
                                foreach (var h in Physics.RaycastAll(new Vector3(sx, DownCeiling, sz), Vector3.down, DownCeiling - DownFloor, ~0, QueryTriggerInteraction.Ignore))
                                    if (h.collider.transform.IsChildOf(trackRoot) && h.collider.gameObject.layer != Layers.CarGuard) under = Mathf.Min(under, h.point.y - deck - 0.25f);
                        if (under >= top) continue;
                        Hide(step.gameObject, "under the landing: a lower block in its place");
                        Cube("LandingStep_" + (i + 1), Child(root, "LandingSteps"), new Vector3((x0 + x1) / 2f, (DownFloor + under) / 2f, (StairZ0 + DownZ1 - 0.5f) / 2f), new Vector3(StairRun, under - DownFloor, DownZ1 - 0.5f - StairZ0), DownMats.Stair);
                        lowered++;
                        foreach (Transform t in stairs) if (t.name == "Post" && Mathf.Abs(t.position.x - (x0 + StairRun / 2f)) < 1f) Hide(t.gameObject, "a banister post that stood on that step");
                    }
                Log.AppendLine($"3. {lowered} steps lowered to make the landing");

                // the hole in the north wall: the wall modules round it swapped for painted blocks with an opening, a trim
                // frame, a warm light inside
                var hw = Child(root, "MouseHole");
                float hy0 = landingY - deck - 0.5f, hy1 = landingY + TunnelHigh + 1f, minX = float.MaxValue, maxX = float.MinValue;
                var shell = down.Find("Shell");
                if (shell != null)
                    foreach (Transform w in shell)
                        if (w.name.StartsWith("Wall_North_") && w.gameObject.activeSelf && w.position.x + Tile / 2f > holeX0 - 1f && w.position.x - Tile / 2f < holeX1 + 1f)
                        { minX = Mathf.Min(minX, w.position.x - Tile / 2f); maxX = Mathf.Max(maxX, w.position.x + Tile / 2f); Hide(w.gameObject, "the mouse hole is cut here: painted blocks with the opening in its place"); }
                if (minX < maxX)
                {
                    float zc = DownZ1 + 2.75f, th = 5.5f, h = DownCeiling - DownFloor;
                    Cube("WallW", hw, new Vector3((minX + holeX0) / 2f, DownFloor + h / 2f, zc), new Vector3(holeX0 - minX, h, th), DownMats.Paint);
                    Cube("WallE", hw, new Vector3((holeX1 + maxX) / 2f, DownFloor + h / 2f, zc), new Vector3(maxX - holeX1, h, th), DownMats.Paint);
                    Cube("WallUnder", hw, new Vector3((holeX0 + holeX1) / 2f, (DownFloor + hy0) / 2f, zc), new Vector3(holeX1 - holeX0, hy0 - DownFloor, th), DownMats.Paint);
                    Cube("WallOver", hw, new Vector3((holeX0 + holeX1) / 2f, (hy1 + DownCeiling) / 2f, zc), new Vector3(holeX1 - holeX0, DownCeiling - hy1, th), DownMats.Paint);
                    Cube("FrameTop", hw, new Vector3((holeX0 + holeX1) / 2f, hy1 + 0.8f, DownZ1 - 0.3f), new Vector3(holeX1 - holeX0 + 3f, 1.6f, 0.8f), DownMats.Trim);
                    Cube("FrameW", hw, new Vector3(holeX0 - 0.8f, (hy0 + hy1) / 2f, DownZ1 - 0.3f), new Vector3(1.6f, hy1 - hy0, 0.8f), DownMats.Trim);
                    Cube("FrameE", hw, new Vector3(holeX1 + 0.8f, (hy0 + hy1) / 2f, DownZ1 - 0.3f), new Vector3(1.6f, hy1 - hy0, 0.8f), DownMats.Trim);
                    PointLight("HoleGlow", hw, new Vector3((holeX0 + holeX1) / 2f, landingY + 5f, DownZ1 + 4f), 30f, 3f, new Color(1f, 0.8f, 0.5f));
                    PointLight("HoleLight", hw, new Vector3((holeX0 + holeX1) / 2f, landingY + 8f, DownZ1 - 8f), 26f, 1.5f, new Color(1f, 0.85f, 0.6f));
                    Log.AppendLine($"3. mouse hole: x {holeX0:F1}..{holeX1:F1}, y {hy0:F1}..{hy1:F1} in the north wall (z {DownZ1}), walls rebuilt x {minX:F0}..{maxX:F0}, lit");
                }
                else SRep.Add("NOT cut: the mouse hole (no Downstairs/Shell/Wall_North_ module over x " + holeX0.ToString("F0") + ".." + holeX1.ToString("F0") + ")");

                // the tall end's west wall: the same, the hole at the tunnel's mouth
                var tallW = r3.Find("TallWallW");
                if (tallW != null && tallW.gameObject.activeSelf)
                {
                    var tb = tallW.GetComponent<Renderer>().bounds; var tm = tallW.GetComponent<Renderer>().sharedMaterial;
                    Hide(tallW.gameObject, "the tunnel comes out through it: copies with a hole in its place");
                    var tw = Child(root, "TallEndHole");
                    float hz0 = exitZ - kit.Half - 2f, hz1 = exitZ + kit.Half + 2f, ty1 = hallRoad + TunnelHigh + 1f, cx = tb.center.x, th = tb.size.x;
                    Cube("TallWallW_S", tw, new Vector3(cx, tb.center.y, (tb.min.z + hz0) / 2f), new Vector3(th, tb.size.y, hz0 - tb.min.z), tm);
                    Cube("TallWallW_N", tw, new Vector3(cx, tb.center.y, (hz1 + tb.max.z) / 2f), new Vector3(th, tb.size.y, tb.max.z - hz1), tm);
                    Cube("TallWallW_Under", tw, new Vector3(cx, (tb.min.y - 1f) / 2f, exitZ), new Vector3(th, -1f - tb.min.y, hz1 - hz0), tm);
                    Cube("TallWallW_Over", tw, new Vector3(cx, (ty1 + tb.max.y) / 2f, exitZ), new Vector3(th, tb.max.y - ty1, hz1 - hz0), tm);
                    PointLight("TallHoleLight", tw, new Vector3(cx + 6f, 6f, exitZ), 20f, 2f, new Color(1f, 0.82f, 0.55f));
                    var climbed = Trigger("Climbed", tw, new Vector3(cx + 4f, 3f, exitZ), new Vector3(4f, 6f, hz1 - hz0));
                    Set(climbed.AddComponent<StairwayClimbed>(), "outward", Vector3.right);
                    Log.AppendLine($"3. tall end: hole in its west wall at z {hz0:F0}..{hz1:F0}, y -1..{ty1:F1}; the Climbed trigger just inside (moving east through it marks \"{s.climbedKey}\")");
                }
                else SRep.Add("NOT cut: the tall end's hole (no active R3_SkirtingRun/TallWallW)");

                // what stands in the road: furniture is hidden; anything else is reported
                Physics.SyncTransforms();
                var furniture = down.Find("Furniture");
                var clashes = new List<string>();
                foreach (var p in path.All)
                    foreach (var bx in p.Boxes)
                        foreach (var c in Physics.OverlapBox(bx.centre, bx.half, bx.turn, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (c.transform.IsChildOf(root) || !c.gameObject.activeInHierarchy) continue;
                            if (c.bounds.max.y < DownFloor + 1.2f && furniture != null && c.transform.IsChildOf(furniture)) continue;   // a rug: the car drives over it
                            if (furniture != null && c.transform.IsChildOf(furniture))
                            {
                                var top = c.transform; while (top.parent != furniture) top = top.parent;
                                Hide(top.gameObject, "it stood in the road at " + p.Go.name);
                                continue;
                            }
                            if (p.Go.name.StartsWith("OnRamp") || p.Go.name.StartsWith("OffRamp")) { if (c.bounds.max.y < bx.centre.y + 0.5f) continue; }   // a ramp's foot ends in the floor
                            string line = $"{p.Go.name} meets {PathOf(c.transform)} (top {c.bounds.max.y:F1})";
                            if (!clashes.Contains(line)) clashes.Add(line);
                        }
                foreach (var w in tun.GetComponentsInChildren<BoxCollider>())
                    foreach (var c in Physics.OverlapBox(w.bounds.center, w.bounds.extents * 0.95f, w.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (!c.transform.IsChildOf(root) && c.gameObject.activeInHierarchy)
                        { string line = $"the tunnel's {w.name} near {w.transform.position} meets {PathOf(c.transform)}"; if (!clashes.Contains(line)) clashes.Add(line); break; }
                Log.AppendLine(clashes.Count == 0 ? "3. road clear: nothing solid stands in it" : $"3. road clashes ({clashes.Count}):");
                foreach (var c in clashes) SRep.Add("NOT clear: " + c);

                // boosts and repair hearts
                if (s.boosts)
                {
                    var arrow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Traversal/BoostArrow.prefab");
                    if (arrow == null) SRep.Add("NOT placed: boost arrows (no Pieces/Traversal/BoostArrow: run Shift Jam > Workshop > Build Boost Pieces)");
                    else foreach (var (at, turn) in boostSpots)
                        {
                            var b = (GameObject)PrefabUtility.InstantiatePrefab(arrow, Child(root, "Boosts")); b.name = "BoostArrow";
                            b.transform.SetPositionAndRotation(at + turn * Vector3.up * 0.02f, turn);
                            Log.AppendLine($"2. boost arrow at {at} ({-turn.eulerAngles.x:F0} deg up)");
                        }
                }
                if (s.repairs)
                {
                    var heart = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Interactables/RepairHeart.prefab");
                    if (heart == null) SRep.Add("NOT placed: repair hearts (no Pieces/Interactables/RepairHeart: run Build Boost Pieces)");
                    else foreach (var (at, dir) in repairSpots)
                        {
                            var hgo = (GameObject)PrefabUtility.InstantiatePrefab(heart, Child(root, "Repairs")); hgo.name = "RepairHeart";
                            hgo.transform.SetPositionAndRotation(RoadUnder(at, trackRoot), Quaternion.LookRotation(dir));
                            Log.AppendLine($"2. repair heart at {hgo.transform.position}");
                        }
                }
                Checkpoint("CP_TrackStart", root, new Vector3(190f, roadF + 2f, zStart + 18f), new Vector3(14f, 4f, 6f));
                Log.AppendLine($"2. checkpoints: CP_TrackStart (190, {zStart + 18f}), CP_Halfway (on the landing)");

                // grade against what the car can do (ArcadeCarSettings, gravity)
                var cs = AssetDatabase.LoadAssetAtPath<ArcadeCarSettings>("Assets/_Game/Data/ArcadeCarSettings.asset");
                if (cs != null)
                {
                    float g = -Physics.gravity.y, pullLow = cs.acceleration * cs.accelLow, slope = g * Mathf.Sin(stairDeg * Mathf.Deg2Rad);
                    float hold = 0f; for (float sh = 0f; sh <= 1.001f; sh += 0.005f) if (cs.AccelerationAt(sh) * cs.acceleration >= slope) hold = sh;
                    Log.AppendLine($"2. grade: stairs {stairDeg:F1} deg ({rise:F2} up in {StairRun}); gravity {g} pulls a car back {slope:F1}/s2 on it; the engine pulls {pullLow:F1}/s2 to {cs.accelKnee * 100f:F0}% of top ({cs.TopSpeed:F0}), fading to {cs.acceleration * cs.accelAtTop:F1} at top; so without help it holds {hold * cs.TopSpeed:F1} ({hold * 100f:F0}% of top) up the stairs and starts from a stop at {pullLow - slope:F1}/s2. The climbing pieces are sticky track as well (the car's weight pressed onto the road: climbing costs no speed, going down gains none), tunnel climbs {s.tunnelClimb} deg");
                }
            }
            else if (s.track) SRep.Add("NOT built: the track (no Playroom RoadLoop_02 for the Expressway's kit)");

            // ---- 4. the cars ----
            if (s.cars)
            {
                var cars = Child(root, "Cars");
                var bottom = AssetDatabase.LoadAssetAtPath<GameObject>(CarPieces + s.bottomCar + ".prefab");
                var top = AssetDatabase.LoadAssetAtPath<GameObject>(CarPieces + s.topCar + ".prefab");
                if (bottom == null || top == null) SRep.Add($"NOT parked: the cars (no {CarPieces}{s.bottomCar} / {s.topCar}: run Shift Jam > Workshop > Build Combat & Vehicle Pieces)");
                else
                {
                    var c1 = (GameObject)PrefabUtility.InstantiatePrefab(bottom, cars); c1.name = "Ride_StairwayBottom";
                    c1.transform.SetPositionAndRotation(bottomCarAt, Quaternion.LookRotation(Vector3.forward));
                    var c2 = (GameObject)PrefabUtility.InstantiatePrefab(top, cars); c2.name = "Ride_StairwayTop";
                    c2.transform.SetPositionAndRotation(new Vector3(252f, 0.02f, HallTallZ0 + 4.5f), Quaternion.LookRotation(Vector3.left));
                    c2.AddComponent<StairwayCarLock>();
                    Log.AppendLine($"4. cars: {s.bottomCar} at {c1.transform.position} on the track's start facing north; {s.topCar} at {c2.transform.position} on the tall end's floor by its south wall, nose to the tunnel, LOCKED (\"{s.lockedPrompt}\") until \"{s.climbedKey}\" (the stair top is a shut, dark stairwell under the playroom: no floor up there to park on)");
                    foreach (var c in new[] { c1, c2 }) if (!RideFits(c, out float gr)) SRep.Add($"NOT clear: {c.name} at {c.transform.position} touches something (ground under it {gr:F1})");
                }
            }

            // ---- 5. monsters ----
            if (s.monsters || s.hallMonsters)
            {
                var mon = Child(root, "Monsters");
                int placed = 0;
                if (s.monsters)
                {
                    var couch = BoxXZ(245f, 300f, -250f, -170f, DownFloor);
                    placed += Monster(mon, "SlimeMonster", "Couch_Slime_1", new Vector3(255f, DownFloor, -185f), couch, s) ? 1 : 0;
                    placed += Monster(mon, "SlimeMonster", "Couch_Slime_2", new Vector3(288f, DownFloor, -205f), couch, s) ? 1 : 0;
                    placed += Monster(mon, "TurtleShellMonster", "Couch_Turtle", new Vector3(270f, DownFloor, -238f), couch, s) ? 1 : 0;
                    foreach (var m in roadMonsters) placed += Monster(mon, m.piece, m.name, m.at, m.cave, s) ? 1 : 0;
                }
                if (s.hallMonsters)
                {
                    // the hallway: between the skittles and the cover box, and in the tall end away from its checkpoint
                    placed += Monster(mon, "SlimeMonster", "Hall_Slime", new Vector3(120f, 0f, LaneZ), BoxXZ(116f, 125f, LaneZ - 6f, LaneZ + 6f, 0f), s) ? 1 : 0;
                    placed += Monster(mon, "BlueSlimeMonster", "Tall_BlueSlime", new Vector3(250f, 0f, -152f), BoxXZ(244f, 260f, -160f, -143f, 0f), s) ? 1 : 0;
                    // the Flat Zone: on the lane's line only (a cave strip as wide as the body, centred on z -150)
                    placed += Monster(mon, "SlimeMonster", "Flat_Slime", new Vector3(52f, 0f, LaneZ), BoxXZ(45f, 59f, LaneZ, LaneZ, 0f), s, true) ? 1 : 0;
                    placed += Monster(mon, "StarFishMonster", "Flat_StarFish", new Vector3(9f, 12.5f, LaneZ), BoxXZ(4f, 15f, LaneZ, LaneZ, 12.2f), s, true) ? 1 : 0;
                }
                Log.AppendLine($"5. monsters: {placed} placed under {StairRoot}/Monsters (the Flat Zone's two too: kept on its lane by a cave strip the width of their body)");
            }

            EditorSceneManager.MarkSceneDirty(roomGo.scene);
            var report = "[Stairway D-0265] built under Room/" + StairRoot + " (scene marked changed, NOT saved)\n" + Log + (SRep.Count > 0 ? string.Join("\n", SRep) + "\n" : "") + $"{SRep.Count} NOT lines";
            if (SRep.Count > 0) Debug.LogWarning(report); else Debug.Log(report);
        }

        // ---------- helpers ----------

        static StairwaySettings StairSettingsAsset()
        {
            var s = AssetDatabase.LoadAssetAtPath<StairwaySettings>(StairSettingsPath);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<StairwaySettings>();
            AssetDatabase.CreateAsset(s, StairSettingsPath);
            AssetDatabase.SaveAssets();
            Log.AppendLine("made " + StairSettingsPath + " (the defaults)");
            return s;
        }


        /// <summary>A transform's place as its scene root's name and sibling indices ("Room:2/0/5"): names repeat (Post, Step),
        /// indices do not, and Transform.Find cannot see by index.</summary>
        static string IndexPath(Transform t)
        {
            var idx = new List<int>(); while (t.parent != null) { idx.Add(t.GetSiblingIndex()); t = t.parent; }
            idx.Reverse(); return t.name + ":" + string.Join("/", idx);
        }

        static Transform ByIndexPath(string p)
        {
            int colon = p.IndexOf(':'); if (colon < 0) return null;
            var t = GameObject.Find(p.Substring(0, colon)) != null ? GameObject.Find(p.Substring(0, colon)).transform : null;
            if (t == null) return null;
            foreach (var part in p.Substring(colon + 1).Split('/'))
            {
                if (part.Length == 0) continue;
                if (!int.TryParse(part, out int i) || i < 0 || i >= t.childCount) return null;
                t = t.GetChild(i);
            }
            return t;
        }

        static Bounds BoxXZ(float x0, float x1, float z0, float z1, float y)
        {
            var b = new Bounds(); b.SetMinMax(new Vector3(x0, y - 2f, z0), new Vector3(x1, y + 10f, z1)); return b;
        }

        static Bounds StripAlong(Vector3 a, Vector3 b, float half)
        {
            var box = new Bounds(); box.SetMinMax(Vector3.Min(a, b) - new Vector3(half, 2f, half), Vector3.Max(a, b) + new Vector3(half, 10f, half)); return box;
        }

        /// <summary>The road's top under a point (the track's own colliders, not its guards), or the point itself.</summary>
        static Vector3 RoadUnder(Vector3 at, Transform trackRoot)
        {
            Physics.SyncTransforms();
            foreach (var h in Physics.RaycastAll(at + Vector3.up * 6f, Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.transform.IsChildOf(trackRoot) && h.collider.gameObject.layer != Layers.CarGuard) return h.point;
            return at;
        }

        /// <summary>The Playroom pillow as a cushion to come down on: its bounce (LaunchPad), its carrying and its triggers
        /// taken off, so it is a soft-looking floor, not a trampoline.</summary>
        static GameObject Cushion(Transform parent, Vector3 at)
        {
            var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Traversal/PillowPad.prefab");
            if (pre == null) { SRep.Add("NOT placed: the landing cushion (no Pieces/Traversal/PillowPad)"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pre, parent); go.name = "LandingCushion";
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in go.GetComponentsInChildren<Carried>(true)) Object.DestroyImmediate(c);
            foreach (var c in go.GetComponentsInChildren<LaunchPad>(true)) Object.DestroyImmediate(c);
            foreach (var c in go.GetComponentsInChildren<Carryable>(true)) Object.DestroyImmediate(c);
            foreach (var c in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(c);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) if (c.isTrigger) Object.DestroyImmediate(c);
            go.transform.position = at; Rest(go, DownFloor, null);
            if (!go.GetComponentsInChildren<Collider>().Any()) { var b = B(go); var bc = go.AddComponent<BoxCollider>(); bc.center = go.transform.InverseTransformPoint(b.center); bc.size = b.size; }
            return go;
        }

        /// <summary>A row of baby gates (the stairs' gate's look: posts, two rails, bars) from a to b on the floor, with a
        /// clear wall to the ceiling so nothing climbs over.</summary>
        static void BabyGateLine(Transform parent, string name, Vector3 a, Vector3 b)
        {
            var g = Child(parent, name);
            Vector3 along = b - a; float len = along.magnitude; Vector3 dir = along / len; Quaternion turn = Quaternion.LookRotation(dir);
            const float gh = 40f;
            int posts = Mathf.Max(1, Mathf.CeilToInt(len / 50f));
            for (int i = 0; i <= posts; i++) Cube("Post", g, a + dir * (len * i / posts) + Vector3.up * gh / 2f, new Vector3(2.5f, gh, 2.5f), DownMats.Trim);
            Cube("RailLow", g, (a + b) / 2f + Vector3.up * 4f, new Vector3(1.5f, 1.5f, len), DownMats.Trim).transform.rotation = turn;
            Cube("RailHigh", g, (a + b) / 2f + Vector3.up * (gh - 2f), new Vector3(1.5f, 1.5f, len), DownMats.Trim).transform.rotation = turn;
            for (float d = 6f; d < len - 3f; d += 6f) Cube("Bar", g, a + dir * d + Vector3.up * gh / 2f, new Vector3(0.8f, gh - 6f, 0.8f), DownMats.Trim);
            var wall = new GameObject("ClearWall"); wall.transform.SetParent(g, false);
            wall.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * (DownCeiling - DownFloor) / 2f, turn);
            wall.AddComponent<BoxCollider>().size = new Vector3(3f, DownCeiling - DownFloor, len);
        }

        static void OverlapReport(Transform what, Transform root, string label)
        {
            Physics.SyncTransforms();
            foreach (var bc in what.GetComponentsInChildren<BoxCollider>())
                foreach (var c in Physics.OverlapBox(bc.bounds.center, bc.bounds.extents * 0.98f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(root) && c.bounds.max.y > DownFloor + 0.3f && !c.name.StartsWith("Wall_") && !c.name.StartsWith("Pillar") && !c.name.StartsWith("Floor"))
                    { SRep.Add($"NOT clear: {label} {bc.transform.parent.name}/{bc.name} meets {PathOf(c.transform)}"); break; }
        }

        /// <summary>A Roam monster (one of the Monsters prefabs, the bedroom cave's look and size) standing on what is under
        /// <paramref name="at"/>, kept inside <paramref name="cave"/>. A spot with something solid in the body is moved in
        /// small steps within the cave; one with no clear spot is reported and left out. <paramref name="onLine"/>: the cave is
        /// a strip on a line (the Flat Zone's lane): its z is set so the body's middle keeps to that line.</summary>
        static bool Monster(Transform parent, string piece, string name, Vector3 at, Bounds cave, StairwaySettings s, bool onLine = false)
        {
            var pre = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPieces + piece + ".prefab");
            if (pre == null) { SRep.Add($"NOT placed: {name} (no {MonsterPieces}{piece}: run the monsters' maker)"); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pre, parent); go.name = name;
            go.transform.localScale = Vector3.one * s.monsterScale;
            var cc = go.GetComponent<CharacterController>();
            float r = cc != null ? cc.radius * s.monsterScale : 1f;
            if (onLine) { var mid = cave.center; cave.SetMinMax(new Vector3(cave.min.x, cave.min.y, mid.z - r), new Vector3(cave.max.x, cave.max.y, mid.z + r)); }
            Physics.SyncTransforms();
            string why = "no floor"; bool ok = false;
            for (int k = 0; k < 16 && !ok; k++)
            {
                Vector3 tryAt = at + (k == 0 ? Vector3.zero : new Vector3(Mathf.Cos(k * 2.4f), 0f, Mathf.Sin(k * 2.4f)) * (1.5f * k));
                if (onLine) tryAt.z = cave.center.z;
                tryAt.x = Mathf.Clamp(tryAt.x, cave.min.x + r, Mathf.Max(cave.min.x + r, cave.max.x - r));
                tryAt.z = Mathf.Clamp(tryAt.z, cave.min.z + r, Mathf.Max(cave.min.z + r, cave.max.z - r));
                bool floor = false; float fy = tryAt.y;
                foreach (var h in Physics.RaycastAll(tryAt + Vector3.up * 8f, Vector3.down, 16f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    if (!h.collider.transform.IsChildOf(go.transform)) { floor = true; fy = h.point.y; break; }
                if (!floor) { why = "no floor"; continue; }
                go.transform.SetPositionAndRotation(new Vector3(tryAt.x, fy, tryAt.z), Quaternion.LookRotation(onLine ? Vector3.back : Vector3.right));
                var b = B(go); go.transform.position += Vector3.up * (fy + 0.02f - b.min.y); b = B(go);
                Physics.SyncTransforms();
                var hit = Physics.OverlapBox(b.center + Vector3.up * 0.2f, new Vector3(b.extents.x * 0.9f, Mathf.Max(0.05f, b.extents.y - 0.3f), b.extents.z * 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                    .FirstOrDefault(c => !c.transform.IsChildOf(go.transform) && c.gameObject.layer != Layers.CarGuard);
                if (hit != null) { why = "inside " + PathOf(hit.transform); continue; }
                ok = true;
            }
            if (!ok) { SRep.Add($"NOT placed: {name} near {at}: {why}"); Object.DestroyImmediate(go); return false; }
            var so = new SerializedObject(go.GetComponent<DarkMonster>());
            so.FindProperty("mode").enumValueIndex = (int)DarkMonster.Mode.Roam;
            so.FindProperty("cave").boundsValue = cave;
            so.FindProperty("caveBack").vector3Value = new Vector3(cave.center.x, go.transform.position.y, cave.center.z);
            so.FindProperty("laneFrom").vector3Value = go.transform.position;
            so.FindProperty("laneTo").vector3Value = go.transform.position;
            so.FindProperty("laneHalfWidth").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Log.AppendLine($"5. {name} ({piece}) at {go.transform.position}, keeps to x {cave.min.x:F1}..{cave.max.x:F1}, z {cave.min.z:F1}..{cave.max.z:F1}");
            return true;
        }
    }
}
#endif
