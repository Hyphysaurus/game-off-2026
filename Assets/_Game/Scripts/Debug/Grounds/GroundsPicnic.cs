#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A picnic row of the layout (D-0280): tables evenly from its first to its last, each turned Table Turn from the row,
    /// an umbrella through every other table, a red blanket on the lawn beside the row's middle and a grill past its end.
    /// </summary>
    public static class GroundsPicnic
    {
        public static void Build(GroundsKit k, GroundsLayout.PicnicRow row, int index)
        {
            Transform area = k.Group($"Picnic Row {index + 1}");
            Vector2 along = (row.to - row.from).sqrMagnitude > 0.01f ? (row.to - row.from).normalized : Vector2.right;
            Vector2 side = new Vector2(-along.y, along.x);
            float rowYaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
            for (int i = 0; i < row.tables; i++)
            {
                Vector2 at = row.tables == 1 ? (row.from + row.to) * 0.5f : Vector2.Lerp(row.from, row.to, i / (row.tables - 1f));
                k.Put(k.kit.picnicTable, area, at.x, at.y, 0f, rowYaw + row.tableTurn);
                if (row.umbrellas && i % 2 == 0) k.Put(k.kit.umbrella, area, at.x, at.y, -1f);
                k.KeepOut(at, 55f);
            }
            Vector2 mid = (row.from + row.to) * 0.5f + side * 70f;
            GameObject cloth = k.Shape(PrimitiveType.Cube, "Blanket", area, k.Plain("Garden_Blanket", k.kit.blanket));
            cloth.transform.SetPositionAndRotation(new Vector3(mid.x, 0f, mid.y), Quaternion.Euler(0f, rowYaw + 12f, 0f));
            cloth.transform.localScale = new Vector3(44f, 0.4f, 60f);
            Lay(k, cloth.transform);
            k.KeepOut(mid, 40f);
            Vector2 grill = row.to + along * 70f + side * 20f;
            k.Put(k.kit.grill, area, grill.x, grill.y, 0f, rowYaw + 180f);
            k.KeepOut(grill, 30f);
            k.log.AppendLine($"[Grounds] PICNIC ROW {index + 1}: {row.tables} tables from ({row.from.x:F0}, {row.from.y:F0}) to ({row.to.x:F0}, {row.to.y:F0}){(row.umbrellas ? ", umbrellas" : "")}, a blanket, a grill.");
        }

        /// <summary>A cloth flat on the grass, its top a hair over the highest blade under it (D-0561: it stood up to a toy's knees).</summary>
        public static void Lay(GroundsKit k, Transform cloth)
        {
            float hi = float.MinValue; Vector3 s = cloth.localScale;
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { Vector3 p = cloth.position + cloth.rotation * new Vector3(x * s.x * 0.25f, 0f, z * s.z * 0.25f); hi = Mathf.Max(hi, k.GroundAt(p.x, p.z)); }
            cloth.position = new Vector3(cloth.position.x, hi + 0.12f - s.y * 0.5f, cloth.position.z);
        }
    }
}
#endif
