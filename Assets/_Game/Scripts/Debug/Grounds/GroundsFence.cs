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
        /// <summary>How far the pickets stand in from the fence's line: the invisible wall's face is flush with them (D-0561).</summary>
        public const float Inside = 3.6f;
        private const float SealThick = 6f;
        /// <summary>The fence at the pen's end, this far out (D-0564): in front of the bank the ground makes there.</summary>
        private const float PenEnd = 94f;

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
            Vector2[] o = L.Fence; var g = new Gate { width = L.gateWidth }; float best = float.MaxValue;
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 from = o[i], ab = o[(i + 1) % o.Length] - from;
                Vector2 on = from + ab * Mathf.Clamp01(Vector2.Dot(L.gate - from, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                float d = Vector2.Distance(L.gate, on);
                if (d >= best) continue;
                best = d; g.centre = on; g.outward = new Vector2(ab.y, -ab.x).normalized;
            }
            return g;
        }

        public static void Build(GroundsKit k, Gate gate)
        {
            GroundsLayout L = k.layout;
            Transform area = k.Group("Fence");
            Vector2[] o = L.Fence;
            int panels = 0;
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Length];
                if (!GateOn(gate, a, b, out Vector2 g0, out Vector2 g1)) { panels += Line(k, area, a, b); continue; }
                panels += Line(k, area, a, g0) + Line(k, area, g1, b);
                k.Put(k.kit.fencePost, area, g0.x, g0.y, -1f);
                k.Put(k.kit.fencePost, area, g1.x, g1.y, -1f);
            }
            Seals(k.Group("Seals"), L, gate, k.G);
            k.log.AppendLine($"[Grounds] FENCE: {panels} panels round the plot ({L.plotMin.x:F0}..{L.plotMax.x:F0} x {L.plotMin.y:F0}..{L.plotMax.y:F0}); the gate {gate.width:F0} wide at ({gate.centre.x:F0}, {gate.centre.y:F0}) facing ({gate.outward.x:F0}, {gate.outward.y:F0}); seals {SealHeight:F0} high and round the gate's pen.");
        }

        /// <summary>The pen past the gate (D-0564): it ended in bare black banks of earth. Pickets round it, their insides flush with its
        /// invisible walls, a post at each corner and the mailbox by the gate.</summary>
        public static void Pen(GroundsKit k, Gate gate)
        {
            Transform old = k.root.Find("Gate Pen"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform area = k.Group("Gate Pen"); Vector2 outward = gate.outward, dir = new Vector2(-outward.y, outward.x), side = dir * (gate.width * 0.5f + 4f - SealThick * 0.5f + Inside), end = outward * PenEnd;
            int panels = Line(k, area, gate.centre - side + outward * 3f, gate.centre - side + end) + Line(k, area, gate.centre - side + end, gate.centre + side + end) + Line(k, area, gate.centre + side + end, gate.centre + side + outward * 3f);
            foreach (Vector2 p in new[] { gate.centre - side + end, gate.centre + side + end }) k.Put(k.kit.fencePost, area, p.x, p.y, -1f);
            Vector2 box = gate.centre + dir * (gate.width * 0.5f - 8f) + outward * 26f; GameObject mail = k.Put(k.kit.mailbox, area, box.x, box.y, -1f, Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg);
            k.log.AppendLine($"[Grounds] PEN: {panels} panels round it, {(mail != null ? "the mailbox by the gate" : "NO mailbox")}");
        }

        /// <summary>Is the gate on this run of the fence, and where are its two posts?</summary>
        private static bool GateOn(Gate gate, Vector2 a, Vector2 b, out Vector2 g0, out Vector2 g1)
        {
            float len = Vector2.Distance(a, b); Vector2 dir = (b - a) / Mathf.Max(len, 1e-4f), outward = new Vector2(dir.y, -dir.x); float t = Vector2.Dot(gate.centre - a, dir), half = gate.width * 0.5f;
            g0 = a + dir * Mathf.Clamp(t - half, 0f, len); g1 = a + dir * Mathf.Clamp(t + half, 0f, len);
            return Vector2.Distance(a + dir * Mathf.Clamp(t, 0f, len), gate.centre) < 0.5f && Vector2.Dot(outward, gate.outward) > 0.99f;
        }

        /// <summary>The invisible walls: one behind every run of pickets, and round the pen past the gate. Each one's face is flush with the
        /// pickets' inside (it stood in the middle of them), it ends at the gate's posts (it reached 10 into the opening), and where the
        /// line turns inward it stops at the corner (it stuck out up to 7 into the yard). D-0561.</summary>
        public static int Seals(Transform seals, GroundsLayout L, Gate gate, float ground)
        {
            Vector2[] o = L.Fence; int n = o.Length, made = 0;
            Vector2 Dir(int i) => (o[(i + 1) % n] - o[(i + n) % n]).normalized;
            // how far a wall runs on past the corner between two runs: over an outward corner freely, at an inward one only to where the two faces meet
            float Past(Vector2 from, Vector2 to) { float cross = from.x * to.y - from.y * to.x, turn = Vector2.Angle(from, to) * Mathf.Deg2Rad; return cross >= 0f ? 7f : Inside * Mathf.Tan(turn * 0.5f) + 0.02f; }
            void Run(Vector2 a, Vector2 b, float before, float after)
            {
                Vector2 dir = (b - a).normalized, outward = new Vector2(dir.y, -dir.x); a -= dir * before; b += dir * after;
                Seal(seals, (a + b) * 0.5f + outward * (SealThick * 0.5f - Inside), Vector2.Distance(a, b), dir, ground); made++;
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % n]; float before = Past(Dir(i + n - 1), Dir(i)), after = Past(Dir(i), Dir((i + 1) % n));
                if (!GateOn(gate, a, b, out Vector2 g0, out Vector2 g1)) { Run(a, b, before, after); continue; }
                Run(a, g0, before, Inside); Run(g1, b, Inside, after);
                // the pen past the gate: its two sides and its end
                Vector2 dir = (b - a).normalized, side = dir * (gate.width * 0.5f + 4f);
                Seal(seals, gate.centre - side + gate.outward * (PenDepth * 0.5f), PenDepth, gate.outward, ground);
                Seal(seals, gate.centre + side + gate.outward * (PenDepth * 0.5f), PenDepth, gate.outward, ground);
                Seal(seals, gate.centre + gate.outward * (PenEnd - Inside + SealThick * 0.5f), gate.width + 14f, dir, ground); made += 3;
            }
            return made;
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
                // The seals do the blocking. A collider on the panel left a ledge a life-size jump could land on.
                foreach (Collider col in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            }
            return count;
        }

        private static void Seal(Transform parent, Vector2 centre, float length, Vector2 along, float ground)
        {
            var g = new GameObject("Seal");
            g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation(new Vector3(centre.x, ground + SealHeight * 0.5f - 20f, centre.y), Quaternion.LookRotation(new Vector3(along.x, 0f, along.y)));
            g.AddComponent<BoxCollider>().size = new Vector3(SealThick, SealHeight, length);
        }
    }
}
#endif
