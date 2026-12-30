#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0663, his note of 29 Dec 23:55 ("we can place this ON the machine itself, right now its floating"): the prize hatch lay on an unseen slab
    /// 15 over the claw machine. It lies on the machine's own roof now, and the slab is off: the machine's own shape is solid.</summary>
    public static class ClawHatchLander
    {
        private const string Root = "Claw hatch (D-0663)";

        [MenuItem("Shift Jam/House/Claw Hatch On The Roof (D-0663)")]
        public static void Land()
        {
            var l = new MiniGameLanding("ClawHatch"); if (!l.Open(Root)) return; Transform way = l.All.FirstOrDefault(t => t != null && t.name == "Way in" && t.GetComponent<ClawCaseDoor>() != null), lid = l.Find("Claw machine lid");
            if (!l.Check(way != null, "the hatch") || !l.Check(lid != null, "the unseen slab")) { l.Finish(); return; }
            foreach (Collider c in lid.GetComponents<Collider>()) c.enabled = false; Physics.SyncTransforms(); Vector3 at = way.position; float low = 0f, high = 0f; string on = ""; bool flat = false;
            foreach (Vector2 to in new[] { new Vector2(-98.5f, 105.2f), new Vector2(-100.5f, 104.6f), new Vector2(-101.5f, 104f), new Vector2(-102.5f, 104.5f), new Vector2(-100.5f, 102.5f), new Vector2(-103f, 102f), new Vector2(-100f, 107f) })
            {
            if (flat) break; at.x = to.x; at.z = to.y; low = float.MaxValue; high = float.MinValue;
            foreach (float x in new[] { -3.3f, 0f, 3.3f }) foreach (float z in new[] { -1.9f, 0f, 1.9f }) { bool hit = Physics.Raycast(new Vector3(at.x + x, 84f, at.z + z), Vector3.down, out RaycastHit h, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); float y = hit ? h.point.y : 0f; low = Mathf.Min(low, y); high = Mathf.Max(high, y); on = hit ? h.collider.name : "nothing"; }
            flat = high - low < 0.06f && low > 60f;
            }
            if (l.Check(flat, $"the roof is flat under it at {at.x:F1}, {at.z:F1} ({low:F2} to {high:F2}, {on})")) way.position = new Vector3(at.x, high + 0.02f, at.z);
            // the summit's star and its coins lay on the slab too
            int moved = 0; foreach (Transform t in l.All.Where(t => t != null && (t.name == "Summit Star" && t.GetComponent<WayBackStar>() != null || t.name.StartsWith("Coin bp_claw_top")) && t.position.y > 85f).ToArray())
            {
                Vector3 p = t.position; float over = p.y - 85f; for (int k = 0; k < 12; k++, p.x = Mathf.MoveTowards(p.x, -97f, 1.5f)) if (Physics.Raycast(new Vector3(p.x, 90f, p.z), Vector3.down, out RaycastHit h, 24f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { t.position = h.point + Vector3.up * over; moved++; break; }
            }
            l.Say($"{moved} things of the summit put down on the roof");
            Transform bucket = l.Find("Bucket on the roof (the way in)"); if (bucket != null) l.Say("the old bucket is " + (bucket.TryGetComponent(out Renderer r) && r.enabled && bucket.gameObject.activeInHierarchy ? "seen" : "off")); l.Finish();
        }
    }
}
#endif
