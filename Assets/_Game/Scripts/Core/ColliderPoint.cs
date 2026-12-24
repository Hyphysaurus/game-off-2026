using UnityEngine;

namespace ShiftJam
{
    /// <summary>The nearest point of a collider. Unity answers it only for boxes, balls, capsules and convex shapes, and warns for the rest
    /// (a stomp in the yard, D-0561): for those the box round it is near enough.</summary>
    public static class ColliderPoint
    {
        public static Vector3 Nearest(Collider c, Vector3 from)
        {
            bool simple = c is BoxCollider || c is SphereCollider || c is CapsuleCollider || c is MeshCollider m && m.convex;
            return simple ? c.ClosestPoint(from) : c.bounds.ClosestPoint(from);
        }
    }
}
