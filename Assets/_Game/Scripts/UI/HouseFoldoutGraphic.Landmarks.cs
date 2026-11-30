using UnityEngine;
using UnityEngine.UI;
using Landmark = ShiftJam.HouseAtlasCatalog.Landmark;

namespace ShiftJam
{
    public sealed partial class HouseFoldoutGraphic
    {
        private const int IconCircleSteps = 12, IconRaceSteps = 20, IconSpiralSteps = 28;
        private const float IconTurn = 2f * Mathf.PI;
        private static readonly Color32 IconCream = new Color32(250, 227, 197, 255);
        private static readonly Color32 IconGlass = new Color32(58, 120, 146, 255);
        private static readonly Color32 IconWater = new Color32(65, 158, 184, 255);
        private static readonly Color32 IconGrass = new Color32(83, 123, 107, 255);
        private static readonly Color32 IconTarmac = new Color32(76, 63, 97, 255);

        private void DrawLandmark(VertexHelper mesh, string areaId, int index, HouseAtlasCatalog.Landmark mark)
        {
            // Match HouseAtlasCatalog's authored order, not the display labels (which may change).
            switch (areaId)
            {
                case "bedroom":
                    switch (index)
                    {
                        case 0: IconToyBox(mesh, mark); break;
                        case 1: IconBed(mesh, mark); break;
                        case 2: IconClawCabinet(mesh, mark); break;
                        case 3: IconDoor(mesh, mark, Rose, WoodSide); break;
                    }
                    break;
                case "playroom":
                    switch (index)
                    {
                        case 0: IconDesk(mesh, mark, true); break;
                        case 1: IconFort(mesh, mark, false); break;
                        case 2: IconToyTrack(mesh, mark); break;
                        case 3: IconFan(mesh, mark); break;
                        case 4: IconWardrobe(mesh, mark); break;
                    }
                    break;
                case "wardrobe":
                    switch (index)
                    {
                        case 0: IconBookStairs(mesh, mark); break;
                        case 1: IconShelf(mesh, mark); break;
                        case 2: IconPillow(mesh, mark, 0f, 0f, 0.48f, 0.45f, 0.815f, 1f); break;
                        case 3: IconFlashlight(mesh, mark); break;
                        case 4: IconCore(mesh, mark, 0.647f); break;
                    }
                    break;
                case "window-sill":
                    switch (index)
                    {
                        case 0: IconSill(mesh, mark); break;
                        case 1: IconCore(mesh, mark, 0.4f); break;
                        case 2: IconGlider(mesh, mark, 0.78f, 1f); break;
                        case 3: IconWindowStep(mesh, mark); break;
                    }
                    break;
                case "stairway-tunnel":
                    switch (index)
                    {
                        case 0: IconPortal(mesh, mark, Wood, WoodSide); break;
                        case 1: IconBend(mesh, mark, false); break;
                        case 2: IconLocalTrack(mesh, mark, false); break;
                        case 3: IconLocalTrack(mesh, mark, true); break;
                        case 4: IconPortal(mesh, mark, HallPaper, HallShade); break;
                    }
                    break;
                case "backyard":
                    switch (index)
                    {
                        case 0: IconLanding(mesh, mark); break;
                        case 1: IconMaze(mesh, mark); break;
                        case 2: IconPond(mesh, mark); break;
                        case 3: IconFlowerbed(mesh, mark); break;
                        case 4: IconGate(mesh, mark); break;
                    }
                    break;
                case "raceway":
                    switch (index)
                    {
                        case 0: IconStartingGrid(mesh, mark); break;
                        case 1: IconLoop(mesh, mark); break;
                        case 2: IconSpiral(mesh, mark); break;
                        case 3: IconBend(mesh, mark, true); break;
                        case 4: IconDoor(mesh, mark, HallPaper, HallShade); break;
                    }
                    break;
                case "colour-corner":
                    switch (index)
                    {
                        case 0: IconPaintMats(mesh, mark); break;
                        case 1: IconCrate(mesh, mark); break;
                        case 2: IconRocket(mesh, mark); break;
                        case 3: IconFort(mesh, mark, true); break;
                        case 4: IconSkittles(mesh, mark); break;
                    }
                    break;
                case "workshop":
                    switch (index)
                    {
                        case 0: IconGarage(mesh, mark); break;
                        case 1: IconCannon(mesh, mark); break;
                        case 2: IconTargets(mesh, mark); break;
                        case 3: IconStuntLane(mesh, mark); break;
                        case 4: IconDesk(mesh, mark, false); break;
                    }
                    break;
            }
        }

        // All helpers use footprint fractions of the full size (±.5) and relief fractions of Height (0–1).
        private Vector2 IconAt(in Landmark mark, float x, float z, float y) =>
            AtlasPoint(mark.Center + new Vector2(x * mark.Size.x, z * mark.Size.y), y * mark.Height);

        private Vector2 IconAt(in Landmark mark, Vector2 point, float y) => IconAt(mark, point.x, point.y, y);

        private void IconBlock(VertexHelper mesh, in Landmark mark, float x, float z, float width, float depth,
            float bottom, float top, Color32 face, Color32 side) =>
            AtlasBox(mesh, mark.Center + new Vector2(x * mark.Size.x, z * mark.Size.y),
                new Vector2(width * mark.Size.x, depth * mark.Size.y), bottom * mark.Height, top * mark.Height, face, side);

        private void IconTop(VertexHelper mesh, in Landmark mark, float x0, float x1, float z0, float z1, float y, Color32 tint) =>
            Quad(mesh, IconAt(mark, x0, z0, y), IconAt(mark, x1, z0, y), IconAt(mark, x1, z1, y), IconAt(mark, x0, z1, y), tint);

        private void IconFront(VertexHelper mesh, in Landmark mark, float x0, float x1, float z, float bottom, float top, Color32 tint) =>
            Quad(mesh, IconAt(mark, x0, z, top), IconAt(mark, x1, z, top), IconAt(mark, x1, z, bottom), IconAt(mark, x0, z, bottom), tint);

        private static Vector2 IconPolar(float angle, float radiusX, float radiusZ) =>
            new Vector2(radiusX * Mathf.Cos(angle), radiusZ * Mathf.Sin(angle));

        private void IconOval(VertexHelper mesh, in Landmark mark, float x, float z, float y, float radiusX, float radiusZ, Color32 tint)
        {
            Vector2 center = new Vector2(x, z);
            int start = mesh.currentVertCount;
            mesh.AddVert(IconAt(mark, center, y), tint, Vector2.zero);
            for (int step = 0; step < IconCircleSteps; step++)
                mesh.AddVert(IconAt(mark, center + IconPolar(IconTurn * step / IconCircleSteps, radiusX, radiusZ), y), tint, Vector2.zero);
            for (int step = 0; step < IconCircleSteps; step++)
                mesh.AddTriangle(start, start + 1 + step, start + 1 + (step + 1) % IconCircleSteps);
        }

