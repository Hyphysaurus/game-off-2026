#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sinking blocks in the kitchen (D-0456). Re-run safe: replaces its own root.</summary>
    public static class SinkLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const int Across = 8;
        private const float Side = 2.6f, High = 1.3f;

        [MenuItem("Shift Jam/Mini Games/Land Sinking Blocks (D-0456)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Sink");
            if (!l.Open("Sinking Blocks (D-0456)")) return;
            var s = l.Settings<SinkSettings>(SinkSettings.ResourceName);
            l.Cue(s, "step", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "fell", Sfx + "UI/Defeat.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Sinking blocks", "Downstairs");
            float half = Across * Side * 0.5f; var wish = new Vector3(512f, 0f, -70f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, Vector2.one * (half + 2f), 20f, 220f); Vector3 o = l.Root.position; var blocks = new Object[Across * Across];
            for (int i = 0; i < blocks.Length; i++)
            {
                int x = i % Across, z = i / Across; Transform t = l.Child("Block " + i, l.Root, o + new Vector3((x + 0.5f) * Side - half, 0f, (z + 0.5f) * Side - half), Quaternion.identity); Transform look = l.Child("Look", t, t.position + Vector3.up * (High * 0.5f), Quaternion.identity);
                if (l.Fit(Wood + ((x + z) % 2 == 0 ? "Wooden_Cube_01.prefab" : "Wooden_Cube_02.prefab"), look, new Vector3(Side - 0.08f, High, Side - 0.08f)) == null) { l.Finish(); return; }
                var box = t.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.up * (High * 0.5f); box.size = new Vector3(Side, High, Side); blocks[i] = t;
            }
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(half * 2f + 4f, 6f, half * 2f + 4f);
            l.Set(play.gameObject.AddComponent<SinkGame>(), ("blocks", blocks), ("across", Across), ("side", Side), ("high", High));
            l.Check(SinkGame.Cell(blocks[19] is Transform b ? b.localPosition.x : 0f, ((Transform)blocks[19]).localPosition.z, Across, Side) == 19, "feet and blocks are counted the same way"); l.Check(High < 1.9f, "the toy can jump up");

            string[] names = { "one that looks for room", "one that runs anywhere", "one that stands" }; var stars = new int[3];
            for (int kind = 0; kind < 3; kind++) { float sum = 0f; for (int seed = 0; seed < 200; seed++) { float t = Play(s, seed, kind); sum += t / 200f; if (t >= s.starSeconds) stars[kind]++; } l.Say($"{names[kind]}: {sum:F0} s, the star {stars[kind]} of 200"); }
            l.Check(stars[0] >= 100, "looking for room wins the star"); l.Check(stars[1] <= stars[0] / 3 && stars[2] == 0, "running anywhere seldom, standing never");
            l.Picture("sink_toy", o + new Vector3(4f, 9f, -22f), o, 55f); l.Picture("sink_room", o + new Vector3(-35f, 32f, -42f), o, 60f);
            l.Finish();
        }

        /// <summary>Runs 7.75 a second from block to block and never jumps over a hole (a player can). Kind 0 stays on a block nearly as long as it holds.</summary>
        private static float Play(SinkSettings s, int seed, int kind)
        {
            var run = new SinkRun(s, Across * Across, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; float half = Across * Side * 0.5f; int to = Across * 4 + 4, was = -1; float since = 0f; Vector2 Mid(int i) => new Vector2((i % Across + 0.5f) * Side - half, (i / Across + 0.5f) * Side - half); Vector2 at = Mid(to);
            while (run.Time < 120f)
            {
                int on = SinkGame.Cell(at.x, at.y, Across, Side); if (on < 0 || run.Down(on)) break; run.Tick(Dt, on); if (kind == 2) continue;
                since = on == was ? since + Dt : 0f; was = on; bool go = kind == 1 || since > Mathf.Lerp(s.holds.x, s.holds.y, run.Time / s.hardAfter) - 0.3f;
                if ((go && (at - Mid(to)).magnitude < 0.3f) || run.Down(to))
                {
                    float best = -99f; int cx = on % Across, cz = on / Across;
                    for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, z = cz + dz; if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= Across || z >= Across) continue; int i = z * Across + x; if (run.Down(i) || run.Shaking(i)) continue;
                        // not through a corner between two holes
                        if (dx != 0 && dz != 0 && (run.Down(cz * Across + x) || run.Down(z * Across + cx))) continue; float worth = (float)dice.NextDouble();
                        if (kind == 0) for (int ez = -2; ez <= 2; ez++) for (int ex = -2; ex <= 2; ex++) { int px = x + ex, pz = z + ez; if (px >= 0 && pz >= 0 && px < Across && pz < Across && !run.Down(pz * Across + px) && !run.Shaking(pz * Across + px)) worth += Mathf.Max(Mathf.Abs(ex), Mathf.Abs(ez)) == 1 ? 1.5f : 0.6f; }
                        if (worth > best) { best = worth; to = i; }
                    }
                }
                at = Vector2.MoveTowards(at, Mid(to), 7.75f * Dt);
            }
            return run.Time;
        }
    }
}
#endif
