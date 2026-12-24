using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where to stand for each mini game of the open scene, for the debug console's `game` command and the headless
    /// check (D-0446). Nothing is listed by hand: a game with a <see cref="MiniGameSession"/> or the mark
    /// <see cref="IMiniGameSpot"/> is found by itself, and no lander saves a game that is not found.</summary>
    public static class GameStops
    {
        // the player's body and E's reach at scale 1 (CharacterController and Interactor on the player prefab)
        private const float Radius = 0.3f, Tall = 1.8f, Reach = 1.6f, Chest = 0.9f, LifeReach = 1.2f;

        public static List<Component> All()
        {
            var all = new List<Component>();
            all.AddRange(Find<MiniGameSession>()); all.AddRange(Find<MonoBehaviour>().Where(b => b is IMiniGameSpot)); all.AddRange(Find<DiscPickup>());
            return all.Distinct().OrderBy(Name).ToList();
        }
        private static T[] Find<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        /// <summary>The root's name without its decision number; a disc by its own name.</summary>
        public static string Name(Component game)
        {
            if (game is DiscPickup) return game.name;
            string n = game.transform.root.name; int at = n.IndexOf(" (D-", System.StringComparison.Ordinal); return at > 0 ? n.Substring(0, at) : n;
        }

        private static Collider Spot(Component game) => game.GetComponents<Collider>().OrderByDescending(c => c.isTrigger).FirstOrDefault() ?? game.GetComponentInChildren<Collider>();

        /// <summary>The nearest clear floor from which E reaches the game, facing it: beside a table and not on it, and never through a wall
        /// (D-0568). Colliders under <paramref name="self"/> are not in the way.</summary>
        public static bool Stand(Component game, ShiftSize size, float scale, Transform self, out Vector3 at, out Quaternion facing)
        {
            at = game.transform.position; facing = Quaternion.identity;
            Collider spot = Spot(game); if (spot == null) return false;
            float k = scale, half = Reach * k * 0.5f * (size == ShiftSize.Kid ? LifeReach : 1f), body = Radius * k;
            Bounds b = spot.bounds; float out_ = body + half, best = float.MaxValue; const int Steps = 14;
            for (int x = 0; x <= Steps; x++) for (int z = 0; z <= Steps; z++)
            {
                var top = new Vector3(Mathf.Lerp(b.min.x - out_, b.max.x + out_, x / (float)Steps), b.max.y + 0.5f * k, Mathf.Lerp(b.min.z - out_, b.max.z + out_, z / (float)Steps));
                foreach (RaycastHit hit in Physics.RaycastAll(top, Vector3.down, b.size.y + 3f * k, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.normal.y < 0.8f || (self != null && hit.transform.IsChildOf(self))) continue;
                    Vector3 p = hit.point, to = b.center - p; to.y = 0f; if (to.sqrMagnitude < 0.0001f) to = Vector3.forward; to.Normalize();
                    float score = (p - new Vector3(b.center.x, b.min.y, b.center.z)).sqrMagnitude;
                    if (size == ShiftSize.Kid && p.y > b.min.y - 8f) score += 1e6f; if (p.y > b.min.y + (size == ShiftSize.Kid ? 24f : 1.2f)) score += 1e6f; if (score >= best) continue;
                    if (Blocked(p, body, Tall * k, self)) continue;
                    Vector3 chest = p + Vector3.up * (Chest * k) + to * half, low = p + Vector3.up * Mathf.Min(Chest * k, half * 0.8f) + to * half;
                    if (!Physics.OverlapCapsule(low, chest, half, ~0, QueryTriggerInteraction.Collide).Contains(spot)) continue;
                    if (!Sees(p + Vector3.up * (1.55f * k), b, game.transform.root) && !Sees(p + Vector3.up * (Chest * k), b, game.transform.root) && !Sees(p + Vector3.up * (0.45f * k), b, game.transform.root)) continue;
                    best = score; at = p; facing = Quaternion.LookRotation(to);
                }
            }
            return best < float.MaxValue;
        }

        // nothing between an eye and the game but the game itself
        private static bool Sees(Vector3 eye, Bounds spot, Transform root)
        {
            foreach (float up in new[] { 0f, 0.7f })
            {
                Vector3 to = spot.center + Vector3.up * (spot.extents.y * up); bool free = true;
                foreach (RaycastHit h in Physics.RaycastAll(eye, to - eye, (to - eye).magnitude - 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!h.collider.transform.IsChildOf(root) && h.collider.GetComponentInParent<CharacterController>() == null) { free = false; break; }
                if (free) return true;
            }
            return false;
        }

        private static bool Blocked(Vector3 feet, float radius, float tall, Transform self)
        {
            Vector3 low = feet + Vector3.up * (radius * 1.15f), high = feet + Vector3.up * (tall - radius);
            foreach (Collider c in Physics.OverlapCapsule(low, high, radius * 0.95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (self == null || !c.transform.IsChildOf(self)) return true;
            return false;
        }
    }
}
