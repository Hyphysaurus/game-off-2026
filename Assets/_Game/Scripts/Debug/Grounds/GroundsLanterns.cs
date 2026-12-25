#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The garden's shift cores (D-0564): one core stood by the veranda for the whole garden, so a toy in the woods with no charge left had to
    /// walk back across the lawn. Each one of the layout's lanterns is a flat stone with a core on it that changes either size and is never
    /// spent, a checkpoint beside it, and over it a lantern on a post, high enough for a kid to walk under, to find it by.
    /// </summary>
    public static class GroundsLanterns
    {
        public const string Area = "Lanterns";
        /// <summary>What a lantern needs round its core: free ground this wide.</summary>
        public const float Room = 38f;
        private const float StoneWide = 26f, StoneTop = 0.4f, CoreHigh = 2.5f, PostAway = 25f, PostTall = 100f, PostWide = 4.4f, Arm = 13f, Back = 14f;

        /// <summary>Where the post of a lantern stands, and what its lamp hangs over.</summary>
        public static (Vector2 foot, Vector2 hang) Post(Vector2 at, float post)
        {
            float turn = post * Mathf.Deg2Rad; Vector2 to = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), foot = at + to * PostAway; return (foot, foot + new Vector2(to.y, -to.x) * (Arm + 1f));
        }

        public static void KeepOut(GroundsKit k) { foreach (GroundsLayout.Lantern n in k.layout.lanterns) k.KeepOut(n.at, Room + 8f); }

        public static int Build(GroundsKit k)
        {
            Transform old = k.root.Find(Area); if (old != null) Object.DestroyImmediate(old.gameObject); Transform area = k.Group(Area); int made = 0;
            foreach (GroundsLayout.Lantern n in k.layout.lanterns) { One(k, area, n); made++; }
            k.log.AppendLine($"[Grounds] LANTERNS: {made} cores with a checkpoint under a lantern: {string.Join(", ", k.layout.lanterns.Select(n => $"{n.core} ({n.at.x:F0}, {n.at.y:F0})"))}"); return made;
        }

        internal static void One(GroundsKit k, Transform area, GroundsLayout.Lantern n)
        {
            Transform on = k.Group("Lantern " + n.core, area); float turn = n.post * Mathf.Deg2Rad; Vector2 to = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), side = new Vector2(to.y, -to.x); (Vector2 foot, Vector2 hang) = Post(n.at, n.post);

            // the stone, its top just over the grass
            float ground = float.MinValue; for (int i = 0; i < 8; i++) ground = Mathf.Max(ground, k.GroundAt(n.at.x + Mathf.Cos(i * 0.785f) * 9f, n.at.y + Mathf.Sin(i * 0.785f) * 9f));
            GameObject stone = k.Put(k.kit.slab, on, n.at.x, n.at.y, 0f, n.post, StoneWide); float top = ground + StoneTop;
            if (stone != null)
            {
                stone.name = "Stone"; stone.transform.position += Vector3.up * (top - GroundsKit.BoundsOf(stone).max.y); Physics.SyncTransforms();
                foreach (RaycastHit h in Physics.RaycastAll(new Vector3(n.at.x, top + 5f, n.at.y), Vector3.down, 12f)) if (h.collider.transform.IsChildOf(stone.transform)) top = h.point.y;
            }

            // the core, and the checkpoint on its open side
            var coreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ShiftCore.mat"); GameObject core = CourseBuilder.Core(n.core, on, new Vector3(n.at.x, top + CoreHigh, n.at.y), ShiftSource.Mode.Toggle, coreMat, false);
            core.AddComponent<CoreMarker>().Setup(n.core, true, true); Vector2 back = n.at - to * Back;
            CourseBuilder.Checkpoint("CP_" + n.core.Substring(n.core.IndexOf('_') + 1), on, new Vector3(back.x, k.GroundAt(back.x, back.y) + 5f, back.y), new Vector3(48f, 10f, 48f));

            // the post, its arm and the lantern under the arm
            Material wood = k.Plain("Garden_LanternPost", new Color(0.4f, 0.27f, 0.18f)); float low = k.GroundAt(foot.x, foot.y) - 3f, high = k.GroundAt(foot.x, foot.y) + PostTall; Quaternion face = Quaternion.LookRotation(new Vector3(side.x, 0f, side.y));
            GameObject Wood(string name, Vector3 at, Vector3 size, float lean = 0f) { GameObject g = k.Shape(PrimitiveType.Cube, name, on, wood); g.transform.SetPositionAndRotation(at, face * Quaternion.Euler(lean, 0f, 0f)); g.transform.localScale = size; g.AddComponent<BoxCollider>(); g.isStatic = true; return g; }
            Vector3 post = new Vector3(foot.x, 0f, foot.y), along = new Vector3(side.x, 0f, side.y);
            Wood("Post", post + Vector3.up * ((low + high) * 0.5f), new Vector3(PostWide, high - low, PostWide)); Wood("Post Cap", post + Vector3.up * (high + 0.8f), new Vector3(PostWide + 2f, 1.6f, PostWide + 2f)); Wood("Post Foot", post + Vector3.up * (low + 5f), new Vector3(PostWide + 2.4f, 10f, PostWide + 2.4f));
            float armY = high - 7f; Wood("Arm", post + along * (Arm * 0.5f + 1f) + Vector3.up * armY, new Vector3(2.6f, 2.6f, Arm + 6f)); Wood("Brace", post + along * 5.6f + Vector3.up * (armY - 5.4f), new Vector3(1.8f, 1.8f, 12.5f), -45f);
            GameObject lamp = k.Put(k.kit.lamp, on, hang.x, hang.y, 0f, n.post); if (lamp == null) { k.log.AppendLine("[Grounds] LANTERN " + n.core + ": NO lamp prefab"); return; }
            lamp.name = "Lamp"; lamp.transform.position += Vector3.up * (armY - 2.2f - GroundsKit.BoundsOf(lamp).max.y); Vector3 middle = GroundsKit.BoundsOf(lamp).center;
            GameObject hook = k.Shape(PrimitiveType.Cube, "Hook", on, k.Plain("Garden_LanternHook", new Color(0.2f, 0.19f, 0.19f))); hook.transform.position = new Vector3(hang.x, armY - 1.6f, hang.y); hook.transform.localScale = new Vector3(0.7f, 2.4f, 0.7f);
            CourseBuilder.PointLight("Light", on, middle + Vector3.down * 2f, 150f, 1500f, new Color(1f, 0.8f, 0.48f));
        }
    }
}
#endif
