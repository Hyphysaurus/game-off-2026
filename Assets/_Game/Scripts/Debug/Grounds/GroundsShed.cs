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
                Tools(k, shed, k.Put(k.kit.wheelbarrow, area, shed.at.x, shed.at.y), k.Put(k.kit.shovel, area, shed.at.x, shed.at.y));
            }
            k.KeepOut(shed.at, radius + 15f);
            k.log.AppendLine($"[Grounds] SHED {index + 1}: at ({shed.at.x:F0}, {shed.at.y:F0}) facing {shed.facing:F0}{(shed.tools ? ", a wheelbarrow and a shovel by it" : "")}.");
        }

        /// <summary>The barrow under the shed's roof, the shovel by a front post (D-0561: beside the door they stood in the balcony's fan and in the trampoline).</summary>
        public static void Tools(GroundsKit k, GroundsLayout.Shed shed, GameObject barrow, GameObject shovel)
        {
            Quaternion turn = Quaternion.Euler(0f, shed.facing, 0f);
            void Stand(GameObject g, float right, float front, float yaw) { if (g == null) return; g.transform.rotation = Quaternion.Euler(0f, shed.facing + yaw, 0f); Vector3 p = new Vector3(shed.at.x, 0f, shed.at.y) + turn * new Vector3(right, 0f, front); k.Seat(g, p.x, p.z, 0f); }
            Stand(barrow, -8f, -6f, 60f); Stand(shovel, 34f, 40f, 20f);
        }
    }
}
#endif
