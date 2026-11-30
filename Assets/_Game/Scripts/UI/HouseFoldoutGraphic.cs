using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>Draws the explored house as isometric paper cutaways, without rendering live rooms or uncovering fogged sheets.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed partial class HouseFoldoutGraphic : MaskableGraphic
    {
        // Detailed Greybox cutaways; other room sheets share the same projection in the atlas partial.
        private const float HallStart = -60f, HopStart = -32f, HopEnd = -28.5f, GapStart = 68f, GapEnd = 73.5f, BridgeStart = 172f, BridgeEnd = 206f;
        private const float HallZ = -150f, HallNear = -160f, HallFar = -140f, TallNear = -196f;
        private const float TallStart = 232f, HallEnd = 281f, ShelfStart = 263f, ShelfTop = 40f;
        private const float RoomWest = 30f, RoomEast = 483.5f, RoomSouth = -330f, RoomNorth = 60f, EntryGateX = 141.5f, EntryGateZ = -61.5f;
        private const float RoomFloor = -160f, StairX = 270f, StairZ = 6f, StairLane = 30f, StairTread = 10f;
        private const int Steps = 21;
        private const float StairRise = 130f / Steps, StairEnd = StairX + Steps * StairTread;
        private const float BookStart = -22f, BoxEnd = 21.4f, BoxTop = 12.17f;
        private const float LandingHalfWidth = 10f;
        private const float GridStep = 56f, DashLength = 10f, DashPeriod = 18f;
        private const float MarkerMoveSquared = 0.16f, HeadingChangeSquared = 0.0001f, FlatHeadingSquared = 0.0001f;

        // Orthonormal screen axes: yaw 25 degrees, pitch 30 degrees, with +X always to the right.
        private static readonly Vector3 Across = new Vector3(0.90631f, 0f, -0.42262f);
        private static readonly Vector3 Up = new Vector3(0.21131f, 0.86603f, 0.45315f);
        private static readonly Vector3 HallOrigin = new Vector3((HallStart + HallEnd) * 0.5f, 0f, HallZ);
        private static readonly Vector3 RoomOrigin = new Vector3((RoomWest + RoomEast) * 0.5f, RoomFloor, -135f);
        private static readonly Vector3 Drop = new Vector3((GapStart + GapEnd) * 0.5f, 0f, HallZ);
        private static readonly Vector3 Landing = new Vector3(232f, -149.17f, -228f); // CP_Landing minus its 3-unit offset
        private static readonly Vector3 StairTop = new Vector3(475f, -26f, StairLane); // CP_StairTop minus its 2-unit offset
        private static readonly Vector3 TallExit = new Vector3(235.5f, 0f, -180f); // TallEndHole/Climbed projected onto its floor
        private static readonly float[] Ropes = { 24.98f, 30.18f, 35.38f, 40.58f };

        private static readonly Color32 Ink = new Color32(24, 16, 37, 255);
        private static readonly Color32 Shadow = new Color32(15, 10, 26, 155);
        private static readonly Color32 Grid = new Color32(111, 84, 145, 37);
        private static readonly Color32 Rule = new Color32(112, 92, 142, 160);
        private static readonly Color32 QuietPaper = new Color32(62, 51, 80, 255);
        private static readonly Color32 HallPaper = new Color32(134, 112, 199, 255);
        private static readonly Color32 HallShade = new Color32(80, 59, 121, 255);
        private static readonly Color32 HallBack = new Color32(91, 70, 150, 255);
        private static readonly Color32 Wood = new Color32(170, 110, 86, 255);
        private static readonly Color32 WoodSide = new Color32(102, 61, 66, 255);
        private static readonly Color32 Trim = new Color32(217, 159, 116, 255);
        private static readonly Color32 Sage = new Color32(109, 146, 132, 255);
        private static readonly Color32 Rose = new Color32(169, 110, 144, 255);
        private static readonly Color32 Denim = new Color32(75, 96, 155, 255);

        internal enum Note { FlatZone, SprintGap, TallEnd, Landing, Stairway, Count }

        internal readonly struct Layout
        {
            internal readonly float Width;
            internal readonly bool Upstairs, Expanded;
            private readonly Vector2 hall, room;
            private readonly float hallScale, roomScale;

            internal Layout(float width, bool upstairs, bool expanded)
            {
                Width = width;
                Upstairs = upstairs;
                Expanded = expanded;
                float fit = Mathf.Lerp(1f, 1.13f, Mathf.InverseLerp(1192f, 1512f, width));
                hall = expanded ? new Vector2(-width * 0.17f, 80f) : new Vector2(0f, -31f);
                room = expanded ? new Vector2(width * 0.16f, -118f) : new Vector2(0f, -80f);
                hallScale = (expanded ? 1.48f : 2.35f) * fit;
                roomScale = (expanded ? 0.76f : 1.04f) * fit;
            }

            internal Vector2 At(bool upper, Vector3 world) => upper
                ? hall + Project(world - HallOrigin) * hallScale
                : room + Project(world - RoomOrigin) * roomScale;

            internal bool GetNote(Note note, out Vector2 anchor, out Vector2 label)
            {
                bool upper = (int)note <= (int)Note.TallEnd;
                anchor = label = Vector2.zero;
                if (!Expanded && Upstairs != upper) return false;
                switch (note)
                {
                    case Note.FlatZone:
                        anchor = At(true, new Vector3(9f, BoxTop, HallNear));
                        label = anchor + (Expanded ? new Vector2(-30f, 81f) : new Vector2(-24f, 91f));
                        break;
                    case Note.SprintGap:
                        anchor = At(true, Drop);
                        label = anchor + (Expanded ? new Vector2(-65f, -112f) : new Vector2(52f, -92f));
                        break;
                    case Note.TallEnd:
                        anchor = At(true, TallExit);
                        label = anchor + (Expanded ? new Vector2(140f, -66f) : new Vector2(17f, -90f));
                        break;
                    case Note.Landing:
                        anchor = At(false, Landing);
                        label = anchor + (Expanded ? new Vector2(-42f, -99f) : new Vector2(52f, -112f));
                        break;
                    case Note.Stairway:
                        anchor = At(false, StairTop);
                        label = anchor + (Expanded ? new Vector2(112f, 85f) : new Vector2(96f, 66f));
                        break;
                    default:
                        return false;
                }
                // Leave the heading strip and the discovered route footer unobstructed at every supported aspect.
                label.y = Mathf.Clamp(label.y, -242f, 192f);
                label.x = Mathf.Clamp(label.x, -Width * 0.5f + 104f, Width * 0.5f - 104f);
                return true;
            }

            internal float Emphasis(bool upper) => upper == Upstairs ? 1f : Expanded ? 0.60f : 0.39f;
        }

        private Layout layout;
        private bool hasLayout, hasPlayer;
        private Vector2 playerPoint, bodyBearing, cameraBearing;

        // Discovery and the visible marker use a single scene-aware location classification.
        private static Vector3 CutawaySurface(Vector3 world, bool upper)
        {
            Vector3 surface = world;
            if (upper)
            {
                surface.y = world.x >= ShelfStart && world.y >= ShelfTop - 3f ? ShelfTop
                    : world.x >= BookStart && world.x <= BoxEnd ? Mathf.Clamp(world.y, 0f, BoxTop) : 0f;
            }
            else
            {
                bool stairs = world.x >= StairX && world.z >= StairZ;
                bool cushion = Mathf.Abs(world.x - Landing.x) <= LandingHalfWidth && Mathf.Abs(world.z - Landing.z) <= LandingHalfWidth;
                surface.y = stairs ? Mathf.Clamp(world.y, RoomFloor, StairTop.y) : cushion && world.y >= Landing.y - 2f ? Landing.y : RoomFloor;
            }
            return surface;
        }

        private static Vector2 Project(Vector3 world) => new Vector2(Vector3.Dot(Across, world), Vector3.Dot(Up, world));

        private static Vector2 Bearing(Vector3 forward)
        {
            forward.y = 0f;
            return forward.sqrMagnitude >= FlatHeadingSquared ? Project(forward).normalized : Vector2.zero;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!hasLayout) return;
            DrawBoard(mesh);
            if (!knownSheet) { DrawFoggedPaper(mesh); return; }
            if (detailedCutaway)
            {
                if (layout.Expanded && layout.Upstairs) DrawRoom(mesh);
                if (layout.Upstairs || layout.Expanded) DrawHall(mesh);
                if (!layout.Upstairs) DrawRoom(mesh);
                if (layout.Expanded) DrawLinks(mesh);
                DrawNotes(mesh);
            }
            else DrawAtlasRoom(mesh);
            if (hasPlayer) DrawMarker(mesh);
        }

        private void DrawBoard(VertexHelper mesh)
        {
            Rect rect = rectTransform.rect;
            const float inset = 22f, mark = 17f;
            for (float x = -Mathf.Floor(rect.width / (2f * GridStep)) * GridStep; x <= rect.xMax - 18f; x += GridStep)
                if (x >= rect.xMin + 18f) Line(mesh, new Vector2(x, rect.yMin + 14f), new Vector2(x, rect.yMax - 14f), 1f, Grid);
            for (float y = -Mathf.Floor(rect.height / (2f * GridStep)) * GridStep; y <= rect.yMax - 14f; y += GridStep)
                if (y >= rect.yMin + 14f) Line(mesh, new Vector2(rect.xMin + 14f, y), new Vector2(rect.xMax - 14f, y), 1f, Grid);
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            {
                Vector2 p = new Vector2(x * (rect.width * 0.5f - inset), y * (rect.height * 0.5f - inset));
                Line(mesh, p, p - new Vector2(x * mark, 0f), 2f, Rule);
                Line(mesh, p, p - new Vector2(0f, y * mark), 2f, Rule);
            }
            // The view owns the marker legend and heading strip; only the paper grid belongs to this mesh.
        }

        private void DrawHall(VertexHelper mesh)
        {
            const float floorThickness = 4f;
            ShadowOnFloor(mesh, true, HallStart, HallEnd, HallNear, HallFar, 0f);
            Box(mesh, true, HallStart, HopStart, HallNear, HallFar, -floorThickness, 0f, HallPaper, HallShade);
            Box(mesh, true, HopEnd, GapStart, HallNear, HallFar, -floorThickness, 0f, HallPaper, HallShade);
            Box(mesh, true, GapEnd, BridgeStart, HallNear, HallFar, -floorThickness, 0f, HallPaper, HallShade);
            Box(mesh, true, BridgeEnd, TallStart, HallNear, HallFar, -floorThickness, 0f, HallBack, HallShade);
            Box(mesh, true, BridgeStart, BridgeEnd, HallZ - 2f, HallZ + 2f, -2f, 0f, Trim, WoodSide);
            Box(mesh, true, TallStart, HallEnd, TallNear, HallFar, -floorThickness, 0f, HallPaper, HallShade);

            Box(mesh, true, HallStart, GapStart, HallFar - 1f, HallFar, 0f, 11f, HallBack, HallShade);
            Box(mesh, true, GapEnd, TallStart, HallFar - 1f, HallFar, 0f, 11f, HallBack, HallShade);
            Box(mesh, true, TallStart, HallEnd, HallFar - 1f, HallFar, 0f, 18f, HallBack, HallShade);
            Box(mesh, true, ShelfStart, HallEnd, TallNear + 3f, HallFar - 2f, 0f, ShelfTop, HallBack, HallShade);
            Box(mesh, true, 4f, BoxEnd, HallZ - 7f, HallZ + 7f, 0f, BoxTop, Trim, WoodSide);
            const int books = 11;
            for (int i = books - 1; i >= 0; --i)
            {
                float x0 = Mathf.Lerp(BookStart, 4f, (float)i / books);
                float x1 = Mathf.Lerp(BookStart, 4f, (i + 1f) / books);
                Color32 cover = i % 3 == 0 ? Rose : i % 3 == 1 ? Sage : Denim;
                Box(mesh, true, x0, x1, HallZ - 5f, HallZ + 5f, 0f, BoxTop * (i + 1f) / books, cover, HallShade);
            }
            foreach (float x in Ropes)
            {
                Vector2 top = layout.At(true, new Vector3(x, 18f, HallZ));
                Vector2 foot = layout.At(true, new Vector3(x - 0.8f, 4f, HallZ));
                Line(mesh, top, foot, 2.7f, Tone(true, Trim));
                Diamond(mesh, top, 3.2f, Tone(true, PixelKit.Gold));
            }
            Vector3 edge = new Vector3(TallStart + 0.25f, 0.25f, TallExit.z);
            Line(mesh, layout.At(true, edge - Vector3.forward * 5f), layout.At(true, edge + Vector3.forward * 5f),
                3f, Tone(true, PixelKit.Gold));
        }

        private void DrawRoom(VertexHelper mesh)
        {
            // The closed kitchen and entry gates aren't explorable rooms. Cut those corners out of the paper, too.
            ShadowOnFloor(mesh, false, RoomWest, RoomEast, RoomSouth, EntryGateZ, RoomFloor);
            ShadowOnFloor(mesh, false, EntryGateX, RoomEast, EntryGateZ, RoomNorth, RoomFloor);
            Box(mesh, false, RoomWest, RoomEast, RoomSouth, EntryGateZ, RoomFloor - 9f, RoomFloor, Wood, WoodSide);
            Box(mesh, false, EntryGateX, RoomEast, EntryGateZ, RoomNorth, RoomFloor - 9f, RoomFloor, Wood, WoodSide);
            for (float z = RoomSouth + 21f; z < RoomNorth; z += 21f)
                Line(mesh, layout.At(false, new Vector3(z > EntryGateZ ? EntryGateX : RoomWest, RoomFloor + 0.4f, z)),
                    layout.At(false, new Vector3(RoomEast, RoomFloor + 0.4f, z)), 1f, Tone(false, Trim));
            Box(mesh, false, EntryGateX, RoomEast, RoomNorth - 3f, RoomNorth, RoomFloor, RoomFloor + 13f, Sage, WoodSide);
            Box(mesh, false, RoomEast - 3f, RoomEast, RoomSouth, RoomNorth, RoomFloor, RoomFloor + 13f, Sage, WoodSide);

            FloorQuad(mesh, false, 141f, 259f, -278f, -168f, RoomFloor + 0.5f, Tone(false, Rose));
            Couch(mesh, 189f, -150f, true);
            Couch(mesh, 189f, -262f, false);
            Box(mesh, false, 171f, 207f, -215f, -193f, RoomFloor, RoomFloor + 14f, Trim, WoodSide);
            Box(mesh, false, Landing.x - LandingHalfWidth, Landing.x + LandingHalfWidth, Landing.z - LandingHalfWidth,
                Landing.z + LandingHalfWidth, RoomFloor, Landing.y, PixelKit.Cyan, Denim);
            // The blanket fort stands east of the couches. Show its folded fabric roof, not the blocked kitchen furniture.
            Vector3 west = new Vector3(326f, RoomFloor + 12f, -191f), east = new Vector3(404f, RoomFloor + 12f, -191f);
            Vector3 ridge = Vector3.up * 19f, hem = Vector3.forward * 27f;
            Box(mesh, false, 326f, 404f, -218f, -164f, RoomFloor, RoomFloor + 3f, Rose, HallShade);
            Quad(mesh, layout.At(false, west + hem), layout.At(false, east + hem), layout.At(false, east + ridge), layout.At(false, west + ridge), Tone(false, HallPaper));
            Quad(mesh, layout.At(false, west + ridge), layout.At(false, east + ridge), layout.At(false, east - hem), layout.At(false, west - hem), Tone(false, Rose));

            for (int i = Steps - 1; i >= 0; --i)
            {
                float x = StairX + i * StairTread;
                float top = RoomFloor + (i + 1) * StairRise;
                Box(mesh, false, x, x + StairTread, StairZ, RoomNorth - 0.5f, RoomFloor, top,
                    i % 2 == 0 ? Trim : Wood, WoodSide);
            }
            // North from the couch, turn east, then climb to the mouse hole. The tunnel is shown as a link, not a drivable line.
            Vector3 start = new Vector3(190f, RoomFloor + 2f, -112f);
            Vector3 corner = new Vector3(190f, RoomFloor + 2f, StairLane - 35f);
            Vector3 exit = new Vector3(225f, RoomFloor + 2f, StairLane);
            Vector3 foot = new Vector3(StairX, RoomFloor + 3f, StairLane);
            Vector2 p0 = layout.At(false, start), p1 = layout.At(false, corner);
            Vector2 p2 = layout.At(false, exit), p3 = layout.At(false, foot);
            Color track = Tone(false, PixelKit.Gold);
            Line(mesh, p0, p1, 3f, track);
            DrawCurve(mesh, p1, p1 + (p2 - p1) * 0.33f, p2 + (p1 - p2) * 0.17f, p2, 3f, track, false);
            Line(mesh, p2, p3, 3f, track);
            Line(mesh, p3, layout.At(false, StairTop), 4f, track);
        }

        private void Couch(VertexHelper mesh, float x, float z, bool north)
        {
            Box(mesh, false, x - 36f, x + 36f, z - 15f, z + 15f, RoomFloor, RoomFloor + 15f, Sage, WoodSide);
            float back = z + (north ? 11f : -11f);
            Box(mesh, false, x - 36f, x + 36f, back - 3f, back + 3f, RoomFloor + 15f, RoomFloor + 29f, Sage, WoodSide);
            for (float side = -1; side <= 1; side += 2)
            {
                float arm = x + side * 33f;
                Box(mesh, false, arm - 3f, arm + 3f, z - 13f, z + 13f, RoomFloor + 15f, RoomFloor + 22f, Sage, WoodSide);
            }
        }

        private void DrawLinks(VertexHelper mesh)
        {
            Vector2 drop = layout.At(true, Drop), land = layout.At(false, Landing);
            Vector2 stairs = layout.At(false, StairTop), tall = layout.At(true, TallExit);
            DrawLink(mesh, drop, drop + new Vector2(-14f, -174f), land + new Vector2(-170f, -42f), land, PixelKit.Cyan);
            if (tunnelCharted) DrawLink(mesh, stairs, stairs + new Vector2(-135f, 26f), tall + new Vector2(84f, -89f), tall, PixelKit.Gold);
        }

        private static void DrawLink(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            DrawCurve(mesh, a, b, c, d, 7f, Ink, false);
            DrawCurve(mesh, a, b, c, d, 3.4f, tint, true);
            Vector2 along = (d - c).normalized, perpendicular = new Vector2(-along.y, along.x);
            Vector2 basePoint = d - along * 13f;
            Triangle(mesh, d, basePoint + perpendicular * 6f, basePoint - perpendicular * 6f, tint);
        }

        private void DrawNotes(VertexHelper mesh)
        {
            for (int i = 0; i < (int)Note.Count; i++)
            {
                var note = (Note)i;
                if (!layout.GetNote(note, out Vector2 anchor, out Vector2 label)) continue;
                Color tint = note == Note.FlatZone ? PixelKit.Pink : note == Note.SprintGap || note == Note.Landing ? PixelKit.Cyan : PixelKit.Gold;
                Vector2 edge = label + new Vector2(0f, label.y < anchor.y ? 16f : -16f);
                Vector2 elbow = new Vector2(anchor.x, Mathf.Lerp(anchor.y, edge.y, 0.60f));
                // These leader lines are deliberately finer and quieter than the spread's dashed route links.
                Line(mesh, anchor, elbow, 2f, Rule);
                Line(mesh, elbow, edge, 2f, Rule);
                Diamond(mesh, anchor, 6.5f, Ink);
                Diamond(mesh, anchor, 4.3f, tint);
            }
        }

        private void DrawMarker(VertexHelper mesh)
        {
            // Keep the open view arrow outside the solid body dart even when they share a bearing.
            Diamond(mesh, playerPoint, 10f, Ink);
            Diamond(mesh, playerPoint, 6f, PixelKit.Cyan);
            if (bodyBearing != Vector2.zero) DrawBody(mesh, playerPoint, bodyBearing);
            if (cameraBearing != Vector2.zero) DrawCamera(mesh, playerPoint, cameraBearing);
        }

        internal static void DrawBody(VertexHelper mesh, Vector2 point, Vector2 along)
        {
            Vector2 side = new Vector2(-along.y, along.x);
            Triangle(mesh, point + along * 22f, point - along * 9f + side * 11f, point - along * 9f - side * 11f, Ink);
            Triangle(mesh, point + along * 17f, point - along * 6f + side * 7f, point - along * 6f - side * 7f, PixelKit.Cyan);
        }

        internal static void DrawCamera(VertexHelper mesh, Vector2 point, Vector2 along)
        {
            Vector2 side = new Vector2(-along.y, along.x);
            Vector2 tip = point + along * 37f, basePoint = point + along * 26f;
            Line(mesh, basePoint + side * 9f, tip, 7f, Ink);
            Line(mesh, basePoint - side * 9f, tip, 7f, Ink);
            Line(mesh, basePoint + side * 9f, tip, 3f, PixelKit.Gold);
            Line(mesh, basePoint - side * 9f, tip, 3f, PixelKit.Gold);
        }

        private Color Tone(bool upper, Color color) => Color.Lerp(QuietPaper, color, layout.Emphasis(upper));

        private void ShadowOnFloor(VertexHelper mesh, bool upper, float x0, float x1, float z0, float z1, float y)
        {
            Vector2 offset = new Vector2(0f, -12f);
            Quad(mesh, layout.At(upper, new Vector3(x0, y, z0)) + offset, layout.At(upper, new Vector3(x1, y, z0)) + offset,
                layout.At(upper, new Vector3(x1, y, z1)) + offset, layout.At(upper, new Vector3(x0, y, z1)) + offset, Shadow);
        }

        private void FloorQuad(VertexHelper mesh, bool upper, float x0, float x1, float z0, float z1, float y, Color tint)
        {
            Quad(mesh, layout.At(upper, new Vector3(x0, y, z0)), layout.At(upper, new Vector3(x1, y, z0)),
                layout.At(upper, new Vector3(x1, y, z1)), layout.At(upper, new Vector3(x0, y, z1)), tint);
        }

        private void Box(VertexHelper mesh, bool upper, float x0, float x1, float z0, float z1, float bottom, float top, Color face, Color side)
        {
            Vector2 a = layout.At(upper, new Vector3(x0, top, z0)), b = layout.At(upper, new Vector3(x1, top, z0));
            Vector2 c = layout.At(upper, new Vector3(x1, top, z1)), d = layout.At(upper, new Vector3(x0, top, z1));
            Vector2 bottomA = layout.At(upper, new Vector3(x0, bottom, z0));
            Vector2 down = bottomA - a;
            Quad(mesh, d, a, bottomA, d + down, Tone(upper, side));
            Quad(mesh, a, b, b + down, bottomA, Tone(upper, Color.Lerp(side, Ink, 0.20f)));
            Quad(mesh, a, b, c, d, Tone(upper, face));
            Color border = Tone(upper, Ink);
            Line(mesh, a, b, 1.4f, border);
            Line(mesh, b, c, 1.4f, border);
            Line(mesh, c, d, 1.4f, border);
            Line(mesh, d, a, 1.4f, border);
        }

        private static void DrawCurve(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color tint, bool dashed)
        {
            const int segments = 40;
            Vector2 previous = a;
            float distance = 0f;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments, u = 1f - t;
                Vector2 point = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
                float length = Vector2.Distance(point, previous);
                if (dashed && length > 0.001f)
                {
                    for (float start = 0f; start < length;)
                    {
                        float phase = (distance + start) % DashPeriod;
                        bool on = phase < DashLength;
                        float end = Mathf.Min(length, start + Mathf.Max(0.001f, (on ? DashLength : DashPeriod) - phase));
                        if (on) Line(mesh, Vector2.LerpUnclamped(previous, point, start / length),
                            Vector2.LerpUnclamped(previous, point, end / length), width, tint);
                        start = end;
                    }
                }
                else if (!dashed) Line(mesh, previous, point, width, tint);
                distance += length;
                previous = point;
            }
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            Vector2 along = b - a;
            if (along.sqrMagnitude < 0.00001f) return;
            Vector2 halfWidth = new Vector2(-along.y, along.x).normalized * (width * 0.5f);
            Quad(mesh, a + halfWidth, a - halfWidth, b - halfWidth, b + halfWidth, tint);
        }

        private static void Diamond(VertexHelper mesh, Vector2 p, float r, Color32 tint) =>
            Quad(mesh, p + Vector2.right * r, p + Vector2.up * r, p - Vector2.right * r, p - Vector2.up * r, tint);

        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
