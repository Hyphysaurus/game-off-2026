#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the chick line in the playroom (D-0512). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class DuckLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Chick Line (D-0512)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Duck");
            if (!l.Open("Chick Line (D-0512)")) return;
            var s = l.Settings<DuckSettings>(DuckSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "join", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "broken", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Chick line", "Playroom"); const float H = DuckRun.Half; l.Root.position = l.Free(new Vector3(500f, 0f, 30f), Vector2.one * (H + 1.2f), 25f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material yard = l.Paint("KeeperGrass", new Color(0.3f, 0.62f, 0.3f), 0.1f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), yellow = l.Paint("ChickYellow", new Color(1f, 0.84f, 0.25f), 0.15f), orange = l.Paint("ChickBeak", new Color(0.97f, 0.5f, 0.12f), 0.3f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Edge", l.Root, Vector3.up * 0.02f, new Vector3(H * 2f + 0.8f, 0.04f, H * 2f + 0.8f), white); Part(PrimitiveType.Cube, "Yard", l.Root, Vector3.up * 0.04f, new Vector3(H * 2f, 0.04f, H * 2f), yard); Transform mark = Part(PrimitiveType.Cylinder, "Waits here", l.Root, Vector3.up * 0.07f, new Vector3(1.9f, 0.01f, 1.9f), gold).transform; Transform middle = l.Child("Middle", l.Root, o + Vector3.up * 0.06f, Quaternion.identity);
            var chicks = new Object[s.goal + 1]; for (int i = 0; i < chicks.Length; i++) { Transform t = l.Child("Chick " + (i + 1), middle, middle.position, Quaternion.identity); Part(PrimitiveType.Sphere, "Body", t, new Vector3(0f, 0.42f, -0.05f), new Vector3(0.72f, 0.68f, 0.85f), yellow); Part(PrimitiveType.Sphere, "Head", t, new Vector3(0f, 0.92f, 0.16f), Vector3.one * 0.52f, yellow); Part(PrimitiveType.Cube, "Beak", t, new Vector3(0f, 0.88f, 0.47f), new Vector3(0.18f, 0.1f, 0.2f), orange); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Eye", t, new Vector3(side * 0.14f, 1f, 0.38f), new Vector3(0.07f, 0.09f, 0.05f), black); t.localPosition = new Vector3((i % 9 - 4) * 1.7f, 0f, i / 9 * 1.6f + 1f); t.localRotation = Quaternion.Euler(0f, 180f + (i * 37 % 50 - 25), 0f); chicks[i] = t; }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(H * 2f, 4f, H * 2f); l.Set(play.gameObject.AddComponent<DuckGame>(), ("middle", middle), ("chicks", chicks), ("mark", mark));

            string[] names = { "goes round its line, at a sprint", "the same, walking", "always straight to the next", "wanders about" }; for (int k = 0; k < 4; k++) { int star = 0; float n = 0f, time = 0f; for (int seed = 0; seed < 100; seed++) { DuckRun r = Play(s, seed, k); n += r.Best / 100f; time += (s.seconds - r.Left) / 100f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 100, at most {n:F1} in line, {time:F0} s"); if (k == 0) l.Check(star >= 60, "going round wins the star"); if (k == 3) l.Check(star <= 5, "wandering does not"); }
            mark.gameObject.SetActive(false); l.Picture("duck_room", o + new Vector3(-21f, 14f, -23f), o, 60f);
            var show = new DuckRun(s, 4, Vector2.zero); Vector2 p = Vector2.zero; for (int i = 0; i < 4000 && show.Line.Count < 9; i++) { p = Vector2.MoveTowards(p, show.Waits, 0.15f); show.Tick(1f / 60f, p, true); } var home = chicks.Select(c => (((Transform)c).localPosition, ((Transform)c).localRotation)).ToArray(); for (int i = 0; i < chicks.Length; i++) { var t = (Transform)chicks[i]; t.gameObject.SetActive(i <= show.Line.Count); if (i < show.Line.Count) { t.localPosition = new Vector3(show.Line[i].x, 0f, show.Line[i].y); t.localRotation = Quaternion.LookRotation(new Vector3(show.Looks[i].x, 0f, show.Looks[i].y)); } else if (i == show.Line.Count) t.localPosition = new Vector3(show.Waits.x, 0f, show.Waits.y); } mark.gameObject.SetActive(true); mark.localPosition = new Vector3(show.Waits.x, 0.07f, show.Waits.y); l.Picture("duck_view", o + new Vector3(-5f, 10f, -15f), o + new Vector3(0f, 0.5f, -1f), 58f);
            for (int i = 0; i < chicks.Length; i++) { var t = (Transform)chicks[i]; t.gameObject.SetActive(true); t.localPosition = home[i].Item1; t.localRotation = home[i].Item2; } mark.localPosition = Vector3.up * 0.07f; l.Finish();
        }

        private static DuckRun Play(DuckSettings s, int seed, int kind)
        {
            var run = new DuckRun(s, seed, Vector2.zero); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; Vector2 p = Vector2.zero, v = Vector2.zero, wish = Vector2.up; float top = kind == 1 ? 7.75f : 12.2f, think = 0f, turn = 0f;
            while (!run.Over)
            {
                if ((think -= Dt) <= 0f)
                {
                    think = 0.13f; Vector2 to = run.Waits - p; wish = to.normalized;
                    if (kind == 3) { turn += ((float)dice.NextDouble() - 0.5f) * 1.6f; wish = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)); if (p.magnitude > 6f) wish = -p.normalized; }
                    else if (kind < 2)
                    {
                        // of sixteen ways the one nearest to the goal that is free of the line for a while
                        float best = float.MaxValue; for (int a = 0; a < 16; a++) { Vector2 w = new Vector2(Mathf.Sin(a * Mathf.PI / 8f), Mathf.Cos(a * Mathf.PI / 8f)); float bad = -Vector2.Dot(w, to.normalized) * 1.5f; for (float d = 0.5f; d <= Mathf.Min(4f, to.magnitude + 0.5f); d += 0.5f) { Vector2 q = p + w * d; for (int i = 2; i < run.Line.Count; i++) if ((run.Line[i] - q).magnitude < s.touch + 0.35f) bad += (4.5f - d) * 2f; if (Mathf.Abs(q.x) > DuckRun.Half + 2f || Mathf.Abs(q.y) > DuckRun.Half + 2f) bad += 2f; } if (bad < best) { best = bad; wish = w; } }
                    }
                }
                v = Vector2.MoveTowards(v, wish * top, 60f * Dt); p += v * Dt; run.Tick(Dt, p, false);
            }
            return run;
        }
    }
}
#endif
