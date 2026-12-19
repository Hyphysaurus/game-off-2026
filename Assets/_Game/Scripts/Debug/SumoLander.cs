#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sumo ring in the garden (D-0508). Re-run safe: replaces its own root.</summary>
    public static class SumoLander
    {
        private const string Bodies = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Full_Body/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 1f;

        [MenuItem("Shift Jam/Mini Games/Land Sumo Ring (D-0508)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Sumo");
            if (!l.Open("Sumo Ring (D-0508)")) return;
            var s = l.Settings<SumoSettings>(SumoSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bump", Sfx + "Toys/Ball_Bounce_v1.wav"); l.Cue(s, "gone", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "fall", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Sumo ring", "Garden"); const float R = SumoRun.Ring; var wish = new Vector3(548f, 0f, 250f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, Vector2.one * (R + 2f), 20f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material clay = l.Paint("SumoClay", new Color(0.86f, 0.66f, 0.42f), 0.1f), side = l.Paint("SumoSide", new Color(0.62f, 0.42f, 0.26f), 0.1f), rope = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f);
            GameObject Round(string name, float up, float tall, float wide, Material m, bool solid) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(l.Root, false); g.transform.localPosition = Vector3.up * up; g.transform.localScale = new Vector3(wide * 2f, tall * 0.5f, wide * 2f); g.GetComponent<MeshRenderer>().sharedMaterial = m; if (solid) g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; return g; }
            Round("Mound", High * 0.5f - 0.3f, High + 0.58f, R + 0.45f, side, true); Round("Rope", High - 0.04f, 0.1f, R + 0.2f, rope, false); Round("Clay", High - 0.03f, 0.1f, R - 0.15f, clay, false); foreach (float z in new[] { -1.3f, 1.3f }) { GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube); line.name = "Start line"; Object.DestroyImmediate(line.GetComponent<Collider>()); line.transform.SetParent(l.Root, false); line.transform.localPosition = new Vector3(0f, High + 0.03f, z); line.transform.localScale = new Vector3(2.4f, 0.03f, 0.25f); line.GetComponent<MeshRenderer>().sharedMaterial = rope; }
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * (High + 0.02f), Quaternion.identity); string[] who = { "Sushi_001", "Mushroom_001", "Eggplant_001" }; var foes = new Object[s.rounds.Max()]; for (int i = 0; i < foes.Length; i++)
            {
                Transform t = l.Child("Wrestler " + (i + 1), middle, middle.position, Quaternion.identity); GameObject g = l.Place(Bodies + who[i % who.Length] + ".prefab", t); if (g == null) { l.Finish(); return; } foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Animator || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(2.7f / b.size.y, 2.8f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += Vector3.up * (t.position.y - b.min.y); l.Say($"{who[i % who.Length]} is {b.size:F1}"); t.localPosition = new Vector3((i - (foes.Length - 1) * 0.5f) * 3.2f, 0f, 3.2f); t.localRotation = Quaternion.Euler(0f, 180f, 0f); foes[i] = t; var solid = t.gameObject.AddComponent<CapsuleCollider>(); solid.radius = SumoRun.Body; solid.height = 2.8f; solid.center = Vector3.up * 1.4f;
            }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(R * 2f + 4f, 5f, R * 2f + 4f); l.Set(play.gameObject.AddComponent<SumoGame>(), ("middle", middle), ("foes", foes), ("high", High));

            string[] names = { "steps aside, then pushes outwards, at a sprint", "the same, walking", "runs at the nearest", "stands still", "runs round and round" }; for (int k = 0; k < names.Length; k++) { int star = 0; float n = 0f, time = 0f; for (int seed = 0; seed < 100; seed++) { SumoRun r = Play(s, seed, k, out float t); n += r.Round / 100f; time += t / 100f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 100, {n:F1} rounds, {time:F0} s"); if (k == 0) l.Check(star >= 60, "a good player wins the star"); if (k == 3) l.Check(star <= 5, "standing still does not"); if (k == 4) l.Check(star <= 35, "running round seldom does"); }
            l.Picture("sumo_view", o + new Vector3(-6f, 8f, -16f), o + new Vector3(0f, 1.5f, 0f), 58f); l.Picture("sumo_room", o + new Vector3(-24f, 14f, -24f), o, 60f); l.Finish();
        }

        /// <summary>A toy that speeds up and stops as the real one does (60 and 50 a second per second).</summary>
        internal static SumoRun Play(SumoSettings s, int seed, int kind, out float time)
        {
            var run = new SumoRun(s, seed); const float Dt = 1f / 60f; Vector2 p = SumoRun.Start, v = Vector2.zero, wish = Vector2.zero; float top = kind == 1 ? 7.75f : 12.2f, think = 0f;
            for (time = 0f; time < 300f && !run.Over; time += Dt)
            {
                if ((think -= Dt) <= 0f)
                {
                    think = 0.12f; int near = -1; float best = float.MaxValue; for (int i = 0; i < run.Foes.Length; i++) if (run.Foes[i].Now != SumoRun.Mood.Out) { float d = (run.Foes[i].At - p).magnitude; if (d < best) { best = d; near = i; } }
                    wish = Vector2.zero; if (kind == 4) { float a = Mathf.Atan2(p.x, p.y) + 0.5f; wish = (new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 5f - p).normalized; }
                    else if (kind != 3 && near >= 0 && !run.Waits)
                    {
                        SumoRun.Foe f = run.Foes[near]; wish = (f.At - p).normalized;
                        if (kind < 2)
                        {
                            int danger = -1; for (int i = 0; i < run.Foes.Length; i++) { SumoRun.Foe g = run.Foes[i]; if ((g.Now == SumoRun.Mood.Leans && g.Time < 0.3f) || g.Now == SumoRun.Mood.Charges) { Vector2 d = p - g.At; float along = Vector2.Dot(d, g.Way), beside = Mathf.Abs(d.x * g.Way.y - d.y * g.Way.x); if (along > -0.5f && along < 8.5f && beside < 2f) danger = i; } }
                            if (danger >= 0) { SumoRun.Foe g = run.Foes[danger]; Vector2 aside = new Vector2(g.Way.y, -g.Way.x); if (Vector2.Dot(aside, p - g.At) < 0f) aside = -aside; if ((p + aside * 2f).magnitude > SumoRun.Ring - 0.8f) aside = -aside; wish = aside; }
                            // from the middle's side, so that the push goes outwards; where that is far, round it
                            else { Vector2 outward = f.At.magnitude > 0.5f ? f.At.normalized : (f.At - p).normalized; if (Vector2.Dot((f.At - p).normalized, outward) < 0.5f) { Vector2 behind = f.At - outward * 2.6f, go = behind - p; wish = go.magnitude > 0.3f ? go.normalized : (f.At - p).normalized; } if (p.magnitude > SumoRun.Ring - 1.3f && Vector2.Dot(wish, p) > 0f) wish = -p.normalized; }
                        }
                    }
                }
                if (kind < 3 && !run.Waits && (p + v * 0.22f).magnitude > SumoRun.Ring - 0.2f) wish = -p.normalized; v = Vector2.MoveTowards(v, wish * top, (wish == Vector2.zero ? 50f : 60f) * Dt); p += v * Dt; foreach (SumoRun.Foe f in run.Foes) { if (f.Now == SumoRun.Mood.Out) continue; Vector2 d = p - f.At; float near = SumoRun.Body + 0.3f; if (d.magnitude >= near || d.sqrMagnitude < 1e-4f) continue; d.Normalize(); p = f.At + d * near; float into = Vector2.Dot(v, d); if (into < 0f) v -= d * into; } SumoRun.Event e = run.Tick(Dt, p, out Vector2 knock); v += knock; if ((e & (SumoRun.Event.Off | SumoRun.Event.Round)) != 0) { p = SumoRun.Start; v = Vector2.zero; }
            }
            return run;
        }
    }
}
#endif
