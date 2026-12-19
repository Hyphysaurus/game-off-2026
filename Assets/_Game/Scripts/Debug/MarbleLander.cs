#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the marble ring (D-0449). Re-run safe: replaces its own root.</summary>
    public static class MarbleLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";

        [MenuItem("Shift Jam/Mini Games/Land Marble Ring (D-0449)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Marble");
            if (!l.Open("Marble Ring (D-0449)")) return;
            var s = l.Settings<MarbleSettings>(MarbleSettings.ResourceName);
            l.Cue(s, "shoot", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "click", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "outside", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v2.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Marble ring", "Downstairs");
            float half = s.ring + 2.5f;
            var wish = new Vector3(360f, 0f, -210f); wish.y = l.TopOf(new Vector3(wish.x, -130f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(half, half + 1f), 30f, 220f); Vector3 o = l.Root.position;
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * 0.05f, Quaternion.identity);

            // the ring: short chalk strokes round it
            Material chalk = l.Paint("MarbleChalk", new Color(0.96f, 0.95f, 0.88f), 0.05f); const int Strokes = 48;
            for (int i = 0; i < Strokes; i++) { float a = i * 360f / Strokes; Transform t = l.Block("Chalk", middle); t.localRotation = Quaternion.Euler(0f, a, 0f); t.localPosition = t.localRotation * Vector3.forward * s.ring; t.localScale = new Vector3(s.ring * 6.283f / Strokes * 0.8f, 0.06f, 0.35f); t.GetComponentInChildren<Renderer>().sharedMaterial = chalk; }
            Color[] colours = { new Color(0.97f, 0.97f, 0.95f), new Color(0.93f, 0.26f, 0.24f), new Color(0.2f, 0.55f, 0.95f), new Color(1f, 0.78f, 0.15f), new Color(0.25f, 0.75f, 0.4f), new Color(0.65f, 0.35f, 0.85f) };
            var run = new MarbleRun(s, 0); var marbles = new Object[s.marbles + 1];
            for (int i = 0; i < marbles.Length; i++)
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.name = i == 0 ? "Shooter" : "Marble " + i; Object.DestroyImmediate(ball.GetComponent<Collider>()); ball.transform.SetParent(middle, false); marbles[i] = ball.transform;
                float r = i == 0 ? s.shooter : s.small; ball.transform.localScale = Vector3.one * (r * 2f); ball.transform.localPosition = new Vector3(run.At[i].x, r, run.At[i].y);
                int c = i == 0 ? 0 : 1 + (i - 1) % (colours.Length - 1); ball.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("Marble" + c, colours[c], 0.92f);
            }
            Transform arrow = l.Child("Arrow", l.Root, o, Quaternion.identity); Material gold = l.Glow(Art + "AimLight.mat");
            Transform shaft = l.Block("Shaft", arrow); shaft.localPosition = new Vector3(0f, 0f, 4.2f); shaft.localScale = new Vector3(0.45f, 0.08f, 5.6f); shaft.GetComponentInChildren<Renderer>().sharedMaterial = gold;

            Vector3 aim = o + new Vector3(0f, 0f, -1f);
            Transform view = l.Child("View", l.Root, o + new Vector3(0f, 29f, -23f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(half * 2f, 8f, half * 2f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<MarbleGame>(), ("session", session), ("view", view), ("middle", middle), ("marbles", marbles), ("arrow", arrow));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.up * 5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            var clock = System.Diagnostics.Stopwatch.StartNew(); var one = new System.Random(5); var fresh = new MarbleRun(s, 0); for (int i = 0; i < 100; i++) { fresh.Idea(one, out float w, out float a, out float p); fresh.Would(w, a, p); }
            l.Say($"a shot tried in the head takes {clock.Elapsed.TotalMilliseconds / 100.0:F2} ms here");
            // the player's stand-ins: one who aims well, one fairly, one at random
            string[] names = { "a good eye", "a fair one", "anyhow" }; var wins = new int[3]; int longest = 0;
            for (int kind = 0; kind < 3; kind++)
            {
                for (int seed = 0; seed < 60; seed++) if (Match(s, seed, kind, ref longest)) wins[kind]++;
                l.Say($"{names[kind]} wins {wins[kind]} of 60");
            }
            l.Say("the longest match: " + longest + " shots");
            l.Check(wins[0] >= 35, "aiming well beats the computer more often than not"); l.Check(wins[1] >= 8 && wins[1] < wins[0], "fair aim now and then"); l.Check(wins[2] <= 6, "anyhow hardly ever"); l.Check(longest < 120, "every match ends");

            arrow.SetPositionAndRotation(middle.TransformPoint(new Vector3(run.At[0].x, 0.12f, run.At[0].y)), Quaternion.identity);
            l.Picture("marble_view", view.position, aim, s.fieldOfView); arrow.gameObject.SetActive(false);
            l.Picture("marble_near", o + new Vector3(8f, 5f, -17f), o, 50f); l.Picture("marble_room", o + new Vector3(45f, 38f, -50f), o, 60f);
            l.Finish();
        }

        private static bool Match(MarbleSettings s, int seed, int kind, ref int longest)
        {
            var run = new MarbleRun(s, seed % 2); var dice = new System.Random(seed * 7 + kind); int shots = 0; float R(float by) => ((float)dice.NextDouble() * 2f - 1f) * by;
            while (!run.Over && shots++ < 200)
            {
                int tries = run.Turn == 1 ? s.tries : kind == 0 ? 26 : kind == 1 ? 8 : 1; float off = run.Turn == 1 ? s.shaky : kind == 0 ? 1.5f : kind == 1 ? 3f : 25f;
                int best = -1; Vector3 shot = Vector3.zero;
                for (int i = 0; i < tries; i++) { run.Idea(dice, out float w, out float a, out float p); int outs = tries == 1 ? 0 : run.Would(w, a, p); if (outs > best) { best = outs; shot = new Vector3(w, a, p); } }
                run.Shoot(shot.x, shot.y + R(off), shot.z); while (!run.Tick(0.05f)) { }
            }
            longest = Mathf.Max(longest, shots); return run.Score[0] > run.Score[1];
        }
    }
}
#endif
