using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    public sealed partial class HouseFoldoutGraphic
    {
        private const string HallId = "hallway", LivingId = "living-room", TunnelId = "stairway-tunnel";
        private const string PlayroomId = "playroom", WardrobeId = "wardrobe", RacewayId = "raceway";
        private const float ArtMidY = -40f, ReliefLimit = 0.17f, AtlasHeight = 359f;
        private const float LabelEdge = 146f, LabelSeparation = 65f, LabelTop = 155f, LabelBottom = -211f;
        private const float FogBankThickness = 3f, BookletPanel = 89f;
        private const int CoverFolds = 3, CoverStrokes = 7, StrokeSegments = 20, MaxLandmarks = 7;
        private static readonly string[] CutawayNoteNames = { "Flat Zone", "Sprint gap", "Tall end", "Glide landing", "Stairway" };
        private static readonly Color32 Meadow = new Color32(79, 128, 105, 255), Lilac = new Color32(131, 112, 161, 255);
        private static readonly Color32 Blueprint = new Color32(78, 108, 139, 255), Felt = new Color32(107, 124, 144, 255);
        private static readonly Color32 FogShadow = new Color32(50, 40, 68, 255), FogLit = new Color32(116, 99, 145, 255);
        private static readonly Color32 FogFold = new Color32(85, 71, 107, 255), FogEtch = new Color32(155, 138, 180, 255);

        // Plan samples simplified from the solo Raceway scene's baked 664-point RacePath, not the party variant.
        private static readonly Vector2[] RacewayLap =
        {
            new(-75, -80), new(53, -78), new(0, -55), new(83, -53), new(102, -47), new(123, -21),
            new(121, 14), new(107, 31), new(87, 39), new(49, 40), new(29, 31), new(16, 12), new(16, -12),
            new(29, -31), new(51, -40), new(72, -36), new(89, -19), new(94, 2), new(87, 23), new(69, 37),
            new(47, 39), new(26, 29), new(15, 10), new(16, -12), new(29, -31), new(49, -40), new(71, -36),
            new(87, -22), new(94, -2), new(88, 21), new(72, 36), new(55, 40), new(-75, 40), new(-101, 34),
            new(-129, 7), new(-134, -32), new(-127, -51), new(-112, -67)
        };
        private HouseAtlasCatalog.Area selectedArea;
        private bool knownSheet, detailedCutaway, tunnelCharted, playroomCharted, wardrobeCharted;
        private Vector2 atlasOrigin;
        private float atlasScale, maxRelief;
        private readonly Vector2[] notePoints = new Vector2[MaxLandmarks], noteCenters = new Vector2[MaxLandmarks];
        private readonly int[] noteOrder = new int[MaxLandmarks];
        private int noteCount;

        /// <summary>Composes the selected sheet. A sealed sheet never consults its landmarks or builds its mesh.</summary>
        internal void SetSheet(int selected, bool known, bool linkedPair, float width)
        {
            selectedArea = HouseAtlasCatalog.Areas[selected];
            knownSheet = known;
            hasLayout = true;
            hasPlayer = false;
            noteCount = 0;
            bool hall = selectedArea.Id == HallId;
            detailedCutaway = known && (hall || selectedArea.Id == LivingId);
            layout = new Layout(width, hall, detailedCutaway && linkedPair);
            if (known)
            {
                tunnelCharted = HouseAtlasDiscovery.HasVisited(TunnelId);
                playroomCharted = HouseAtlasDiscovery.HasVisited(PlayroomId);
                wardrobeCharted = HouseAtlasDiscovery.HasVisited(WardrobeId);
                if (!detailedCutaway) LayOutAtlasSheet(width);
            }
            SetVerticesDirty();
        }

        /// <summary>Shows the paused player's bearings only on their own charted sheet or its visible linked cutaway.</summary>
        internal void SetAtlasPlayer(string currentAreaId, Vector3 world, Vector3 body, Vector3 camera)
        {
            bool visible = knownSheet && (currentAreaId == selectedArea.Id ||
                (layout.Expanded && (currentAreaId == HallId || currentAreaId == LivingId)));
            Vector2 point = Vector2.zero;
            if (visible)
            {
                if (detailedCutaway)
                {
                    bool upper = currentAreaId == HallId;
                    point = layout.At(upper, CutawaySurface(world, upper));
                }
                else point = AtlasPoint(new Vector2(world.x, world.z)); // Plan position; flying or growing never slides the marker across the room.
            }
            Vector2 nextBody = visible ? Bearing(body) : Vector2.zero, nextEye = visible ? Bearing(camera) : Vector2.zero;
            if (hasPlayer == visible && (point - playerPoint).sqrMagnitude < MarkerMoveSquared &&
                (nextBody - bodyBearing).sqrMagnitude < HeadingChangeSquared && (nextEye - cameraBearing).sqrMagnitude < HeadingChangeSquared) return;
            hasPlayer = visible;
            playerPoint = point;
            bodyBearing = nextBody;
            cameraBearing = nextEye;
            SetVerticesDirty();
        }

        internal bool GetSheetNote(int index, out Vector2 labelPosition, out string labelText)
        {
            labelPosition = default;
            labelText = null;
            if (!knownSheet || index < 0) return false;
            if (detailedCutaway)
            {
                if (index >= CutawayNoteNames.Length || !layout.GetNote((Note)index, out _, out labelPosition)) return false;
                labelText = CutawayNoteNames[index];
                return true;
            }
            if (index >= noteCount) return false;
            labelPosition = noteCenters[index];
            // An actual door or cabinet may be visible from here; its destination is not inked in until visited.
            if (selectedArea.Id == RacewayId && index == 4 && !playroomCharted) labelText = "Return door";
            else if (selectedArea.Id == PlayroomId && index == 4 && !wardrobeCharted) labelText = "Tall cabinet";
            else if (selectedArea.Id == TunnelId && index == 4 && !HouseAtlasDiscovery.HasVisited(HallId)) labelText = "Tunnel mouth";
            else labelText = selectedArea.Landmarks[index].Name;
            return true;
        }

        private void LayOutAtlasSheet(float width)
        {
            Rect floor = selectedArea.Footprint;
            atlasOrigin = floor.center;
            maxRelief = Mathf.Max(floor.width, floor.height) * ReliefLimit;
            float relief = 0f;
            foreach (var mark in selectedArea.Landmarks) relief = Mathf.Max(relief, Mathf.Min(mark.Height, maxRelief));
            float extentX = Across.x * floor.width - Across.z * floor.height;
            float extentY = Up.x * floor.width + Up.z * floor.height;
            atlasScale = Mathf.Min(width * 0.56f / extentX, AtlasHeight / (extentY + Up.y * relief));
            noteCount = Mathf.Min(selectedArea.Landmarks.Length, MaxLandmarks);
            for (int i = 0; i < noteCount; i++)
            {
                var mark = selectedArea.Landmarks[i];
                notePoints[i] = AtlasPoint(mark.Center, mark.Height);
                noteOrder[i] = i;
            }
            // Put the westernmost labels on one margin and the easternmost on the other, sorting each rail from top to bottom.
            SortNotes(0, noteCount, true);
            int leftCount = (noteCount + 1) / 2;
            PlaceNotes(0, leftCount, LabelEdge - width * 0.5f);
            PlaceNotes(leftCount, noteCount, width * 0.5f - LabelEdge);
        }

        private void SortNotes(int start, int end, bool byX)
        {
            for (int i = start + 1; i < end; i++)
            {
                int key = noteOrder[i], at = i;
                while (at > start && (byX ? notePoints[noteOrder[at - 1]].x > notePoints[key].x : notePoints[noteOrder[at - 1]].y < notePoints[key].y))
                { noteOrder[at] = noteOrder[at - 1]; at--; }
                noteOrder[at] = key;
            }
        }

        private void PlaceNotes(int start, int end, float railX)
        {
            SortNotes(start, end, false);
            float ceiling = LabelTop;
            for (int i = start; i < end; i++)
            {
                int mark = noteOrder[i];
                float y = Mathf.Clamp(notePoints[mark].y, LabelBottom + (end - i - 1) * LabelSeparation, ceiling);
                noteCenters[mark] = new Vector2(railX, y);
                ceiling = y - LabelSeparation;
            }
        }

        private Vector2 AtlasPoint(Vector2 xz, float relief = 0f)
        {
            Vector2 delta = xz - atlasOrigin;
            return new Vector2(0f, ArtMidY) + Project(new Vector3(delta.x, Mathf.Min(relief, maxRelief), delta.y)) * atlasScale;
        }

        private void AtlasBox(VertexHelper mesh, Vector2 center, Vector2 size, float bottom, float top, Color32 face, Color32 side)
        {
            Vector2 half = size * 0.5f;
            Vector2 a = AtlasPoint(center - half, top), c = AtlasPoint(center + half, top);
            Vector2 b = AtlasPoint(center + new Vector2(half.x, -half.y), top), d = AtlasPoint(center + new Vector2(-half.x, half.y), top);
            Vector2 down = AtlasPoint(center, bottom) - AtlasPoint(center, top);
            Quad(mesh, d, a, a + down, d + down, side);
            Quad(mesh, a, b, b + down, a + down, Color.Lerp(side, Ink, 0.22f));
            Quad(mesh, a, b, c, d, face);
            Line(mesh, a, b, 1.4f, Ink); Line(mesh, b, c, 1.4f, Ink);
            Line(mesh, c, d, 1.4f, Ink); Line(mesh, d, a, 1.4f, Ink);
        }

        private void DrawAtlasRoom(VertexHelper mesh)
        {
            Rect floor = selectedArea.Footprint;
            if (selectedArea.Id == TunnelId) DrawTunnelPlan(mesh);
            else
            {
                Color32 paper = selectedArea.Id switch
                {
                    "backyard" => Meadow, "colour-corner" => Felt, "window-sill" => Lilac,
                    "wardrobe" => Wood, "workshop" => Blueprint, "raceway" => Denim, "playroom" => HallPaper, _ => Rose
                };
                float thickness = Mathf.Min(floor.width, floor.height) * 0.025f;
                AtlasBox(mesh, floor.center, floor.size, -thickness, 0f, paper, Color.Lerp(paper, Ink, 0.50f));
                const int rulingCount = 11;
                for (int i = 1; i < rulingCount; i++)
                {
                    float z = Mathf.Lerp(floor.yMin, floor.yMax, (float)i / rulingCount);
                    Line(mesh, AtlasPoint(new Vector2(floor.xMin, z)), AtlasPoint(new Vector2(floor.xMax, z)), 1f,
                        Color.Lerp(paper, Ink, 0.14f));
                }
            }
            if (selectedArea.Id == RacewayId)
            {
                Vector2 last = AtlasPoint(RacewayLap[RacewayLap.Length - 1]);
                foreach (Vector2 sample in RacewayLap)
                {
                    Vector2 point = AtlasPoint(sample);
                    Line(mesh, last, point, 10f, Ink);
                    Line(mesh, last, point, 5f, Trim);
                    last = point;
                }
            }
            for (int i = 0; i < selectedArea.Landmarks.Length; i++) DrawLandmark(mesh, selectedArea.Id, i, selectedArea.Landmarks[i]);
            for (int i = 0; i < noteCount; i++)
            {
                Vector2 point = notePoints[i], center = noteCenters[i];
                float direction = Mathf.Sign(center.x);
                Vector2 elbow = new Vector2(center.x - direction * 122f, center.y);
                Line(mesh, point, elbow, 2f, Rule);
                Line(mesh, elbow, center, 2f, Rule);
                Diamond(mesh, point, 5.5f, Ink); Diamond(mesh, point, 3.2f, PixelKit.Gold);
            }
        }

        // The tunnel is a narrow run with three bends, not the rectangle that bounds it on the page.
        private void DrawTunnelPlan(VertexHelper mesh)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                float width = pass == 0 ? 13f : 8f;
                Color32 color = pass == 0 ? QuietPaper : Trim;
                Vector2 last = AtlasPoint(new Vector2(483.5f, 30f));
                void To(Vector2 world)
                {
                    Vector2 p = AtlasPoint(world);
                    Line(mesh, last, p, width, color); last = p;
                }
                void Arc(float cx, float cz, float startDegrees, float endDegrees)
                {
                    const int arcSteps = 14;
                    const float radius = 35f;
                    for (int i = 0; i <= arcSteps; i++)
                    {
                        float angle = Mathf.Lerp(startDegrees, endDegrees, (float)i / arcSteps) * Mathf.Deg2Rad;
                        To(new Vector2(cx + Mathf.Cos(angle) * radius, cz + Mathf.Sin(angle) * radius));
                    }
                }
                Arc(489.5f, 65f, -90f, 90f);
                Arc(55f, 65f, 90f, 180f);
                Arc(55f, -145f, 180f, 270f);
                To(new Vector2(232f, -180f));
            }
        }

        // A single neutral engraving for every unknown sheet: even its outline contains no information about the room.
        private static void DrawFoggedPaper(VertexHelper mesh)
        {
            const float left = -CoverFolds * BookletPanel * 0.5f, foot = -136f, head = 55f, ridge = 17f;
            for (int panel = 0; panel < CoverFolds; panel++)
            {
                float x = left + panel * BookletPanel, rise = panel % 2 == 0 ? ridge : 0f, end = ridge - rise;
                Vector2 a = new Vector2(x, foot + rise), b = new Vector2(x + BookletPanel, foot + end);
                Vector2 c = new Vector2(b.x, head + end), d = new Vector2(a.x, head + rise);
                Vector2 offset = new Vector2(5f, -9f);
                Quad(mesh, a + offset, b + offset, c + offset, d + offset, FogShadow);
                Quad(mesh, a, b, c, d, panel == 1 ? FogFold : FogLit);
                Line(mesh, a, d, 2f, FogEtch);
                for (int row = 1; row <= CoverStrokes; row++)
                {
                    Vector2 previous = default;
                    for (int step = 0; step <= StrokeSegments; step++)
                    {
                        float u = (float)step / StrokeSegments, global = panel + u;
                        float wisp = Mathf.Sin(global * 4.4f + row * 0.56f) * 9f + Mathf.Sin(global * 8f - row * 0.39f) * 4f;
                        Vector2 p = new Vector2(x + u * BookletPanel, Mathf.Lerp(foot, head, (float)row / (CoverStrokes + 1)) + Mathf.Lerp(rise, end, u) + wisp);
                        if (step > 0) Line(mesh, previous, p, FogBankThickness, panel == 1 ? FogLit : FogEtch);
                        previous = p;
                    }
                }
            }
            Vector2 seal = new Vector2(0f, -32f);
            Diamond(mesh, seal, 28f, Ink); Diamond(mesh, seal, 24f, FogEtch); Diamond(mesh, seal, 20f, FogFold);
            Line(mesh, seal + new Vector2(-7f, 5f), seal + new Vector2(-4f, 10f), 3f, PixelKit.Cream);
            Line(mesh, seal + new Vector2(-4f, 10f), seal + new Vector2(5f, 10f), 3f, PixelKit.Cream);
            Line(mesh, seal + new Vector2(5f, 10f), seal + new Vector2(7f, 4f), 3f, PixelKit.Cream);
            Line(mesh, seal + new Vector2(7f, 4f), seal + Vector2.down * 3f, 3f, PixelKit.Cream);
            Diamond(mesh, seal + Vector2.down * 9f, 2.5f, PixelKit.Cream);
        }
    }
}
