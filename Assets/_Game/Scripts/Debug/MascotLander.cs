#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Hides the lost mascots about the house (D-0493): in each room, in the most tucked-away place a toy can walk to. Re-run
    /// safe: replaces its own root.</summary>
    public static class MascotLander
    {
        private const string Stadium = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Characters/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Tall = 2.4f;

        [MenuItem("Shift Jam/Mini Games/Land Lost Mascots (D-0493)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Mascot");
            if (!l.Open("Lost Mascots (D-0493)")) return;
            var s = l.Settings<MascotSettings>(MascotSettings.ResourceName); l.Cue(s, "one", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "last", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Lost mascots", "Playroom"); float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f);
            var rooms = new (string room, Vector3 from, float within, (string name, string prefab)[] who)[]
            {
                ("bedroom", new Vector3(0f, 0f, 10f), 130f, new[] { ("The bull", "Bull_001"), ("The chick", "Chick_001") }),
                ("playroom", new Vector3(488f, 0f, -117f), 190f, new[] { ("The robot", "Robot_001"), ("The octopus", "Octopus_001"), ("The red bird", "Bird_001") }),
                ("living room", new Vector3(333f, -160f, -146f), 220f, new[] { ("The ostrich", "Ostrich_001"), ("The blue pig", "Pig_001") }),
                ("kitchen", new Vector3(601f, -160f, -126f), 190f, new[] { ("The cactus", "Cactus_001"), ("The other robot", "Robot_002") }),
                ("garden", new Vector3(506f, lawn, 130f), 200f, new[] { ("The green bird", "Bird_002") })
            };
            // nothing in the middle of a game, and no two mascots close together
            var keep = new List<Bounds>(); foreach (GameObject g in l.Scene.GetRootGameObjects()) if (g.transform != l.Root && MiniGameLanding.IsGame(g.name)) foreach (Collider c in g.GetComponentsInChildren<Collider>()) if (c.isTrigger) { Bounds b = c.bounds; b.Expand(4f); keep.Add(b); }
            var placed = new List<Vector3>(); var mascots = new List<Object>();
            foreach (var (room, from, within, who) in rooms)
            {
                List<Vector3> ground = l.Walk(from, 3f, within, room == "garden" ? 3f : 0.6f, 0.9f); var tried = ground.Where(p => (p - from).magnitude > within * 0.35f && !keep.Any(b => b.Contains(p + Vector3.up))).Select(p => (p, hidden: Hidden(p))).OrderByDescending(x => x.hidden).ToList(); l.Say($"{room}: {ground.Count} places to walk to, the most hidden {(tried.Count > 0 ? tried[0].hidden : 0):F2}");
                foreach (var (name, prefab) in who)
                {
                    var best = tried.FirstOrDefault(x => placed.All(q => (q - x.p).magnitude > 60f)); if (!l.Check(best.hidden > (room == "garden" ? 0.3f : 0.45f), $"{name} at {best.p:F0}, {best.hidden:P0} of the directions closed")) { l.Finish(); return; } placed.Add(best.p);
                    Transform t = l.Child(name, l.Root, best.p, Quaternion.identity); t.gameObject.layer = 2; var touch = t.gameObject.AddComponent<SphereCollider>(); touch.isTrigger = true; touch.radius = 1.6f; touch.center = Vector3.up * 1.2f; Transform look = l.Child("Looks", t, t.position, Quaternion.identity); GameObject body = l.Place(Stadium + prefab + ".prefab", look); if (body == null) { l.Finish(); return; }
                    foreach (Component c in body.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Animator || c is MonoBehaviour)) Object.DestroyImmediate(c); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; Bounds b = MiniGameLanding.Box(body.transform); body.transform.localScale *= Tall / b.size.y; b = MiniGameLanding.Box(body.transform); body.transform.position += best.p - new Vector3(b.center.x, b.min.y, b.center.z); mascots.Add(t);
                }
            }
            Transform play = l.Child("Finder", l.Root, Vector3.zero, Quaternion.identity); l.Set(play.gameObject.AddComponent<LostMascots>(), ("mascots", mascots.ToArray())); l.Check(mascots.Select(m => m.name).Distinct().Count() == mascots.Count, mascots.Count + " mascots, no name twice");
            for (int i = 0; i < placed.Count; i++) { Vector3 best = Vector3.zero; float far = 0f; for (int a = 0; a < 24; a++) { Vector3 way = Quaternion.Euler(-14f, a * 15f, 0f) * Vector3.forward; float d = Physics.Raycast(placed[i] + Vector3.up * 1.5f, way, out RaycastHit h, 14f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 14f; if (d > far) { far = d; best = way; } } l.Picture("mascot_" + i, placed[i] + Vector3.up * 1.5f + best * (far * 0.9f), placed[i] + Vector3.up * 1.2f, 60f); } l.Finish();
        }

        /// <summary>The share of directions that something closes within twelve, counted at a toy's eyes and at twice that.</summary>
        private static float Hidden(Vector3 p) { int n = 0; for (int a = 0; a < 16; a++) foreach (float up in new[] { 1.5f, 5f }) if (Physics.Raycast(p + Vector3.up * up, Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) n++; if (Physics.Raycast(p + Vector3.up * 3f, Vector3.up, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) n += 6; return n / 38f; }
    }
}
#endif
