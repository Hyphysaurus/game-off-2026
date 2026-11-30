#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A flower bed of the layout (D-0280): its soil patch (the terrain paints the soil), a cottage mix of every flower in the
    /// kit's Bed Flowers list set out in loose rows with seeded jitter, and bushes along the bed's long side nearest the
    /// house (the back of the bed, as seen from the garden), with a low brick edge round it.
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
            int rows = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(bed.flowers * (longX ? r.height / Mathf.Max(1f, r.width) : r.width / Mathf.Max(1f, r.height)))));
            int perRow = Mathf.Max(1, Mathf.CeilToInt(bed.flowers / (float)rows));
            int placed = 0;
            for (int row = 0; row < rows && placed < bed.flowers; row++)
                for (int i = 0; i < perRow && placed < bed.flowers; i++, placed++)
                {
                    float u = (i + 0.5f) / perRow, v = (row + 0.5f) / rows;
                    float x = longX ? Mathf.Lerp(r.xMin + 8f, r.xMax - 8f, u) : Mathf.Lerp(r.xMin + 8f, r.xMax - 8f, v);
                    float z = longX ? Mathf.Lerp(r.yMin + 8f, r.yMax - 8f, v) : Mathf.Lerp(r.yMin + 8f, r.yMax - 8f, u);
                    k.Put(k.kit.bedFlowers, area, x + k.Range(-5f, 5f), z + k.Range(-5f, 5f), -0.5f, k.Range(0f, 360f));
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
