#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the memory path in the garden (D-0482). Re-run safe: replaces its own root.</summary>
    public static class TrailLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Side = 2.2f;

        [MenuItem("Shift Jam/Mini Games/Land Memory Path (D-0482)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Trail");
            if (!l.Open("Memory Path (D-0482)")) return;
            var s = l.Settings<TrailSettings>(TrailSettings.ResourceName);
            l.Cue(s, "step", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "across", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Memory path", "Garden"); float wide = TrailRun.W * Side, deep = TrailRun.H * Side;
            var wish = new Vector3(470f, 0f, 225f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f);   // the lawn's height; the pond lies lower
             l.Root.position = l.Free(wish, new Vector2(wide * 0.5f + 2f, deep * 0.5f + 2.2f), 12f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material plain = l.Paint("TrailPlain", new Color(0.62f, 0.66f, 0.72f), 0.25f), dark = l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), green = l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f);
            MeshRenderer Slab(string name, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(l.Root, false); g.transform.localPosition = at; g.transform.localScale = size; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; return r; }
            Slab("Ground", Vector3.zero, new Vector3(wide + 0.8f, 0.5f, deep + 0.8f), dark); Transform corner = l.Child("Corner", l.Root, o + new Vector3(-wide * 0.5f, 0.28f, -deep * 0.5f), Quaternion.identity);
            var tiles = new Object[TrailRun.Tiles]; for (int i = 0; i < tiles.Length; i++) tiles[i] = Slab("Tile " + (i + 1), new Vector3((i % TrailRun.W + 0.5f) * Side - wide * 0.5f, 0.24f, (i / TrailRun.W + 0.5f) * Side - deep * 0.5f), new Vector3(Side * 0.92f, 0.1f, Side * 0.92f), plain);
            var solid = l.Child("Solid", l.Root, o, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * 0.04f; solid.size = new Vector3(wide + 0.8f, 0.5f, deep + 0.8f);
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(wide + 5f, 6f, deep + 6f);
            l.Set(play.gameObject.AddComponent<TrailGame>(), ("corner", corner), ("side", Side), ("tiles", tiles), ("plain", plain), ("shown", gold), ("right", green), ("wrong", red));

            bool fine = true; int shortest = 99, longest = 0; for (int seed = 0; seed < 500; seed++) { var r = new TrailRun(s, seed); shortest = Mathf.Min(shortest, r.Path.Count); longest = Mathf.Max(longest, r.Path.Count); fine &= r.Path.Distinct().Count() == r.Path.Count && r.Path[0] / TrailRun.W == 0 && r.Path[r.Path.Count - 1] / TrailRun.W == TrailRun.H - 1; for (int i = 1; i < r.Path.Count; i++) { int a = r.Path[i - 1], b = r.Path[i]; fine &= Mathf.Abs(a % TrailRun.W - b % TrailRun.W) + Mathf.Abs(a / TrailRun.W - b / TrailRun.W) == 1; } }
            l.Check(fine, $"500 paths go from end to end without a gap, {shortest} to {longest} tiles long");
            string[] names = { "remembers it all", "forgets one step in twelve", "guesses the way", "runs straight across", "runs round to the end" }; var won = new int[5]; for (int k = 0; k < 5; k++) { for (int seed = 0; seed < 200; seed++) if (Play(s, seed, k)) won[k]++; l.Say($"{names[k]}: the star {won[k]} of 200"); }
            l.Check(won[0] == 200 && won[1] >= 60, "remembering wins the star"); l.Check(won[2] <= 4 && won[3] + won[4] == 0, "nothing else does");
            var show = new TrailRun(s, 8); foreach (int t in show.Path) ((MeshRenderer)tiles[t]).sharedMaterial = gold; l.Picture("trail_look", o + new Vector3(0f, 9f, -17f), o + new Vector3(0f, 0f, 1f), 60f); foreach (Object t in tiles) ((MeshRenderer)t).sharedMaterial = plain; l.Picture("trail_garden", o + new Vector3(-26f, 18f, -28f), o, 60f);
            l.Finish();
        }

        private static bool Play(TrailSettings s, int seed, int kind)
        {
            var run = new TrailRun(s, seed); var dice = new System.Random(seed + 5); const float Dt = 1f / 60f; Vector2 at = new Vector2(2.5f, -0.6f); int along = -1, aim = -1; Vector2 Mid(int t) => new Vector2(t % TrailRun.W + 0.5f, t / TrailRun.W + 0.5f); Vector2 to = at;
            for (float t = 0f; t < 240f && !run.Over; t += Dt)
            {
                bool up = run.Round % 2 == 0; float edge = up ? -0.6f : TrailRun.H + 0.6f;
                if (run.Now != TrailRun.Phase.Cross) { along = aim = -1; to = new Vector2(Mathf.Clamp(run.Now == TrailRun.Phase.Look ? Mid(run.Path[0]).x : at.x, 0.5f, TrailRun.W - 0.5f), edge); if (run.Now == TrailRun.Phase.Off && at.y > 0f && at.y < TrailRun.H) to = new Vector2(at.x < TrailRun.W * 0.5f ? -0.6f : TrailRun.W + 0.6f, at.y); }
                else if (aim < 0 || (at - to).magnitude < 0.05f)
                {
                    if (kind == 3) { aim = 0; to = new Vector2(Mid(run.Path[0]).x, up ? TrailRun.H + 1f : -1f); }
                    else if (kind == 4) { aim = 0; int last = run.Path[run.Path.Count - 1]; to = at.x < TrailRun.W && at.x > 0f ? new Vector2(TrailRun.W + 0.6f, at.y) : at.y < 0f || at.y > TrailRun.H || Mathf.Abs(at.y - Mid(last).y) > 0.1f ? new Vector2(TrailRun.W + 0.6f, Mid(last).y) : Mid(last); }
                    else
                    {
                        along = Mathf.Max(along, run.Along) + 1; if (along >= run.Path.Count) along = run.Path.Count - 1; aim = run.Path[along]; int from = along > 0 ? run.Path[along - 1] : -1;
                        if (from >= 0 && ((kind == 1 && dice.Next(12) == 0) || kind == 2)) { int x = from % TrailRun.W, y = from / TrailRun.W; int way = dice.Next(3); aim = way == 0 && x > 0 ? from - 1 : way == 1 && x < TrailRun.W - 1 ? from + 1 : (y + (up ? 1 : -1)) * TrailRun.W + x; aim = Mathf.Clamp(aim, 0, TrailRun.Tiles - 1); }
                        to = Mid(aim);
                    }
                }
                at = Vector2.MoveTowards(at, to, 7.75f / Side * Dt); run.Tick(Dt, at, true); if (run.Now == TrailRun.Phase.Cross) along = run.Along;
            }
            return run.Now == TrailRun.Phase.Won;
        }
    }
}
#endif
