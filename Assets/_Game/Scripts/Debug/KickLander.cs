#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the penalty shootout in the garden (D-0448). Re-run safe: replaces its own root.</summary>
    public static class KickLander
    {
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";

        [MenuItem("Shift Jam/Mini Games/Land Penalty Kicks (D-0448)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Kick");
            if (!l.Open("Penalty Kicks (D-0448)")) return;
            var s = l.Settings<KickSettings>(KickSettings.ResourceName);
            l.Cue(s, "kick", Sfx + "Toys/Chess_Fall_v1.wav"); l.Cue(s, "goalSound", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "miss", Sfx + "UI/Defeat.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Penalty kicks", "Garden");

            float w = s.goal.x * 0.5f, h = s.goal.y, half = s.distance * 0.5f + 5f;
            var wish = new Vector3(480f, 0f, 190f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f);
            l.Root.position = l.Free(wish, new Vector2(w + 3f, half), 30f, 220f);
            Vector3 o = l.Root.position; Transform goal = l.Child("Goal", l.Root, o + Vector3.forward * (s.distance * 0.5f), Quaternion.identity);
            Material white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), net = l.Paint("KickNet", new Color(0.8f, 0.84f, 0.88f), 0.1f);
            Transform Part(string name, Transform on, Vector3 at, Vector3 size, Material m, bool solid)
            {
                Transform t = l.Block(name, on); t.localPosition = at; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = m; if (solid) t.gameObject.AddComponent<BoxCollider>(); return t;
            }
            Part("Post left", goal, new Vector3(-w - 0.4f, h * 0.5f, 0f), new Vector3(0.8f, h, 0.8f), white, true); Part("Post right", goal, new Vector3(w + 0.4f, h * 0.5f, 0f), new Vector3(0.8f, h, 0.8f), white, true); Part("Bar", goal, new Vector3(0f, h + 0.4f, 0f), new Vector3(s.goal.x + 1.6f, 0.8f, 0.8f), white, true);
            const float Deep = 5f; const int Across = 11, Up = 5;
            for (int i = 0; i <= Across; i++) { float x = Mathf.Lerp(-w, w, i / (float)Across); Part("Net", goal, new Vector3(x, h * 0.5f, Deep), new Vector3(0.1f, h, 0.1f), net, false); Part("Net", goal, new Vector3(x, h, Deep * 0.5f), new Vector3(0.1f, 0.1f, Deep), net, false); }
            for (int i = 0; i <= Up; i++) { float y = Mathf.Lerp(0.1f, h, i / (float)Up); Part("Net", goal, new Vector3(0f, y, Deep), new Vector3(s.goal.x, 0.1f, 0.1f), net, false); foreach (int side in new[] { -1, 1 }) Part("Net", goal, new Vector3(side * w, y, Deep * 0.5f), new Vector3(0.1f, 0.1f, Deep), net, false); }
            foreach (int side in new[] { -1, 1 }) Part("Net", goal, new Vector3(side * w, h * 0.5f, Deep * 0.5f), new Vector3(0.1f, h, 0.1f), net, false);
            Part("Line", goal, new Vector3(0f, 0.06f, 0f), new Vector3(s.goal.x, 0.08f, 0.6f), white, false);

            Transform ball = l.Child("Ball", l.Root, o + new Vector3(0f, s.ball, -s.distance * 0.5f), Quaternion.Euler(55f, 0f, 35f)); l.Fit(Toys + "Ball_01.prefab", ball, Vector3.one * (s.ball * 2f));
            Part("Spot", l.Root, new Vector3(0f, 0.06f, -s.distance * 0.5f), new Vector3(3.4f, 0.08f, 3.4f), white, false);
            Transform keeper = l.Child("Keeper", l.Root, goal.position + Vector3.back, Quaternion.Euler(0f, 180f, 0f)); GameObject bear = l.Place(Toys + "Toy_Bear_01.prefab", keeper); if (bear == null) { l.Finish(); return; }
            foreach (Component c in bear.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Bounds b = MiniGameLanding.Box(bear.transform); bear.transform.localScale *= 6.4f / b.size.y; b = MiniGameLanding.Box(bear.transform); bear.transform.position += keeper.position - new Vector3(b.center.x, b.min.y, b.center.z);
            l.Say($"the keeper is {b.size.x:F1} wide and {b.size.y:F1} tall; his reach {s.reach.x * 2f:F1} wide");
            Material gold = l.Glow(Art + "AimLight.mat"); Transform mark = l.Child("Mark", l.Root, goal.position + Vector3.up * 4f, Quaternion.identity);
            foreach ((Vector3 at, Vector3 size) in new[] { (new Vector3(0f, 1.5f, 0f), new Vector3(3.3f, 0.3f, 0.1f)), (new Vector3(0f, -1.5f, 0f), new Vector3(3.3f, 0.3f, 0.1f)), (new Vector3(1.5f, 0f, 0f), new Vector3(0.3f, 2.7f, 0.1f)), (new Vector3(-1.5f, 0f, 0f), new Vector3(0.3f, 2.7f, 0.1f)), (Vector3.zero, new Vector3(0.5f, 0.5f, 0.1f)) }) Part("Side", mark, at, size, gold, false);

            // the strength: a post beside the ball that fills, red where the ball goes over
            const float Tall = 5f; Vector3 beside = ball.position + new Vector3(4f, -s.ball, 0f); Transform gauge = l.Child("Gauge", l.Root, beside, Quaternion.identity);
            Part("Back", gauge, new Vector3(0f, Tall * 0.5f, 0.35f), new Vector3(1.3f, Tall + 0.4f, 0.2f), l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), false);
            Part("Too hard", gauge, new Vector3(0f, Tall * (s.tooHard + 1f) * 0.5f, 0.2f), new Vector3(1.3f, Tall * (1f - s.tooHard), 0.2f), l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), false);
            Transform strength = l.Child("Strength", gauge, beside, Quaternion.identity); Part("Fill", strength, new Vector3(0f, 0.5f, 0f), Vector3.one, gold, false); strength.localScale = new Vector3(0.8f, Tall, 0.25f);

            Vector3 eye = ball.position + new Vector3(0f, 7f, -13f), aim = goal.position + Vector3.up * 1.5f;
            Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(aim - eye));
            Transform spot = l.Child("Play", l.Root, ball.position + Vector3.down * s.ball, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(12f, 8f, 12f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<KickGame>(), ("session", session), ("view", view), ("goal", goal), ("ball", ball), ("keeper", keeper), ("mark", mark), ("strength", strength));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, goal.position + new Vector3(0f, 3f, -2f), ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            string[] names = { "a good shooter", "a fair one", "always the middle", "weak shots to the corner", "anyhow" }; var stars = new int[names.Length];
            for (int kind = 0; kind < names.Length; kind++)
            {
                float goals = 0f; for (int seed = 0; seed < 200; seed++) { int got = Play(s, seed, kind); goals += got / 200f; if (got >= s.starGoals) stars[kind]++; }
                l.Say($"{names[kind]}: {goals:F1} goals, the star {stars[kind]} of 200");
            }
            l.Check(stars[0] >= 150, "shooting well wins the star"); l.Check(stars[1] > 20 && stars[1] < stars[0], "fair shots sometimes"); l.Check(stars[2] + stars[3] + stars[4] < 12, "without aim or strength hardly ever");

            mark.position = goal.position + new Vector3(8f, 6f, -0.4f); keeper.position += Vector3.left * 4f; l.Picture("kick_view", view.position, aim, s.fieldOfView);
            mark.gameObject.SetActive(false); strength.gameObject.SetActive(false); keeper.position += Vector3.right * 4f;
            l.Picture("kick_near", o + new Vector3(16f, 7f, 4f), goal.position + Vector3.up * 3f, 55f); l.Picture("kick_garden", o + new Vector3(50f, 40f, -70f), o, 60f);
            l.Finish();
        }

        private static int Play(KickSettings s, int seed, int kind)
        {
            var run = new KickRun(s, seed); var dice = new System.Random(seed); float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            Vector2 to = Vector2.zero; float strong = 0f, wait = 0f; bool ready = false; float was = 0f; const float Dt = 1f / 60f;
            for (float t = 0f; t < 600f && run.Now != KickRun.Phase.Over; t += Dt)
            {
                if (run.Now != KickRun.Phase.Aim) { ready = false; run.Tick(Dt, Vector2.zero, false); continue; }
                if (!ready)
                {
                    ready = true; wait = R(0.4f, 1.6f); float side = dice.Next(2) == 0 ? -1f : 1f, off = kind == 0 ? 0.5f : 1.6f;
                    to = kind == 2 ? new Vector2(R(-1f, 1f), 3f) : kind == 4 ? new Vector2(R(-11f, 11f), R(1.3f, 9f)) : new Vector2(side * 8.6f + R(-off, off), 4f + R(-off, off));
                    strong = kind == 0 ? R(0.74f, 0.88f) : kind == 1 ? R(0.62f, 0.92f) : kind == 2 ? 0.8f : kind == 3 ? R(0.1f, 0.4f) : R(0f, 1f);
                }
                wait -= Dt; Vector2 left = to - run.Aim; bool there = left.magnitude < 0.3f;
                // the fair one starts when the keeper is on the other side, the good one when he is on his way there: he is far over
                // by the time the strength is right
                float over = run.Keeper * Mathf.Sign(to.x), going = (run.Keeper - was) * Mathf.Sign(to.x); was = run.Keeper;
                bool go = wait <= 0f && there && (run.Pulling || (kind == 0 ? Mathf.Abs(over) < 2f && going < 0f : kind > 1 || over < -0.5f)), hold = run.Pulling ? run.Strength < strong : go;
                run.Tick(Dt, there ? Vector2.zero : Vector2.ClampMagnitude(left, 1f), hold);
            }
            return run.Goals;
        }
    }
}
#endif
