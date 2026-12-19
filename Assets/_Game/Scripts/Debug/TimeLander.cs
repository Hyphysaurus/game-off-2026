#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands set the clock in the bedroom (D-0486). Re-run safe: replaces its own root.</summary>
    public static class TimeLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Wide = 7f;

        [MenuItem("Shift Jam/Mini Games/Land Set the Clock (D-0486)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Time");
            if (!l.Open("Set the Clock (D-0486)")) return;
            var s = l.Settings<TimeSettings>(TimeSettings.ResourceName);
            l.Cue(s, "tick", Sfx + "Props/Safe_Dial_v1.wav"); l.Cue(s, "right", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Set the clock", "Bedroom");
            l.Root.position = l.Free(new Vector3(10f, 0f, -125f), new Vector2(4f, 4.2f), 9f, 45f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            l.Root.rotation = Quaternion.Euler(0f, 270f, 0f); Transform lean = l.Child("Lean", l.Root, o + Vector3.up * (Wide * 0.5f + 0.25f), l.Root.rotation * Quaternion.Euler(-8f, 0f, 0f)); GameObject clock = l.Place(Pack + "Prefabs/Decor/Clock_01.prefab", lean); if (clock == null) { l.Finish(); return; }
            foreach (Component c in clock.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c); clock.transform.localPosition = Vector3.zero; clock.transform.localRotation = Quaternion.identity; clock.transform.localScale *= Wide / 28.24f;
            Transform big = clock.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Clock_01_HandBig"), small = clock.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Clock_01_HandSmall"); if (!l.Check(big != null && small != null, "the clock has two hands")) { l.Finish(); return; }
            // the pack's hands are nearly the same length
            small.localScale = new Vector3(small.localScale.x * 1.5f, small.localScale.y * 0.68f, small.localScale.z);
            Transform foot = l.Block("Foot", l.Root); foot.localPosition = new Vector3(0f, 0.35f, 0.1f); foot.localScale = new Vector3(4.6f, 0.7f, 2.2f); var solid = l.Child("Solid", l.Root, o, l.Root.rotation).gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, 3.6f, 0f); solid.size = new Vector3(Wide * 0.9f, 7.2f, 1.6f);
            Vector3 eye = l.Root.TransformPoint(new Vector3(0f, 4.6f, 12.5f)), look = l.Root.TransformPoint(new Vector3(0f, 3.5f, 0f)); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, l.Root.rotation); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 3.5f, 1f); area.size = new Vector3(8f, 7f, 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(spot.gameObject.AddComponent<TimeGame>(), ("session", session), ("view", view), ("big", big), ("small", small));

            l.Check(TimeRun.Say(s, 41) == "Twenty-five past three" && TimeRun.Say(s, 45) == "Quarter to four" && TimeRun.Say(s, 0) == "twelve o'clock" && TimeRun.Say(s, 143) == "Five to twelve", "the words: " + string.Join(", ", new[] { 0, 41, 42, 45, 143 }.Select(t => TimeRun.Say(s, t))));
            string[] names = { "reads clocks well", "has to think", "only five minutes at a time", "sets anything" }; float[] think = { 1.6f, 5f, 1.6f, 0.3f }; var won = new int[4]; for (int k = 0; k < 4; k++) { float left = 0f; for (int seed = 0; seed < 200; seed++) { TimeRun r = Play(s, seed, think[k], k == 2, k == 3); if (r.Won) { won[k]++; left += r.Left; } } l.Say($"{names[k]}: the star {won[k]} of 200" + (won[k] > 0 ? $", {left / won[k]:F0} s left" : "")); }
            l.Check(won[0] >= 190 && won[1] <= 170 && won[3] == 0, "knowing the clock wins the star"); Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + (eye - look).normalized * 2f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            big.localRotation = Quaternion.Euler(0f, 0f, 41 % 12 * 30f); small.localRotation = Quaternion.Euler(0f, 0f, 41 * 2.5f); l.Picture("time_view", eye, look, s.fieldOfView); l.Picture("time_hall", o + new Vector3(-20f, 9f, 3f), o + Vector3.up * 3f, 60f); l.Finish();
        }

        private static TimeRun Play(TimeSettings s, int seed, float think, bool slow, bool anything)
        {
            var run = new TimeRun(s, seed, 122); var dice = new System.Random(seed + 9);
            while (!run.Over)
            {
                run.Tick(think * (0.7f + 0.6f * (float)dice.NextDouble())); int to = anything ? dice.Next(TimeRun.Round) : run.Wanted, d = ((to - run.Shown) % 144 + 144) % 144; if (d > 72) d -= 144; int hours = slow ? 0 : Mathf.RoundToInt(d / 12f), rest = d - hours * 12;
                // single presses: about seven a second at most; held down, the same
                run.Tick((Mathf.Abs(hours) + Mathf.Abs(rest)) * 0.16f + 0.3f); run.Turn(d); run.Set();
            }
            return run;
        }
    }
}
#endif
