#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A clothesline of the layout (D-0280): two poles, a rope between their tops, and laundry pegged on (the kit's colours
    /// in turn, each a seeded width and drop). The laundry and pegs have no colliders.
    /// </summary>
    public static class GroundsClothesline
    {
        public static void Build(GroundsKit k, GroundsLayout.Clothesline line, int index)
        {
            Transform area = k.Group($"Clothesline {index + 1}");
            GameObject a = k.Put(k.kit.clothesPole, area, line.from.x, line.from.y, -2f);
            GameObject b = k.Put(k.kit.clothesPole, area, line.to.x, line.to.y, -2f);
            float top = Mathf.Min(Top(k, a), Top(k, b)) - 4f;
            var p0 = new Vector3(line.from.x, top, line.from.y);
            var p1 = new Vector3(line.to.x, top, line.to.y);
            GameObject rope = k.Shape(PrimitiveType.Cylinder, "Rope", area, k.Plain("Garden_Rope", k.kit.rope));
            rope.transform.SetPositionAndRotation((p0 + p1) * 0.5f, Quaternion.FromToRotation(Vector3.up, (p1 - p0).normalized));
            rope.transform.localScale = new Vector3(0.8f, Vector3.Distance(p0, p1) * 0.5f, 0.8f);
            Vector3 along = (p1 - p0).normalized;
            Color[] colours = k.kit.laundry;
            Material peg = k.Plain("Garden_Peg", new Color(0.72f, 0.55f, 0.36f));
            for (int i = 0; i < line.laundry && colours != null && colours.Length > 0; i++)
            {
                float t = (i + 0.6f) / (line.laundry + 0.2f);
                Vector3 at = Vector3.Lerp(p0, p1, t);
                float w = k.Range(k.kit.laundryWidth.x, k.kit.laundryWidth.y), d = k.Range(k.kit.laundryDrop.x, k.kit.laundryDrop.y);
                int c = (i + index * 2) % colours.Length;
                GameObject piece = k.Shape(PrimitiveType.Cube, "Laundry " + (i + 1), area, k.Plain("Garden_Laundry_" + (c + 1), colours[c]));
                piece.transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up)) * Quaternion.Euler(0f, 0f, k.Range(-2f, 2f));
                piece.transform.localScale = new Vector3(w, d, 0.35f);
                piece.transform.position = at + Vector3.down * (d * 0.5f - 0.3f);
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject g = k.Shape(PrimitiveType.Cube, "Peg", area, peg);
                    g.transform.rotation = piece.transform.rotation;
                    g.transform.localScale = new Vector3(0.9f, 3.2f, 1.1f);
                    g.transform.position = at + along * (s * (w * 0.5f - 2f)) + Vector3.down * 0.6f;
                }
            }
            k.KeepOut(line.from, 30f); k.KeepOut(line.to, 30f); k.KeepOut((line.from + line.to) * 0.5f, Vector2.Distance(line.from, line.to) * 0.5f + 10f);
            k.log.AppendLine($"[Grounds] CLOTHESLINE {index + 1}: ({line.from.x:F0}, {line.from.y:F0}) to ({line.to.x:F0}, {line.to.y:F0}), rope at y {top:F1}, {line.laundry} pieces pegged on.");
        }

        private static float Top(GroundsKit k, GameObject pole) => pole != null ? GroundsKit.BoundsOf(pole).max.y : k.G + 90f;
    }
}
#endif
