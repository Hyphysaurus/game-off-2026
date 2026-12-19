#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the koi pond (D-0450): finds a stretch of shore by itself. Re-run safe: replaces its own root.</summary>
    public static class KoiLander
    {
        private const string Koi = "Assets/ToonScapes/Spring Isles/Prefabs/Animals/TSI_Fish_01", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Water = "Assets/ARTnGAME/Toon Effects Maker/Sounds/water/", Art = "Assets/_Game/Art/MiniGames/";
        private const int Count = 6;

        [MenuItem("Shift Jam/Mini Games/Land Koi Pond (D-0450)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Koi");
            if (!l.Open("Koi Pond (D-0450)")) return;
            var s = l.Settings<KoiSettings>(KoiSettings.ResourceName);
            l.Cue(s, "dip", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "under", Water + "190085__tran5ient__splash3.wav"); l.Cue(s, "land", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Error_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Koi pond", "Garden");

            MeshFilter pond = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(m => m.name == "Water" && m.transform.parent != null && m.transform.parent.name == "Pond");
            if (pond == null) { l.Fail("no pond"); l.Finish(); return; }
            Vector3[] edge = pond.sharedMesh.vertices.Select(v => pond.transform.TransformPoint(v)).ToArray(); float water = edge[0].y;
            if (!Shore(l, s, edge, water, out Vector3 stand, out Vector3 into, out Vector3 eye, out Vector3 fished)) { l.Fail("no stretch of shore is open enough"); l.Finish(); return; }
            Quaternion facing = Quaternion.LookRotation(into); l.Root.position = stand;
            Transform middle = l.Child("Middle", l.Root, fished, facing);

            var koi = new Object[Count]; var start = new KoiRun(s, Count, 1);
            for (int i = 0; i < Count; i++)
            {
                Transform t = l.Child("Koi " + (i + 1), middle, middle.position, facing); koi[i] = t; GameObject g = l.Place(Koi + "ABC"[i % 3] + ".prefab", t); if (g == null) { l.Finish(); return; }
                foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (Animator a in g.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;
                g.transform.localScale *= 3.6f / MiniGameLanding.Box(g.transform).size.z; g.transform.position += t.position - MiniGameLanding.Box(g.transform).center;
                t.localPosition = new Vector3(start.Fish[i].At.x, -0.7f, start.Fish[i].At.y); t.localRotation = Quaternion.Euler(0f, start.Fish[i].Way, 0f);
            }
            Transform Ball(string name, Transform on, Vector3 at, float size, Material m) { var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); b.name = name; Object.DestroyImmediate(b.GetComponent<Collider>()); b.transform.SetParent(on, false); b.transform.localPosition = at; b.transform.localScale = Vector3.one * size; b.GetComponent<MeshRenderer>().sharedMaterial = m; return b.transform; }
            Material red = l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), gold = l.Glow(Art + "AimLight.mat"), wood = l.Paint("KoiRod", new Color(0.5f, 0.32f, 0.18f), 0.2f);
            Transform bob = l.Child("Float", middle, middle.position, facing); Ball("Red", bob, new Vector3(0f, 0.25f, 0f), 1f, red); Ball("White", bob, new Vector3(0f, 0.05f, 0f), 0.96f, white);
            Transform mark = l.Child("Mark", middle, middle.position, facing); Transform sign = l.Block("Sign", mark); sign.localRotation = Quaternion.Euler(45f, 0f, 45f); sign.localScale = Vector3.one * 1.1f; sign.GetComponentInChildren<Renderer>().sharedMaterial = gold;

            // the rod stands in the bank and leans out over the water
            Vector3 right = Vector3.Cross(Vector3.up, into), foot = Ground(stand + right * 5f, water), end = foot + into * 8f + Vector3.up * 9f;
            Transform rod = l.Child("Rod", l.Root, foot, Quaternion.LookRotation(end - foot)); Transform stick = l.Block("Stick", rod); stick.localPosition = Vector3.forward * ((end - foot).magnitude * 0.5f - 0.4f); stick.localScale = new Vector3(0.35f, 0.35f, (end - foot).magnitude + 0.8f); stick.GetComponentInChildren<Renderer>().sharedMaterial = wood;
            Transform tip = l.Child("Tip", l.Root, end, facing), line = l.Child("Line", l.Root, end, facing); Transform thread = l.Block("Thread", line); thread.localPosition = Vector3.forward * 0.5f; thread.localScale = new Vector3(0.07f, 0.07f, 1f); thread.GetComponentInChildren<Renderer>().sharedMaterial = white;
            Vector3 post = middle.position + right * (s.half.x * 0.75f) - into * (s.half.y * 0.6f); Transform strain = l.Gauge(l.Root, post, facing, 5f, 0.75f, out GameObject gauge);

            Vector3 aim = middle.position - into * 1f; Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(aim - eye));
            Transform spot = l.Child("Play", l.Root, stand, facing); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(14f, 10f, 10f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<KoiGame>(), ("session", session), ("view", view), ("middle", middle), ("koi", koi), ("bob", bob), ("mark", mark), ("tip", tip), ("line", line), ("strain", strain), ("gauge", gauge));

            string[] names = { "a careful hand", "a slow one", "holds on always", "presses all the time" }; var stars = new int[names.Length]; float longest = 0f;
            for (int kind = 0; kind < names.Length; kind++)
            {
                float landed = 0f; for (int seed = 0; seed < 100; seed++) { int got = Play(s, seed, kind, ref longest); landed += got / 100f; if (got >= s.starKoi) stars[kind]++; }
                l.Say($"{names[kind]}: {landed:F1} koi, the star {stars[kind]} of 100");
            }
            l.Say($"the longest round ended by itself: {longest:F0} s"); l.Check(stars[0] >= 75, "a careful hand wins the star"); l.Check(stars[1] < stars[0], "a slow one less often"); l.Check(stars[2] == 0 && stars[3] == 0, "holding on or hammering never");

            bob.localPosition = new Vector3(3f, 0f, 1f); mark.localPosition = new Vector3(3f, 2.8f, 1f); Vector3 way = bob.position - tip.position; line.rotation = Quaternion.LookRotation(way); line.localScale = new Vector3(1f, 1f, way.magnitude);
            l.Picture("koi_view", view.position, aim, s.fieldOfView); foreach (Transform t in new[] { bob, mark, line, gauge.transform }) t.gameObject.SetActive(false);
            l.Picture("koi_near", stand - right * 10f - into * 8f + Vector3.up * 7f, middle.position, 60f); l.Picture("koi_garden", stand - into * 50f + Vector3.up * 35f, middle.position, 60f);
            l.Finish();
        }

        private static Vector3 Ground(Vector3 p, float water) => Physics.Raycast(new Vector3(p.x, water + 40f, p.z), Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : p;

        /// <summary>The pond's bed: the first thing under a point of the water.</summary>
        private static float Bed(Vector3 p, float water) { RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 0.2f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore); return hits.Length == 0 ? water - 40f : hits.Max(h => h.point.y); }

        private static bool Inside(Vector3[] edge, Vector3 p)
        {
            bool inside = false; for (int i = 0, j = edge.Length - 1; i < edge.Length; j = i++) if (edge[i].z > p.z != edge[j].z > p.z && p.x < (edge[j].x - edge[i].x) * (p.z - edge[i].z) / (edge[j].z - edge[i].z) + edge[i].x) inside = !inside;
            return inside;
        }

        /// <summary>Walks round the pond: dry, level ground with nothing over it, the whole fished water in the pond and deep, and
        /// nothing between the view and it. The least cluttered place nearest the house wins.</summary>
        private static bool Shore(MiniGameLanding l, KoiSettings s, Vector3[] edge, float water, out Vector3 stand, out Vector3 into, out Vector3 eye, out Vector3 fished)
        {
            Physics.SyncTransforms(); stand = into = eye = fished = Vector3.zero; float best = float.MaxValue; int open = 0, dry = 0, over = 0, shape = 0, shallow = 0, seen = 0, busy = 0;
            Bounds[] others = l.Scene.GetRootGameObjects().Where(g => g.transform != l.Root && MiniGameLanding.IsGame(g.name)).SelectMany(g => g.GetComponentsInChildren<Renderer>()).Select(r => r.bounds).ToArray();
            // reeds and lilies have no colliders: their drawn boxes count
            Bounds[] plants = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.name != "Water" && r.transform.root != l.Root && r.bounds.size.x < 60f && r.bounds.size.z < 60f && r.bounds.max.y > water - 0.5f && r.bounds.min.y < water + 30f).Select(r => r.bounds).ToArray();
            for (int i = 0; i < edge.Length; i++)
                for (float t = 0f; t < 1f; t += 0.1f)
                {
                    Vector3 a = edge[i], b = edge[(i + 1) % edge.Length], p = Vector3.Lerp(a, b, t), n = Vector3.Cross(Vector3.up, (b - a).normalized); if (!Inside(edge, p + n * 3f)) n = -n;
                    for (float back = 4f; back <= 14f; back += 2f)
                    {
                        Vector3 at = Ground(p - n * back, water); if (Inside(edge, at) || at.y < water + 0.3f || at.y > water + 8f) { dry++; continue; }
                        Vector3 mid = p + n * (s.half.y + 10f); mid.y = water; Vector3 side = Vector3.Cross(Vector3.up, n), from = at + n * 3f + Vector3.up * 16f; bool good = !Physics.CheckCapsule(at + Vector3.up * 1.2f, at + Vector3.up * 3f, 0.9f, ~0, QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(from, 1f, ~0, QueryTriggerInteraction.Ignore); if (!good) over++;
                        for (int x = -1; x <= 1 && good; x++) for (int z = -1; z <= 1 && good; z++)
                        {
                            Vector3 w = mid + side * (x * (s.half.x + 1f)) + n * (z * s.half.y); if (!Inside(edge, w)) { shape++; good = false; } else if (Bed(w, water) > water - 1.3f) { shallow++; good = false; } else if (Physics.Linecast(from, w + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore)) { seen++; good = false; }
                        }
                        if (!good) continue; open++;
                        var box = new Bounds(mid, new Vector3(Mathf.Abs(side.x) * s.half.x + Mathf.Abs(n.x) * s.half.y, 3f, Mathf.Abs(side.z) * s.half.x + Mathf.Abs(n.z) * s.half.y) * 2f); if (others.Any(o => o.Intersects(new Bounds(at, Vector3.one * 24f)) || o.Intersects(box))) { busy++; continue; }
                        float clutter = plants.Count(o => o.Intersects(box)); for (int x = -2; x <= 2; x++) { Vector3 w = mid + side * (x * s.half.x * 0.5f); var ray = new Ray(from, w - from); clutter += 2f * plants.Count(o => o.IntersectRay(ray, out float d) && d < (w - from).magnitude); }
                        float score = clutter * 60f + Vector3.Distance(at, new Vector3(480f, water, 135f)); if (score < best) { best = score; stand = at; into = n; eye = from; fished = mid; }
                    }
                }
            l.Say($"shore: {open} open; turned down: ground {dry}, something over it {over}, pond too narrow {shape}, too shallow {shallow}, view {seen}, another game {busy}");
            if (best < float.MaxValue) l.Say($"ok: {open} open places on the shore; taken {stand}, score {best:F0}"); return best < float.MaxValue;
        }

        private static int Play(KoiSettings s, int seed, int kind, ref float longest)
        {
            var run = new KoiRun(s, Count, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; float seen = 0f, t = 0f, react = 0f; KoiRun.Phase was = run.Now; bool pulled = false, hold = false;
            for (; t < 900f && run.Now != KoiRun.Phase.Over; t += Dt)
            {
                if (run.Now != was || run.Pulling != pulled) { was = run.Now; pulled = run.Pulling; seen = 0f; react = kind == 0 ? 0.2f + 0.15f * (float)dice.NextDouble() : 0.3f + 0.3f * (float)dice.NextDouble(); }
                seen += Dt; Vector2 stick = Vector2.zero; bool press = false;
                if (run.Now == KoiRun.Phase.Float && run.On < 0)
                {
                    Vector2 near = Vector2.one * 99f; foreach (KoiRun.Koi f in run.Fish) if (f.Fright <= 0f && (f.At - run.Float).magnitude < near.magnitude) near = f.At - run.Float;
                    if (near.magnitude > 5f && near.magnitude < 50f) stick = near.normalized;
                }
                if (kind == 3) { press = Mathf.FloorToInt(t / Dt) % 8 == 0; hold = true; }
                else if (run.Now == KoiRun.Phase.Bite) press = seen > react;
                else if (run.Now == KoiRun.Phase.Reel) hold = kind == 2 || (seen > react ? !run.Pulling : hold);
                run.Tick(Dt, stick, press, hold);
            }
            longest = Mathf.Max(longest, t); return run.Landed;
        }
    }
}
#endif
