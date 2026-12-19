#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the turning bar in the kitchen (D-0455). Re-run safe: replaces its own root.</summary>
    public static class SkipLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Mat = 0.06f;

        [MenuItem("Shift Jam/Mini Games/Land Skip Bar (D-0455)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Skip");
            if (!l.Open("Skip Bar (D-0455)")) return;
            var s = l.Settings<SkipSettings>(SkipSettings.ResourceName);
            l.Cue(s, "hop", Sfx + "UI/UI_Select_v1.wav"); l.Cue(s, "turn", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v2.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Skip bar", "Downstairs");
            var wish = new Vector3(515f, 0f, -285f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, Vector2.one * (s.length + 2f), 16f, 220f); Vector3 o = l.Root.position;
            GameObject Disc(string name, float size, float y, Material m) { var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = name; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(l.Root, false); d.transform.localPosition = Vector3.up * y; d.transform.localScale = new Vector3(size, 0.02f, size); d.GetComponent<MeshRenderer>().sharedMaterial = m; return d; }
            Disc("Rim", (s.length + 0.8f) * 2f, 0.02f, l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f)); Disc("Mat", s.length * 2f, Mat - 0.02f, l.Paint("StatueMat", new Color(0.36f, 0.55f, 0.42f), 0.1f));
            Transform post = l.Child("Post", l.Root, o + Vector3.up * 2.2f, Quaternion.identity); l.Fit(Wood + "Wooden_Cylinder_01.prefab", post, new Vector3(s.hub * 2f, 4.4f, s.hub * 2f)); var solid = post.gameObject.AddComponent<CapsuleCollider>(); solid.radius = s.hub; solid.height = 6f; solid.center = Vector3.up * 0.8f;
            Transform arm = l.Child("Arm", l.Root, o, Quaternion.identity), bar = l.Child("Bar", arm, o + new Vector3(0f, s.top - s.thick * 0.5f, s.length * 0.5f), Quaternion.identity); l.Fit(Wood + "Wooden_Cylinder_02.prefab", bar, new Vector3(s.thick, s.length, s.thick)); bar.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Transform tip = l.Child("Tip", arm, o + new Vector3(0f, s.top - s.thick * 0.5f, s.length - 0.5f), Quaternion.Euler(90f, 0f, 0f)); var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(band.GetComponent<Collider>()); band.transform.SetParent(tip, false); band.transform.localScale = new Vector3(s.thick * 1.12f, 0.4f, s.thick * 1.12f); band.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f);
            arm.localRotation = Quaternion.Euler(0f, 115f, 0f);
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(s.length * 2f, 6f, s.length * 2f);
            l.Set(play.gameObject.AddComponent<SkipGame>(), ("arm", arm));

            string[] names = { "steady hand", "uneven hand", "one that only hops", "one that stands" }; var stars = new int[4];
            for (int kind = 0; kind < 4; kind++) { float sum = 0f; for (int seed = 0; seed < 200; seed++) { int n = Play(s, seed, kind); sum += n / 200f; if (n >= s.starHops) stars[kind]++; } l.Say($"{names[kind]}: {sum:F0} hops, the star {stars[kind]} of 200"); }
            l.Check(stars[0] >= 150, "a steady hand wins the star"); l.Check(stars[1] < stars[0], "an uneven one less often"); l.Check(stars[2] + stars[3] == 0, "hopping without looking never");
            l.Picture("skip_toy", o + new Vector3(3f, 5f, -15f), o + Vector3.up * 1.5f, 55f); l.Picture("skip_room", o + new Vector3(-35f, 30f, -40f), o, 60f);
            l.Finish();
        }

        /// <summary>The toy's own jump (2 high, gravity 25). It means to be highest when the bar is there, with a hand that errs.</summary>
        private static int Play(SkipSettings s, int seed, int kind)
        {
            const float Dt = 1f / 60f, G = 25f; float take = Mathf.Sqrt(2f * G * 2f), air = take / G, err = kind == 0 ? 0.07f : 0.17f, y = 0f, v = 0f; var toy = new Vector3(0f, 0f, 6f); var run = new SkipRun(s, seed, toy); var dice = new System.Random(seed); float R() => ((float)dice.NextDouble() + (float)dice.NextDouble() - 1f) * err * 1.7f; float off = R();
            for (float t = 0f; t < 180f && !run.Over; t += Dt)
            {
                if (y <= 0f && v <= 0f)
                {
                    y = 0f; v = 0f; float w = run.Speed, to = Mathf.DeltaAngle(run.Angle, 0f), left = Mathf.Abs(w) < 5f ? 99f : to / w; if (left < 0f) left = 99f;
                    if (kind == 2 || (kind < 2 && left < air + off)) { v = take; off = R(); }
                }
                if (v != 0f || y > 0f) { v -= G * Dt; y += v * Dt; if (y < 0f) { y = 0f; v = 0f; } }
                toy.y = y; run.Tick(Dt, toy);
            }
            return run.Hops;
        }
    }
}
#endif
