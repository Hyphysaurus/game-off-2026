#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0639: every floor inside the house where a life-size body can stand, looked at in four directions: may it step off an edge and fall?
    /// A railing or a wall stops the step; a stair is no fall. For any lander that makes floors, openings or landings.</summary>
    internal static class DropCheck
    {
        private const float Radius = 10f, High = 62f, Knee = 10.6f, Step = 16f, Grid = 4f, Fall = 45f;
        private static readonly Rect House = Rect.MinMaxRect(-140f, -240f, 560f, 162f);

        [MenuItem("Shift Jam/House/Check: Drops Without a Railing")] private static void Menu() { var found = Find(); Debug.Log(found.Count == 0 ? "[DropCheck] none" : "[DropCheck]\n" + string.Join("\n", found)); }

        internal static void Report(MiniGameLanding l) { List<string> found = Find(); foreach (string s in found) l.Say("a drop: " + s); l.Check(found.Count == 0, $"places indoors where a life-size step ends in a fall: {found.Count}"); }

        internal static List<string> Find()
        {
            Physics.SyncTransforms(); var bad = new List<(Vector3 at, char way, float drop, string on)>(); var hits = new RaycastHit[64]; int all = ~0; const QueryTriggerInteraction no = QueryTriggerInteraction.Ignore;
            for (float x = House.xMin; x < House.xMax; x += Grid) for (float z = House.yMin; z < House.yMax; z += Grid)
            {
                int n = Physics.RaycastNonAlloc(new Vector3(x, 100f, z), Vector3.down, hits, 262f, all, no);
                for (int i = 0; i < n; i++)
                {
                    Vector3 f = hits[i].point; if (hits[i].normal.y < 0.9f || f.y > 1f || f.y < -100f && (f.y < -165f || f.y > -155f)) continue;   // the floors of all storeys but the basement's, which has nothing under it (D-0644: the ground floor too, the basement's stairs open in it). Between the two storeys there is only furniture: hopping off a chair is no fall
                    Vector3 a = f + Vector3.up * (Radius + 1f), b = f + Vector3.up * (High - Radius); if (Physics.CheckCapsule(a, b, Radius + 0.5f, all, no) || !Physics.Raycast(b, Vector3.up, 260f, all, no)) continue;   // nobody fits (a wall it only just touches would not stop the cast below), or it is out of doors
                    if (!Wide(f)) continue; Vector3 up = Vector3.up * Knee; if (Physics.CheckCapsule(a + up, b + up, Radius, all, no)) up = Vector3.up * 0.5f;
                    foreach (var (way, to) in new[] { ('E', Vector3.right), ('W', Vector3.left), ('N', Vector3.forward), ('S', Vector3.back) })
                    {
                        if (Physics.CapsuleCast(a + up, b + up, Radius, to, Step, all, no)) continue;
                        float drop = Physics.SphereCast(f + to * Step + Vector3.up * (Radius + 2f), 2f, Vector3.down, out RaycastHit under, 300f, all, no) ? f.y - under.point.y : 300f; if (drop > Fall) bad.Add((f, way, drop, Path(hits[i].transform)));
                    }
                }
            }
            return bad.GroupBy(b => (b.on, b.way)).Select(g => $"{g.Key.way}, {g.Max(b => b.drop):F0} deep, from {g.Key.on}: x {g.Min(b => b.at.x):F0}..{g.Max(b => b.at.x):F0}, y {g.First().at.y:F0}, z {g.Min(b => b.at.z):F0}..{g.Max(b => b.at.z):F0}").ToList();
        }

        /// <summary>A floor, not the top of a railing or a cable.</summary>
        private static bool Wide(Vector3 f) { int on = 0; foreach (Vector3 d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) if (Physics.Raycast(f + d * 5f + Vector3.up * 2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore)) on++; return on >= 3; }

        private static string Path(Transform t) { string p = t.name; while ((t = t.parent) != null) p = t.name + "/" + p; return p; }
    }
}
#endif
