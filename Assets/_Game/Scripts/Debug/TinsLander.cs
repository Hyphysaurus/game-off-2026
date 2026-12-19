#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the can throw in the garden (D-0464). Re-run safe: replaces its own root.</summary>
    public static class TinsLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Away = 18f, Top = 3.2f, Tall = 6f;

        [MenuItem("Shift Jam/Mini Games/Land Can Throw (D-0464)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tins");
            if (!l.Open("Can Throw (D-0464)")) return;
            var s = l.Settings<TinsSettings>(TinsSettings.ResourceName);
            l.Cue(s, "thrown", Sfx + "Toys/Toy_Gun_v1.wav"); l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "missed", Sfx + "Toys/SoftToy_Rustle_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Can throw", "Garden");
            var wish = new Vector3(475f, 0f, 190f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f);
            l.Root.position = l.Free(wish, new Vector2(6f, Away * 0.5f + 3f), 14f, 120f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position, at = o + new Vector3(0f, Top, Away * 0.5f);

            Transform stack = l.Child("Stack", l.Root, at, Quaternion.identity);
            Transform top = l.Block("Table top", l.Root); top.position = at + Vector3.down * 0.2f; top.localScale = new Vector3(9f, 0.4f, 3.4f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { Transform leg = l.Block("Leg", l.Root); leg.position = at + new Vector3(x * 4f, -Top * 0.5f - 0.3f, z * 1.2f); leg.localScale = new Vector3(0.5f, Top, 0.5f); }
            var solid = stack.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.down * (Top * 0.5f); solid.size = new Vector3(9f, Top, 3.4f);
            Vector2[] spots = TinsRun.Spots(s); var cans = new Object[spots.Length];
            for (int i = 0; i < spots.Length; i++) { Transform c = l.Child("Can " + (i + 1), l.Root, stack.TransformPoint(spots[i]), Quaternion.identity); l.Fit(Pack + (i % 2 == 0 ? "Other/Can_01.prefab" : "Other/Can_02.prefab"), c, new Vector3(s.can.x, s.can.y, s.can.x)); c.Rotate(0f, 180f, 0f); cans[i] = c; }
            var balls = new Object[s.balls]; for (int i = 0; i < s.balls; i++) { Transform b = l.Child("Ball " + (i + 1), l.Root, o + new Vector3(4.2f, s.ball, -Away * 0.5f + 3f + i * 1.5f), Quaternion.identity); l.Fit(Pack + "Toys/Ball_01.prefab", b, Vector3.one * (s.ball * 2f)); balls[i] = b; }
            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Transform line = l.Block("Line", l.Root); line.position = o + new Vector3(0f, 0.06f, -Away * 0.5f); line.localScale = new Vector3(8f, 0.08f, 0.7f); line.GetComponentInChildren<Renderer>().sharedMaterial = gold;
            var mark = GameObject.CreatePrimitive(PrimitiveType.Sphere); mark.name = "Aim"; Object.DestroyImmediate(mark.GetComponent<Collider>()); mark.transform.SetParent(l.Root, false); mark.transform.localScale = new Vector3(0.65f, 0.65f, 0.1f); mark.transform.position = at + new Vector3(-0.7f, 1.2f, -1f); mark.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("CanAim", new Color(0.25f, 1f, 0.35f), 0.2f);
            Transform fill = l.Gauge(l.Root, at + new Vector3(6f, 0f, 0f), Quaternion.identity, Tall, s.right + 0.12f, out GameObject post);
            Transform right = l.Block("The line to let go at", post.transform); right.localPosition = new Vector3(0f, Tall * s.right, -0.1f); right.localScale = new Vector3(2f, 0.16f, 0.3f); right.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f);

            Vector3 look = at + new Vector3(0.8f, 3.6f, 0f), eye = at + new Vector3(0.8f, 4.6f, -17f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * (Away * 0.5f), Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(9f, 6f, 6f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<TinsGame>(), ("session", session), ("view", view), ("stack", stack), ("cans", cans), ("balls", balls), ("mark", mark.transform), ("gauge", fill), ("gaugeTall", Tall));

            string[] names = { "aims low between two cans, good strength", "the same, strength off", "aims at the top", "lets go at once", "throws anywhere" }; var won = new int[names.Length];
            for (int kind = 0; kind < names.Length; kind++) { float left = 0f; for (int seed = 0; seed < 200; seed++) { TinsRun r = Play(s, seed, kind); left += r.Standing / 200f; if (r.Won) won[kind]++; } l.Say($"{names[kind]}: all down {won[kind]} of 200, {left:F1} cans left on average"); }
            l.Check(won[0] >= 140, "good throws win the star"); l.Check(won[1] < won[0] && won[2] + won[3] <= 10 && won[4] <= 20, "others seldom do");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, at + new Vector3(0f, 3f, -2f), ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            l.Picture("tins_view", eye, look, s.fieldOfView); l.Picture("tins_garden", o + new Vector3(-24f, 14f, -26f), o + Vector3.up * 2f, 60f); mark.SetActive(false); post.SetActive(false);
            l.Finish();
        }

        private static TinsRun Play(TinsSettings s, int seed, int kind)
        {
            var run = new TinsRun(s, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; float R(float a, float b) => a + (float)dice.NextDouble() * (b - a); Vector2[] spots = TinsRun.Spots(s); Vector2 to = Vector2.zero; float want = 0f, held = 0f, rest = 0f; bool fresh = true;
            for (float t = 0f; !run.Over && t < 100f; t += Dt)
            {
                if (run.Flying) { fresh = true; run.Tick(Dt, Vector2.zero, false); continue; }
                if (fresh)
                {
                    fresh = false; held = rest = 0f; var low = Enumerable.Range(0, s.lowest).Where(i => !run.Down[i]).ToList(); want = kind == 3 ? 0.1f : kind == 4 ? R(0.1f, 1f) : s.right + (kind == 1 ? R(-0.3f, 0.3f) : R(-0.08f, 0.08f));
                    if (kind == 2) to = spots[spots.Length - 1]; else if (kind == 4) to = new Vector2(R(-3f, 3f), R(0f, 9f));
                    else to = low.Count == 0 ? Vector2.zero : low.Count == 1 || low[1] != low[0] + 1 ? spots[low[0]] : (spots[low[0]] + spots[low[1]]) * 0.5f; to += new Vector2(R(-0.15f, 0.15f), R(-0.15f, 0.15f));
                }
                Vector2 off = to - run.Aim; bool there = off.magnitude < 0.08f; rest += Dt; bool press = there && rest > 0.2f && held < want * s.fills; if (press) held += Dt; run.Tick(Dt, there ? Vector2.zero : off.normalized, press);
            }
            return run;
        }
    }
}
#endif
