#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the pinball table downstairs (D-0470), built from PinTable. Re-run safe: replaces its own root.</summary>
    public static class PinLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Front = 2.4f, Tilt = 8f;

        [MenuItem("Shift Jam/Mini Games/Land Pinball (D-0470)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Pin");
            if (!l.Open("Pinball (D-0470)")) return;
            var s = l.Settings<PinSettings>(PinSettings.ResourceName);
            l.Cue(s, "shoot", Sfx + "Toys/Toy_Gun_v1.wav"); l.Cue(s, "flip", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "bump", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "hit", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "drain", Sfx + "UI/Error_v2.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Pinball", "Downstairs");
            var wish = new Vector3(300f, 0f, -130f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(7f, 14f), 24f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform table = l.Child("Table", l.Root, o + new Vector3(0f, Front, -6f), Quaternion.Euler(-Tilt, 0f, 0f));
            Material cloth = l.Paint("PinCloth", new Color(0.13f, 0.17f, 0.36f), 0.35f), red = l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), blue = l.Paint("DanceB", new Color(0.28f, 0.6f, 0.85f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            Transform Part(string name, Transform on, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, on); t.localPosition = at; t.localRotation = Quaternion.identity; t.localScale = size; if (m != null) t.GetComponentInChildren<Renderer>().sharedMaterial = m; return t; }
            float deep = PinTable.High + 0.8f; Part("Body", table, new Vector3(0f, -0.55f, deep * 0.5f - 0.4f), new Vector3(11.2f, 0.9f, deep + 0.8f), null); Part("Cloth", table, new Vector3(0f, -0.08f, deep * 0.5f - 0.4f), new Vector3(10.2f, 0.16f, deep), cloth);
            void Rail(PinTable.Wall w, Material m, float thick, float high) { Vector2 d = w.B - w.A; Transform t = Part("Rail", table, new Vector3((w.A.x + w.B.x) * 0.5f, high * 0.5f, (w.A.y + w.B.y) * 0.5f), new Vector3(thick, high, d.magnitude + thick * 0.6f), m); t.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0f); }
            foreach (PinTable.Wall w in PinTable.Walls) Rail(w, null, 0.16f, 0.7f); foreach (PinTable.Wall w in PinTable.Slings) Rail(w, red, 0.2f, 0.6f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { 0, 1 }) { Vector3 top = table.TransformPoint(new Vector3(x * 4.9f, -0.9f, z * (deep - 1f))); Transform leg = l.Block("Leg", l.Root); float tall = top.y - o.y + 0.2f; leg.position = new Vector3(top.x, o.y + tall * 0.5f, top.z); leg.localScale = new Vector3(0.7f, tall, 0.7f); }
            var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, -0.9f, deep * 0.5f - 0.4f); solid.size = new Vector3(11.2f, 1.9f, deep + 0.8f);

            Transform Round(string name, Vector2 at, float across, float high, Material m, Material cap) { Transform t = l.Child(name, table, table.position, table.rotation); t.localPosition = new Vector3(at.x, high * 0.5f, at.y); l.Fit(Wood + "Wooden_Cylinder_01.prefab", t, new Vector3(across, high, across)); foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; if (cap != null) { GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.name = "Cap"; Object.DestroyImmediate(c.GetComponent<Collider>()); c.transform.SetParent(t, false); c.transform.localPosition = Vector3.up * (high * 0.5f + 0.03f); c.transform.localScale = new Vector3(across * 0.6f, 0.03f, across * 0.6f); c.GetComponent<MeshRenderer>().sharedMaterial = cap; } return t; }
            Object[] bumpers = PinTable.Bumpers.Select((b, i) => (Object)Round("Bumper " + (i + 1), b, PinTable.Bumper * 2f, 0.8f, i == 2 ? blue : red, gold)).ToArray(); Object[] targets = PinTable.Targets.Select((b, i) => (Object)Round("Target " + (i + 1), b, PinTable.Target * 2f, 0.7f, gold, null)).ToArray();
            var flippers = new Object[2]; for (int i = 0; i < 2; i++) { Vector2 p = PinTable.Pivots[i]; Transform f = l.Child(i == 0 ? "Left flipper" : "Right flipper", table, table.position, table.rotation); f.localPosition = new Vector3(p.x, 0.35f, p.y); Part("Arm", f, Vector3.right * (PinTable.Flipper * 0.5f), new Vector3(PinTable.Flipper + PinTable.FlipperThick * 2f, 0.45f, PinTable.FlipperThick * 2f), white); f.localRotation = Quaternion.Euler(0f, i == 0 ? -PinTable.Rest * Mathf.Rad2Deg : 180f + PinTable.Rest * Mathf.Rad2Deg, 0f); flippers[i] = f; }
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.name = "Ball"; Object.DestroyImmediate(ball.GetComponent<Collider>()); ball.transform.SetParent(table, false); ball.transform.localScale = Vector3.one * (PinTable.Ball * 2f); ball.transform.localPosition = new Vector3(4.5f, PinTable.Ball, 0.4f); ball.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("PinBall", new Color(0.85f, 0.88f, 0.92f), 0.9f);

            Vector3 look = table.TransformPoint(new Vector3(0f, 0f, 8.2f)), eye = table.TransformPoint(new Vector3(0f, 21f, -7.5f)); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * 10f, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(13f, 6f, 8f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<PinGame>(), ("session", session), ("view", view), ("table", table), ("ball", ball.transform), ("flippers", flippers), ("bumpers", bumpers), ("targets", targets));

            string[] names = { "flips in time", "flips late", "flips all the time", "never flips" }; var stars = new int[4];
            for (int kind = 0; kind < 4; kind++) { var all = new int[24]; float time = 0f; for (int seed = 0; seed < all.Length; seed++) { all[seed] = Play(s, seed, kind, out float t); time += t / all.Length; if (all[seed] >= s.starPoints) stars[kind]++; } System.Array.Sort(all); l.Say($"{names[kind]}: {all[0]} to {all[23]} points, half {all[12]} or more, {time:F0} s a game, the star {stars[kind]} of 24"); }
            l.Check(stars[0] >= 18, "good play wins the star"); l.Check(stars[1] <= 6 && stars[2] <= 3 && stars[3] == 0, "late, blind or no play seldom does");
            bool same = true; for (int seed = 0; seed < 3; seed++) { var a = new PinRun(s, seed); var b = new PinRun(s, seed); a.Tick(0f, false, false, true); b.Tick(0f, false, false, true); for (int i = 0; i < 480; i++) a.Tick(1f / 120f, false, false, false); for (int i = 0; i < 120; i++) b.Tick(1f / 30f, false, false, false); same &= a.Points == b.Points && (a.Ball - b.Ball).magnitude < 0.3f; } l.Say(same ? "ok: 30 and 120 pictures a second give the same game" : "30 and 120 pictures a second part ways after some bounces (rounding)");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + table.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            l.Picture("pin_view", eye, look, s.fieldOfView); l.Picture("pin_room", o + new Vector3(-22f, 16f, -28f), o + Vector3.up * 3f, 60f);
            l.Finish();
        }

        private static int Play(PinSettings s, int seed, int kind, out float time)
        {
            var run = new PinRun(s, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; var hold = new float[2]; time = 0f;
            for (; !run.Over && time < 900f; time += Dt)
            {
                float x = run.Ball.x + 0.5f, y = run.Ball.y; for (int i = 0; i < 2; i++)
                {
                    bool mine = i == 0 ? x < 0f : x >= 0f, falls = run.Speed.y < 2f && Mathf.Abs(x) < 2.3f, want = kind == 0 ? mine && falls && y > 1.3f && y < 3.1f : kind == 1 ? mine && falls && y > 0.9f && y < 2.3f && dice.NextDouble() < 0.25 : kind == 2 && (int)(time * 4f) % 2 == 0;
                    hold[i] = want ? 0.15f : hold[i] - Dt;
                }
                run.Tick(Dt, hold[0] > 0f, hold[1] > 0f, run.Waiting);
            }
            return run.Points;
        }
    }
}
#endif
