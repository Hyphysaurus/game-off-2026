#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the balloon bounce in the garden (D-0530). Re-run safe: replaces its own root.</summary>
    public static class LeapLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Model = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Obstacles/trampoline_3_001.prefab";

        [MenuItem("Shift Jam/Mini Games/Land Balloon Bounce (D-0530)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Leap");
            if (!l.Open("Balloon Bounce (D-0530)")) return;
            var s = l.Settings<LeapSettings>(LeapSettings.ResourceName); l.Cue(s, "bounce", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "pop", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "spike", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Balloon bounce", "Garden"); var wish = new Vector3(400f, 0f, 120f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(7.5f, 7.5f), 22f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            // the Battle Stadium's round trampoline, the one the toy trampoline piece has
            Transform looks = l.Child("Trampoline", l.Root, o, Quaternion.identity); GameObject g = l.Place(Model, looks); if (g == null) { l.Finish(); return; }
            foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Rigidbody || c is AudioSource || c is MonoBehaviour).OrderBy(c => c is Collider ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c);
            Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= (LeapRun.Round * 2f + 1.6f) / Mathf.Max(b.size.x, b.size.z); b = MiniGameLanding.Box(g.transform); g.transform.position += o - new Vector3(b.center.x, b.min.y, b.center.z); b = MiniGameLanding.Box(g.transform); l.Say($"the trampoline is {b.size:F2}");
            // where its mat is: a ray down its middle on its own mesh
            float top = b.max.y; foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>(true)) { var m = f.gameObject.AddComponent<MeshCollider>(); m.sharedMesh = f.sharedMesh; } Physics.SyncTransforms(); top = Physics.RaycastAll(new Ray(o + new Vector3(0.4f, 30f, 0.3f), Vector3.down), 31f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider.transform.IsChildOf(g.transform)).Select(h => h.point.y).DefaultIfEmpty(b.max.y).Max(); foreach (MeshCollider m in g.GetComponentsInChildren<MeshCollider>(true)) Object.DestroyImmediate(m); l.Say($"its mat is {top - o.y:F2} over the lawn");
            Transform solid = l.Child("Solid", l.Root, new Vector3(o.x, (top + o.y) * 0.5f, o.z), Quaternion.identity); solid.localScale = new Vector3(LeapRun.Round * 2f + 1f, (top - o.y) * 0.5f, LeapRun.Round * 2f + 1f); GameObject drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder); var hull = solid.gameObject.AddComponent<MeshCollider>(); hull.sharedMesh = drum.GetComponent<MeshFilter>().sharedMesh; hull.convex = true; Object.DestroyImmediate(drum);
            Transform mat = l.Child("Mat", l.Root, new Vector3(o.x, top, o.z), Quaternion.identity);

            Material[] looksOf = { l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("GearYellow", new Color(0.98f, 0.76f, 0.2f), 0.4f), l.Paint("GearGreen", new Color(0.36f, 0.75f, 0.38f), 0.4f), l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f) }; Material black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject p = GameObject.CreatePrimitive(kind); p.name = name; Object.DestroyImmediate(p.GetComponent<Collider>()); p.transform.SetParent(on, false); p.transform.localPosition = at; p.transform.localScale = size; p.GetComponent<MeshRenderer>().sharedMaterial = m; return p; }
            var show = new LeapRun(s, 2); Transform[] balloons = Enumerable.Range(0, LeapRun.Out).Select(i => { Transform t = l.Child("Balloon " + (i + 1), mat, mat.position + show.At[i], Quaternion.identity); Part(PrimitiveType.Sphere, "Skin", t, Vector3.zero, new Vector3(1.25f, 1.5f, 1.25f), looksOf[i % looksOf.Length]); Part(PrimitiveType.Sphere, "Knot", t, Vector3.down * 0.8f, new Vector3(0.24f, 0.2f, 0.24f), looksOf[i % looksOf.Length]); Part(PrimitiveType.Cylinder, "String", t, Vector3.down * 1.35f, new Vector3(0.04f, 0.5f, 0.04f), white); return t; }).ToArray();
            Transform spike = l.Child("Spiky ball", mat, mat.position + show.Spike, Quaternion.identity); Part(PrimitiveType.Sphere, "Ball", spike, Vector3.zero, Vector3.one * 0.95f, black); foreach (Vector3 way in new[] { Vector3.up, Vector3.right, Vector3.forward, new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f), new Vector3(1f, 1f, -1f), new Vector3(-1f, 1f, -1f) }) Part(PrimitiveType.Cube, "Spike", spike, Vector3.zero, new Vector3(0.13f, 1.5f, 0.13f), black).transform.localRotation = Quaternion.FromToRotation(Vector3.up, way.normalized);
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(14f, 4f, 14f); l.Set(play.gameObject.AddComponent<LeapGame>(), ("mat", mat), ("looks", looks), ("balloons", balloons.Cast<Object>().ToArray()), ("spike", spike));

            (string name, float late, bool minds)[] hands = { ("steers well", 0.1f, true), ("steers slowly (0.35 s)", 0.35f, true), ("does not mind the ball", 0.2f, false), ("never steers", 99f, false) }; foreach (var h in hands) { int star = 0; float n = 0f, left = 0f; for (int seed = 0; seed < 200; seed++) { LeapRun r = Play(s, seed, h.late, h.minds); n += r.Popped / 200f; left += Mathf.Max(0f, r.Seconds) / 200f; if (r.Won) star++; } l.Say($"{h.name}: the star {star} of 200, {n:F1} balloons, {left:F0} s left"); if (h.late == 0.1f) l.Check(star >= 140, "good steering wins the star"); if (h.late > 1f) l.Check(star <= 6, "that does not"); }
            l.Picture("leap_view", o + new Vector3(0f, 6f, -19f), o + Vector3.up * 5.5f, 58f); l.Picture("leap_room", o + new Vector3(-22f, 15f, -24f), o + Vector3.up * 3f, 60f); l.Finish();
        }

        private static LeapRun Play(LeapSettings s, int seed, float late, bool minds)
        {
            var r = new LeapRun(s, seed); const float Dt = 1f / 60f; Vector3 p = Vector3.up * 0.3f, v = Vector3.zero; float think = 0f; Vector2 go = Vector2.zero;
            while (!r.Over)
            {
                if (p.y <= 0f && v.y <= 0f) { p.y = 0f; if (new Vector2(p.x, p.z).magnitude > LeapRun.Round + 0.5f) { r.Low(); p = Vector3.up * 0.3f; v = Vector3.zero; } else v.y = Mathf.Sqrt(2f * 25f * r.Bounce()); }
                if (late < 50f && (think -= Dt) <= 0f)
                {
                    think = late; float apex = v.y > 0f ? p.y + v.y * v.y / 50f : p.y, best = float.MaxValue; Vector3 to = Vector3.zero; foreach (Vector3 b in r.At) { float flat = new Vector2(b.x - p.x, b.z - p.z).magnitude, up = b.y - LeapRun.Chest; if (up > apex + 1f) continue; float cost = flat + (v.y <= 0f && up > p.y + 1f ? 9f : 0f) + Mathf.Abs(up - p.y) * 0.3f; if (cost < best) { best = cost; to = b; } }
                    var want = new Vector2(to.x, to.z); if (best > 900f) want = Vector2.zero; if (v.y < 0f && p.y < 1.8f) want = Vector2.ClampMagnitude(new Vector2(p.x, p.z), 3.2f); Vector2 d = want - new Vector2(p.x, p.z) - new Vector2(v.x, v.z) * 0.15f; if (minds) { Vector3 away = p + Vector3.up * LeapRun.Chest - r.Spike; if (away.magnitude < 2.6f) d += new Vector2(away.x, away.z).normalized * 3f; } go = Vector2.ClampMagnitude(d, 1f);
                }
                var flatV = Vector2.MoveTowards(new Vector2(v.x, v.z), go * 7.75f, 30f * Dt); v = new Vector3(flatV.x, v.y - (v.y > 0f ? 25f : 37.5f) * Dt, flatV.y); p += v * Dt; if (r.Tick(Dt, p) == LeapRun.Event.Spike) v.y = Mathf.Min(v.y, 0f);
            }
            return r;
        }
    }
}
#endif
