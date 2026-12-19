#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the colour call in the first room with space (D-0520). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class CallLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Colour Call (D-0520)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Call");
            if (!l.Open("Colour Call (D-0520)")) return;
            var s = l.Settings<CallSettings>(CallSettings.ResourceName); l.Cue(s, "call", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "drop", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "safe", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float Wide = CallRun.Side * CallRun.Step + 0.8f; (string room, Vector3 wish)[] rooms = { ("Playroom", new Vector3(560f, 0f, -150f)), ("Bedroom", new Vector3(-60f, 0f, -20f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, Vector2.one * (Wide * 0.5f + 1.2f), 10f, r.room == "Playroom" ? 220f : 130f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Colour call", room); Vector3 o = l.Root.position;

            Material night = l.Paint("BeamNight", new Color(0.13f, 0.15f, 0.25f), 0.35f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f); Material[] colours = { l.Paint("FloodRed", new Color(0.9f, 0.25f, 0.27f), 0.3f), l.Paint("FloodYellow", new Color(0.98f, 0.82f, 0.27f), 0.3f), l.Paint("FloodGreen", new Color(0.22f, 0.6f, 0.32f), 0.3f), l.Paint("FloodBlue", new Color(0.18f, 0.33f, 0.78f), 0.3f), l.Paint("FloodSky", new Color(0.72f, 0.9f, 0.97f), 0.3f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Base", l.Root, Vector3.up * 0.02f, new Vector3(Wide, 0.04f, Wide), night); Transform middle = l.Child("Middle", l.Root, o + Vector3.up * 0.08f, Quaternion.identity); var run = new CallRun(s, 4); var tiles = Enumerable.Range(0, CallRun.Tiles).Select(i => Part(PrimitiveType.Cube, "Tile", middle, CallRun.At(i) + Vector3.down * 0.01f, new Vector3(CallRun.Step - 0.1f, 0.05f, CallRun.Step - 0.1f), colours[run.Is[i]]).GetComponent<MeshRenderer>()).ToArray();
            // none on the near side, where the eye is behind the toy; the panel names the colour too
            var signs = Enumerable.Range(0, 3).Select(i => { Quaternion turn = Quaternion.Euler(0f, (i - 1) * 90f, 0f); Transform t = l.Child("Post " + (i + 1), middle, middle.position + turn * Vector3.forward * (Wide * 0.5f + 0.3f), turn); Part(PrimitiveType.Cube, "Pole", t, Vector3.up * 1.5f, new Vector3(0.25f, 3f, 0.25f), white); Part(PrimitiveType.Cube, "Frame", t, Vector3.up * 4f, new Vector3(2.7f, 2.2f, 0.3f), white); return Part(PrimitiveType.Cube, "Sign", t, Vector3.up * 4f, new Vector3(2.3f, 1.8f, 0.36f), night).GetComponent<MeshRenderer>(); }).ToArray();
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(Wide, 4f, Wide); l.Set(play.gameObject.AddComponent<CallGame>(), ("middle", middle), ("tiles", tiles.Cast<Object>().ToArray()), ("signs", signs.Cast<Object>().ToArray()), ("colours", colours.Cast<Object>().ToArray()), ("blank", night));

            string[] names = { "sees it in 0.35 s, sprints", "sees it in 0.35 s, walks", "sees it in 0.6 s, sprints", "stands in the middle", "runs anywhere" }; for (int k = 0; k < names.Length; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 200; seed++) { CallRun r = Play(s, seed, k); n += r.Round / 200f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} rounds"); if (k == 0) l.Check(star >= 120, "quick eyes win the star"); if (k > 2) l.Check(star <= 4, "that does not"); }
            l.Picture("call_room", o + new Vector3(-20f, 15f, -24f), o, 60f); for (int i = 0; i < 400 && (run.Gone || run.Called < 0); i++) run.Tick(0.02f, Vector2.zero); for (int i = 0; i < tiles.Length; i++) { tiles[i].sharedMaterial = colours[run.Is[i]]; if (run.Is[i] != run.Called) tiles[i].transform.localScale = new Vector3(0.9f, 0.05f, 0.9f); } foreach (MeshRenderer r in signs) r.sharedMaterial = colours[run.Called]; l.Picture("call_view", o + new Vector3(0f, 8f, -14f), o + new Vector3(0f, 1f, 1f), 60f); foreach (MeshRenderer t in tiles) t.transform.localScale = new Vector3(CallRun.Step - 0.1f, 0.05f, CallRun.Step - 0.1f); foreach (MeshRenderer r in signs) r.sharedMaterial = night; l.Finish();
        }

        private static CallRun Play(CallSettings s, int seed, int kind)
        {
            var run = new CallRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; Vector2 p = Vector2.zero, v = Vector2.zero, goal = Vector2.zero; float wait = 0f, top = kind == 1 ? 7.75f : 12.2f; bool knows = true;
            while (!run.Over)
            {
                CallRun.Event e = run.Tick(Dt, p); if (e == CallRun.Event.Call) { wait = (kind == 2 ? 0.6f : 0.35f) + (float)dice.NextDouble() * 0.1f; knows = false; }
                if (!knows && (wait -= Dt) <= 0f) { knows = true; if (kind == 4) goal = new Vector2((float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f) * 11f; else if (kind < 3) { float near = float.MaxValue; for (int i = 0; i < CallRun.Tiles; i++) { Vector3 t = CallRun.At(i); var at = new Vector2(t.x, t.z); if (run.Is[i] == run.Called && (at - p).magnitude < near) { near = (at - p).magnitude; goal = at; } } } }
                Vector2 to = goal - p; v = Vector2.MoveTowards(v, to.magnitude < 0.2f ? Vector2.zero : to.normalized * Mathf.Min(top, to.magnitude * 8f), 60f * Dt); p += v * Dt;
            }
            return run;
        }
    }
}
#endif
