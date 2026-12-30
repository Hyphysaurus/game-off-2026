#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0652: small notes of his play of 29 Dec, all in Greybox. The bedroom's lattice is a shut door now, the leaning tower's blocks touch, the
    /// tunnel's boosts point both ways, the brick outside the playroom window can be run along, and the ride on the string of lights ends where
    /// teal arrows (those of the wardrobe roof) lead up the ruler and out of the window. Can be run again: what it adds is under its own root.
    /// </summary>
    public static class NotesDec29Lander
    {
        private const string RootName = "Notes of 29 Dec (D-0652)", Garden = "Environment/Zones/R0_Outside/Garden Gameplay/", Glow = "Travel_Glow";

        [MenuItem("Shift Jam/House/Notes of 29 Dec, Lay Them Again (D-0652)")]
        public static void Land()
        {
            var l = new MiniGameLanding("NotesDec29"); if (!l.Open(RootName)) return;
            Transform Get(string path) { Transform t = Objectives.Resolve(l.Scene, path); l.Check(t != null, path); return t; }

            // the door out of the bedroom: a panel behind the bars, it slides away with them
            Transform screen = Get("House Great Hall/Long view/Lattice/Screen");
            if (screen != null)
            {
                Transform old = screen.Find("Panel"); if (old != null) Object.DestroyImmediate(old.gameObject);
                Bounds b = screen.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                Material paint = Get("House Great Hall/Long view/Jamb")?.GetComponent<Renderer>().sharedMaterial;
                Cube(screen, "Panel", b.center, new Vector3(0.4f, b.size.y - 5f, b.size.z - 5f), Quaternion.identity, paint, false);
                RoadGate gate = screen.parent.GetComponent<RoadGate>(); if (l.Check(gate != null, "the lattice's gate")) l.Set(gate, ("unseenWords", GreatHallLayout.ShutWords));
            }

            // the tower: every block on the one below
            Transform tower = Get("House Things/Playroom/Leaning tower/Tower");
            if (tower != null)
            {
                float top = float.NaN;
                foreach (Transform k in tower.Cast<Transform>().Where(t => t.GetComponent<Renderer>() != null).OrderBy(t => t.position.y).ToList())
                {
                    Bounds b = k.GetComponent<Renderer>().bounds; if (!float.IsNaN(top)) k.position += Vector3.up * (top - b.min.y);
                    top = k.GetComponent<Renderer>().bounds.max.y; EditorUtility.SetDirty(k);
                }
                l.Say($"tower stands {top:F1} high");
            }

            // the tunnel's boosts push whichever way one drives: an arrow at either end, nothing between
            int both = 0;
            foreach (Transform pad in l.All.Where(t => t != null && t.name == "BoostArrow" && Mathf.Abs(t.position.y + 26f) < 1f && Mathf.Abs(t.position.z + 40f) < 1f))
            {
                Transform arrows = pad.Find("Arrows"), mid = arrows != null ? arrows.Find("Chevron2") : null, back = arrows != null ? arrows.Find("Chevron3") : null; if (mid == null || back == null) continue;
                mid.gameObject.SetActive(false); back.localEulerAngles = Vector3.zero; both++;
            }
            l.Check(both == 4, $"{both} boosts of the tunnel point both ways");

            // the brick outside, from the window to the corner
            int walls = 0; foreach (Transform w in l.All.Where(t => t != null && t.parent != null && t.parent.name == "R3_Playroom" && t.name == "Wall_N" && t.TryGetComponent(out Collider c) && c.bounds.max.z > 27f && c.bounds.min.x > 540f && t.gameObject.activeInHierarchy)) { if (w.GetComponent<RunWall>() == null) w.gameObject.AddComponent<RunWall>(); walls++; }
            l.Check(walls == 2, $"{walls} brick walls to run along");

            // the window: out over the ruler and the block
            Transform edge = Get("Grip Edges (D-0416)/Window ramp"); if (edge != null) edge.gameObject.SetActive(false);   // a grab edge half way up the ruler, over nothing
            Transform step = Get(Garden + "Window Step"), ruler = Get(Garden + "Window Ramp"); Material glow = l.All.Where(t => t != null).Select(t => t.GetComponent<Renderer>()).Where(r => r != null && r.sharedMaterial != null).Select(r => r.sharedMaterial).FirstOrDefault(m => m.name == Glow);
            if (l.Check(step != null && ruler != null && glow != null, "the block, the ruler and the arrows' glow"))
            {
                Bounds s = step.GetComponent<Renderer>().bounds;
                Cube(l.Root, "Block beside the step", new Vector3(s.max.x + 2.2f, s.center.y, 20.2f), new Vector3(4.4f, s.size.y, 2.8f), Quaternion.identity, step.GetComponent<Renderer>().sharedMaterial, true);
                Physics.SyncTransforms();
                foreach (float x in new[] { 498f, 495.6f, 493.2f, 490.8f }) Arrow(l, new Vector3(x, 52f, 17.3f), Vector3.left, glow);
                foreach (float z in new[] { 17.4f, 19.8f }) Arrow(l, new Vector3(s.center.x, 52f, z), Vector3.forward, glow);
            }
            l.Finish();
        }

        private static GameObject Cube(Transform on, string name, Vector3 at, Vector3 size, Quaternion turn, Material m, bool solid)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(on, true); g.transform.SetPositionAndRotation(at, turn); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }

        /// <summary>Two thin bars on what lies under the point, their tip the way it leads.</summary>
        private static void Arrow(MiniGameLanding l, Vector3 over, Vector3 way, Material glow)
        {
            if (!Physics.Raycast(over, Vector3.down, out RaycastHit h, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.normal.y < 0.6f) { l.Fail($"nothing to paint an arrow on at {over}"); return; }
            Vector3 ahead = Vector3.ProjectOnPlane(way, h.normal).normalized; Quaternion flat = Quaternion.LookRotation(ahead, h.normal);
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject bar = Cube(l.Root, "Arrow", h.point + h.normal * 0.03f + flat * new Vector3(side * 0.42f, 0f, 0f), new Vector3(1.1f, 0.03f, 0.26f), flat * Quaternion.Euler(0f, side * 32f, 0f), glow, false);
                bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
#endif
