#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the crumbling floor downstairs (D-0494). Re-run safe: replaces its own root.</summary>
    public static class CrumbleLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const int N = CrumbleRun.Side;
        private const float Wide = 2.6f, High = 3.2f;

        [MenuItem("Shift Jam/Mini Games/Land Crumbling Floor (D-0494)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Crumble");
            if (!l.Open("Crumbling Floor (D-0494)")) return;
            var s = l.Settings<CrumbleSettings>(CrumbleSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "drop", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Crumbling floor", "Downstairs"); float all = N * Wide;
            l.Root.position = l.Free(new Vector3(560f, -160f, -60f), Vector2.one * (all * 0.5f + 1.5f), 14f, 400f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material whole = l.Paint("CrumbleWhole", new Color(0.36f, 0.68f, 0.86f), 0.35f), cracked = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f); Transform corner = l.Child("Corner", l.Root, o + new Vector3(-all * 0.5f, High, -all * 0.5f), Quaternion.identity); var tiles = new Object[N * N];
            for (int i = 0; i < N * N; i++) { GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cube); t.name = "Tile"; t.transform.SetParent(l.Root, false); t.transform.position = corner.position + new Vector3((i % N + 0.5f) * Wide, -0.2f, (i / N + 0.5f) * Wide); t.transform.localScale = new Vector3(Wide - 0.12f, 0.4f, Wide - 0.12f); t.GetComponent<BoxCollider>().size = new Vector3(Wide / (Wide - 0.12f), 1f, Wide / (Wide - 0.12f)); t.GetComponent<MeshRenderer>().sharedMaterial = whole; tiles[i] = t.transform; }
            float post = all * 0.5f + 0.35f; foreach (float x in new[] { -post, post }) foreach (float z in new[] { -post, post }) { Transform p = l.Block("Post", l.Root); p.localPosition = new Vector3(x, (High + 0.6f) * 0.5f, z); p.localScale = new Vector3(0.6f, High + 0.6f, 0.6f); }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(all + 2f, 4f, all + 2f); l.Set(play.gameObject.AddComponent<CrumbleGame>(), ("tiles", tiles), ("corner", corner), ("wide", Wide), ("whole", whole), ("cracked", cracked));

            string[] names = { "waits on each tile, then walks on", "the same at a sprint", "looks, but moves on late", "runs anywhere", "stands still" }; float[] speed = { 7.75f, 12.2f, 7.75f, 12.2f, 0f }, leaves = { 0.45f, 0.35f, 0.8f, 9f, 0f };
            for (int k = 0; k < 5; k++) { int star = 0; float sum = 0f; for (int seed = 0; seed < 100; seed++) { float t = Play(s, seed, speed[k], leaves[k], k == 3); sum += t; if (t >= s.starSeconds) star++; } l.Say($"{names[k]}: the star {star} of 100, {sum / 100f:F0} s on average"); if (k == 1) l.Check(star >= 55, "watching the floor wins the star more often than not"); if (k >= 3) l.Check(star == 0, "not watching does not"); }
            foreach (int i in new[] { 10, 17, 23, 30, 31 }) ((Transform)tiles[i]).gameObject.SetActive(false); foreach (int i in new[] { 24, 25, 38 }) ((Transform)tiles[i]).GetComponent<MeshRenderer>().sharedMaterial = cracked; l.Picture("crumble_play", o + new Vector3(-4f, 11f, -19f), o + new Vector3(0f, 2.5f, 0f), 55f); foreach (Object t in tiles) { ((Transform)t).gameObject.SetActive(true); ((Transform)t).GetComponent<MeshRenderer>().sharedMaterial = whole; }
            l.Picture("crumble_room", o + new Vector3(-27f, 16f, -30f), o, 60f); l.Finish();
        }

        /// <summary>How long a player lasts that stays in the middle of a tile until it has this much left, then goes to the neighbour
        /// with the most whole tiles round it (or to any, at once).</summary>
        private static float Play(CrumbleSettings s, int seed, float speed, float leaves, bool any)
        {
            var run = new CrumbleRun(s, seed); var dice = new System.Random(seed + 9); const float Dt = 1f / 60f; Vector2 p = Vector2.one * (N * Wide * 0.5f); int to = -1;
            bool In(int x, int z) => x >= 0 && z >= 0 && x < N && z < N; bool Whole(int x, int z) => In(x, z) && run[z * N + x] == CrumbleRun.Tile.Whole; bool Stands(int x, int z) => In(x, z) && run[z * N + x] != CrumbleRun.Tile.Gone; Vector2 Mid(int i) => new Vector2(i % N + 0.5f, i / N + 0.5f) * Wide;
            while (!run.Won && run.Time < 300f)
            {
                int x = Mathf.FloorToInt(p.x / Wide), z = Mathf.FloorToInt(p.y / Wide); if (!Stands(x, z)) return run.Time; int on = z * N + x; run.Tick(Dt, on); if (speed <= 0f) continue;
                if (to >= 0 && (run[to] == CrumbleRun.Tile.Gone || (to != on && run[to] == CrumbleRun.Tile.Cracked) || (to == on && (p - Mid(on)).magnitude < Wide * 0.35f))) to = -1;
                if (to < 0)
                {
                    if (run[on] == CrumbleRun.Tile.Whole || run.Left(on) > leaves) continue; float best = -1f;
                    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { if (a == 0 && b == 0 || !Whole(x + a, z + b) || !Stands(x + a, z) || !Stands(x, z + b)) continue; float v = (float)dice.NextDouble(); if (!any) for (int c = -2; c <= 2; c++) for (int d = -2; d <= 2; d++) if (Whole(x + a + c, z + b + d)) v++; if (v > best) { best = v; to = (z + b) * N + x + a; } }
                    // over a gap: a jump of two tiles
                    if (to < 0 && !any) { var far = new List<int>(); for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) if (Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)) == 2 && Whole(x + a, z + b)) far.Add((z + b) * N + x + a); if (far.Count > 0) p = Mid(far[dice.Next(far.Count)]); }
                    if (to < 0) continue;
                }
                p += (Mid(to) - p).normalized * speed * Dt;
            }
            return run.Time;
        }
    }
}
#endif
