#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the hurdle race in the playroom (D-0514). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class HurdleLander
    {
        private const string Bodies = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Full_Body/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Hurdle Race (D-0514)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Hurdle");
            if (!l.Open("Hurdle Race (D-0514)")) return;
            var s = l.Settings<HurdleSettings>(HurdleSettings.ResourceName); l.Cue(s, "ready", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "go", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "tooEarly", Sfx + "UI/Error_v3.wav"); l.Cue(s, "first", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float Lane = HurdleRun.Lane, Long = HurdleRun.Length + 10f, Wide = Lane * 4f;
            // a long strip is rare: both ways in three rooms, the first that is free
            (string room, Vector3 wish)[] rooms = { ("Playroom", new Vector3(490f, 0f, -90f)), ("Hallway", new Vector3(180f, 0f, -100f)), ("Bedroom", new Vector3(0f, 0f, 0f)) }; string room = null; foreach (var r in rooms) { foreach (bool across in new[] { false, true }) { var half = new Vector2(Wide * 0.5f + 0.6f, Long * 0.5f + 0.4f); Vector3 at = l.Free(r.wish, across ? new Vector2(half.y, half.x) : half, 9f, r.room == "Playroom" ? 220f : 130f, false); l.Say($"{r.room}, {(across ? "across" : "along")}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, across ? 90f : 0f, 0f)); room = r.room; break; } if (room != null) break; }
            if (room == null) { l.Fail("no strip for the track"); l.Finish(); return; } l.Star(s.star, "Hurdle race", room); Vector3 o = l.Root.position;

            Material track = l.Paint("HurdleTrack", new Color(0.78f, 0.33f, 0.24f), 0.1f), own = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), green = l.Paint("ChickGo", new Color(0.25f, 0.85f, 0.35f), 0.4f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Track", l.Root, Vector3.up * 0.02f, new Vector3(Wide + 0.5f, 0.04f, Long), track); float ownX = -0.5f * Lane; Part(PrimitiveType.Cube, "Own lane", l.Root, new Vector3(ownX, 0.04f, 0f), new Vector3(Lane, 0.04f, Long), own); for (int i = 0; i <= 4; i++) Part(PrimitiveType.Cube, "Line", l.Root, new Vector3((i - 2) * Lane, 0.06f, 0f), new Vector3(0.14f, 0.03f, Long), white);
            Transform start = l.Child("Start", l.Root, l.Root.TransformPoint(new Vector3(ownX, 0.06f, -Long * 0.5f + 4.5f)), l.Root.rotation); Part(PrimitiveType.Cube, "Start line", start, new Vector3(-ownX, 0.01f, 0.6f), new Vector3(Wide, 0.03f, 0.3f), white); for (int i = 0; i < 16; i++) Part(PrimitiveType.Cube, "Finish", start, new Vector3(-ownX + (i % 8 - 3.5f) * Lane * 0.5f, 0.01f, HurdleRun.Length + (i / 8 - 0.5f) * 0.8f), new Vector3(Lane * 0.5f, 0.03f, 0.8f), (i / 8 + i) % 2 == 0 ? white : black);
            float[] lanes = { -Lane, Lane, 2f * Lane }; Transform Hurdle(float x, int i) { Transform t = l.Child("Hurdle " + (i + 1), start, start.TransformPoint(new Vector3(x, 0f, HurdleRun.Hurdle(i))), start.rotation); Part(PrimitiveType.Cube, "Bar", t, Vector3.up * 0.95f, new Vector3(Lane - 0.5f, 0.28f, 0.1f), x == 0f ? white : red); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Post", t, new Vector3(side * (Lane * 0.5f - 0.35f), 0.42f, 0f), new Vector3(0.12f, 0.84f, 0.12f), black); return t; }
            var mine = Enumerable.Range(0, HurdleRun.Hurdles).Select(i => Hurdle(0f, i)).ToArray(); foreach (float x in lanes) for (int i = 0; i < HurdleRun.Hurdles; i++) Hurdle(x, i);
            string[] who = { "Sausage", "Banana", "Astronaut" }; var others = new Transform[HurdleRun.Others]; for (int i = 0; i < others.Length; i++)
            {
                Transform t = l.Child(who[i], start, start.TransformPoint(new Vector3(lanes[i], 0f, 0f)), start.rotation); GameObject g = l.Place(Bodies + who[i] + "_001.prefab", t); if (g == null) { l.Finish(); return; } foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Animator || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(2f / b.size.y, 2.2f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += Vector3.up * (t.position.y - b.min.y); others[i] = t;
            }
            Transform post = l.Child("Lamp", start, start.TransformPoint(new Vector3(-ownX - Wide * 0.5f - 0.5f, 0f, 3f)), start.rotation); Part(PrimitiveType.Cube, "Post", post, Vector3.up * 1.3f, new Vector3(0.22f, 2.6f, 0.22f), black); var lamp = Part(PrimitiveType.Sphere, "Light", post, Vector3.up * 2.9f, Vector3.one * 1f, red).GetComponent<MeshRenderer>();
            Transform play = l.Child("Play", l.Root, start.position, start.rotation); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(-ownX, 2f, 1f); area.size = new Vector3(Wide + 1f, 4f, 11f); l.Set(play.gameObject.AddComponent<HurdleGame>(), ("start", start), ("others", others.Cast<Object>().ToArray()), ("hurdles", mine.Cast<Object>().ToArray()), ("lamp", lamp), ("stop", red), ("go", green));

            string[] names = { "sprints and jumps well", "sprints, a slow start and late jumps", "sprints, never jumps", "jumps all the time", "walks and jumps well" }; for (int k = 0; k < names.Length; k++) { int star = 0; float heats = 0f, hits = 0f; for (int seed = 0; seed < 200; seed++) { Play(s, seed, k, out int h, out int n, out bool won); heats += h / 200f; hits += n / 200f; if (won) star++; } l.Say($"{names[k]}: the star {star} of 200, {heats:F1} heats, {hits:F1} hurdles hit"); if (k == 0) l.Check(star >= 150, "good running wins the star"); if (k == 2 || k == 4) l.Check(star <= 10, "that does not"); }
            l.Picture("hurdle_start", start.TransformPoint(new Vector3(0f, 4.2f, -7f)), start.TransformPoint(new Vector3(1f, 1f, 8f)), 62f); var show = new HurdleRun(s, 3); for (int i = 0; i < 400; i++) show.Tick(0.02f, new Vector3(0f, 5f, Mathf.Max(0f, (i - 180) * 0.1f))); for (int i = 0; i < others.Length; i++) others[i].localPosition = new Vector3(lanes[i], show.High(i), show.At[i]); l.Picture("hurdle_race", start.TransformPoint(new Vector3(-13f, 8f, show.At[0] - 8f)), start.TransformPoint(new Vector3(1f, 1f, show.At[0] + 4f)), 60f); for (int i = 0; i < others.Length; i++) others[i].localPosition = new Vector3(lanes[i], 0f, 0f); l.Picture("hurdle_room", l.Root.TransformPoint(new Vector3(-30f, 24f, -44f)), o, 60f); l.Finish();
        }

        private static void Play(HurdleSettings s, int seed, int kind, out int heats, out int hits, out bool won)
        {
            var run = new HurdleRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; float z = 0f, y = 0f, v = 0f, up = 0f, top = kind == 4 ? 7.75f : 12.2f, wait = 0f, jumpAt = 0f, time = 0f; hits = 0; won = false; bool ground = true; float Aim() => kind == 1 ? 1.2f + (float)dice.NextDouble() * 3f : 3.2f + (float)dice.NextDouble() * 1.6f; jumpAt = Aim(); int next = 0;
            while (!run.Over && time < 120f)
            {
                time += Dt; if (run.Again(Dt)) { z = y = v = up = 0f; ground = true; next = 0; } bool going = run.Wait <= 0f && run.Rest <= 0f; if (!going) wait = kind == 1 ? 0.45f : 0.25f; else wait -= Dt; v = Mathf.MoveTowards(v, going && wait <= 0f ? top : 0f, 60f * Dt);
                if (next != run.Passed) { next = run.Passed; jumpAt = Aim(); } float share = top / 12.2f, to = run.Passed < HurdleRun.Hurdles ? HurdleRun.Hurdle(run.Passed) - z : 99f; if (ground && going && kind != 2 && (kind == 3 || to < jumpAt * share)) { up = 10f; ground = false; }
                if (!ground) { up -= (up > 0f ? 25f : 37.5f) * Dt; y += up * Dt; if (y <= 0f) { y = 0f; up = 0f; ground = true; } } z += v * Dt; switch (run.Tick(Dt, new Vector3(0f, y, z))) { case HurdleRun.Event.Hit: hits++; v -= s.shove; break; case HurdleRun.Event.Won: won = true; break; }
            }
            heats = won ? s.paces.Length : run.Heat;
        }
    }
}
#endif
