#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A shed of the layout (D-0280): the kit's shed turned to face Facing (degrees from north), with a wheelbarrow and a
    /// shovel leaning beside its door when Tools is on.
    /// </summary>
    public static class GroundsShed
    {
        public static void Build(GroundsKit k, GroundsLayout.Shed shed, int index)
        {
            Transform area = k.Group($"Shed {index + 1}");
            GameObject s = k.Put(k.kit.shed, area, shed.at.x, shed.at.y, -0.5f, shed.facing);
            float radius = 60f;
            if (s != null) { Bounds b = GroundsKit.BoundsOf(s); radius = Mathf.Max(b.extents.x, b.extents.z) + 20f; }
            if (shed.tools)
            {
                Vector3 front = Quaternion.Euler(0f, shed.facing, 0f) * Vector3.forward, right = Quaternion.Euler(0f, shed.facing, 0f) * Vector3.right;
                Vector3 w = new Vector3(shed.at.x, 0f, shed.at.y) + front * (radius - 5f) + right * (radius * 0.6f);
                k.Put(k.kit.wheelbarrow, area, w.x, w.z, 0f, shed.facing + 160f);
                Vector3 sv = new Vector3(shed.at.x, 0f, shed.at.y) + front * (radius - 10f) - right * (radius * 0.55f);
                k.Put(k.kit.shovel, area, sv.x, sv.z, 0f, shed.facing + 20f);
            }
            k.KeepOut(shed.at, radius + 15f);
            k.log.AppendLine($"[Grounds] SHED {index + 1}: at ({shed.at.x:F0}, {shed.at.y:F0}) facing {shed.facing:F0}{(shed.tools ? ", a wheelbarrow and a shovel by it" : "")}.");
        }
    }
}
#endif
