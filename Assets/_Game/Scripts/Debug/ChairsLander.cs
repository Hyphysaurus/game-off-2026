#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands musical chairs in the playroom (D-0496). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class ChairsLander
    {
        private const string Pack = "Assets/_Imports/ithappy/", Folk = Pack + "Funny_Characters/Prefabs/", Sfx = Pack + "Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Musical Chairs (D-0496)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Chairs");
            if (!l.Open("Musical Chairs (D-0496)")) return;
            var s = l.Settings<ChairsSettings>(ChairsSettings.ResourceName); l.Cue(s, "music", Sfx + "Music/Toy_Room_Menu_Music_v2.wav"); l.Cue(s, "sit", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Musical chairs", "Playroom"); l.Root.position = l.Free(new Vector3(560f, 0f, -60f), Vector2.one * 7.5f, 8f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material mat = l.Paint("ChairsMat", new Color(0.42f, 0.3f, 0.62f), 0.1f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), green = l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f);
            GameObject Disc(string name, Transform on, float up, float wide, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = Vector3.up * up; g.transform.localScale = new Vector3(wide, 0.012f, wide); g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Disc("Mat", l.Root, 0.02f, 14.2f, mat); Disc("Line", l.Root, 0.035f, ChairsRun.Line * 2f + 0.3f, white); Disc("Inside", l.Root, 0.05f, ChairsRun.Line * 2f, mat);
            var chairs = new Object[ChairsRun.Others]; var others = new Object[ChairsRun.Others]; var marks = new Object[ChairsRun.Others]; string[] hats = { "Hat_068", "Hat_048", "Hat_091", "Hat_071" }, bodies = { "Body_Red_001", "Body_Yellow_001", "Body_Blue_001", "Body_Orange_001" };
            for (int i = 0; i < ChairsRun.Others; i++)
            {
                Vector2 c = ChairsRun.Chair(i, ChairsRun.Others); Transform chair = l.Child("Chair", l.Root, o + new Vector3(c.x, 0f, c.y), Quaternion.LookRotation(new Vector3(c.x, 0f, c.y))); GameObject looks = l.Place(Pack + "Playroom/Prefabs/Furniture/Chair_01.prefab", chair); if (looks == null) { l.Finish(); return; } foreach (Component x in looks.GetComponentsInChildren<Component>().Where(x => x is Collider || x is Rigidbody).OrderBy(x => x is Rigidbody ? 1 : 0)) Object.DestroyImmediate(x);
                looks.transform.localPosition = Vector3.zero; looks.transform.localRotation = Quaternion.identity; Bounds b = MiniGameLanding.Box(looks.transform); looks.transform.localScale *= 1.2f / b.size.y; b = MiniGameLanding.Box(looks.transform); looks.transform.position += chair.position + Vector3.up * 0.06f - new Vector3(b.center.x, b.min.y, b.center.z); if (i == 0) l.Say($"a chair is {b.size:F1}"); marks[i] = Disc("Mark", chair, 0.07f, 1.9f, green).GetComponent<Renderer>(); chairs[i] = chair;
                float a = i * 2f * Mathf.PI / ChairsRun.Others; Vector3 at = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ChairsRun.Walk; Transform who = l.Child("Other " + (i + 1), l.Root, o + at, Quaternion.LookRotation(-at)); foreach (string part in new[] { "Body/" + bodies[i], "Hats/" + hats[i] }) { GameObject g = l.Place(Folk + part + ".prefab", who); if (g == null) { l.Finish(); return; } foreach (Component x in g.GetComponentsInChildren<Component>().Where(x => x is Collider || x is Animator || x is MonoBehaviour)) Object.DestroyImmediate(x); g.transform.localPosition = Vector3.up * 0.05f; g.transform.localRotation = Quaternion.identity; foreach (Transform bone in g.GetComponentsInChildren<Transform>()) if (bone.name == "LeftArm" || bone.name == "RightArm") bone.Rotate(who.forward, bone.name == "LeftArm" ? 68f : -68f, Space.World); } others[i] = who;
            }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(14f, 4f, 14f); l.Set(play.gameObject.AddComponent<ChairsGame>(), ("middle", l.Root), ("chairs", chairs), ("others", others), ("marks", marks), ("free", green), ("taken", red), ("seat", 1.2f));

            string[] names = { "quick, at a sprint", "slower to notice, at a sprint", "quick, walking", "asleep", "waits on a chair" }; float[] notice = { 0.28f, 0.5f, 0.28f, 99f, 0f }, speed = { 12.2f, 12.2f, 7.75f, 0f, 0f };
            for (int k = 0; k < 5; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 200; seed++) { ChairsRun r = Play(s, seed, notice[k], speed[k], k == 4); n += r.Round / 200f; if (r.Now == ChairsRun.Phase.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} rounds"); if (k == 0) l.Check(star >= 130, "quick feet win the star more often than not"); if (k >= 3) l.Check(star == 0, "neither sleeping nor sitting early does"); }
            l.Picture("chairs_view", o + new Vector3(-6f, 7f, -13f), o + Vector3.up * 1f, 55f); l.Picture("chairs_room", o + new Vector3(-22f, 13f, -22f), o, 60f); l.Finish();
        }

        private static ChairsRun Play(ChairsSettings s, int seed, float notice, float speed, bool early)
        {
            var run = new ChairsRun(s, seed); var dice = new System.Random(seed + 5); const float Dt = 1f / 60f; float a = 4f, wait = 0f; Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ChairsRun.Walk;
            for (float t = 0f; t < 200f && !run.Over; t += Dt)
            {
                if (early) p = ChairsRun.Chair(0, run.Chairs);
                else if (run.Now == ChairsRun.Phase.Music) { a += 0.5f * Dt; p = Vector2.MoveTowards(p, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (ChairsRun.Line + 0.7f), 7.75f * Dt); wait = notice * (0.8f + 0.5f * (float)dice.NextDouble()); }
                else if (run.Now == ChairsRun.Phase.Rush && run.Mine < 0 && (wait -= Dt) <= 0f) { int best = -1; float near = 99f; for (int c = 0; c < run.Chairs; c++) { float d = (ChairsRun.Chair(c, run.Chairs) - p).magnitude; if (d < near && !run.Taken(c)) { near = d; best = c; } } if (best >= 0) p = Vector2.MoveTowards(p, ChairsRun.Chair(best, run.Chairs), speed * Dt); }
                run.Tick(Dt, p);
            }
            return run;
        }
    }
}
#endif
