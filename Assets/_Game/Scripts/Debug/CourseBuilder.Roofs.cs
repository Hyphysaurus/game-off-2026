#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    public static partial class CourseBuilder
    {
        /// <summary>D-0656, the two low roofs under the wardrobe's window (his note of 29 Dec, 16:57: more on the roofs). A cushion put out to air takes the
        /// landing, a rose lattice leads up from the balcony, the gutter is a rail, and a crow keeps a nest of shiny things at the far end. The bunting takes one down to the lawn.</summary>
        private sealed partial class ClimbsMaker
        {
            private const float Flat = -6f, Eave = 69.6f; private GrindRail gutter;
            /// <summary>How high the slates lie at z.</summary>
            private static float Slates(float z) => Mathf.Lerp(-11.2f, -26.3f, (z - 32f) / 36f);

            private void Roofs()
            {
                Transform on = Child(root, "4 The roofs"); Physics.SyncTransforms();
                // under the window
                Carpentry.Slab(on, "Cushion out to air", V(478f, Flat, 34f), V(498f, Flat + 1.6f, 50f), wool[1]); for (float x = 480f; x < 497f; x += 4f) look.Box(wool[3], V(x, Flat + 0.1f, 33.95f), V(x + 1.6f, Flat + 1.63f, 50.05f));
                Transform soft = l.Child("Soft: cushion", on, V(490f, Flat + 5f, 45f), Quaternion.identity); soft.gameObject.layer = 2; var falls = soft.gameObject.AddComponent<BoxCollider>(); falls.isTrigger = true; falls.size = V(60f, 10f, 34f); soft.gameObject.AddComponent<SoftFall>(); Mark(on, Flat, V(512f, 0f, 47f), V(26f, 7f, 28f), 90f);
                // up from the balcony
                Vector3 foot = V(528f, -47.6f, 66.5f); Transform t = l.Child("Rose lattice", on, foot, Quaternion.Euler(0f, 180f, 0f)); t.gameObject.AddComponent<MeshFilter>(); t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = wood; t.gameObject.AddComponent<MeshCollider>(); t.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); Point(t, 0, foot); Point(t, 1, V(528f, -27f, 66.5f)); Point(t, 2, V(528f, -6.3f, 66.5f));
                var made = t.gameObject.AddComponent<Trellis>(); made.Set(6.6f, 0.6f, 0.09f, new TrellisShape.Hole { at = new Vector2(16f, -1.2f), size = new Vector2(4f, 3f) }, new TrellisShape.Hole { at = new Vector2(29f, 1.2f), size = new Vector2(4f, 3f) }); scarves.Add((made, Vector3.back, ""));
                Carpentry.Slab(on, "Boards behind the lattice", V(524.2f, -49f, 64.9f), V(531.8f, -6.1f, 66.2f), rope);   // or one ends up between lattice and wall
                foreach (float x in new[] { 524.4f, 531.6f }) look.Beam(wood, V(x, -49f, 66.4f), V(x, -6.1f, 66.4f), 0.5f, 0.5f); var rng = new System.Random(7); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a;
                for (int i = 0; i < 25; i++) { bool left = i % 2 == 0; Vector3 at = V((left ? 524.4f : 531.6f) + R(0.5f), -48f + i * 1.68f, 66.75f + R(0.15f)); float s = 0.55f + R(0.15f); look.Box(wool[2], at - V(s, s * 0.8f, 0.12f), at + V(s, s * 0.8f, 0.12f)); if (i % 3 == 1) look.Box(wool[i % 2 == 0 ? 0 : 4], at + V(-0.3f, -0.3f, 0.1f), at + V(0.3f, 0.3f, 0.45f)); }
                Line(on, "Way up", new[] { V(528f, -48f, 68f), V(528f, -27f, 67.4f), V(528f, -5f, 67.4f), V(528f, -4.4f, 62f) }, Lamp(on, V(528f, -30f, 76f), 26f, 60f)); foreach (float y in new[] { -38f, -24f, -12f }) Coin(on, "roof-lattice", V(528f, y, 67.6f));

                // the gutter, then the bunting down to the lawn: the first way that is clear
                var way = new List<Vector3> { V(512f, Flat + 1.1f, 60f), V(534f, Flat + 0.9f, 63f), V(547f, Flat + 0.5f, 65f), V(562f, -13f, 67.6f), V(576f, -21.6f, 69f), V(592f, -24.8f, Eave), V(630f, -24.8f, Eave), V(676f, -24.8f, Eave), V(692f, -24.4f, Eave + 1f) }; Vector3 end = Vector3.zero;
                foreach (float turn in new[] { 40f, 25f, 55f, 10f, 70f, 85f })
                {
                    Vector3 dir = Quaternion.Euler(0f, 90f - turn, 0f) * Vector3.forward, from = V(692f, -24.4f, Eave + 1f), to = from + dir * 165f; if (!Physics.Raycast(V(to.x, -20f, to.z), Vector3.down, out RaycastHit lawn, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !(lawn.collider is TerrainCollider) || lawn.point.y < -166f) continue; to.y = lawn.point.y + 5f;
                    Vector3 At(float k) { Vector3 q = Vector3.Lerp(from, to, k); q.y -= Mathf.Sin(k * Mathf.PI) * 9f; return q; } bool clear = true; for (float k = 0.03f; k < 1f && clear; k += 0.01f) clear = !Physics.CheckCapsule(At(k) + Vector3.up * 1f, At(k) + Vector3.up * 2.6f, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    if (!clear) { l.Say($"bunting at {turn:F0} degrees: something is in the way"); continue; } for (int i = 1; i <= 10; i++) way.Add(At(i / 10f)); end = to; l.Say($"the bunting goes {turn:F0} degrees off the wall, down to {to:F0}"); break;
                }
                if (!l.Check(end != Vector3.zero, "a clear way for the bunting")) return;
                Rail(on, "Gutter and bunting", way.ToArray(), "roof-gutter", 18); gutter = rails[rails.Count - 1]; look.Beam(wood, end + Vector3.down * 6.5f, end + Vector3.up * 1f, 0.9f, 0.9f); look.Box(wool[0], end + V(-0.7f, 1f, -0.7f), end + V(0.7f, 2f, 0.7f));
                for (float d = 210f; d < gutter.Length - 4f; d += 5.5f) { Vector3 p = gutter.Point(d, out Vector3 along) + Vector3.down * Thick; along.y = 0f; along.Normalize(); Material m = wool[Mathf.RoundToInt(d / 5.5f) % 5]; Vector3 n = Vector3.Cross(Vector3.up, along); Vector3 a = p - along * 1.5f, b = p + along * 1.5f, c = p + Vector3.down * 3.2f; look.Face(m, n, a, b, c); look.Face(m, -n, a, b, c); }

                // the nest
                const float nx = 672f, nz = 42f; Vector3 nest = V(nx, Slates(nz), nz); for (int ring = 0; ring < 4; ring++) for (int i = 0; i < 14; i++) { float a = (i + ring * 0.45f) * Mathf.PI / 7f, r = 5.4f + ring * 0.35f; Vector3 p = nest + V(Mathf.Cos(a) * r, 0.6f + ring * 0.75f + R(0.2f), Mathf.Sin(a) * r), q = nest + V(Mathf.Cos(a + 0.62f) * (r + R(0.4f)), 0.6f + ring * 0.75f + R(0.35f), Mathf.Sin(a + 0.62f) * r); p.y += Slates(p.z) - nest.y; q.y += Slates(q.z) - nest.y; look.Beam((i + ring) % 3 == 0 ? wood : hanger, p, q, 0.42f, 0.42f); }
                for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 1.2f + i * 0.36f; Vector3 p = nest + V(Mathf.Cos(a) * r, 0.3f, Mathf.Sin(a) * r); p.y = Slates(p.z) + 0.35f; look.Box(wool[i % 5], p - V(0.55f, 0.15f, 0.55f), p + V(0.55f, 0.15f, 0.55f)); }
                l.Star("roof-crow", "The crow's treasure", "Garden"); YardQuestLander.Star(Child(on, "Goal"), "roof-crow", nest + Vector3.up * 2.2f, YardQuestLander.StarMesh(), Mat("Assets/_Game/Art/Garden/Materials/Yard_Gold.mat")); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Vector3 p = nest + V(Mathf.Cos(a) * 3f, 0f, Mathf.Sin(a) * 3f); p.y = Slates(p.z) + 1.3f; Coin(on, "roof-nest", p); }
                LineKit.CrowAt(l, on, "Crow at the nest", V(684f, Slates(36f), 36f), 270f, 30f); LineKit.CrowAt(l, on, "Crow on the slates", V(604f, Slates(35f), 35f), 250f, 26f);   // neither sees the gutter: who rides it cannot step aside
                for (int i = 0; i < 6; i++) { float x = 556f + i * 18f, z = 40f + (i % 2) * 12f; Coin(on, "roof-slates", V(x, Slates(z) + 1.3f, z)); }
            }

            private void RoofChecks()
            {
                l.Check(Physics.Raycast(V(620f, 20f, 50f), Vector3.down, out RaycastHit h, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - Slates(50f)) < 1f, $"the slates lie at {h.point.y:F1}, reckoned {Slates(50f):F1}"); l.Check(Free(V(664.5f, Slates(42f) + 0.4f, 42f)), "room to walk up to the nest");
            }
        }
    }
}
#endif
