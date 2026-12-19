#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the block shower in the playroom (D-0503). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class HailLander
    {
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Block Shower (D-0503)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Hail");
            if (!l.Open("Block Shower (D-0503)")) return;
            var s = l.Settings<HailSettings>(HailSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "land", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "bump", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Block shower", "Playroom"); const float H = HailRun.Half; l.Root.position = l.Free(new Vector3(520f, 0f, -20f), Vector2.one * (H + 1f), 45f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material mat = l.Paint("HailMat", new Color(0.95f, 0.82f, 0.38f), 0.1f), edge = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), dark = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f);
            GameObject Part(PrimitiveType kind, string name, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(l.Root, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Edge", Vector3.up * 0.02f, new Vector3(H * 2f + 1f, 0.04f, H * 2f + 1f), edge); Part(PrimitiveType.Cube, "Mat", Vector3.up * 0.04f, new Vector3(H * 2f, 0.04f, H * 2f), mat);
            var blocks = new Object[HailRun.Most]; var shadows = new Object[HailRun.Most]; for (int i = 0; i < HailRun.Most; i++) { Transform b = l.Child("Block " + (i + 1), l.Root, o + new Vector3((i % 4 - 1.5f) * 3f, 1f + i, (i / 4 - 1) * 3f), Quaternion.identity); if (l.Fit(Toys + "Cube_Alphabet_0" + (i % 4 + 1) + ".prefab", b, Vector3.one * 1.8f) == null) { l.Finish(); return; } blocks[i] = b; shadows[i] = Part(PrimitiveType.Cylinder, "Shadow", new Vector3((i % 4 - 1.5f) * 3f, 0.07f, (i / 4 - 1) * 3f), new Vector3(2.3f, 0.01f, 2.3f), dark).transform; }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(H * 2f, 4f, H * 2f); l.Set(play.gameObject.AddComponent<HailGame>(), ("middle", l.Root), ("blocks", blocks), ("shadows", shadows));

            string[] names = { "watches the shadows, at a sprint", "watches them, walking", "only leaves the shadow it stands in, late", "runs round and round", "stands still" }; for (int k = 0; k < 5; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 100; seed++) { HailRun r = Play(s, seed, k); n += r.Time / 100f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 100, {n:F0} s"); if (k == 0) l.Check(star >= 70, "watching wins the star"); if (k >= 3) l.Check(star <= 15, "not watching hardly ever does"); }
            l.Picture("hail_view", o + new Vector3(-7f, 10f, -17f), o + new Vector3(0f, 2.5f, 0f), 58f); foreach (Object b in blocks) ((Transform)b).gameObject.SetActive(false); foreach (Object b in shadows) ((Transform)b).gameObject.SetActive(false); l.Picture("hail_room", o + new Vector3(21f, 14f, 23f), o, 60f); l.Finish();
        }

        private static HailRun Play(HailSettings s, int seed, int kind)
        {
            var run = new HailRun(s, seed); const float Dt = 1f / 60f; Vector2 p = Vector2.zero, to = Vector2.zero; float speed = kind == 1 ? 7.75f : 12.2f, think = 0f;
            while (!run.Over)
            {
                if (kind == 3) { float a = run.Time * 1.6f; to = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 5f; }
                else if (kind < 3 && (think -= Dt) <= 0f)
                {
                    think = kind == 2 ? 0.45f : 0.22f; float Risk(Vector2 q) { float r = q.magnitude * 0.04f; foreach (HailRun.Block b in run.Blocks) if (b.Falls && b.Left > 0f) { float d = (b.At - q).magnitude; if (d < s.wide + 0.4f) r += 10f * (1.4f - Mathf.Min(1f, b.Left)); else r += 0.15f / d; } return r; }
                    if (kind == 2 && Risk(p) < 5f) continue; float best = Risk(p); to = p; for (int a = 0; a < 16; a++) foreach (float far in new[] { 1.8f, 3.4f }) { Vector2 q = p + new Vector2(Mathf.Sin(a * Mathf.PI / 8f), Mathf.Cos(a * Mathf.PI / 8f)) * far; if (Mathf.Abs(q.x) > HailRun.Half - 0.5f || Mathf.Abs(q.y) > HailRun.Half - 0.5f) continue; float r = Risk(q) + far * 0.02f; if (r < best - 0.02f) { best = r; to = q; } }
                }
                if (kind != 4) p = Vector2.MoveTowards(p, to, speed * Dt); HailRun.Event e = run.Tick(Dt, p); if (e == HailRun.Event.Off) p = to = Vector2.zero;
            }
            return run;
        }
    }
}
#endif
