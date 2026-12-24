#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A flower bed of the layout (D-0280): its soil patch (the terrain paints the soil), rows of flowers, and bushes along the bed's long
    /// side nearest the house (the back of the bed, as seen from the garden), with a low brick edge round it. Each kind of flower in the
    /// kit's Bed Flowers list (names alike but for the last letter: its colours) has its own rows, the list's first kind in front and low,
    /// the last at the back and tall; along a row the colour changes every few plants (D-0563: they were single stems strewn about).
    /// </summary>
    public static class GroundsFlowerBed
    {
        public static void Build(GroundsKit k, GroundsLayout.FlowerBed bed, int index, Vector2 houseCentre)
        {
            Transform area = k.Group($"Flower Bed {index + 1}");
            Rect r = GroundsTerrain.Corners(bed.min, bed.max);
            bool longX = r.width >= r.height;
            // The back: the long side nearest the house.
            Vector2 backA, backB;
            if (longX) { float z = Mathf.Abs(r.yMin - houseCentre.y) < Mathf.Abs(r.yMax - houseCentre.y) ? r.yMin + 10f : r.yMax - 10f; backA = new Vector2(r.xMin + 10f, z); backB = new Vector2(r.xMax - 10f, z); }
            else { float x = Mathf.Abs(r.xMin - houseCentre.x) < Mathf.Abs(r.xMax - houseCentre.x) ? r.xMin + 10f : r.xMax - 10f; backA = new Vector2(x, r.yMin + 10f); backB = new Vector2(x, r.yMax - 10f); }
            for (int i = 0; i < bed.bushes; i++)
            {
                Vector2 p = Vector2.Lerp(backA, backB, bed.bushes == 1 ? 0.5f : i / (bed.bushes - 1f));
                k.Put(k.kit.bedBushes, area, p.x, p.y, -1f, k.Range(0f, 360f));
            }
            // the rows run along the bed, in front of the bushes
            const float Strip = 40f, Rim = 10f; bool low = longX ? backA.y < r.center.y : backA.x < r.center.x; Rect soil = r; if (bed.bushes > 0) { if (longX) { if (low) soil.yMin += Strip; else soil.yMax -= Strip; } else if (low) soil.xMin += Strip; else soil.xMax -= Strip; }
            var kinds = k.kit.bedFlowers.prefabs.Where(p => p != null).GroupBy(p => p.name.Substring(0, p.name.Length - 1)).Select(g => g.ToArray()).ToArray();
            float across = longX ? soil.height : soil.width, along = longX ? soil.width : soil.height; int rows = kinds.Length == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(bed.flowers * across / Mathf.Max(1f, along))));
            int perRow = Mathf.Max(1, Mathf.CeilToInt(bed.flowers / (float)Mathf.Max(1, rows)));
            int placed = 0;
            for (int row = 0; row < rows; row++)
            {
                float v = rows == 1 ? 0.5f : row / (rows - 1f), front = low ? 1f - v : v, tall = Mathf.Lerp(k.kit.bedFlowers.height.x, k.kit.bedFlowers.height.y, v); GameObject[] kind = kinds[Mathf.Min(kinds.Length - 1, row * kinds.Length / rows)]; int colour = row, left = 0;
                for (int i = 0; i < perRow && placed < bed.flowers; i++, placed++)
                {
                    if (left-- <= 0) { colour++; left = 3 + k.rng.Next(4); }
                    float u = (i + (row % 2 == 0 ? 0.3f : 0.7f)) / perRow, x = longX ? Mathf.Lerp(soil.xMin + Rim, soil.xMax - Rim, u) : Mathf.Lerp(soil.xMin + Rim, soil.xMax - Rim, front), z = longX ? Mathf.Lerp(soil.yMin + Rim, soil.yMax - Rim, front) : Mathf.Lerp(soil.yMin + Rim, soil.yMax - Rim, u);
                    k.Put(new GaiaYardSettings.Piece { prefabs = new[] { kind[colour % kind.Length] }, height = new Vector2(tall * 0.92f, tall * 1.08f) }, area, x + k.Range(-2f, 2f), z + k.Range(-2f, 2f), -0.6f, k.Range(0f, 360f));
                }
            }
            Material brick = k.Plain("Garden_Bed_Edge", new Color(0.62f, 0.33f, 0.26f));
            Edge(k, area, brick, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin));
            Edge(k, area, brick, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax));
            Edge(k, area, brick, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax));
            Edge(k, area, brick, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin));
            k.KeepOut(r, 12f);
            k.log.AppendLine($"[Grounds] FLOWER BED {index + 1}: {r.width:F0} x {r.height:F0} at ({r.center.x:F0}, {r.center.y:F0}), {placed} flowers in {rows} rows, {bed.bushes} bushes along its back, a brick edge.");
        }

        private static void Edge(GroundsKit k, Transform parent, Material m, Vector2 a, Vector2 b)
        {
            GameObject g = k.Shape(PrimitiveType.Cube, "Bed Edge", parent, m);
            Vector2 mid = (a + b) * 0.5f;
            g.transform.SetPositionAndRotation(new Vector3(mid.x, k.GroundAt(mid.x, mid.y) + 1.5f, mid.y), Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y)));
            g.transform.localScale = new Vector3(3.5f, 4f, Vector2.Distance(a, b) + 3.5f);
        }
    }
}
#endif
