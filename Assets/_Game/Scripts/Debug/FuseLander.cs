#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands hot potato in the first room with space (D-0522). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class FuseLander
    {
        private const string Bodies = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Full_Body/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Hot Potato (D-0522)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Fuse");
            if (!l.Open("Hot Potato (D-0522)")) return;
            var s = l.Settings<FuseSettings>(FuseSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "mine", Sfx + "UI/Error_v3.wav"); l.Cue(s, "passed", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "tick", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "bang", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float H = FuseRun.Half; (string room, Vector3 wish)[] rooms = { ("Playroom", new Vector3(500f, 0f, -170f)), ("Bedroom", new Vector3(-80f, 0f, -40f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, Vector2.one * (H + 1.2f), 10f, r.room == "Playroom" ? 200f : 130f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Hot potato", room); Vector3 o = l.Root.position;

            Material floor = l.Paint("FuseFloor", new Color(0.95f, 0.74f, 0.42f), 0.1f), line = l.Paint("FuseLine", new Color(0.8f, 0.42f, 0.24f), 0.1f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), rope = l.Paint("PourPeg", new Color(0.94f, 0.82f, 0.62f), 0.2f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Edge", l.Root, Vector3.up * 0.02f, new Vector3(H * 2f + 1f, 0.04f, H * 2f + 1f), line); Part(PrimitiveType.Cube, "Floor", l.Root, Vector3.up * 0.04f, new Vector3(H * 2f, 0.04f, H * 2f), floor); Part(PrimitiveType.Cylinder, "Circle", l.Root, Vector3.up * 0.06f, new Vector3(5f, 0.01f, 5f), line); Part(PrimitiveType.Cylinder, "Circle inside", l.Root, Vector3.up * 0.065f, new Vector3(4.5f, 0.012f, 4.5f), floor);
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * 0.07f, Quaternion.identity); string[] who = { "Hot_dog", "Sushi", "Eggplant" }; var start = new FuseRun(s, 1); var others = new Transform[who.Length]; for (int i = 0; i < who.Length; i++)
            {
                Transform t = l.Child(who[i].Replace('_', ' '), middle, middle.TransformPoint(new Vector3(start.At[i + 1].x, 0f, start.At[i + 1].y)), Quaternion.Euler(0f, 180f, 0f)); GameObject g = l.Place(Bodies + who[i] + "_001.prefab", t); if (g == null) { l.Finish(); return; } foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Animator || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(2f / b.size.y, 2f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += Vector3.up * (t.position.y - b.min.y); others[i] = t;
            }
            Transform bomb = l.Child("Bomb", middle, middle.position + Vector3.up * 0.62f, Quaternion.identity); Part(PrimitiveType.Sphere, "Ball", bomb, Vector3.zero, Vector3.one * 1.15f, black); Part(PrimitiveType.Cylinder, "Neck", bomb, Vector3.up * 0.6f, new Vector3(0.36f, 0.1f, 0.36f), black); Part(PrimitiveType.Cylinder, "Fuse", bomb, new Vector3(0.06f, 0.82f, 0f), new Vector3(0.09f, 0.18f, 0.09f), rope).transform.localRotation = Quaternion.Euler(0f, 0f, -18f); MeshRenderer spark = Part(PrimitiveType.Sphere, "Spark", bomb, new Vector3(0.12f, 1.05f, 0f), Vector3.one * 0.3f, red).GetComponent<MeshRenderer>(); Transform ring = Part(PrimitiveType.Cylinder, "Ring", middle, Vector3.up * 0.015f, new Vector3(2.3f, 0.01f, 2.3f), red).transform;
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(H * 2f, 4f, H * 2f); l.Set(play.gameObject.AddComponent<FuseGame>(), ("middle", middle), ("others", others.Cast<Object>().ToArray()), ("bomb", bomb), ("ring", ring), ("spark", spark), ("sparkOn", gold), ("sparkOff", red));

            string[] names = { "runs away well, hunts the nearest", "the same, walking", "runs from it, but slow to see (0.4 s)", "stands still", "wanders about" }; for (int k = 0; k < names.Length; k++) { int star = 0; float place = 0f, time = 0f; for (int seed = 0; seed < 200; seed++) { FuseRun r = Play(s, seed, k, out float t); time += t / 200f; place += (r.Won ? 1 : r.Many + 1) / 200f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, place {place:F1} on average, {time:F0} s"); if (k == 0) l.Check(star >= 80, "good running often wins the star"); if (k > 2) l.Check(star <= 24, "that seldom does"); }
            ring.gameObject.SetActive(false); l.Picture("fuse_room", o + new Vector3(-20f, 14f, -22f), o, 60f); others[0].localPosition = new Vector3(-3f, 0f, 0f); others[1].localPosition = new Vector3(4f, 0f, 3f); others[2].localPosition = new Vector3(1f, 0f, 6f); bomb.localPosition = others[0].localPosition + Vector3.up * 2.6f; ring.gameObject.SetActive(true); ring.localPosition = new Vector3(-3f, 0.015f, 0f); l.Picture("fuse_view", o + new Vector3(0f, 7f, -14f), o + new Vector3(0f, 1f, 1f), 58f); for (int i = 0; i < others.Length; i++) others[i].localPosition = new Vector3(start.At[i + 1].x, 0f, start.At[i + 1].y); bomb.localPosition = Vector3.up * 0.62f; ring.localPosition = Vector3.up * 0.015f; l.Finish();
        }

        private static FuseRun Play(FuseSettings s, int seed, int kind, out float time)
        {
            var run = new FuseRun(s, seed); var dice = new System.Random(seed + 11); const float Dt = 1f / 60f; var p = new Vector2(0f, -5f); Vector2 v = Vector2.zero, go = Vector2.zero; float think = 0f, top = kind == 1 ? 7.75f : 12.2f, turn = 0f; time = 0f;
            while (!run.Over && time < 120f)
            {
                time += Dt; if ((think -= Dt) <= 0f)
                {
                    think = kind == 2 ? 0.4f : 0.13f; go = Vector2.zero; if (kind == 4) { turn += ((float)dice.NextDouble() - 0.5f) * 1.5f; go = p.magnitude > 6f ? -p.normalized : new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)); }
                    else if (kind != 3) { if (run.Has == 0) { float best = float.MaxValue; for (int i = 1; i < FuseRun.All; i++) if (run.In[i] && (run.At[i] - p).magnitude < best) { best = (run.At[i] - p).magnitude; go = (run.At[i] + run.Looks(i) * 0.15f - p).normalized; } } else if (run.Has > 0) { Vector2 from = run.At[run.Has]; if ((from - p).magnitude < 7f) { float most = float.MinValue; for (int a = 0; a < 16; a++) { var w = new Vector2(Mathf.Sin(a * Mathf.PI / 8f), Mathf.Cos(a * Mathf.PI / 8f)); Vector2 q = p + w * 3f; float over = Mathf.Max(0f, Mathf.Abs(q.x) - 7f) + Mathf.Max(0f, Mathf.Abs(q.y) - 7f), good = (q - from).magnitude - over * 3f - q.magnitude * 0.15f; if (good > most) { most = good; go = w; } } } } }
                }
                v = Vector2.MoveTowards(v, go * top, 60f * Dt); p += v * Dt; p = new Vector2(Mathf.Clamp(p.x, -8.5f, 8.5f), Mathf.Clamp(p.y, -8.5f, 8.5f)); run.Tick(Dt, p);
            }
            return run;
        }
    }
}
#endif
