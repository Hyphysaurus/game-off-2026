#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The fence round the plot and its gate (D-0280). The gate stands on whichever side of the plot its point is nearest,
    /// Gate Width wide, with a post either side; past it a small pen (the Goal stands in it). Panels are squeezed to fit
    /// each run exactly, so none hangs into the gate. Invisible seals behind the fence and round the pen keep both sizes in
    /// (the kid jumps 70; the fence is lower than that).
    /// </summary>
    public static class GroundsFence
    {
        public const float SealHeight = 400f, PenDepth = 100f;

        /// <summary>Where the gate is: its middle on the fence line, the way out, and its width.</summary>
        public struct Gate
        {
            public Vector2 centre, outward;
            public float width;

            /// <summary>The pen past the gate, where the Goal stands.</summary>
            public Rect Pen(GroundsLayout L)
            {
                Vector2 side = new Vector2(-outward.y, outward.x), half = side * (width * 0.5f + 30f);
                Vector2 a = centre - half, b = centre + half + outward * PenDepth;
                return GroundsTerrain.Corners(a, b);
            }

            /// <summary>Where the Goal stands: the middle of the pen.</summary>
            public Vector2 Goal => centre + outward * (PenDepth * 0.45f);
        }

        public static Gate GateOf(GroundsLayout L)
        {
            Vector2 p = L.gate;
            float dW = Mathf.Abs(p.x - L.plotMin.x), dE = Mathf.Abs(p.x - L.plotMax.x), dS = Mathf.Abs(p.y - L.plotMin.y), dN = Mathf.Abs(p.y - L.plotMax.y);
            float m = Mathf.Min(Mathf.Min(dW, dE), Mathf.Min(dS, dN));
            var g = new Gate { width = L.gateWidth };
            if (m == dE) { g.centre = new Vector2(L.plotMax.x, Mathf.Clamp(p.y, L.plotMin.y, L.plotMax.y)); g.outward = Vector2.right; }
            else if (m == dW) { g.centre = new Vector2(L.plotMin.x, Mathf.Clamp(p.y, L.plotMin.y, L.plotMax.y)); g.outward = Vector2.left; }
            else if (m == dN) { g.centre = new Vector2(Mathf.Clamp(p.x, L.plotMin.x, L.plotMax.x), L.plotMax.y); g.outward = Vector2.up; }
            else { g.centre = new Vector2(Mathf.Clamp(p.x, L.plotMin.x, L.plotMax.x), L.plotMin.y); g.outward = Vector2.down; }
            return g;
        }

        public static void Build(GroundsKit k, Gate gate)
        {
            GroundsLayout L = k.layout;
            Transform area = k.Group("Fence");
            Vector2 sw = L.plotMin, ne = L.plotMax, se = new Vector2(ne.x, sw.y), nw = new Vector2(sw.x, ne.y);
            Vector2[][] sides = { new[] { sw, se }, new[] { se, ne }, new[] { ne, nw }, new[] { nw, sw } };
            int panels = 0;
            Transform seals = k.Group("Seals");
            foreach (Vector2[] side in sides)
            {
                Vector2 a = side[0], b = side[1], dir = (b - a).normalized;
                Vector2 outward = new Vector2(dir.y, -dir.x);   // the plot's corners go round counter-clockwise: outward is to the right
                bool hasGate = Vector2.Dot(outward, gate.outward) > 0.99f;
                if (!hasGate)
                {
                    panels += Line(k, area, a, b);
                    Seal(seals, (a + b) * 0.5f + outward * 8f, Vector2.Distance(a, b) + 20f, dir, k.G);
                    continue;
                }
                float t = Vector2.Dot(gate.centre - a, dir), half = gate.width * 0.5f, len = Vector2.Distance(a, b);
                Vector2 g0 = a + dir * Mathf.Clamp(t - half, 0f, len), g1 = a + dir * Mathf.Clamp(t + half, 0f, len);
                panels += Line(k, area, a, g0) + Line(k, area, g1, b);
                k.Put(k.kit.fencePost, area, g0.x, g0.y, -1f);
                k.Put(k.kit.fencePost, area, g1.x, g1.y, -1f);
                Seal(seals, (a + g0) * 0.5f + outward * 8f, Vector2.Distance(a, g0) + 20f, dir, k.G);
                Seal(seals, (g1 + b) * 0.5f + outward * 8f, Vector2.Distance(g1, b) + 20f, dir, k.G);
                // the pen past the gate: its two sides and its end
                Vector2 side2 = dir * (half + 4f);
                Seal(seals, gate.centre - side2 + outward * (PenDepth * 0.5f), PenDepth, outward, k.G);
                Seal(seals, gate.centre + side2 + outward * (PenDepth * 0.5f), PenDepth, outward, k.G);
                Seal(seals, gate.centre + outward * PenDepth, gate.width + 14f, dir, k.G);
            }
            k.log.AppendLine($"[Grounds] FENCE: {panels} panels round the plot ({L.plotMin.x:F0}..{L.plotMax.x:F0} x {L.plotMin.y:F0}..{L.plotMax.y:F0}); the gate {gate.width:F0} wide at ({gate.centre.x:F0}, {gate.centre.y:F0}) facing ({gate.outward.x:F0}, {gate.outward.y:F0}); seals {SealHeight:F0} high and round the gate's pen.");
        }

        /// <summary>Fence panels from a to b, squeezed to fit exactly.</summary>
        private static int Line(GroundsKit k, Transform parent, Vector2 a, Vector2 b)
        {
            GameObject pf = k.Pick(k.kit.fence);
            float total = Vector2.Distance(a, b);
            if (pf == null || total < 1f) return 0;
            GameObject probe = k.Put(k.kit.fence, parent, a.x, a.y);
            Bounds bb = GroundsKit.BoundsOf(probe);
            bool alongX = bb.size.x >= bb.size.z;
            float len = Mathf.Max(alongX ? bb.size.x : bb.size.z, 5f);
            Object.DestroyImmediate(probe);
            int count = Mathf.Max(1, Mathf.CeilToInt(total / len));
            float stretch = total / (count * len), step = total / count;
            Vector2 dir = (b - a).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + (alongX ? -90f : 0f);
            for (int i = 0; i < count; i++)
            {
                Vector2 c = a + dir * (step * (i + 0.5f));
                GameObject g = k.Put(k.kit.fence, parent, c.x, c.y, -1f, yaw);
                if (g == null) continue;
                Vector3 ls = g.transform.localScale;
                if (alongX) ls.x *= stretch; else ls.z *= stretch;
                g.transform.localScale = ls;
                k.Seat(g, c.x, c.y, -1f);
            }
            return count;
        }

        private static void Seal(Transform parent, Vector2 centre, float length, Vector2 along, float ground)
        {
            var g = new GameObject("Seal");
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(new Vector3(centre.x, ground + SealHeight * 0.5f - 20f, centre.y), Quaternion.LookRotation(new Vector3(along.x, 0f, along.y)));
            g.AddComponent<BoxCollider>().size = new Vector3(6f, SealHeight, length);
        }
    }
}
#endif
