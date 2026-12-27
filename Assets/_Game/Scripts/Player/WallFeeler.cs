using UnityEngine;

namespace ShiftJam
{
    /// <summary>Feels for a wall beside the body (the wall run, climbing): the nearest upright face that way that is not the body's own, not loose and not somebody.</summary>
    public static class WallFeeler
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[12];

        /// <summary>From <paramref name="from"/> toward <paramref name="to"/>, at most <paramref name="beyond"/> outside a capsule of <paramref name="radius"/>.
        /// <paramref name="upright"/>: how far a face may lean up or down and still be a wall. The normal comes back flat.</summary>
        public static bool Feel(Transform self, Vector3 from, Vector3 to, float radius, float beyond, float upright, out RaycastHit best, out Vector3 normal)
        {
            best = default; normal = Vector3.zero; float near = float.MaxValue; int count = Physics.SphereCastNonAlloc(from, radius * 0.5f, to, Hits, radius * 0.5f + beyond, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = Hits[i]; if (h.distance <= 0f || h.distance >= near || h.collider.transform.IsChildOf(self) || Mathf.Abs(h.normal.y) > upright) continue;
                if (h.collider is CharacterController) continue;   // somebody (the horse): no wall
                if (h.rigidbody != null && !h.rigidbody.isKinematic) continue;   // nothing loose
                Vector3 n = h.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) continue; near = h.distance; best = h; normal = n.normalized;
            }
            return near < float.MaxValue;
        }

        /// <summary>Something to stand on at most <paramref name="far"/> under <paramref name="feet"/>.</summary>
        public static bool Under(Transform self, Vector3 feet, float far, float lift)
        {
            int count = Physics.RaycastNonAlloc(feet + Vector3.up * lift, Vector3.down, Hits, far + lift, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Hits[i].normal.y > 0.5f && !Hits[i].collider.transform.IsChildOf(self)) return true;
            return false;
        }
    }
}