        private void IconRound(VertexHelper mesh, in Landmark mark, float x, float z, float bottom, float top,
            float radiusX, float radiusZ, float taper, Color32 face, Color32 side)
        {
            Vector2 center = new Vector2(x, z);
            Vector2 previous = new Vector2(radiusX, 0f);
            for (int step = 1; step <= IconCircleSteps; step++)
            {
                Vector2 next = IconPolar(IconTurn * step / IconCircleSteps, radiusX, radiusZ);
                Vector2 a = IconAt(mark, center + previous, bottom), b = IconAt(mark, center + next, bottom);
                Vector2 c = IconAt(mark, center + next * taper, top), d = IconAt(mark, center + previous * taper, top);
                if (IconFacing(a, b, d) > 0f)
                    Quad(mesh, a, b, c, d, step > IconCircleSteps * 2 / 3 ? Color32.Lerp(side, Ink, 0.20f) : side);
                previous = next;
            }
            if (taper > 0f) IconOval(mesh, mark, x, z, top, radiusX * taper, radiusZ * taper, face);
        }

        private static float IconFacing(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        private void IconBadge(VertexHelper mesh, in Landmark mark, float x, float z, float y, float radiusX, float radiusY, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(IconAt(mark, x, z, y), tint, Vector2.zero);
            for (int step = 0; step < IconCircleSteps; step++)
            {
                Vector2 point = IconPolar(IconTurn * step / IconCircleSteps, radiusX, radiusY);
                mesh.AddVert(IconAt(mark, x + point.x, z, y + point.y), tint, Vector2.zero);
            }
            for (int step = 0; step < IconCircleSteps; step++)
                mesh.AddTriangle(start, start + 1 + step, start + 1 + (step + 1) % IconCircleSteps);
        }

        private void IconBurst(VertexHelper mesh, in Landmark mark, float x, float z, float y, float radiusX, float radiusZ, Color32 tint)
        {
            const int points = 10;
            Vector2 center = new Vector2(x, z);
            int start = mesh.currentVertCount;
            mesh.AddVert(IconAt(mark, center, y), tint, Vector2.zero);
            for (int step = 0; step < points; step++)
            {
                float radius = step % 2 == 0 ? 1f : 0.49f;
                Vector2 point = center + IconPolar(IconTurn * step / points, radiusX * radius, radiusZ * radius);
                mesh.AddVert(IconAt(mark, point, y), tint, Vector2.zero);
            }
            for (int step = 0; step < points; step++)
                mesh.AddTriangle(start, start + 1 + step, start + 1 + (step + 1) % points);
        }

        private void IconToyBox(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.94f, 0.84f, 0f, 0.51f, Trim, WoodSide);
            IconTop(mesh, mark, -0.39f, 0.39f, -0.33f, 0.33f, 0.51f, Ink);
            Quad(mesh, IconAt(mark, -0.46f, 0.29f, 0.51f), IconAt(mark, 0.46f, 0.29f, 0.51f),
                IconAt(mark, 0.46f, 0.49f, 1f), IconAt(mark, -0.46f, 0.49f, 1f), Wood);
            Quad(mesh, IconAt(mark, -0.38f, 0.32f, 0.57f), IconAt(mark, 0.38f, 0.32f, 0.57f),
                IconAt(mark, 0.38f, 0.46f, 0.91f), IconAt(mark, -0.38f, 0.46f, 0.91f), Trim);
            IconBlock(mesh, mark, 0.18f, 0.14f, 0.28f, 0.26f, 0.51f, 0.75f, PixelKit.Cyan, Denim);
            IconRound(mesh, mark, -0.18f, 0.03f, 0.51f, 0.80f, 0.16f, 0.19f, 0.69f, PixelKit.Gold, Wood);
            IconFront(mesh, mark, -0.43f, 0.43f, -0.421f, 0.10f, 0.39f, Rose);
            IconFront(mesh, mark, -0.085f, 0.085f, -0.422f, 0.26f, 0.43f, PixelKit.Gold);
        }

        private void IconBed(VertexHelper mesh, in Landmark mark)
        {
            IconLegs(mesh, mark, 0.42f, 0.40f, 0.09f, 0.09f, 0.41f);
            IconBlock(mesh, mark, 0f, 0.44f, 0.96f, 0.12f, 0.23f, 1f, Trim, WoodSide);
            IconBlock(mesh, mark, 0f, -0.02f, 0.95f, 0.9f, 0.39f, 0.61f, Wood, WoodSide);
            IconBlock(mesh, mark, 0f, -0.02f, 0.87f, 0.86f, 0.61f, 0.74f, IconCream, Trim);
            IconBlock(mesh, mark, 0f, -0.17f, 0.9f, 0.57f, 0.63f, 0.79f, Denim, HallShade);
            IconTop(mesh, mark, -0.42f, 0.42f, 0.024f, 0.107f, 0.79f, HallPaper);
            IconTop(mesh, mark, -0.38f, 0.38f, -0.28f, -0.25f, 0.79f, HallPaper);
            IconTop(mesh, mark, -0.02f, 0.02f, -0.42f, 0.024f, 0.79f, HallPaper);
            IconPillow(mesh, mark, 0.22f, 0.27f, 0.19f, 0.115f, 0.74f, 0.91f, false);
            IconPillow(mesh, mark, -0.22f, 0.27f, 0.19f, 0.115f, 0.74f, 0.91f, false);
        }

        private void IconPillow(VertexHelper mesh, in Landmark mark, float x, float z, float radiusX, float radiusZ,
            float bottom, float top, bool bounce = true)
        {
            IconRound(mesh, mark, x, z, bottom, top, radiusX, radiusZ, 0.75f, bounce ? Rose : IconCream, bounce ? HallShade : Trim);
            if (bounce) IconBurst(mesh, mark, x, z, top, radiusX * 0.42f, radiusZ * 0.46f, PixelKit.Pink);
        }

        private void IconClawCabinet(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0.04f, 0.84f, 0.83f, 0f, 0.32f, Rose, HallShade);
            IconBlock(mesh, mark, 0f, 0.09f, 0.78f, 0.69f, 0.32f, 0.89f, IconGlass, Denim);
            IconFront(mesh, mark, -0.35f, 0.35f, -0.256f, 0.34f, 0.86f, IconCream);
            IconFront(mesh, mark, -0.30f, 0.30f, -0.257f, 0.39f, 0.82f, IconGlass);
            IconFront(mesh, mark, -0.034f, 0.034f, -0.258f, 0.665f, 0.82f, Ink);
            Quad(mesh, IconAt(mark, -0.025f, -0.258f, 0.71f), IconAt(mark, -0.17f, -0.258f, 0.61f),
                IconAt(mark, -0.11f, -0.258f, 0.53f), IconAt(mark, -0.080f, -0.258f, 0.62f), IconCream);
            Quad(mesh, IconAt(mark, 0.025f, -0.258f, 0.71f), IconAt(mark, 0.080f, -0.258f, 0.62f),
                IconAt(mark, 0.11f, -0.258f, 0.53f), IconAt(mark, 0.17f, -0.258f, 0.61f), IconCream);
            IconBadge(mesh, mark, -0.18f, -0.259f, 0.44f, 0.09f, 0.05f, PixelKit.Gold);
            IconBadge(mesh, mark, 0.08f, -0.259f, 0.46f, 0.08f, 0.06f, PixelKit.Pink);
            IconBlock(mesh, mark, 0f, 0.08f, 0.88f, 0.74f, 0.88f, 1f, Rose, HallShade);
            IconFront(mesh, mark, -0.28f, 0.28f, -0.291f, 0.91f, 0.97f, PixelKit.Pink);
            IconBlock(mesh, mark, -0.18f, -0.39f, 0.10f, 0.10f, 0.32f, 0.42f, PixelKit.Gold, Wood);
            IconFront(mesh, mark, -0.14f, 0.14f, -0.376f, 0.09f, 0.18f, Ink);
        }

