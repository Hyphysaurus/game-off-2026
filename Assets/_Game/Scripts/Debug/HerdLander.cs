#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the chicken yard in the garden (D-0458). Re-run safe: replaces its own root.</summary>
    public static class HerdLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Chicken = "Assets/ithappy/Animals_FREE/Prefabs/Chicken_001.prefab", Panel = "Assets/Toon Suburban Pack/Prefabs/Exterior Props/TSP_Fence_Wood_01A.prefab";
        private static readonly Vector2[] Starts = { new Vector2(-9f, -2f), new Vector2(8f, -5f), new Vector2(-4f, -9f), new Vector2(10f, 5f), new Vector2(1f, 0f) };

        [MenuItem("Shift Jam/Mini Games/Land Chicken Yard (D-0458)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Herd");
            if (!l.Open("Chicken Yard (D-0458)")) return;
            var s = l.Settings<HerdSettings>(HerdSettings.ResourceName);
            l.Cue(s, "scared", Sfx + "Toys/Toy_Squeak_Single_v1.wav"); l.Cue(s, "home", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Chicken yard", "Garden");
            var wish = new Vector3(480f, 0f, 200f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f);
            l.Root.position = l.Free(wish, Vector2.one * (s.half + 1f), 20f, 320f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position; float e = s.half;

            GameObject probe = l.Place(Panel, l.Root); if (probe == null) { l.Finish(); return; } Vector3 native = MiniGameLanding.Box(probe.transform).size; Object.DestroyImmediate(probe); bool along = native.x >= native.z; l.Say("fence panel " + native.ToString("F2"));
            void Rail(Vector2 a, Vector2 b, float high)
            {
                Vector2 d = b - a; float turn = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90f; Transform rail = l.Child("Rail", l.Root, o + new Vector3((a.x + b.x) * 0.5f, high * 0.5f, (a.y + b.y) * 0.5f), Quaternion.identity);
                float ratio = Mathf.Max(native.x, native.z) / native.y; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / (high * ratio))); float each = d.magnitude / n;
                for (int i = 0; i < n; i++) { Transform p = l.Child("Panel", rail, rail.position + Vector3.right * ((i + 0.5f) * each - d.magnitude * 0.5f), Quaternion.identity); l.Fit(Panel, p, along ? new Vector3(each, high, 0.25f) : new Vector3(0.25f, high, each)); if (!along) p.localRotation = Quaternion.Euler(0f, 90f, 0f); }
                var box = rail.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(d.magnitude, high, 0.3f); rail.localRotation = Quaternion.Euler(0f, turn, 0f);
            }
            foreach ((Vector2 a, Vector2 b) in new HerdRun(s, Starts, 0).Rails) Rail(a, b, 1.9f);
            Rail(new Vector2(-e, e), new Vector2(e, e), 1.9f); Rail(new Vector2(-e, -e), new Vector2(-e, e), 1.4f); Rail(new Vector2(e, -e), new Vector2(e, e), 1.4f); Rail(new Vector2(-e, -e), new Vector2(-3f, -e), 1.4f); Rail(new Vector2(3f, -e), new Vector2(e, -e), 1.4f);
            Transform mat = l.Block("Pen floor", l.Root); mat.position = o + new Vector3(0f, 0.03f, (s.penFrom + e) * 0.5f); mat.localScale = new Vector3(s.penHalf * 2f, 0.06f, e - s.penFrom); mat.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("HerdStraw", new Color(0.93f, 0.78f, 0.36f), 0.1f);

            var birds = new Object[Starts.Length];
            for (int i = 0; i < birds.Length; i++)
            {
                Transform t = l.Child("Chicken " + (i + 1), l.Root, o + new Vector3(Starts[i].x, 0.03f, Starts[i].y), Quaternion.Euler(0f, i * 77f, 0f)); GameObject g = l.Place(Chicken, t); if (g == null) { l.Finish(); return; }
                // the pack's own scripts read the keyboard: only the picture and its animator stay
                foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is MonoBehaviour || c is Collider || c is Rigidbody).OrderBy(c => c is MonoBehaviour ? 0 : c is Collider ? 1 : 2)) Object.DestroyImmediate(c);
                g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= 1.5f / b.size.y; b = MiniGameLanding.Box(g.transform); g.transform.position += Vector3.up * (t.position.y - b.min.y); birds[i] = t;
                var a = g.GetComponentInChildren<Animator>(); if (a == null || a.runtimeAnimatorController == null) { l.Fail("a chicken without animation"); l.Finish(); return; } a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullCompletely;
            }
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(e * 2f, 6f, e * 2f);
            l.Set(play.gameObject.AddComponent<HerdGame>(), ("birds", birds));

            string[] names = { "one that goes round behind them", "one that runs at them", "one that stands" }; var won = new int[3];
            for (int kind = 0; kind < 3; kind++) { float homes = 0f, time = 0f; for (int seed = 0; seed < 100; seed++) { HerdRun r = Play(s, seed, kind); homes += r.Homes / 100f; if (r.All) { won[kind]++; time += r.Time; } } l.Say($"{names[kind]}: all in {won[kind]} of 100" + (won[kind] > 0 ? $" after {time / won[kind]:F0} s" : "") + $", {homes:F1} on average"); }
            l.Check(won[0] >= 60, "going round behind them wins the star"); l.Check(won[1] <= won[0] / 3 && won[2] == 0, "running at them seldom, standing never");
            l.Picture("herd_toy", o + new Vector3(2f, 8f, -24f), o + new Vector3(0f, 0f, 2f), 55f); l.Picture("herd_garden", o + new Vector3(-30f, 32f, -36f), o, 60f);
            l.Finish();
        }

        /// <summary>Runs 7.75 a second. Kind 0 takes the one nearest the gate and gets to the side of it away from the gate, keeping its distance on the way.</summary>
        private static HerdRun Play(HerdSettings s, int seed, int kind)
        {
            var run = new HerdRun(s, Starts, seed); var toy = new Vector2(0f, -s.half); const float Dt = 1f / 60f; var gate = new Vector2(0f, s.penFrom); HerdRun.Bird on = null;
            while (!run.All && run.Time < s.seconds)
            {
                if (on == null || on.Home) on = run.Birds.Where(b => !b.Home).OrderBy(b => (b.At - gate).sqrMagnitude).First(); Vector2 to = toy;
                if (kind == 1) to = on.At;
                if (kind == 0)
                {
                    // out from beside the pen, to the place before the gate, then in
                    float x = Mathf.Abs(on.At.x); Vector2 aim = x < s.gateHalf - 0.6f && on.At.y > s.penFrom - 5f ? gate + Vector2.up * 5f : x > s.gateHalf && on.At.y > s.penFrom - 2f ? new Vector2(Mathf.Sign(on.At.x) * 7f, 1f) : gate + Vector2.down * 3f, away = (on.At - aim).normalized; to = on.At + away * 3.4f;
                    Vector2 off = toy - on.At; float angle = Vector2.SignedAngle(off, away);
                    if (Mathf.Abs(angle) > 35f) { float step = Mathf.Sign(angle) * Mathf.Min(Mathf.Abs(angle), 40f) * Mathf.Deg2Rad; Vector2 n = off.normalized; to = on.At + new Vector2(n.x * Mathf.Cos(step) - n.y * Mathf.Sin(step), n.x * Mathf.Sin(step) + n.y * Mathf.Cos(step)) * (s.fear + 0.4f); }
                }
                if (kind < 2) toy = Vector2.MoveTowards(toy, to, 7.75f * Dt); run.Tick(Dt, toy);
            }
            return run;
        }
    }
}
#endif
