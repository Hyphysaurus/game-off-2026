#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The layout's paths (D-0280): the terrain paints the worn ground; with Stones on, stepping stones every 28 units
    /// along each path, a little off-line and turned, so it reads as a garden path and not a road.
    /// </summary>
    public static class GroundsPaths
    {
        public const float StoneStep = 28f;

        public static void Build(GroundsKit k)
        {
            Transform area = k.Group("Paths");
            int stones = 0;
            foreach (GroundsLayout.Path path in k.layout.paths)
            {
                Vector2[] pts = path.points;
                if (pts == null || pts.Length < 2) continue;
                if (path.stones)
                    for (int i = 0; i + 1 < pts.Length; i++)
                    {
                        Vector2 a = pts[i], b = pts[i + 1];
                        float len = Vector2.Distance(a, b);
                        Vector2 side = new Vector2(-(b - a).y, (b - a).x).normalized;
                        for (float d = StoneStep * 0.5f; d < len; d += StoneStep, stones++)
                        {
                            Vector2 p = Vector2.Lerp(a, b, d / len) + side * k.Range(-3f, 3f);
                            k.Put(k.kit.stones, area, p.x, p.y, -0.6f, k.Range(0f, 360f), path.width * 0.85f);
                        }
                    }
                for (int i = 0; i < pts.Length; i++) k.KeepOut(pts[i], path.width);
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    float len = Vector2.Distance(pts[i], pts[i + 1]);
                    for (float d = 0f; d < len; d += path.width) k.KeepOut(Vector2.Lerp(pts[i], pts[i + 1], d / len), path.width);
                }
            }
            k.log.AppendLine($"[Grounds] PATHS: {k.layout.paths.Length} path(s), {stones} stepping stones.");
        }
    }
}
#endif
