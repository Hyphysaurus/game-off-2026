using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Authored solo atlas. Footprints are world X/Z drawing extents, not a walkability or progression check.</summary>
    internal static class HouseAtlasCatalog
    {
        private const string Greybox = "Greybox", RacewayScene = "Raceway", ColourCornerScene = "ColourCorner", WorkshopScene = "Workshop";
        private const string Upstairs = "Upstairs", Downstairs = "Downstairs", Outside = "Outside", Playgrounds = "Playgrounds";
        private const string Bedroom = "bedroom", Hallway = "hallway", Playroom = "playroom", Wardrobe = "wardrobe", Window = "window-sill";
        private const string LivingRoom = "living-room", StairwayTunnel = "stairway-tunnel", Backyard = "backyard";
        private const string Raceway = "raceway", ColourCorner = "colour-corner", Workshop = "workshop";
        private const float UpperFloor = 0f, LowerFloor = -160f, UpperCeiling = 130f, LowerCeiling = -30f;
        private const float SillFloor = 41.145f, GroundAllowance = 1f;
        private const float HallShaftStart = 232f, HallLowCeiling = 14f;
        private const float SprintGapWest = 68f, SprintGapEast = 73.5f, BridgeGapWest = 172f, BridgeGapEast = 206f;
        private const float EntryGateEdgeX = 141.5f, EntryGateEdgeZ = -61.5f;
        private const float StairwellWest = 421.5f, StairwellEast = 483.5f, StairwellSouth = -3.5f, StairwellNorth = 58.5f, StairwellLid = -8f;
        private const float YardHouseEdge = 22.5f, YardGroundStart = 60f;
        private const float TunnelFloor = -26f, TunnelHalfWidth = 5.6f, TunnelBendRadius = 35f;
        private const float TunnelBelowDeck = 1.6f, TunnelHeadroom = 9.5f;
        private const float TunnelEntryZ = 30f, TunnelNorthBendX = 489.5f, TunnelNorthBendZ = 65f, TunnelNorthRunZ = 100f;
        private const float TunnelWestBendX = 55f, TunnelWestRunX = 20f, TunnelSouthBendZ = -145f, TunnelSouthRunZ = -180f;
        private const float TunnelHallMouthX = 232f;
        private const float SandboxHalf = 260f, ColourCornerHalf = 65f;
        private const int RoomPriority = 0, RoutePriority = 1;

        internal sealed class Area
        {
            internal readonly string Id, Name, Group, Scene;
            internal readonly Rect Footprint;
            internal readonly float Floor;
            internal readonly Landmark[] Landmarks;
            // Outgoing physical or portal routes, including gated routes. A one-way route does not imply a return.
            internal readonly string[] Neighbours;
            internal readonly int Priority;

            private readonly float minY, maxY;
            private readonly Func<Vector3, bool> withinPlayableShape;

            internal Area(string id, string name, string group, string scene, Rect footprint, float floor, float minY, float maxY,
                Landmark[] landmarks, string[] neighbours, Func<Vector3, bool> withinPlayableShape = null, int priority = RoomPriority)
            {
                Id = id;
                Name = name;
                Group = group;
                Scene = scene;
                Footprint = footprint;
                Floor = floor;
                Landmarks = landmarks;
                Neighbours = neighbours;
                this.minY = minY;
                this.maxY = maxY;
                this.withinPlayableShape = withinPlayableShape;
                Priority = priority;
            }

            internal bool Contains(Vector3 point) => point.y >= minY && point.y <= maxY &&
                InRange(point.x, Footprint.xMin, Footprint.xMax) && InRange(point.z, Footprint.yMin, Footprint.yMax) &&
                (withinPlayableShape == null || withinPlayableShape(point));
        }

        internal readonly struct Landmark
        {
            internal readonly string Name;
            internal readonly Vector2 Center, Size;
            internal readonly float Height;

            // Illustration dimensions in world units: X/Z center and plan size, with a relief height above the sheet floor.
            internal Landmark(string name, float x, float z, float width, float depth, float height)
            {
                Name = name;
                Center = new Vector2(x, z);
                Size = new Vector2(width, depth);
                Height = height;
            }
        }

        // Stairway Run's sloped south leg, read as (world X, deck Y) at its authored track joints.
        private static readonly Vector2[] TunnelRise =
        {
            new(TunnelWestBendX, TunnelFloor), new(62.946f, -25.071f), new(70.730f, -23.226f), new(130.928f, -1.316f),
            new(138.713f, 0.529f), new(146.658f, 1.458f), new(TunnelHallMouthX, 1.458f)
        };

        // Floor tiles and route shells in the saved scenes are the source of truth; builder extents alone include blocked space.
        internal static readonly Area[] Areas =
        {
            // The starting toy box and the under-bed cave both lie inside the bedroom, not in separate rooms.
            new(Bedroom, "Bedroom", Upstairs, Greybox, Footprint(-130f, -130f, 130f, 130f),
                UpperFloor, UpperFloor - GroundAllowance, UpperCeiling,
                new Landmark[]
                {
                    new("Toy box", 0f, -20f, 30f, 24f, 15f),
                    new("Bed", 98.8f, 0f, 61f, 108f, 24f),
                    new("Claw machine", -96.8f, 96.5f, 29f, 28f, 25f),
                    new("Toy door", -15f, -128f, 8f, 4f, 5f)
                }, new[] { Hallway }),

            // R3 includes the low approach from the bedroom, the two drop entries and the tall exit shaft.
            new(Hallway, "Hallway", Upstairs, Greybox, Footprint(-60f, -196f, 281f, -140f),
                UpperFloor, LowerCeiling, UpperCeiling,
                new Landmark[]
                {
                    new("Book steps", 0f, -150f, 39f, 12f, 12f),
                    new("Sprint gap", 70.75f, -150f, 5.5f, 20f, 1f),
                    new("Charge core", 162f, -145f, 5f, 5f, 4f),
                    new("Pencil bridge", 189f, -150f, 34f, 7f, 1f),
                    new("Tall shelf", 272f, -168f, 18f, 56f, 40f)
                }, new[] { LivingRoom, Wardrobe, Playroom, StairwayTunnel }, InHallway),

            new(Playroom, "Playroom", Upstairs, Greybox, Footprint(285f, -302.5f, 675f, YardHouseEdge),
                UpperFloor, UpperFloor - GroundAllowance, UpperCeiling,
                new Landmark[]
                {
                    new("Glider desk", 340f, -4f, 60f, 44f, 36f),
                    new("Army fort", 605f, -28f, 100f, 78f, 17f),
                    new("Race track", 480f, -160f, 103f, 72f, 2f),
                    new("Updraft fan", 562.5f, -120.1f, 27f, 27f, 16f),
                    new("Wardrobe", 650f, -265f, 44f, 58f, 36f)
                }, new[] { Hallway, Wardrobe, Window, Raceway, ColourCorner }),

            // The wardrobe was moved next to the house. Use the world bounds of the climb,
            // including the entry and last landing, rather than the old prefab's local space.
            new(Wardrobe, "Wardrobe", Upstairs, Greybox, Footprint(279.5f, -489.2f, 475.5f, -368.2f),
                UpperFloor, UpperFloor - GroundAllowance, 170f,
                new Landmark[]
                {
                    new("First scarf", 318f, -429.35f, 8f, 4f, 40f),
                    new("Shoe boxes", 379f, -414f, 75f, 17f, 12f),
                    new("Hat boxes", 452f, -439f, 24f, 20f, 25f),
                    new("Second scarf", 331.3f, -450f, 6f, 8f, 24f),
                    new("Roof exit", 432f, -370.5f, 9f, 4f, 12f)
                }, new[] { Hallway, Playroom }),

            // This small R6 route wins only in the sill/lower-pane band, not on the playroom floor directly below.
            new(Window, "Window Sill", Upstairs, Greybox, Footprint(458f, 9.5f, 502f, 27.2f),
                SillFloor, SillFloor - GroundAllowance, 80f,
                new Landmark[]
                {
                    new("Sill", 480f, 16.5f, 44f, 12f, 2f),
                    new("Shift core", 468f, 16.5f, 4f, 4f, 4f),
                    new("Paper glider", 497.1f, 13.5f, 8f, 5f, 2f),
                    new("Window step", 484.7f, 18.7f, 6f, 5.8f, 9f)
                }, new[] { Playroom, Backyard }, priority: RoutePriority),

            // Gate_Kitchen excludes the kitchen and dining nook. The front hall is open to it since the great hall (D-0638).
            // DoorHome is still serialized, but its only opener (the Tan Splinter squad) is inactive.
            new(LivingRoom, "Living Room", Downstairs, Greybox, Footprint(30f, -330f, StairwellEast, YardGroundStart),
                LowerFloor, LowerFloor - GroundAllowance, StairwellLid,
                new Landmark[]
                {
                    new("Glide landing", 232f, -228f, 24f, 18f, 11f),
                    new("Coffee table", 189f, -205f, 65f, 46f, 21f),
                    new("Couch", 189f, -261.2f, 105f, 39f, 33f),
                    new("Blanket fort", 365f, -191f, 96f, 70f, 29f),
                    new("Stairway", 375f, 32.75f, 210f, 53.5f, 34f)
                }, new[] { StairwayTunnel }, InLivingRoom),

            // The car climb starts inside the living room. It becomes a distinct route at the mouse hole.
            new(StairwayTunnel, "Stairway Tunnel", Downstairs, Greybox,
                Footprint(TunnelWestRunX - TunnelHalfWidth, TunnelSouthRunZ - TunnelHalfWidth,
                    TunnelNorthBendX + TunnelBendRadius + TunnelHalfWidth, TunnelNorthRunZ + TunnelHalfWidth),
                TunnelFloor, TunnelFloor - TunnelBelowDeck, 11f,
                new Landmark[]
                {
                    new("Stairwell mouse hole", 486f, 30f, 10f, 13f, 9f),
                    new("North bend", 524f, 65f, 11f, 16f, 4f),
                    new("West run", 250f, 100f, 120f, 11f, 4f),
                    new("Uphill track", 102f, -180f, 90f, 11f, 14f),
                    new("Hall mouth", 229f, -180f, 6f, 13f, 9f)
                }, new[] { Hallway, LivingRoom }, InStairwayTunnel, RoutePriority),

            // Ground is y=-160. The pen and old course props, not the full 1000 x 765 scenery slab, define the sheet.
            new(Backyard, "Backyard", Outside, Greybox, Footprint(279f, YardHouseEdge, 681f, 533.5f),
                LowerFloor, LowerFloor - GroundAllowance, UpperCeiling,
                new Landmark[]
                {
                    new("Glide landing", 480f, 146f, 60f, 40f, 2f),
                    new("Grass maze", 480f, 251.5f, 64f, 52f, 12f),
                    new("Pond crossing", 480f, 340.5f, 34f, 34f, 2f),
                    new("Flowerbed", 375f, 412.5f, 70f, 40f, 6f),
                    new("Slatted gate", 480f, 497.5f, 370f, 10f, 26f)
                }, Array.Empty<string>(), point => point.z >= YardGroundStart || point.y >= LowerCeiling),

            // Standalone solo scenes. Stadium loads network players only; its embedded raceway is not the solo Raceway.
            new(Raceway, "Raceway", Playgrounds, RacewayScene, Square(SandboxHalf), UpperFloor, UpperFloor - GroundAllowance, UpperCeiling,
                new Landmark[]
                {
                    new("Starting grid", -61.5f, -80f, 25f, 22f, 10f),
                    new("Loop-the-loop", 27f, -66.5f, 57f, 29f, 33f),
                    new("Spiral climb", 54.2f, 0f, 98f, 98f, 33f),
                    new("West bend", -120f, -20f, 44f, 122f, 10f),
                    new("Door to playroom", -63f, -150.7f, 30f, 10f, 21f)
                }, new[] { Playroom }),

            new(ColourCorner, "Colour Corner", Playgrounds, ColourCornerScene, Square(ColourCornerHalf),
                UpperFloor, UpperFloor - GroundAllowance, UpperCeiling,
                new Landmark[]
                {
                    new("Paint mats", 0f, 0f, 51f, 51f, 1f),
                    new("Supply crate", -6f, 21f, 9f, 8f, 5f),
                    new("Rocket", -18f, 15f, 9f, 9f, 12f),
                    new("Castle", 13f, -13f, 16f, 13f, 9f),
                    new("Skittle targets", 8f, 12f, 12f, 12f, 6f)
                }, new[] { Playroom }),

            new(Workshop, "Workshop", Playgrounds, WorkshopScene, Square(SandboxHalf), UpperFloor, UpperFloor - GroundAllowance, UpperCeiling,
                new Landmark[]
                {
                    new("Garage", 120f, -200f, 65f, 43f, 28f),
                    new("Car cannon", -200f, -170f, 28f, 25f, 20f),
                    new("Practice targets", -100f, 120f, 58f, 18f, 10f),
                    new("Stunt lane", 190f, -95f, 22f, 110f, 16f),
                    new("Desk", 40f, 233.5f, 60f, 44f, 36f)
                }, Array.Empty<string>())
        };

        /// <summary>Gets the area containing a controlled body's world position, or null outside the charted volumes.</summary>
        internal static string Locate(string sceneName, Vector3 worldPosition)
        {
            Area match = null;
            foreach (Area area in Areas)
            {
                if (area.Scene == sceneName && (match == null || area.Priority > match.Priority) && area.Contains(worldPosition))
                    match = area;
            }
            return match?.Id;
        }

        /// <summary>Whether this Unity scene name has at least one solo atlas sheet.</summary>
        internal static bool SupportsScene(string sceneName)
        {
            foreach (Area area in Areas)
                if (area.Scene == sceneName) return true;
            return false;
        }

        /// <summary>Gets the atlas index of a stable area ID, or -1 when it is missing.</summary>
        internal static int IndexOf(string id)
        {
            for (int i = 0; i < Areas.Length; i++)
                if (Areas[i].Id == id) return i;
            return -1;
        }

        private static Rect Footprint(float west, float south, float east, float north) => Rect.MinMaxRect(west, south, east, north);
        private static Rect Square(float halfExtent) => Footprint(-halfExtent, -halfExtent, halfExtent, halfExtent);
        private static bool InRange(float value, float min, float max) => value >= min && value <= max;

        private static bool InHallway(Vector3 point)
        {
            if (point.x >= HallShaftStart) return point.y >= UpperFloor - GroundAllowance;
            bool highRoute = InRange(point.x, -20f, 66f);
            if (point.z < (highRoute ? -164f : -160f) || point.y > (highRoute ? 24f : HallLowCeiling)) return false;
            return point.y >= UpperFloor - GroundAllowance || InRange(point.x, SprintGapWest, SprintGapEast) ||
                InRange(point.x, BridgeGapWest, BridgeGapEast);
        }

        private static bool InLivingRoom(Vector3 point)
        {
            if (point.y > LowerCeiling)
                return point.x >= StairwellWest && InRange(point.z, StairwellSouth, StairwellNorth);
            return point.x >= EntryGateEdgeX || point.z <= EntryGateEdgeZ;
        }

        private static bool InStairwayTunnel(Vector3 point)
        {
            if (InRange(point.z, TunnelSouthRunZ - TunnelHalfWidth, TunnelSouthRunZ + TunnelHalfWidth) &&
                InRange(point.x, TunnelWestBendX, TunnelHallMouthX))
            {
                for (int i = 1; i < TunnelRise.Length; i++)
                {
                    Vector2 start = TunnelRise[i - 1], end = TunnelRise[i];
                    if (point.x > end.x) continue;
                    return InTunnelHeight(point.y, Mathf.Lerp(start.y, end.y, Mathf.InverseLerp(start.x, end.x, point.x)));
                }
            }

            if (!InTunnelHeight(point.y, TunnelFloor)) return false;
            return (InRange(point.x, StairwellEast, TunnelNorthBendX) && Mathf.Abs(point.z - TunnelEntryZ) <= TunnelHalfWidth) ||
                (point.x >= TunnelNorthBendX && InTunnelBend(point, TunnelNorthBendX, TunnelNorthBendZ)) ||
                (InRange(point.x, TunnelWestBendX, TunnelNorthBendX) && Mathf.Abs(point.z - TunnelNorthRunZ) <= TunnelHalfWidth) ||
                (point.x <= TunnelWestBendX && point.z >= TunnelNorthBendZ && InTunnelBend(point, TunnelWestBendX, TunnelNorthBendZ)) ||
                (Mathf.Abs(point.x - TunnelWestRunX) <= TunnelHalfWidth && InRange(point.z, TunnelSouthBendZ, TunnelNorthBendZ)) ||
                (point.x <= TunnelWestBendX && point.z <= TunnelSouthBendZ && InTunnelBend(point, TunnelWestBendX, TunnelSouthBendZ));
        }

        private static bool InTunnelHeight(float y, float deckY) => InRange(y, deckY - TunnelBelowDeck, deckY + TunnelHeadroom);

        private static bool InTunnelBend(Vector3 point, float centerX, float centerZ)
        {
            float dx = point.x - centerX, dz = point.z - centerZ;
            float inner = TunnelBendRadius - TunnelHalfWidth, outer = TunnelBendRadius + TunnelHalfWidth;
            return InRange(dx * dx + dz * dz, inner * inner, outer * outer);
        }
    }
}