        private void IconDoor(VertexHelper mesh, in Landmark mark, Color32 paint, Color32 shade)
        {
            IconBlock(mesh, mark, 0f, -0.11f, 0.96f, 0.78f, 0f, 0.13f, Trim, WoodSide);
            IconBlock(mesh, mark, 0f, 0.08f, 0.84f, 0.44f, 0.13f, 1f, paint, shade);
            IconFront(mesh, mark, -0.35f, 0.35f, -0.141f, 0.13f, 0.91f, Ink);
            IconFront(mesh, mark, -0.29f, 0.29f, -0.142f, 0.15f, 0.85f, paint);
            IconFront(mesh, mark, -0.20f, 0.20f, -0.143f, 0.57f, 0.75f, IconGlass);
            IconFront(mesh, mark, 0.15f, 0.24f, -0.143f, 0.38f, 0.46f, PixelKit.Gold);
        }

        private void IconLegs(VertexHelper mesh, in Landmark mark, float x, float z, float width, float depth, float top)
        {
            IconBlock(mesh, mark, x, z, width, depth, 0f, top, Wood, WoodSide);
            IconBlock(mesh, mark, -x, z, width, depth, 0f, top, Wood, WoodSide);
            IconBlock(mesh, mark, x, -z, width, depth, 0f, top, Wood, WoodSide);
            IconBlock(mesh, mark, -x, -z, width, depth, 0f, top, Wood, WoodSide);
        }

        private void IconDesk(VertexHelper mesh, in Landmark mark, bool glider)
        {
            IconLegs(mesh, mark, 0.39f, 0.37f, 0.13f, 0.13f, 0.77f);
            IconBlock(mesh, mark, -0.20f, -0.30f, 0.48f, 0.33f, 0.52f, 0.78f, Wood, WoodSide);
            IconFront(mesh, mark, -0.37f, -0.03f, -0.466f, 0.59f, 0.72f, Trim);
            IconFront(mesh, mark, -0.24f, -0.16f, -0.467f, 0.63f, 0.67f, Ink);
            IconBlock(mesh, mark, 0f, 0f, 0.98f, 0.98f, 0.77f, 0.85f, Trim, WoodSide);
            if (glider)
            {
                IconGlider(mesh, mark, 0.87f, 1f);
                return;
            }

            IconBlock(mesh, mark, 0.23f, 0.11f, 0.31f, 0.41f, 0.85f, 0.9f, Denim, HallShade);
            IconTop(mesh, mark, 0.11f, 0.29f, 0.02f, 0.22f, 0.9f, IconCream);
            IconRound(mesh, mark, -0.25f, 0.19f, 0.85f, 1f, 0.10f, 0.13f, 1f, PixelKit.Gold, Wood);
            IconOval(mesh, mark, -0.25f, 0.19f, 1f, 0.055f, 0.083f, WoodSide);
        }

        private void IconGlider(VertexHelper mesh, in Landmark mark, float low, float high)
        {
            Vector2 tip = IconAt(mark, 0.46f, -0.14f, high), crease = IconAt(mark, -0.18f, -0.03f, high);
            Triangle(mesh, tip, IconAt(mark, -0.43f, 0.37f, low), crease, IconCream);
            Triangle(mesh, tip, crease, IconAt(mark, -0.41f, -0.39f, low), PixelKit.Cyan);
            Triangle(mesh, tip, IconAt(mark, -0.07f, -0.04f, low), crease, Denim);
        }

        private void IconFort(VertexHelper mesh, in Landmark mark, bool castle)
        {
            Color32 cap = castle ? (Color32)PixelKit.Pink : Sage;
            Color32 wall = castle ? HallPaper : Wood;
            Color32 shadow = castle ? HallShade : WoodSide;
            IconBlock(mesh, mark, 0f, 0f, 0.96f, 0.96f, 0f, 0.13f, castle ? Denim : IconGrass, QuietPaper);
            IconBlock(mesh, mark, 0f, 0.34f, 0.79f, 0.14f, 0.13f, 0.61f, cap, shadow);
            IconTower(mesh, mark, 0.35f, 0.34f, 1f, cap, wall, shadow, castle);
            IconTower(mesh, mark, -0.35f, 0.34f, 1f, cap, wall, shadow, castle);
            IconBlock(mesh, mark, 0.35f, 0f, 0.14f, 0.63f, 0.13f, 0.54f, cap, shadow);
            IconBlock(mesh, mark, -0.35f, 0f, 0.14f, 0.63f, 0.13f, 0.54f, cap, shadow);
            IconTop(mesh, mark, -0.12f, 0.12f, -0.48f, -0.17f, 0.13f, castle ? HallPaper : Trim);
            IconBlock(mesh, mark, 0f, -0.34f, 0.52f, 0.13f, 0.42f, 0.64f, cap, shadow);
            IconTower(mesh, mark, 0.35f, -0.33f, 0.87f, cap, wall, shadow, castle);
            IconTower(mesh, mark, -0.35f, -0.33f, 0.87f, cap, wall, shadow, castle);
        }

        private void IconTower(VertexHelper mesh, in Landmark mark, float x, float z, float top, Color32 cap, Color32 wall,
            Color32 shadow, bool castle)
        {
            if (castle)
            {
                float eave = top - 0.31f;
                IconRound(mesh, mark, x, z, 0.13f, eave, 0.108f, 0.111f, 1f, wall, shadow);
                IconRound(mesh, mark, x, z, eave, top, 0.128f, 0.132f, 0f, cap, cap);
                return;
            }

            IconBlock(mesh, mark, x, z, 0.21f, 0.22f, 0.13f, top - 0.15f, wall, shadow);
            IconBlock(mesh, mark, x - 0.077f, z, 0.084f, 0.23f, top - 0.15f, top, cap, shadow);
            IconBlock(mesh, mark, x + 0.077f, z, 0.084f, 0.23f, top - 0.15f, top, cap, shadow);
            IconFront(mesh, mark, x - 0.025f, x + 0.025f, z - 0.111f, top - 0.46f, top - 0.26f, Ink);
        }

        private void IconToyTrack(VertexHelper mesh, in Landmark mark)
        {
            IconOval(mesh, mark, 0f, 0f, 0.08f, 0.49f, 0.48f, WoodSide);
            IconOval(mesh, mark, 0f, 0f, 0.32f, 0.47f, 0.46f, IconTarmac);
            IconOval(mesh, mark, 0f, 0f, 0.34f, 0.32f, 0.27f, Trim);
            IconOval(mesh, mark, 0f, 0f, 0.35f, 0.28f, 0.23f, IconGrass);
            for (int step = 0; step < IconCircleSteps; step++)
            {
                float angle = IconTurn * step / IconCircleSteps;
                IconRibbon(mesh, mark, IconPolar(angle, 0.41f, 0.38f), IconPolar(angle, 0.39f, 0.35f), 0.36f,
                    IconPolar(angle + 0.15f, 0.41f, 0.38f), IconPolar(angle + 0.15f, 0.39f, 0.35f), 0.36f, 0f, IconCream, Ink);
            }
            IconBlock(mesh, mark, 0f, -0.36f, 0.06f, 0.17f, 0.32f, 1f, PixelKit.Gold, Wood);
        }

