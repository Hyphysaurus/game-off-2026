#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands shuffleboard in the front hall downstairs (D-0475). Re-run safe: replaces its own root.</summary>
    public static class ShuffleLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float High = 0.6f, Behind = 3f, Tall = 5f;

        [MenuItem("Shift Jam/Mini Games/Land Shuffleboard (D-0475)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Shuffle");
            if (!l.Open("Shuffleboard (D-0475)")) return;
            var s = l.Settings<ShuffleSettings>(ShuffleSettings.ResourceName);
            l.Cue(s, "slid", Sfx + "Toys/Skateboard_Roll_v1.wav"); l.Cue(s, "knock", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Shuffleboard", "Downstairs"); float whole = s.lane + Behind;
            l.Root.position = l.Free(new Vector3(86f, -160f, 0f), new Vector2(whole * 0.5f + 5f, s.wide * 0.5f + 3f), 14f, 60f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position; Quaternion turn = Quaternion.Euler(0f, 90f, 0f);

            Transform lane = l.Child("Lane", l.Root, o + new Vector3(-whole * 0.5f + Behind, High, 0f), turn); Vector3 mid = new Vector3(0f, 0f, s.lane * 0.5f - Behind * 0.5f);
            Transform wood = l.Block("Wood", lane); wood.localPosition = mid + Vector3.down * (High * 0.5f); wood.localScale = new Vector3(s.wide, High, whole); Material dark = l.Paint("RailSleeper", new Color(0.46f, 0.31f, 0.2f), 0.2f);
            foreach (int side in new[] { -1, 1 }) { Transform edge = l.Block("Edge", lane); edge.localPosition = mid + new Vector3(side * (s.wide * 0.5f + 0.5f), -High * 0.5f - 0.1f, 0f); edge.localScale = new Vector3(1f, High - 0.2f, whole); edge.GetComponentInChildren<Renderer>().sharedMaterial = dark; }
            var solid = lane.gameObject.AddComponent<BoxCollider>(); solid.center = mid + Vector3.down * (High * 0.5f); solid.size = new Vector3(s.wide + 2f, High, whole);
            Material blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), green = l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Material[] rings = { l.Paint("FourYellow", new Color(1f, 0.82f, 0.18f), 0.4f), white, green };
            for (int i = s.ringRadius.Length - 1; i >= 0; i--) { GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cylinder); r.name = "Ring " + s.ringPoints[i]; Object.DestroyImmediate(r.GetComponent<Collider>()); r.transform.SetParent(lane, false); r.transform.localPosition = new Vector3(0f, 0.012f * (s.ringRadius.Length - i), s.rings); r.transform.localScale = new Vector3(s.ringRadius[i] * 2f, 0.01f, s.ringRadius[i] * 2f); r.GetComponent<MeshRenderer>().sharedMaterial = rings[i % rings.Length]; }
            Transform line = l.Block("Line", lane); line.localPosition = new Vector3(0f, 0.01f, 1.2f); line.localScale = new Vector3(s.wide, 0.03f, 0.2f); line.GetComponentInChildren<Renderer>().sharedMaterial = white;
            var discs = new Object[s.each * 2]; for (int i = 0; i < discs.Length; i++) { bool yours = i % 2 == 0; Transform d = l.Child("Disc " + (i + 1), lane, lane.TransformPoint(new Vector3((yours ? -1f : 1f) * (s.wide * 0.5f - 0.95f - i / 2 % 2 * 1.75f), 0f, -2f + i / 4 * 1.75f)), turn); GameObject g = l.Fit(Pack + "Prefabs/Stationery/Office_Button_01.prefab", d, new Vector3(s.disc * 2f, 0.45f, s.disc * 2f)); if (g == null) { l.Finish(); return; } g.transform.position += Vector3.up * 0.26f; foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = yours ? blue : red; discs[i] = d; }
            Transform arrow = l.Child("Arrow", lane, lane.TransformPoint(Vector3.up * 0.08f), turn); Transform shaft = l.Block("Shaft", arrow); shaft.localPosition = new Vector3(0f, 0f, 5f); shaft.localScale = new Vector3(0.3f, 0.05f, 7f); shaft.GetComponentInChildren<Renderer>().sharedMaterial = gold;
            Transform fill = l.Gauge(lane, lane.TransformPoint(new Vector3(s.wide * 0.5f + 2.2f, 0f, 7f)), turn, Tall, Mathf.InverseLerp(s.slowest, s.fastest, ShuffleRun.SpeedFor(s, s.rings + s.ringRadius[2])), out GameObject post);
            Transform right = l.Block("The middle of the rings", post.transform); right.localPosition = new Vector3(0f, Tall * Mathf.InverseLerp(s.slowest, s.fastest, ShuffleRun.SpeedFor(s, s.rings)), -0.1f); right.localScale = new Vector3(2f, 0.14f, 0.3f); right.GetComponentInChildren<Renderer>().sharedMaterial = white;

            Vector3 eye = lane.TransformPoint(new Vector3(0f, 12.5f, -14f)), look = lane.TransformPoint(new Vector3(0f, 0f, s.rings * 0.55f)); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(whole + 4f, 6f, s.wide + 6f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<ShuffleGame>(), ("session", session), ("view", view), ("lane", lane), ("discs", discs), ("arrow", arrow), ("gauge", fill), ("gaugeTall", Tall));

            string[] names = { "good hands", "fair hands", "anyhow", "always full strength" }; float[] aim = { 1.2f, 2.5f, 14f, 1f }, hold = { 0.04f, 0.09f, 1f, 0f }; var won = new int[4]; for (int k = 0; k < 4; k++) { float you = 0f, it = 0f; for (int seed = 0; seed < 300; seed++) { ShuffleRun r = Play(s, seed, k, aim[k], hold[k], 1f / 60f); you += r.Points(0) / 300f; it += r.Points(1) / 300f; if (r.Points(0) > r.Points(1) && r.Points(0) >= s.starPoints) won[k]++; } l.Say($"{names[k]}: the star {won[k]} of 300, {you:F1} to {it:F1} on average"); }
            l.Check(won[0] >= 160 && won[1] >= 90, "good hands win the star more often than not, fair ones now and then"); l.Check(won[2] <= 45 && won[3] <= 45, "others seldom do");
            bool fine = true; for (int seed = 0; seed < 30; seed++) { ShuffleRun r = Play(s, seed, 1, 2.5f, 0.09f, 1f / 120f); fine &= r.Over && r.Thrown == discs.Length; for (int i = 0; i < discs.Length; i++) for (int j = i + 1; j < discs.Length; j++) if (r.On[i] && r.On[j]) fine &= (r.At[i] - r.At[j]).magnitude > s.disc * 2f - 0.05f; } l.Check(fine, "every game ends, and no disc lies in another");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, lane.TransformPoint(new Vector3(0f, 1f, s.rings)), ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var home = new Vector3[discs.Length]; for (int i = 0; i < home.Length; i++) home[i] = ((Transform)discs[i]).localPosition; ((Transform)discs[4]).localPosition = Vector3.zero; l.Picture("shuffle_start", eye, look, s.fieldOfView);
            ShuffleRun show = Play(s, 3, 0, 1.2f, 0.04f, 1f / 60f); for (int i = 0; i < home.Length; i++) { ((Transform)discs[i]).localPosition = new Vector3(show.At[i].x, 0f, show.At[i].y); ((Transform)discs[i]).gameObject.SetActive(show.On[i]); } arrow.gameObject.SetActive(false); post.SetActive(false); l.Picture("shuffle_end", eye, look, s.fieldOfView); for (int i = 0; i < home.Length; i++) { ((Transform)discs[i]).gameObject.SetActive(true); ((Transform)discs[i]).localPosition = home[i]; } l.Picture("shuffle_hall", o + new Vector3(-34f, 20f, -16f), o, 60f);
            l.Finish();
        }

        private static ShuffleRun Play(ShuffleSettings s, int seed, int kind, float offAim, float offTime, float dt)
        {
            var run = new ShuffleRun(s, seed); var dice = new System.Random(seed + 999); float R(float a) => (float)(dice.NextDouble() * 2.0 - 1.0) * a; int planned = -1; float aim = 0f, want = 0f, held = 0f;
            for (float t = 0f; !run.Over && t < 300f; t += dt)
            {
                if (!run.Yours) { run.Tick(dt, 0f, false); continue; }
                if (planned != run.Thrown) { planned = run.Thrown; held = 0f; aim = R(offAim); want = (kind == 3 ? 1f : kind == 2 ? 0.5f + R(0.5f) : Mathf.InverseLerp(s.slowest, s.fastest, ShuffleRun.SpeedFor(s, s.rings))) * s.fills + R(offTime); if (kind == 2) want = Mathf.Clamp(want, 0.05f, s.fills); }
                float off = aim - run.Aim; if (Mathf.Abs(off) > s.turns * dt && held <= 0f) { run.Tick(dt, Mathf.Sign(off), false); continue; } bool press = held < want; if (press) held += dt; run.Tick(dt, 0f, press);
            }
            return run;
        }
    }
}
#endif
