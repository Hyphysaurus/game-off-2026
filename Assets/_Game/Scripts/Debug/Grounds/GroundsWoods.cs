#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The woods and bridges of the grounds (D-0549). A wood is trees on a shaken grid inside its outline, off the
    /// paths, water and features and out of its clearing, with bushes between; each tree has a solid trunk. A bridge is a
    /// flat deck of planks from bank to bank.</summary>
    public static class GroundsWoods
    {
        public static void Build(GroundsKit k)
        {
            GroundsLayout L = k.layout;
            foreach (GroundsLayout.Wood wood in L.woods)
            {
                if (wood.outline == null || wood.outline.Length < 3) continue;
                Transform area = k.Group(wood.name);
                Rect r = GroundsShape.Bounds(wood.outline);
                float step = Mathf.Max(20f, wood.spacing);
                int trees = 0, bushes = 0;
                for (float x = r.xMin; x < r.xMax; x += step)
                    for (float z = r.yMin; z < r.yMax; z += step)
                    {
                        var p = new Vector2(x + k.Range(-0.35f, 0.35f) * step, z + k.Range(-0.35f, 0.35f) * step);
                        if (!Inside(k, wood, p)) continue;
                        GameObject tree = k.Put(k.kit.trees, area, p.x, p.y, -3f, k.Range(0f, 360f));
                        if (tree == null) continue;
                        trees++;
                        if (tree.GetComponentInChildren<Collider>() == null) Trunk(k, area, p);
                        var q = p + new Vector2(step * 0.5f, k.Range(-0.3f, 0.3f) * step);
                        if (k.Range(0f, 1f) < 0.45f && Inside(k, wood, q) && k.Put(k.kit.bushes, area, q.x, q.y, -2f, k.Range(0f, 360f)) != null) bushes++;
                    }
                k.log.AppendLine($"[Grounds] WOODS {wood.name}: {trees} trees, {bushes} bushes.");
            }
            Transform bridges = k.Group("Bridges");
            Material wooden = k.Plain("Garden_Bridge_Wood", new Color(0.55f, 0.36f, 0.2f));
            foreach (GroundsLayout.Bridge b in L.bridges)
            {
                Vector2 d = b.to - b.from; float len = d.magnitude; int planks = Mathf.Max(1, Mathf.RoundToInt(len / 7f));
                var deck = new GameObject("Bridge").transform;
                deck.SetParent(bridges, false);
                deck.SetPositionAndRotation(new Vector3((b.from.x + b.to.x) * 0.5f, k.G, (b.from.y + b.to.y) * 0.5f), Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
                deck.gameObject.AddComponent<BoxCollider>().size = new Vector3(b.width, 3f, len);
                // a ramp at each end, from the lawn up to the deck: walked on, not jumped onto
                foreach (float end in new[] { -1f, 1f })
                {
                    Vector3 top = new Vector3(0f, 1.5f, end * len * 0.5f), foot = new Vector3(0f, -0.4f, end * (len * 0.5f + 10f));
                    Vector3 slope = end > 0f ? foot - top : top - foot;
                    GameObject ramp = k.Shape(PrimitiveType.Cube, "Ramp", deck, wooden);
                    ramp.transform.localRotation = Quaternion.LookRotation(slope);
                    ramp.transform.localPosition = (top + foot) * 0.5f - ramp.transform.localRotation * Vector3.up * 0.4f;
                    ramp.transform.localScale = new Vector3(b.width, 0.8f, slope.magnitude);
                    if (ramp.GetComponent<Collider>() == null) ramp.AddComponent<BoxCollider>();
                }
                Clear(bridges, deck, new Vector3(b.width + 8f, 40f, len + 28f));
                for (int i = 0; i < planks; i++)
                {
                    GameObject plank = k.Shape(PrimitiveType.Cube, "Plank", deck, wooden);
                    plank.transform.localPosition = new Vector3(0f, 0f, -len * 0.5f + (i + 0.5f) * len / planks);
                    plank.transform.localScale = new Vector3(b.width, 3f, len / planks - 0.8f);
                }
            }
            k.log.AppendLine($"[Grounds] BRIDGES: {L.bridges.Length}.");
        }

        /// <summary>Takes the stream's rocks and reeds (anything small) off a bridge and its ramps.</summary>
        private static void Clear(Transform bridges, Transform deck, Vector3 size)
        {
            Transform root = bridges.parent;
            var gone = new System.Collections.Generic.HashSet<GameObject>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                Transform t = r.transform;
                if (t.IsChildOf(bridges) || r.bounds.size.x > 40f || r.bounds.size.z > 40f) continue;
                // the bounds in the deck's own frame, so a turned bridge is judged by its own box
                Vector3 c = deck.InverseTransformPoint(r.bounds.center), e = r.bounds.extents;
                float reach = Mathf.Max(e.x, e.z);
                if (Mathf.Abs(c.x) > size.x * 0.5f + reach || Mathf.Abs(c.z) > size.z * 0.5f + reach || Mathf.Abs(c.y) > size.y) continue;
                while (t.parent != null && t.parent.parent != root && t.parent != root) t = t.parent;
                gone.Add(t.gameObject);
            }
            foreach (GameObject go in gone) if (go != null) Object.DestroyImmediate(go);
        }

        private static bool Inside(GroundsKit k, GroundsLayout.Wood wood, Vector2 p) =>
            GroundsShape.SignedDistance(wood.outline, p) < 0f && GroundsShape.SignedDistance(k.layout.Fence, p) < -30f &&
            Vector2.Distance(p, wood.clearing) > wood.clearingRadius && k.Free(p);

        private static void Trunk(GroundsKit k, Transform parent, Vector2 p)
        {
            var g = new GameObject("Trunk");
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3(p.x, k.GroundAt(p.x, p.y) + 25f, p.y);
            var c = g.AddComponent<CapsuleCollider>(); c.radius = 4f; c.height = 60f;
        }
    }
}
#endif
