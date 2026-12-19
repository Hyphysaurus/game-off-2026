#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the dart board downstairs (D-0462). Re-run safe: replaces its own root.</summary>
    public static class DartsLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Radius = 5f, Away = 24f, Middle = 7.5f;

        [MenuItem("Shift Jam/Mini Games/Land Darts (D-0462)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Darts");
            if (!l.Open("Darts (D-0462)")) return;
            var s = l.Settings<DartsSettings>(DartsSettings.ResourceName);
            l.Cue(s, "thrown", Sfx + "Toys/Toy_Gun_v1.wav"); l.Cue(s, "stuck", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "bull", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Darts", "Downstairs");
            var wish = new Vector3(345f, 0f, -190f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(7f, Away * 0.5f + 5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position, at = o + new Vector3(0f, Middle, Away * 0.5f);
            Transform board = l.Child("Board", l.Root, at, Quaternion.identity);
            void Round(string name, float edge, float front, float deep, Material m) { Transform t = l.Child(name, board, at, Quaternion.identity); GameObject g = l.Fit(Wood + "Wooden_Cylinder_01.prefab", t, new Vector3(edge * Radius * 2f, deep, edge * Radius * 2f)); if (g != null && m != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; t.localRotation = Quaternion.Euler(90f, 0f, 0f); t.position = at + Vector3.forward * (front + deep * 0.5f); }
            Round("Back", 1.14f, 0.1f, 0.8f, null); Material red = l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            for (int i = s.rings.Length - 1; i >= 0; i--) Round("Ring " + s.rings[i].points, s.rings[i].edge, -0.04f * (s.rings.Length - i), 0.5f, i == 0 ? gold : i % 2 == 1 ? red : white);
            foreach (int side in new[] { -1, 1 }) { Transform leg = l.Block("Leg", l.Root); leg.position = at + new Vector3(side * 3.4f, -Middle * 0.5f, 1.4f); leg.localScale = new Vector3(0.7f, Middle, 0.7f); }
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, -1f, 0.9f); solid.size = new Vector3(Radius * 2f, Middle * 2f - 2f, 1.8f);

            var darts = new Object[s.darts]; Material blue = l.Paint("DanceB", new Color(0.28f, 0.6f, 0.85f), 0.4f);
            for (int i = 0; i < s.darts; i++)
            {
                Transform d = l.Child("Dart " + (i + 1), l.Root, at + new Vector3(i * 0.7f - 2.8f, 0f, -0.1f), Quaternion.identity); darts[i] = d;
                void Part(string prefab, float y, float width, float high, Material m) { Transform t = l.Child("Part", d, d.position, Quaternion.identity); GameObject g = l.Fit(Wood + prefab, t, new Vector3(width, high, width)); if (g != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; t.localRotation = Quaternion.Euler(90f, 0f, 0f); t.localPosition = Vector3.forward * y; }
                Part("Wooden_Cylinder_01.prefab", -0.9f, 0.16f, 1.8f, white); Part("Wooden_Cone_01.prefab", -0.1f, 0.2f, 0.4f, gold); Part("Wooden_Cone_01.prefab", -1.7f, 0.6f, 0.7f, blue);
            }
            var mark = GameObject.CreatePrimitive(PrimitiveType.Sphere); mark.name = "Aim"; Object.DestroyImmediate(mark.GetComponent<Collider>()); mark.transform.SetParent(l.Root, false); mark.transform.localScale = new Vector3(0.45f, 0.45f, 0.1f); mark.transform.position = at + new Vector3(-1.6f, 1.2f, -0.5f); mark.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("DartAim", new Color(0.1f, 0.12f, 0.16f), 0.4f);
            Transform line = l.Block("Line", l.Root); line.position = o + new Vector3(0f, 0.04f, -Away * 0.5f); line.localScale = new Vector3(9f, 0.06f, 0.7f); line.GetComponentInChildren<Renderer>().sharedMaterial = gold;

            Vector3 eye = at + new Vector3(0f, 0.6f, -20f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(at - eye));
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * (Away * 0.5f), Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(10f, 6f, 7f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<DartsGame>(), ("session", session), ("view", view), ("board", board), ("darts", darts), ("mark", mark.transform), ("radius", Radius));

            string[] names = { "steadies and lets go", "steadies, aims badly", "throws at once", "holds too long", "aims anywhere" }; var stars = new int[names.Length];
            for (int kind = 0; kind < names.Length; kind++) { float sum = 0f; for (int seed = 0; seed < 200; seed++) { int p = Play(s, seed, kind); sum += p / 200f; if (p >= s.starPoints) stars[kind]++; } l.Say($"{names[kind]}: {sum:F0} points, the star {stars[kind]} of 200"); }
            l.Check(stars[0] >= 130, "a steady hand wins the star"); l.Check(stars[1] < stars[0] && stars[2] + stars[3] <= 10 && stars[4] == 0, "haste, shaking and luck do not");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, at + Vector3.back * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            for (int i = 0; i < darts.Length; i++) { var d = (Transform)darts[i]; d.position = at + new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f), 0f) * (i * 0.42f); }
            l.Picture("darts_view", eye, at, s.fieldOfView); l.Picture("darts_room", o + new Vector3(-34f, 24f, -34f), o + Vector3.up * 3f, 60f);
            foreach (Object d in darts) ((Transform)d).gameObject.SetActive(false); mark.SetActive(false);
            l.Finish();
        }

        private static int Play(DartsSettings s, int seed, int kind)
        {
            var run = new DartsRun(s, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; float R(float a, float b) => a + (float)dice.NextDouble() * (b - a); Vector2 to = Vector2.zero; float hold = 0f, held = 0f, rest = 0f; bool fresh = true;
            for (float t = 0f; !run.Over && t < 200f; t += Dt)
            {
                if (run.Flying) { fresh = true; run.Tick(Dt, Vector2.zero, false); continue; }
                if (fresh) { fresh = false; held = rest = 0f; float err = kind == 1 ? 0.35f : kind == 4 ? 1f : 0.07f; to = new Vector2(R(-err, err), R(-err, err)); hold = kind == 2 ? 0.1f : kind == 3 ? R(2.5f, 3.5f) : R(0.85f, 1.5f); }
                Vector2 off = to - run.Aim; bool there = off.magnitude < 0.03f; rest += Dt; bool press = there && rest > 0.2f && held < hold; if (press) held += Dt; run.Tick(Dt, there ? Vector2.zero : off.normalized, press);
            }
            return run.Points;
        }
    }
}
#endif
