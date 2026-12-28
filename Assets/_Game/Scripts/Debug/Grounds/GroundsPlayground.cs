#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A playground of the layout (D-0280): its sandy patch (the terrain paints the sand), a swing set at one end of it and
    /// a trampoline at the other, both turned to run along the patch's long side, and a low timber edge round the sand.
    /// </summary>
    public static class GroundsPlayground
    {
        public static void Build(GroundsKit k, GroundsLayout.Playground pg, int index)
        {
            Transform area = k.Group($"Playground {index + 1}");
            Rect r = GroundsTerrain.Corners(pg.min, pg.max);
            bool longX = r.width >= r.height;
            Vector2 axis = longX ? Vector2.right : Vector2.up;
            float yaw = longX ? 90f : 0f, len = longX ? r.width : r.height;
            Vector2 a = r.center - axis * (len * 0.28f), b = r.center + axis * (len * 0.28f);
            if (pg.swing) k.Put(k.kit.swing, area, a.x, a.y, -0.5f, yaw);
            if (pg.trampoline)
            {
                float width = Mathf.Min(k.kit.trampoline.height.x, Mathf.Min(r.width, r.height) * 0.8f);
                GameObject tramp = k.Put(k.kit.trampoline, area, b.x, b.y, 0f, yaw, width);
                if (tramp != null) ToyHopLander.Bounces(tramp, pg.bounce, true);   // D-0636
            }
            Material timber = k.Plain("Garden_Timber", new Color(0.55f, 0.38f, 0.24f));
            Edge(k, area, timber, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin));
            Edge(k, area, timber, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax));
            Edge(k, area, timber, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax));
            Edge(k, area, timber, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin));
            k.KeepOut(r, 14f);
            k.log.AppendLine($"[Grounds] PLAYGROUND {index + 1}: sand {r.width:F0} x {r.height:F0} at ({r.center.x:F0}, {r.center.y:F0}){(pg.swing ? ", a swing set" : "")}{(pg.trampoline ? ", a trampoline" : "")}, a timber edge.");
        }

        private static void Edge(GroundsKit k, Transform parent, Material m, Vector2 a, Vector2 b)
        {
            GameObject g = k.Shape(PrimitiveType.Cube, "Sand Edge", parent, m);
            Vector2 mid = (a + b) * 0.5f;
            g.transform.SetPositionAndRotation(new Vector3(mid.x, k.GroundAt(mid.x, mid.y) + 1.2f, mid.y), Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y)));
            g.transform.localScale = new Vector3(4f, 3f, Vector2.Distance(a, b) + 4f);
        }
    }
}
#endif
