#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the goalkeeper's goal downstairs (D-0498). Re-run safe: replaces its own root.</summary>
    public static class KeeperLander
    {
        private const string Pack = "Assets/_Imports/ithappy/", Folk = Pack + "Funny_Characters/Prefabs/", Sfx = Pack + "Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Goalkeeper (D-0498)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Keeper");
            if (!l.Open("Goalkeeper (D-0498)")) return;
            var s = l.Settings<KeeperSettings>(KeeperSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "kick", Sfx + "Toys/Ball_Bounce_v2.wav"); l.Cue(s, "save", Sfx + "Toys/Ball_Bounce_v1.wav"); l.Cue(s, "goal", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Goalkeeper", "Downstairs"); const float H = KeeperRun.Half, T = KeeperRun.Tall; Vector3 middle = l.Free(new Vector3(260f, -160f, -60f), new Vector2(H + 1.5f, 10f), 9f, 400f); if (!l.Ok) { l.Finish(); return; } l.Root.position = middle - Vector3.forward * 7.5f; Vector3 o = l.Root.position;

            Material grass = l.Paint("KeeperGrass", new Color(0.3f, 0.62f, 0.3f), 0.1f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), net = l.Paint("KeeperNet", new Color(0.82f, 0.86f, 0.9f), 0.2f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Grass", l.Root, new Vector3(0f, 0.02f, 7.4f), new Vector3(H * 2f + 1.8f, 0.04f, 17.6f), grass); Part(PrimitiveType.Cube, "Line", l.Root, new Vector3(0f, 0.05f, 0f), new Vector3(H * 2f, 0.03f, 0.25f), white); Part(PrimitiveType.Cube, "Box", l.Root, new Vector3(0f, 0.05f, KeeperRun.Near), new Vector3(H * 2f + 1.8f, 0.03f, 0.16f), white); Part(PrimitiveType.Cylinder, "Spot", l.Root, new Vector3(0f, 0.05f, KeeperRun.Spot), new Vector3(0.9f, 0.015f, 0.9f), white);
            Transform goal = l.Child("Goal", l.Root, o, Quaternion.identity); foreach (float x in new[] { -H, H }) Part(PrimitiveType.Cylinder, "Post", goal, new Vector3(x, T * 0.5f, 0f), new Vector3(0.28f, T * 0.5f, 0.28f), white); Part(PrimitiveType.Cylinder, "Bar", goal, new Vector3(0f, T, 0f), new Vector3(0.28f, H + 0.14f, 0.28f), white).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // no net behind it: the toy's camera looks on from there
            foreach (float x in new[] { -H, H }) { Part(PrimitiveType.Cylinder, "Stay", goal, new Vector3(x, T * 0.5f, -1f), new Vector3(0.12f, Mathf.Sqrt(T * T + 4f) * 0.5f, 0.12f), net).transform.localRotation = Quaternion.Euler(Mathf.Atan2(2f, T) * Mathf.Rad2Deg, 0f, 0f); }
            Transform ball = l.Child("Ball", l.Root, o + new Vector3(0f, KeeperRun.Ball, KeeperRun.Spot), Quaternion.identity); if (l.Fit(Pack + "Playroom/Prefabs/Toys/Ball_01.prefab", ball, Vector3.one * KeeperRun.Ball * 2f) == null) { l.Finish(); return; }
            Transform kicker = l.Child("Kicker", l.Root, o + new Vector3(0.5f, 0.04f, KeeperRun.Spot + 2.4f), Quaternion.Euler(0f, 180f, 0f)); foreach (string part in new[] { "Body/Body_Orange_001", "Hats/Hat_022" }) { GameObject g = l.Place(Folk + part + ".prefab", kicker); if (g == null) { l.Finish(); return; } foreach (Component x in g.GetComponentsInChildren<Component>().Where(x => x is Collider || x is Animator || x is MonoBehaviour)) Object.DestroyImmediate(x); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; foreach (Transform bone in g.GetComponentsInChildren<Transform>()) if (bone.name == "LeftArm" || bone.name == "RightArm") bone.Rotate(kicker.forward, bone.name == "LeftArm" ? 68f : -68f, Space.World); }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 2.2f, 2f); area.size = new Vector3(H * 2f + 2f, 4.4f, 7f); l.Set(play.gameObject.AddComponent<KeeperGame>(), ("line", l.Root), ("ball", ball), ("kicker", kicker));

            string[] names = { "quick, at a sprint, jumps", "slower, at a sprint, jumps", "quick, walking, jumps", "never jumps", "stands still" }; float[] notice = { 0.28f, 0.45f, 0.28f, 0.28f, 99f }, speed = { 12.2f, 12.2f, 7.75f, 12.2f, 0f };
            for (int k = 0; k < 5; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 200; seed++) { int saved = Play(s, seed, notice[k], speed[k], k < 3); n += saved / 200f; if (saved >= s.starSaves) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} saved"); if (k == 0) l.Check(star >= 130, "quick feet and jumping win the star"); if (k == 4) l.Check(star <= 4, "standing still does not"); }
            l.Picture("keeper_view", o + new Vector3(-8f, 6.5f, -7f), o + new Vector3(0.5f, 1.5f, 6f), 60f); l.Picture("keeper_toy", o + new Vector3(0f, 3f, -3.2f), o + new Vector3(0f, 1.2f, 10f), 60f); l.Picture("keeper_room", o + new Vector3(-22f, 14f, 26f), o + new Vector3(0f, 0f, 6f), 60f); l.Finish();
        }

        private static int Play(KeeperSettings s, int seed, float notice, float speed, bool jumps)
        {
            var run = new KeeperRun(s, seed); var dice = new System.Random(seed + 8); const float Dt = 1f / 60f; float wait = 0f, up = 0f, fall = 0f, off = 0f; Vector3 p = new Vector3(0f, 0f, 0.8f);
            for (float t = 0f; t < 200f && !run.Over; t += Dt)
            {
                float to = 0f; if (run.Flies) { if ((wait -= Dt) > 0f) to = p.x; else { float left = (p.z - run.At.z) / run.Way.z; to = run.At.x + run.Way.x * left + off; if (jumps && up <= 0f && run.At.y + run.Way.y * left > 2.2f && left < 0.3f) { fall = 14f; up = 0.001f; } } } else { wait = notice * (0.8f + 0.5f * (float)dice.NextDouble()); off = ((float)dice.NextDouble() - 0.5f) * 1.2f; }
                p.x = Mathf.MoveTowards(p.x, to, speed * Dt); if (up > 0f) { up += fall * Dt; fall -= 49f * Dt; if (up < 0f) up = 0f; } p.y = up; run.Tick(Dt, p);
            }
            return run.Saved;
        }
    }
}
#endif
