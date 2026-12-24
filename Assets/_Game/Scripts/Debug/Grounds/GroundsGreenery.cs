#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The greenery (D-0280): trees round the outside of the fence (one every Tree Spacing, a little in or out, none in front
    /// of the gate), bushes just inside the fence (one every Bush Spacing), and grass tufts and flower patches scattered
    /// over the open lawn (Grass Per 100 and Flowers Per 100 per 100 x 100 units). Nothing scattered lands in a feature, on a
    /// path, by the house or in the gate: every other part marks its place first (GroundsKit.KeepOut).
    /// </summary>
    public static class GroundsGreenery
    {
        public static void Build(GroundsKit k, GroundsFence.Gate gate)
        {
            GroundsLayout L = k.layout;
            Transform area = k.Group("Greenery");
            Vector2[] o = L.Fence;
            int trees = 0, bushes = 0;
            float len = GroundsShape.Perimeter(o);
            for (float d = L.treeSpacing * 0.5f; d < len; d += L.treeSpacing)
            {
                Vector2 on = GroundsShape.OnEdge(o, (d + k.Range(-0.25f, 0.25f) * L.treeSpacing) / len, out Vector2 outward);
                Vector2 p = on + outward * k.Range(55f, 120f);
                if (Vector2.Distance(p, gate.centre) < gate.width + 80f || GroundsShape.SignedDistance(o, p) < 30f) continue;
                if (k.Put(k.kit.trees, area, p.x, p.y, -3f, k.Range(0f, 360f)) != null) trees++;
            }
            for (float d = L.bushSpacing * 0.5f; d < len; d += L.bushSpacing)
            {
                Vector2 on = GroundsShape.OnEdge(o, (d + k.Range(-0.3f, 0.3f) * L.bushSpacing) / len, out Vector2 outward);
                Vector2 p = on - outward * k.Range(14f, 24f);
                if (Vector2.Distance(p, gate.centre) < gate.width || !k.Free(p)) continue;
                if (k.Put(k.kit.bushes, area, p.x, p.y, -2f, k.Range(0f, 360f)) != null) bushes++;
            }
            float area100 = Mathf.Abs(GroundsShape.Area(o)) / 10000f;
            int grass = Scatter(k, area, k.kit.grass, Mathf.RoundToInt(area100 * L.grassPer100), -0.5f);
            int flowers = Scatter(k, area, k.kit.flowers, Mathf.RoundToInt(area100 * L.flowersPer100), -0.5f);
            k.log.AppendLine($"[Grounds] GREENERY: {trees} trees round the fence, {bushes} bushes inside it, {grass} grass tufts and {flowers} flower patches on the open lawn.");
        }

        private static int Scatter(GroundsKit k, Transform parent, GaiaYardSettings.Piece piece, int count, float sink)
        {
            GroundsLayout L = k.layout;
            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                var p = new Vector2(k.Range(L.plotMin.x + 20f, L.plotMax.x - 20f), k.Range(L.plotMin.y + 20f, L.plotMax.y - 20f));
                if (!k.Free(p) || GroundsShape.SignedDistance(L.Fence, p) > -20f) continue;
                bool bare = false;
                foreach (Vector3 c in L.bare) bare |= Vector2.Distance(p, new Vector2(c.x, c.y)) < c.z;
                if (bare) continue;
                if (k.Put(piece, parent, p.x, p.y, sink, k.Range(0f, 360f)) != null) placed++;
            }
            return placed;
        }
    }
}
#endif