        private void IconFan(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.79f, 0.79f, 0f, 0.21f, HallPaper, HallShade);
            IconRound(mesh, mark, 0f, 0f, 0.21f, 0.78f, 0.48f, 0.48f, 0.97f, IconGlass, Denim);
            IconOval(mesh, mark, 0f, 0f, 0.79f, 0.385f, 0.385f, Ink);
            for (int blade = 0; blade < 3; blade++)
            {
                float angle = IconTurn * blade / 3f;
                Quad(mesh, IconAt(mark, IconPolar(angle - 0.50f, 0.075f, 0.075f), 0.80f),
                    IconAt(mark, IconPolar(angle + 0.23f, 0.365f, 0.365f), 0.80f),
                    IconAt(mark, IconPolar(angle + 0.82f, 0.34f, 0.34f), 0.80f),
                    IconAt(mark, IconPolar(angle + 0.46f, 0.105f, 0.105f), 0.80f), IconCream);
            }
            IconRound(mesh, mark, 0f, 0f, 0.80f, 1f, 0.12f, 0.12f, 0.75f, PixelKit.Gold, Wood);
        }

        private void IconWardrobe(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.87f, 0.84f, 0f, 0.89f, Wood, WoodSide);
            IconBlock(mesh, mark, 0f, 0f, 0.99f, 0.98f, 0.89f, 1f, Trim, WoodSide);
            IconFront(mesh, mark, -0.38f, 0.38f, -0.422f, 0.08f, 0.86f, Ink);
            for (int door = -1; door <= 1; door += 2)
            {
                float x = door * 0.187f;
                IconFront(mesh, mark, x - 0.169f, x + 0.169f, -0.424f, 0.11f, 0.83f, Trim);
                IconFront(mesh, mark, x - 0.131f, x + 0.131f, -0.425f, 0.18f, 0.75f, Wood);
                x = door * 0.058f;
                IconFront(mesh, mark, x - 0.021f, x + 0.021f, -0.427f, 0.41f, 0.53f, PixelKit.Gold);
            }
        }

        private void IconBookStairs(VertexHelper mesh, in Landmark mark)
        {
            const int books = 5;
            for (int book = books - 1; book >= 0; book--)
            {
                float x = (book + 0.5f) / books - 0.5f, top = (book + 1f) / books;
                Color32 spine = book % 3 == 0 ? Rose : book % 3 == 1 ? Denim : Sage;
                IconBlock(mesh, mark, x, 0f, 0.198f, 0.90f, 0f, top, spine, HallShade);
                IconFront(mesh, mark, x - 0.070f, x + 0.070f, -0.452f, 0.04f, top - 0.044f, IconCream);
                IconFront(mesh, mark, x - 0.067f, x + 0.060f, -0.453f, top * 0.45f, top * 0.45f + 0.021f, Trim);
            }
        }

        private void IconShelf(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0.44f, 0.07f, 0.09f, 0.80f, 0f, 0.86f, Trim, WoodSide);
            IconBlock(mesh, mark, -0.44f, 0.07f, 0.09f, 0.80f, 0f, 0.86f, Trim, WoodSide);
            IconBlock(mesh, mark, 0f, 0.36f, 0.94f, 0.20f, 0.24f, 0.86f, Wood, WoodSide);
            IconBlock(mesh, mark, 0f, 0f, 0.99f, 0.99f, 0.82f, 1f, Trim, WoodSide);
            for (int seam = -1; seam <= 1; seam++)
            {
                float x = seam * 0.25f;
                IconTop(mesh, mark, x - 0.004f, x + 0.004f, -0.467f, 0.467f, 1f, Wood);
            }
        }

        private void IconFlashlight(VertexHelper mesh, in Landmark mark)
        {
            IconTube(mesh, mark, -0.24f, 0.45f, 0f, 0.86f, 0.86f, 0.28f, 0.107f, Denim, Denim);
            IconTube(mesh, mark, -0.47f, -0.22f, 0f, 0.865f, 0.865f, 0.45f, 0.135f, Wood, Trim);
            IconTubeCap(mesh, mark, -0.473f, 0f, 0.865f, 0.32f, 0.091f, PixelKit.Gold);
            IconTubeCap(mesh, mark, -0.476f, 0f, 0.865f, 0.19f, 0.052f, IconCream);
        }

        private void IconTube(VertexHelper mesh, in Landmark mark, float nearX, float farX, float z, float nearY, float farY,
            float radiusZ, float radiusY, Color32 cap, Color32 shell)
        {
            Vector2 previous = new Vector2(radiusZ, 0f);
            for (int step = 1; step <= IconCircleSteps; step++)
            {
                Vector2 next = IconPolar(IconTurn * step / IconCircleSteps, radiusZ, radiusY);
                Vector2 a = IconAt(mark, nearX, z + previous.x, nearY + previous.y);
                Vector2 b = IconAt(mark, farX, z + previous.x, farY + previous.y);
                Vector2 c = IconAt(mark, farX, z + next.x, farY + next.y);
                Vector2 d = IconAt(mark, nearX, z + next.x, nearY + next.y);
                if (IconFacing(a, b, d) < 0f)
                    Quad(mesh, a, b, c, d, step > IconCircleSteps / 2 ? Color32.Lerp(shell, Ink, 0.28f) : shell);
                previous = next;
            }
            IconTubeCap(mesh, mark, nearX, z, nearY, radiusZ, radiusY, cap);
        }

        private void IconTubeCap(VertexHelper mesh, in Landmark mark, float x, float z, float y, float radiusZ, float radiusY, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(IconAt(mark, x, z, y), tint, Vector2.zero);
            for (int step = 0; step < IconCircleSteps; step++)
            {
                Vector2 point = IconPolar(IconTurn * step / IconCircleSteps, radiusZ, radiusY);
                mesh.AddVert(IconAt(mark, x, z + point.x, y + point.y), tint, Vector2.zero);
            }
            for (int step = 0; step < IconCircleSteps; step++)
                mesh.AddTriangle(start, start + 1 + step, start + 1 + (step + 1) % IconCircleSteps);
        }

        private void IconCore(VertexHelper mesh, in Landmark mark, float bottom)
        {
            float range = 1f - bottom, middle = bottom + range * 0.42f;
            IconBlock(mesh, mark, 0f, 0f, 0.91f, 0.85f, bottom, bottom + range * 0.16f, HallPaper, HallShade);
            Vector2 peak = IconAt(mark, 0f, 0f, 1f), foot = IconAt(mark, 0f, 0f, bottom + range * 0.16f);
            Vector2 left = IconAt(mark, -0.41f, 0f, middle), right = IconAt(mark, 0.41f, 0f, middle);
            Vector2 front = IconAt(mark, 0f, -0.39f, middle), back = IconAt(mark, 0f, 0.39f, middle);
            Triangle(mesh, peak, left, back, IconWater);
            Triangle(mesh, peak, back, right, HallPaper);
            Triangle(mesh, foot, left, front, Denim);
            Triangle(mesh, foot, front, right, IconGlass);
            Triangle(mesh, peak, left, front, PixelKit.Cyan);
            Triangle(mesh, peak, front, right, IconCream);
        }

        private void IconSill(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.98f, 0.99f, 0f, 0.76f, Trim, WoodSide);
            IconBlock(mesh, mark, 0f, 0.37f, 0.96f, 0.23f, 0.76f, 1f, IconCream, Wood);
            IconTop(mesh, mark, -0.47f, 0.47f, -0.36f, -0.30f, 0.76f, IconCream);
        }

        private void IconWindowStep(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.94f, 0.94f, 0.13f, 0.42f, Trim, WoodSide);
            IconBlock(mesh, mark, 0f, 0.10f, 0.85f, 0.70f, 0.42f, 0.72f, IconCream, Wood);
            IconBlock(mesh, mark, 0f, 0.20f, 0.76f, 0.48f, 0.72f, 1f, Trim, WoodSide);
        }

        private void IconPortal(VertexHelper mesh, in Landmark mark, Color32 paint, Color32 shade)
        {
            const float near = -0.43f, far = 0.43f, width = 0.47f, ridge = 0.25f, shoulder = 0.62f;
            Quad(mesh, IconAt(mark, -width, far, 0f), IconAt(mark, -width, near, 0f),
                IconAt(mark, -width, near, shoulder), IconAt(mark, -width, far, shoulder), shade);
            Quad(mesh, IconAt(mark, -width, far, shoulder), IconAt(mark, -width, near, shoulder),
                IconAt(mark, -ridge, near, 1f), IconAt(mark, -ridge, far, 1f), paint);
            Quad(mesh, IconAt(mark, -ridge, near, 1f), IconAt(mark, ridge, near, 1f),
                IconAt(mark, ridge, far, 1f), IconAt(mark, -ridge, far, 1f), Trim);
            IconArchFace(mesh, mark, near, width, ridge, 0f, shoulder, 1f, paint);
            IconArchFace(mesh, mark, near, 0.32f, 0.17f, 0.04f, 0.53f, 0.77f, Ink);
            IconFront(mesh, mark, -0.24f, 0.24f, near, 0.05f, 0.15f, shade);
        }

        private void IconArchFace(VertexHelper mesh, in Landmark mark, float z, float width, float ridge, float bottom,
            float shoulder, float top, Color32 tint)
        {
            IconFront(mesh, mark, -width, width, z, bottom, shoulder, tint);
            Quad(mesh, IconAt(mark, -width, z, shoulder), IconAt(mark, width, z, shoulder),
                IconAt(mark, ridge, z, top), IconAt(mark, -ridge, z, top), tint);
        }

        private void IconBend(VertexHelper mesh, in Landmark mark, bool raceway)
        {
            Vector2 center = raceway ? new Vector2(0.35f, 0f) : new Vector2(-0.40f, -0.40f);
            float outerX = 0.83f, outerZ = raceway ? 0.46f : 0.86f;
            float innerX = 0.55f, innerZ = raceway ? 0.30f : 0.53f;
            float start = raceway ? Mathf.PI * 0.5f : 0f, span = raceway ? Mathf.PI : Mathf.PI * 0.5f;
            int segments = raceway ? IconRaceSteps : IconCircleSteps;
            for (int step = 0; step < segments; step++)
            {
                float a = start + span * step / segments, b = start + span * (step + 1) / segments;
                IconRibbon(mesh, mark, center + IconPolar(a, outerX, outerZ), center + IconPolar(a, innerX, innerZ), 0.84f,
                    center + IconPolar(b, outerX, outerZ), center + IconPolar(b, innerX, innerZ), 0.84f,
                    0.63f, raceway ? IconTarmac : Wood, WoodSide);
                if (step % 2 == 0)
                    IconRibbon(mesh, mark, center + IconPolar(a, outerX - 0.072f, outerZ - 0.046f),
                        center + IconPolar(a, outerX - 0.135f, outerZ - 0.086f), 1f,
                        center + IconPolar(b, outerX - 0.072f, outerZ - 0.046f),
                        center + IconPolar(b, outerX - 0.135f, outerZ - 0.086f), 1f, 0f, raceway ? IconCream : Trim, Ink);
            }
        }

        private void IconRibbon(VertexHelper mesh, in Landmark mark, Vector2 outer0, Vector2 inner0, float y0,
            Vector2 outer1, Vector2 inner1, float y1, float thickness, Color32 face, Color32 side)
        {
            Vector2 a = IconAt(mark, outer0, y0), b = IconAt(mark, outer1, y1);
            Vector2 c = IconAt(mark, inner1, y1), d = IconAt(mark, inner0, y0);
            if (thickness > 0f)
            {
                Vector2 al = IconAt(mark, outer0, y0 - thickness), bl = IconAt(mark, outer1, y1 - thickness);
                if (IconFacing(al, bl, a) > 0f) Quad(mesh, a, b, bl, al, side);
                Vector2 cl = IconAt(mark, inner1, y1 - thickness), dl = IconAt(mark, inner0, y0 - thickness);
                if (IconFacing(cl, dl, c) > 0f) Quad(mesh, c, d, dl, cl, side);
            }
            Quad(mesh, a, b, c, d, face);
        }

        private void IconLocalTrack(VertexHelper mesh, in Landmark mark, bool uphill)
        {
            const int ties = 8;
            float low = uphill ? 0.12f : 0.75f, high = uphill ? 0.94f : low;
            IconDeck(mesh, mark, -0.48f, 0.48f, -0.40f, 0.40f, low, high, high, low, 0f, Wood, WoodSide);
            for (int tie = 0; tie < ties; tie++)
            {
                float t = (tie + 0.5f) / ties, x = Mathf.Lerp(-0.48f, 0.48f, t), y = Mathf.Lerp(low, high, t);
                IconTop(mesh, mark, x - 0.018f, x + 0.018f, -0.37f, 0.37f, y + 0.06f, Trim);
            }
            for (int rail = -1; rail <= 1; rail += 2)
            {
                float z = rail * 0.26f;
                Quad(mesh, IconAt(mark, -0.47f, z - 0.029f, low + 0.06f), IconAt(mark, 0.47f, z - 0.029f, high + 0.06f),
                    IconAt(mark, 0.47f, z + 0.029f, high + 0.06f), IconAt(mark, -0.47f, z + 0.029f, low + 0.06f), Ink);
            }
        }

        private void IconDeck(VertexHelper mesh, in Landmark mark, float x0, float x1, float z0, float z1,
            float nearLeft, float nearRight, float farRight, float farLeft, float bottom, Color32 face, Color32 side)
        {
            Vector2 a = IconAt(mark, x0, z0, nearLeft), b = IconAt(mark, x1, z0, nearRight);
            Vector2 c = IconAt(mark, x1, z1, farRight), d = IconAt(mark, x0, z1, farLeft);
            Vector2 footing = IconAt(mark, x0, z0, bottom);
            Quad(mesh, d, a, footing, IconAt(mark, x0, z1, bottom), side);
            Quad(mesh, a, b, IconAt(mark, x1, z0, bottom), footing, Color32.Lerp(side, Ink, 0.2f));
            Quad(mesh, a, b, c, d, face);
        }

        private void IconLanding(VertexHelper mesh, in Landmark mark)
        {
            IconOval(mesh, mark, 0f, 0f, 0.14f, 0.48f, 0.48f, QuietPaper);
            IconOval(mesh, mark, 0f, 0f, 0.34f, 0.44f, 0.42f, Sage);
            IconOval(mesh, mark, 0.06f, 0f, 0.55f, 0.32f, 0.33f, IconCream);
            IconOval(mesh, mark, 0.06f, 0f, 0.63f, 0.27f, 0.27f, IconGrass);
            // A small landing arrow in the middle of the pad, not a route line.
            IconTop(mesh, mark, -0.16f, 0.04f, -0.066f, 0.066f, 0.88f, PixelKit.Gold);
            Triangle(mesh, IconAt(mark, 0.04f, -0.18f, 0.88f), IconAt(mark, 0.27f, 0f, 1f),
                IconAt(mark, 0.04f, 0.18f, 0.88f), PixelKit.Gold);
        }

        private void IconMaze(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.97f, 0.97f, 0f, 0.16f, IconGrass, QuietPaper);
            IconBlock(mesh, mark, 0f, 0.41f, 0.92f, 0.10f, 0.16f, 1f, Sage, IconGrass);
            IconBlock(mesh, mark, 0.41f, 0f, 0.10f, 0.73f, 0.16f, 0.93f, Sage, IconGrass);
            IconBlock(mesh, mark, 0.21f, -0.39f, 0.50f, 0.11f, 0.16f, 0.84f, Sage, IconGrass);
            IconBlock(mesh, mark, -0.41f, 0f, 0.10f, 0.73f, 0.16f, 0.93f, Sage, IconGrass);
            IconBlock(mesh, mark, -0.30f, -0.39f, 0.32f, 0.11f, 0.16f, 0.84f, Sage, IconGrass);
            IconBlock(mesh, mark, -0.16f, -0.16f, 0.095f, 0.40f, 0.16f, 0.75f, Sage, IconGrass);
            IconBlock(mesh, mark, 0.05f, 0.04f, 0.52f, 0.11f, 0.16f, 0.81f, Sage, IconGrass);
            IconBlock(mesh, mark, 0.12f, -0.18f, 0.092f, 0.16f, 0.16f, 0.67f, Sage, IconGrass);
        }

        private void IconPond(VertexHelper mesh, in Landmark mark)
        {
            IconOval(mesh, mark, 0f, 0f, 0.08f, 0.49f, 0.47f, IconGrass);
            IconOval(mesh, mark, 0f, 0f, 0.2f, 0.45f, 0.42f, Denim);
            IconOval(mesh, mark, 0f, 0f, 0.24f, 0.41f, 0.37f, IconWater);
            IconTop(mesh, mark, -0.26f, -0.09f, 0.16f, 0.18f, 0.25f, PixelKit.Cyan);
            IconTop(mesh, mark, 0.05f, 0.26f, -0.18f, -0.15f, 0.25f, PixelKit.Cyan);
            IconRound(mesh, mark, 0.25f, 0.13f, 0.24f, 0.8f, 0.11f, 0.11f, 0.8f, IconCream, Wood);
            IconRound(mesh, mark, 0f, 0.04f, 0.24f, 1f, 0.128f, 0.115f, 0.81f, Trim, Wood);
            IconRound(mesh, mark, -0.24f, -0.12f, 0.24f, 0.86f, 0.11f, 0.112f, 0.81f, IconCream, Wood);
        }

        private void IconFlowerbed(VertexHelper mesh, in Landmark mark)
        {
            IconRound(mesh, mark, 0f, 0f, 0f, 0.24f, 0.49f, 0.47f, 0.95f, WoodSide, QuietPaper);
            for (int flower = -2; flower <= 2; flower++)
            {
                float x = flower * 0.16f, z = flower % 2 == 0 ? -0.08f : 0.15f;
                Color32 petals = flower % 2 == 0 ? (Color32)PixelKit.Pink : IconCream;
                IconOval(mesh, mark, x + 0.033f, z - 0.045f, 0.26f, 0.085f, 0.12f, Sage);
                IconRound(mesh, mark, x, z, 0.24f, 0.84f, 0.027f, 0.04f, 0.82f, Sage, IconGrass);
                IconBurst(mesh, mark, x, z, 0.92f, 0.105f, 0.14f, petals);
                IconOval(mesh, mark, x, z, 1f, 0.037f, 0.045f, PixelKit.Gold);
            }
        }

        private void IconGate(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0.23f, 0.92f, 0.20f, 0.22f, 0.36f, Wood, WoodSide);
            IconBlock(mesh, mark, 0f, 0.23f, 0.92f, 0.20f, 0.61f, 0.75f, Wood, WoodSide);
            for (int board = -5; board <= 5; board++)
            {
                float x = board * 0.078f, top = 0.80f + 0.10f * (1f - Mathf.Abs(board) / 5f);
                IconBlock(mesh, mark, x, -0.02f, 0.052f, 0.42f, 0.04f, top, board % 2 == 0 ? Trim : Wood, WoodSide);
            }
            IconBlock(mesh, mark, -0.463f, 0f, 0.072f, 0.81f, 0f, 1f, Trim, WoodSide);
            IconBlock(mesh, mark, 0.463f, 0f, 0.072f, 0.81f, 0f, 1f, Trim, WoodSide);
            IconBrace(mesh, mark, -0.40f, 0.40f, -0.232f, 0.20f, 0.65f, 0.094f, WoodSide);
            IconFront(mesh, mark, -0.034f, 0.034f, -0.234f, 0.43f, 0.53f, PixelKit.Gold);
        }

        private void IconBrace(VertexHelper mesh, in Landmark mark, float x0, float x1, float z, float bottom0, float bottom1,
            float thickness, Color32 tint) =>
            Quad(mesh, IconAt(mark, x0, z, bottom0), IconAt(mark, x1, z, bottom1),
                IconAt(mark, x1, z, bottom1 + thickness), IconAt(mark, x0, z, bottom0 + thickness), tint);

        private void IconStartingGrid(VertexHelper mesh, in Landmark mark)
        {
            const int tiles = 6;
            IconBlock(mesh, mark, 0f, 0f, 0.96f, 0.92f, 0f, 0.19f, IconTarmac, QuietPaper);
            for (int row = 0; row < 2; row++)
            for (int tile = row; tile < tiles; tile += 2)
            {
                float x = -0.42f + 0.14f * tile, z = -0.32f + 0.13f * row;
                IconTop(mesh, mark, x, x + 0.14f, z, z + 0.13f, 0.2f, IconCream);
            }
            IconBlock(mesh, mark, 0f, 0.26f, 0.85f, 0.25f, 0.19f, 1f, HallPaper, HallShade);
            IconFront(mesh, mark, -0.36f, 0.36f, 0.134f, 0.36f, 0.84f, Ink);
            IconBadge(mesh, mark, -0.24f, 0.133f, 0.60f, 0.086f, 0.17f, PixelKit.Pink);
            IconBadge(mesh, mark, 0f, 0.133f, 0.60f, 0.086f, 0.17f, PixelKit.Gold);
            IconBadge(mesh, mark, 0.24f, 0.133f, 0.60f, 0.086f, 0.17f, PixelKit.Cyan);
        }

        private void IconLoop(VertexHelper mesh, in Landmark mark)
        {
            const float near = -0.25f, far = 0.23f, axle = 0.53f;
            IconBlock(mesh, mark, 0f, 0f, 0.96f, 0.80f, 0f, 0.13f, IconTarmac, QuietPaper);
            IconBlock(mesh, mark, -0.26f, 0.04f, 0.14f, 0.56f, 0.13f, 0.28f, Wood, WoodSide);
            IconBlock(mesh, mark, 0.26f, 0.04f, 0.14f, 0.56f, 0.13f, 0.28f, Wood, WoodSide);
            for (int pass = 0; pass < 3; pass++)
            for (int step = 0; step < IconRaceSteps; step++)
            {
                float a = IconTurn * step / IconRaceSteps, b = IconTurn * (step + 1) / IconRaceSteps;
                Vector2 outerA = IconPolar(a, 0.455f, 0.47f), outerB = IconPolar(b, 0.455f, 0.47f);
                Vector2 innerA = IconPolar(a, 0.315f, 0.32f), innerB = IconPolar(b, 0.315f, 0.32f);
                if (pass == 0)
                {
                    IconLoopBand(mesh, mark, far, axle, outerA, outerB, innerA, innerB, HallShade);
                }
                else if (pass == 1)
                {
                    Vector2 outerNearA = IconAt(mark, outerA.x, near, outerA.y + axle);
                    Vector2 outerNearB = IconAt(mark, outerB.x, near, outerB.y + axle);
                    Vector2 outerFarA = IconAt(mark, outerA.x, far, outerA.y + axle);
                    if (IconFacing(outerNearA, outerNearB, outerFarA) < 0f)
                        Quad(mesh, outerNearA, outerNearB, IconAt(mark, outerB.x, far, outerB.y + axle), outerFarA, WoodSide);
                    Vector2 innerNearA = IconAt(mark, innerA.x, near, innerA.y + axle);
                    Vector2 innerNearB = IconAt(mark, innerB.x, near, innerB.y + axle);
                    Vector2 innerFarA = IconAt(mark, innerA.x, far, innerA.y + axle);
                    if (IconFacing(innerNearA, innerNearB, innerFarA) > 0f)
                        Quad(mesh, innerNearA, innerNearB, IconAt(mark, innerB.x, far, innerB.y + axle), innerFarA, Wood);
                }
                else
                {
                    Color32 tint = step % 5 == 1 ? (Color32)PixelKit.Gold : Rose;
                    IconLoopBand(mesh, mark, near, axle, outerA, outerB, innerA, innerB, tint);
                }
            }
        }

        private void IconLoopBand(VertexHelper mesh, in Landmark mark, float z, float y, Vector2 outerA, Vector2 outerB,
            Vector2 innerA, Vector2 innerB, Color32 tint) =>
            Quad(mesh, IconAt(mark, outerA.x, z, y + outerA.y), IconAt(mark, outerB.x, z, y + outerB.y),
                IconAt(mark, innerB.x, z, y + innerB.y), IconAt(mark, innerA.x, z, y + innerA.y), tint);

        private void IconSpiral(VertexHelper mesh, in Landmark mark)
        {
            IconRound(mesh, mark, 0f, 0f, 0f, 0.13f, 0.42f, 0.42f, 0.92f, IconTarmac, QuietPaper);
            IconRound(mesh, mark, 0f, 0f, 0.13f, 0.85f, 0.083f, 0.083f, 1f, Denim, HallShade);
            for (int step = 0; step < IconSpiralSteps; step++)
            {
                float t0 = (float)step / IconSpiralSteps, t1 = (float)(step + 1) / IconSpiralSteps;
                float a = 1.15f + 1.28f * IconTurn * t0, b = 1.15f + 1.28f * IconTurn * t1;
                float r0 = Mathf.Lerp(0.47f, 0.17f, t0), r1 = Mathf.Lerp(0.47f, 0.17f, t1);
                float y0 = Mathf.Lerp(0.17f, 0.99f, t0), y1 = Mathf.Lerp(0.17f, 0.99f, t1);
                IconRibbon(mesh, mark, IconPolar(a, r0, r0), IconPolar(a, r0 - 0.11f, r0 - 0.11f), y0,
                    IconPolar(b, r1, r1), IconPolar(b, r1 - 0.11f, r1 - 0.11f), y1, 0.085f, HallPaper, HallShade);
                IconRibbon(mesh, mark, IconPolar(a, r0 - 0.003f, r0 - 0.003f), IconPolar(a, r0 - 0.019f, r0 - 0.019f), y0 + 0.01f,
                    IconPolar(b, r1 - 0.003f, r1 - 0.003f), IconPolar(b, r1 - 0.019f, r1 - 0.019f), y1 + 0.01f,
                    0f, step % 4 == 0 ? (Color32)PixelKit.Cyan : IconCream, Ink);
            }
        }

        private void IconPaintMats(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.99f, 0.99f, 0f, 0.28f, IconCream, WoodSide);
            for (int row = 0; row < 2; row++)
            for (int column = 0; column < 2; column++)
            {
                float x = column == 0 ? -0.25f : 0.25f, z = row == 0 ? -0.25f : 0.25f;
                Color32 mat = row == 0 ? (column == 0 ? Rose : Denim) : (column == 0 ? HallPaper : Sage);
                Color32 paint = row == 0 ? (column == 0 ? (Color32)PixelKit.Gold : (Color32)PixelKit.Cyan) :
                    (column == 0 ? (Color32)PixelKit.Pink : IconCream);
                IconTop(mesh, mark, x - 0.233f, x + 0.233f, z - 0.233f, z + 0.233f, 0.44f, mat);
                IconBurst(mesh, mark, x - 0.027f, z + 0.028f, 1f, 0.154f, 0.15f, paint);
                IconOval(mesh, mark, x + 0.144f, z - 0.104f, 1f, 0.044f, 0.054f, paint);
            }
        }

        private void IconCrate(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.95f, 0.93f, 0f, 0.74f, Trim, WoodSide);
            IconTop(mesh, mark, -0.39f, 0.39f, -0.38f, 0.38f, 0.74f, Ink);
            IconBlock(mesh, mark, 0.14f, 0.17f, 0.32f, 0.23f, 0.74f, 0.98f, PixelKit.Cyan, Denim);
            IconBlock(mesh, mark, -0.18f, -0.04f, 0.29f, 0.31f, 0.74f, 1f, PixelKit.Pink, HallShade);
            IconFront(mesh, mark, -0.405f, 0.405f, -0.466f, 0.09f, 0.65f, Wood);
            IconFront(mesh, mark, -0.35f, 0.35f, -0.467f, 0.34f, 0.39f, WoodSide);
            IconBrace(mesh, mark, -0.356f, 0.356f, -0.468f, 0.14f, 0.50f, 0.11f, Trim);
        }

        private void IconRocket(VertexHelper mesh, in Landmark mark)
        {
            IconRound(mesh, mark, 0f, 0f, 0f, 0.15f, 0.24f, 0.23f, 0.85f, Denim, HallShade);
            Triangle(mesh, IconAt(mark, 0.14f, 0.02f, 0.42f), IconAt(mark, 0.46f, 0.02f, 0.09f),
                IconAt(mark, 0.14f, -0.025f, 0.12f), Rose);
            Triangle(mesh, IconAt(mark, -0.14f, -0.03f, 0.42f), IconAt(mark, -0.46f, -0.10f, 0.09f),
                IconAt(mark, -0.14f, -0.18f, 0.12f), PixelKit.Pink);
            IconRound(mesh, mark, 0f, 0f, 0.15f, 0.72f, 0.23f, 0.23f, 0.89f, IconCream, IconCream);
            IconRound(mesh, mark, 0f, 0f, 0.72f, 1f, 0.2047f, 0.2047f, 0f, Rose, PixelKit.Pink);
            IconBadge(mesh, mark, 0.012f, -0.225f, 0.58f, 0.116f, 0.097f, Denim);
            IconBadge(mesh, mark, 0.012f, -0.226f, 0.59f, 0.072f, 0.059f, PixelKit.Cyan);
        }

        private void IconSkittles(VertexHelper mesh, in Landmark mark)
        {
            IconSkittle(mesh, mark, 0.20f, 0.21f, 0.93f, Rose);
            IconSkittle(mesh, mark, -0.21f, 0.05f, 1f, Denim);
            IconSkittle(mesh, mark, 0.018f, -0.22f, 0.84f, IconGrass);
        }

        private void IconSkittle(VertexHelper mesh, in Landmark mark, float x, float z, float top, Color32 band)
        {
            IconRound(mesh, mark, x, z, 0f, top * 0.28f, 0.104f, 0.109f, 1.30f, IconCream, Trim);
            IconRound(mesh, mark, x, z, top * 0.28f, top * 0.68f, 0.1352f, 0.1417f, 0.52f, IconCream, IconCream);
            IconRound(mesh, mark, x, z, top * 0.68f, top * 0.80f, 0.0703f, 0.0737f, 0.91f, band, band);
            IconRound(mesh, mark, x, z, top * 0.80f, top, 0.064f, 0.067f, 0.79f, IconCream, Trim);
        }

        private void IconGarage(VertexHelper mesh, in Landmark mark)
        {
            const float left = -0.46f, right = 0.46f, near = -0.43f, far = 0.45f, eave = 0.65f;
            IconBlock(mesh, mark, 0f, 0.015f, 0.92f, 0.89f, 0f, eave, Wood, WoodSide);
            Vector2 peak = IconAt(mark, 0f, near, 1f), ridge = IconAt(mark, 0f, far, 1f);
            Vector2 west = IconAt(mark, left, near, eave), east = IconAt(mark, right, near, eave);
            Quad(mesh, west, peak, ridge, IconAt(mark, left, far, eave), HallPaper);
            Quad(mesh, peak, east, IconAt(mark, right, far, eave), ridge, HallShade);
            Triangle(mesh, west, east, peak, Trim);
            IconFront(mesh, mark, -0.37f, 0.37f, -0.432f, 0f, 0.57f, Ink);
            IconFront(mesh, mark, -0.31f, 0.31f, -0.433f, 0.07f, 0.51f, Denim);
            for (int slat = 1; slat <= 4; slat++)
            {
                float y = 0.08f + slat * 0.083f;
                IconFront(mesh, mark, -0.30f, 0.30f, -0.434f, y, y + 0.014f, HallPaper);
            }
            IconFront(mesh, mark, -0.08f, 0.08f, -0.434f, 0.71f, 0.78f, PixelKit.Gold);
        }

        private void IconCannon(VertexHelper mesh, in Landmark mark)
        {
            // Chunky toy launcher: oversized cap and cart wheels, without a projectile or mechanism detail.
            IconBlock(mesh, mark, 0.11f, 0f, 0.72f, 0.78f, 0.08f, 0.32f, HallPaper, HallShade);
            IconBlock(mesh, mark, 0.16f, 0f, 0.34f, 0.43f, 0.32f, 0.58f, Denim, HallShade);
            IconBadge(mesh, mark, -0.12f, -0.392f, 0.19f, 0.148f, 0.19f, Ink);
            IconBadge(mesh, mark, 0.33f, -0.392f, 0.19f, 0.145f, 0.19f, Ink);
            IconBadge(mesh, mark, -0.12f, -0.393f, 0.19f, 0.082f, 0.105f, PixelKit.Pink);
            IconBadge(mesh, mark, 0.33f, -0.393f, 0.19f, 0.080f, 0.102f, PixelKit.Pink);
            IconTube(mesh, mark, -0.29f, 0.39f, 0f, 0.78f, 0.52f, 0.25f, 0.15f, Rose, HallPaper);
            IconTube(mesh, mark, -0.47f, -0.25f, 0f, 0.82f, 0.78f, 0.35f, 0.18f, Trim, PixelKit.Gold);
            IconTubeCap(mesh, mark, -0.474f, 0f, 0.82f, 0.235f, 0.115f, HallShade);
            IconTubeCap(mesh, mark, -0.477f, 0f, 0.82f, 0.105f, 0.060f, Rose);
        }

        private void IconTargets(VertexHelper mesh, in Landmark mark)
        {
            for (int target = 1; target >= -1; target--)
            {
                float x = target * 0.32f, z = target == 0 ? 0.03f : 0.13f;
                float center = target == 0 ? 0.67f : 0.54f;
                IconBlock(mesh, mark, x, z, 0.15f, 0.61f, 0f, 0.16f, Wood, WoodSide);
                IconBlock(mesh, mark, x, z, 0.074f, 0.18f, 0.16f, center, Trim, WoodSide);
                IconBadge(mesh, mark, x, z - 0.095f, center, 0.147f, 0.33f, WoodSide);
                IconBadge(mesh, mark, x, z - 0.096f, center, 0.125f, 0.28f, IconCream);
                IconBadge(mesh, mark, x, z - 0.098f, center, 0.087f, 0.195f, target == 0 ? (Color32)PixelKit.Pink : Rose);
                IconBadge(mesh, mark, x, z - 0.099f, center, 0.042f, 0.097f, PixelKit.Gold);
            }
        }

        private void IconStuntLane(VertexHelper mesh, in Landmark mark)
        {
            IconBlock(mesh, mark, 0f, 0f, 0.97f, 0.97f, 0f, 0.10f, IconTarmac, QuietPaper);
            IconDeck(mesh, mark, -0.44f, 0.44f, 0.08f, 0.43f, 0.14f, 0.14f, 0.85f, 0.85f, 0.10f, Denim, HallShade);
            IconDeck(mesh, mark, -0.44f, 0.44f, -0.43f, -0.08f, 0.17f, 0.17f, 1f, 1f, 0.10f, Denim, HallShade);
            for (int pass = 0; pass < 2; pass++)
            {
                float z = pass == 0 ? 0.38f : -0.13f;
                float y0 = pass == 0 ? 0.76f : 0.885f, y1 = pass == 0 ? 0.806f : 0.945f;
                Quad(mesh, IconAt(mark, -0.40f, z, y0), IconAt(mark, 0.40f, z, y0),
                    IconAt(mark, 0.40f, z + 0.024f, y1), IconAt(mark, -0.40f, z + 0.024f, y1), PixelKit.Gold);
            }
        }
    }
}
