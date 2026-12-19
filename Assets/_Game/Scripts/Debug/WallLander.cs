#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sliding walls in the first room with space (D-0518). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class WallLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Sliding Walls (D-0518)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Wall");
            if (!l.Open("Sliding Walls (D-0518)")) return;
            var s = l.Settings<WallSettings>(WallSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "through", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "hit", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float X = WallRun.HalfX, Z0 = -WallRun.HalfZ - 1f, Z1 = WallRun.Far + 1.5f, Long = Z1 - Z0, Mid = (Z0 + Z1) * 0.5f;
            (string room, Vector3 wish)[] rooms = { ("Playroom", new Vector3(440f, 0f, -110f)), ("Hallway", new Vector3(180f, 0f, -100f)), ("Bedroom", new Vector3(0f, 0f, 0f)) }; string room = null; foreach (var r in rooms) { foreach (bool across in new[] { false, true }) { var half = new Vector2(X + 1.3f, Long * 0.5f + 1f); Vector3 at = l.Free(r.wish, across ? new Vector2(half.y, half.x) : half, 10f, r.room == "Playroom" ? 200f : 130f, false); l.Say($"{r.room}, {(across ? "across" : "along")}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, across ? 90f : 0f, 0f)); room = r.room; break; } if (room != null) break; }
            if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Sliding walls", room); Transform root = l.Root; Quaternion turn = root.rotation;

            Material floor = l.Paint("TrayTile", new Color(0.32f, 0.5f, 0.52f), 0.2f), rail = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f); Material[] paint = { l.Paint("WallPink", new Color(0.95f, 0.45f, 0.6f), 0.25f), l.Paint("WallOrange", new Color(0.97f, 0.6f, 0.2f), 0.25f), l.Paint("WallLilac", new Color(0.62f, 0.5f, 0.9f), 0.25f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Floor", root, new Vector3(0f, 0.03f, 0f), new Vector3(X * 2f, 0.06f, Long), floor); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Rail", root, new Vector3(side * (X + 0.2f), 0.08f, 0f), new Vector3(0.35f, 0.16f, Long), rail); foreach (float z in new[] { -WallRun.HalfZ, WallRun.HalfZ }) Part(PrimitiveType.Cube, "Line", root, new Vector3(0f, 0.065f, z - Mid), new Vector3(X * 2f, 0.02f, 0.2f), white);
            Transform middle = l.Child("Middle", root, root.TransformPoint(new Vector3(0f, 0.06f, -Mid)), turn); Transform gate = l.Child("Arch", middle, middle.TransformPoint(new Vector3(0f, 0f, WallRun.Far + 1f)), turn); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Post", gate, new Vector3(side * (X + 0.4f), 2.6f, 0f), new Vector3(0.5f, 5.2f, 0.7f), rail); Part(PrimitiveType.Cube, "Top", gate, new Vector3(0f, 5.3f, 0f), new Vector3(X * 2f + 1.3f, 0.5f, 0.7f), rail);
            var walls = Enumerable.Range(0, 5).Select(i => { Transform w = l.Child("Wall " + (i + 1), middle, middle.position, turn); for (int b = 0; b < 4; b++) Part(PrimitiveType.Cube, "Bar", w, Vector3.zero, Vector3.one, paint[i % paint.Length]); return w; }).ToArray();
            Transform play = l.Child("Play", root, middle.position, turn); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(X * 2f + 1f, 4f, WallRun.HalfZ * 2f + 1f); l.Set(play.gameObject.AddComponent<WallGame>(), ("middle", middle), ("walls", walls.Cast<Object>().ToArray()));

            string[] names = { "looks early, sprints", "looks early, walks", "looks late, sprints", "never jumps", "jumps all the time in the middle", "stands still" }; int most = 0; for (int k = 0; k < names.Length; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 200; seed++) { WallRun r = Play(s, seed, k, ref most); n += r.Clean / 200f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} clean walls"); if (k == 0) l.Check(star >= 150, "looking early wins the star"); if (k > 2) l.Check(star <= 5, "that does not"); }
            l.Check(most <= walls.Length, $"at most {most} walls at once, {walls.Length} are there");
            var show = new WallRun(s, 5); for (int i = 0; i < 20000 && show.Sent < 11; i++) { show.Tick(0.02f, show.Walls.Where(w => !w.Met).Select(w => new Vector3((w.Left + w.Right) * 0.5f, w.Low + 0.1f, 0f)).FirstOrDefault()); } for (int i = 0; i < 25; i++) show.Tick(0.02f, show.Walls.Where(w => !w.Met).Select(w => new Vector3((w.Left + w.Right) * 0.5f, w.Low + 0.1f, 0f)).FirstOrDefault());
            for (int i = 0; i < walls.Length; i++) { bool on = i < show.Walls.Count; walls[i].gameObject.SetActive(on); if (on) WallGame.Pose(walls[i], show.Walls[i], 0.5f); } l.Picture("wall_view", middle.TransformPoint(new Vector3(0f, 5f, -12f)), middle.TransformPoint(new Vector3(0f, 1.6f, 4f)), 60f); foreach (Transform w in walls) w.gameObject.SetActive(false); l.Picture("wall_room", root.TransformPoint(new Vector3(-22f, 16f, -30f)), root.position, 60f); l.Finish();
        }

        private static WallRun Play(WallSettings s, int seed, int kind, ref int most)
        {
            var run = new WallRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; float x = 0f, v = 0f, y = 0f, up = 0f, top = kind == 1 ? 7.75f : 12.2f, time = 0f, off = 0f; bool ground = true; WallRun.Wall seen = null; float sees = kind == 2 ? 9f : 18f;
            while (!run.Over && time < 120f)
            {
                time += Dt; WallRun.Wall next = null; foreach (WallRun.Wall w in run.Walls) if (!w.Met && (next == null || w.Z < next.Z)) next = w; if (next != null && next.Z > sees) next = null; if (next != null && next != seen) { seen = next; off = ((float)dice.NextDouble() - 0.5f) * 0.9f; }
                float to = next == null || kind >= 4 ? 0f : (next.Left + next.Right) * 0.5f + off - x; v = Mathf.MoveTowards(v, Mathf.Abs(to) < 0.15f ? 0f : Mathf.Sign(to) * Mathf.Min(top, Mathf.Abs(to) * 8f), 60f * Dt); x = Mathf.Clamp(x + v * Dt, -5f, 5f);
                bool jump = kind == 4 || (kind < 3 && next != null && next.Low > 0f && (next.Z - 0f) / run.Speed < 0.34f + (float)(dice.NextDouble() - 0.5) * 0.12f); if (ground && jump) { up = 10f; ground = false; } if (!ground) { up -= (up > 0f ? 25f : 37.5f) * Dt; y += up * Dt; if (y <= 0f) { y = up = 0f; ground = true; } }
                run.Tick(Dt, new Vector3(x, y, 0f)); most = Mathf.Max(most, run.Walls.Count);
            }
            return run;
        }
    }
}
#endif
