#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The top of the Stairway Run (D-0265, his 26 Nov: "maybe the raceway goes all the way to the top"): the road climbs
    /// the whole stairs and goes straight on into a lit mouse hole in the stairwell's east wall (Stairs/WellE, the end the
    /// climb looks at), into the gap under the floors where the tunnel starts at its own height. The wall is swapped for
    /// copies with the opening (the original hidden, put back by the next run).
    /// </summary>
    public static partial class CourseBuilder
    {
        /// <summary>Cuts the mouse hole round the road (lane middle <paramref name="laneZ"/>, road top <paramref name="roadY"/>,
        /// road half width <paramref name="half"/>) in the stairwell's east wall. False when there is no such wall.</summary>
        static bool StairTopHole(Transform root, Transform stairs, float laneZ, float roadY, float deck, float half, StairwaySettings s, Material dark, System.Action<GameObject, string> hide)
        {
            var wall = stairs != null ? stairs.Find("WellE") : null;
            var rend = wall != null ? wall.GetComponent<Renderer>() : null;
            if (rend == null || !wall.gameObject.activeSelf) { SRep.Add("NOT cut: the mouse hole at the top (no active Downstairs/Dressing/Stairs/WellE)"); return false; }
            var wb = rend.bounds; var mat = rend.sharedMaterial != null ? rend.sharedMaterial : dark;
            hide(wall.gameObject, "the mouse hole at the stairs' top is cut here: copies with the opening in its place");
            var hw = Child(root, "MouseHole");
            float z0 = laneZ - half - s.holeMargin, z1 = laneZ + half + s.holeMargin;
            float y0 = Mathf.Max(wb.min.y, roadY - deck - 0.5f), y1 = Mathf.Min(wb.max.y, roadY + TunnelHigh + s.holeMargin);
            float cx = wb.center.x, th = wb.size.x;
            Cube("WellE_S", hw, new Vector3(cx, wb.center.y, (wb.min.z + z0) / 2f), new Vector3(th, wb.size.y, z0 - wb.min.z), mat);
            Cube("WellE_N", hw, new Vector3(cx, wb.center.y, (z1 + wb.max.z) / 2f), new Vector3(th, wb.size.y, wb.max.z - z1), mat);
            if (y0 > wb.min.y + 0.05f) Cube("WellE_Under", hw, new Vector3(cx, (wb.min.y + y0) / 2f, laneZ), new Vector3(th, y0 - wb.min.y, z1 - z0), mat);
            Cube("WellE_Over", hw, new Vector3(cx, (y1 + wb.max.y) / 2f, laneZ), new Vector3(th, wb.max.y - y1, z1 - z0), mat);
            float fx = wb.min.x - 0.4f;
            Cube("FrameTop", hw, new Vector3(fx, y1 + 0.8f, laneZ), new Vector3(0.8f, 1.6f, z1 - z0 + 3f), DownMats.Trim);
            Cube("FrameS", hw, new Vector3(fx, (y0 + y1) / 2f, z0 - 0.8f), new Vector3(0.8f, y1 - y0, 1.6f), DownMats.Trim);
            Cube("FrameN", hw, new Vector3(fx, (y0 + y1) / 2f, z1 + 0.8f), new Vector3(0.8f, y1 - y0, 1.6f), DownMats.Trim);
            PointLight("HoleGlow", hw, new Vector3(wb.max.x + 4f, roadY + 5f, laneZ), 30f, 3f, new Color(1f, 0.8f, 0.5f));
            PointLight("HoleLight", hw, new Vector3(wb.min.x - 8f, roadY + 8f, laneZ), 26f, 1.5f, new Color(1f, 0.85f, 0.6f));
            Log.AppendLine($"3. mouse hole at the top: in the stairwell's east wall (x {wb.center.x:F1}), z {z0:F1}..{z1:F1}, y {y0:F1}..{y1:F1}, lit");
            return true;
        }

        /// <summary>A point on the steady climb's road at <paramref name="share"/> of its length, and its pitch.</summary>
        static (Vector3 at, Quaternion turn) AlongClimb(List<XwPiece> steady, float share, XwKit kit)
        {
            float total = 0f; foreach (var p in steady) total += p.Boxes[0].half.z * 2f;
            float into = total * Mathf.Clamp01(share); XwPiece on = steady[steady.Count - 1];
            foreach (var p in steady) { float len = p.Boxes[0].half.z * 2f; if (into <= len) { on = p; break; } into -= len; }
            into = Mathf.Min(into, on.Boxes[0].half.z * 2f);
            var bx = on.Boxes[0]; Vector3 start = bx.centre - bx.turn * new Vector3(0f, bx.half.y - (kit.Shape.Depth * XwScale - 0.15f), bx.half.z);
            return (start + bx.turn * Vector3.forward * into, bx.turn);
        }
    }
}
#endif
