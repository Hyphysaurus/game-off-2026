#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the bowling lane in the playroom (D-0506). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class BowlLander
    {
        private const string Room = "Assets/_Imports/ithappy/Playroom/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Bowling (D-0506)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Bowl");
            if (!l.Open("Bowling (D-0506)")) return;
            var s = l.Settings<BowlSettings>(BowlSettings.ResourceName); l.Cue(s, "roll", Sfx + "Toys/Ball_Roll_v1.wav"); l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "good", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Bowling", "Playroom"); const float Wide = (BowlRun.Half + 1.1f) * 2f, Back = 3f, Deep = BowlRun.Long + Back; Vector3 middle = l.Free(new Vector3(560f, 0f, 20f), new Vector2(Wide * 0.5f + 1f, Deep * 0.5f + 1.2f), 20f, 260f); if (!l.Ok) { l.Finish(); return; } l.Root.position = middle - Vector3.forward * (Deep * 0.5f - Back); Vector3 o = l.Root.position;

            Material wood = l.Paint("BowlWood", new Color(0.93f, 0.74f, 0.47f), 0.75f), gutter = l.Paint("BowlGutter", new Color(0.25f, 0.27f, 0.32f), 0.4f), blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m, bool solid = false) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            const float Up = 0.3f; Transform lane = l.Child("Lane", l.Root, o + Vector3.up * Up, Quaternion.identity); float mid = Deep * 0.5f - Back; Part(PrimitiveType.Cube, "Boards", lane, new Vector3(0f, -Up * 0.5f, mid), new Vector3(BowlRun.Half * 2f, Up, Deep), wood, true);
            foreach (int side in new[] { -1, 1 }) { Part(PrimitiveType.Cube, "Gutter", lane, new Vector3(side * (BowlRun.Half + 0.45f), -0.22f, mid), new Vector3(0.9f, 0.12f, Deep), gutter); Part(PrimitiveType.Cube, "Edge", lane, new Vector3(side * (BowlRun.Half + 1f), -0.05f, mid), new Vector3(0.22f, 0.5f, Deep), blue, true); }
            Part(PrimitiveType.Cube, "Line", lane, new Vector3(0f, 0.005f, 0.55f), new Vector3(BowlRun.Half * 2f, 0.02f, 0.12f), red); for (int i = -2; i <= 2; i++) Part(PrimitiveType.Cube, "Mark", lane, new Vector3(i * 0.7f, 0.005f, 6f - Mathf.Abs(i) * 0.7f), new Vector3(0.12f, 0.02f, 0.5f), red);
            Part(PrimitiveType.Cube, "Back wall", lane, new Vector3(0f, 1.5f, BowlRun.Long + 0.15f), new Vector3(Wide, 3.6f, 0.3f), blue, true); Part(PrimitiveType.Cube, "Dark", lane, new Vector3(0f, 1.3f, BowlRun.Long - 0.02f), new Vector3(BowlRun.Half * 2f, 2.6f, 0.05f), black);
            var pins = new Object[BowlRun.Pins]; var start = new BowlRun(s); for (int i = 0; i < pins.Length; i++) { Transform p = l.Child("Pin " + (i + 1), lane, lane.position, Quaternion.identity); GameObject g = l.Place(Room + "Wooden_Toys/Wooden_Skittle_01.prefab", p); if (g == null) { l.Finish(); return; } Bare(g); Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(1.45f / b.size.y, BowlRun.Pin * 2.3f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += p.position - new Vector3(b.center.x, b.min.y, b.center.z); if (i == 0) l.Say($"a pin is {b.size:F2}"); pins[i] = p; BowlGame.Pose(p, start, i); }
            Transform ball = l.Child("Ball", lane, lane.TransformPoint(Vector3.up * BowlRun.Ball), Quaternion.identity); { GameObject g = l.Place(Room + "Toys/Ball_01.prefab", ball); if (g == null) { l.Finish(); return; } Bare(g); Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= BowlRun.Ball * 2f / Mathf.Max(b.size.x, b.size.y, b.size.z); b = MiniGameLanding.Box(g.transform); g.transform.position += ball.position - b.center; }
            Transform arrow = l.Child("Arrow", lane, lane.TransformPoint(Vector3.up * 0.06f), Quaternion.identity); Part(PrimitiveType.Cube, "Shaft", arrow, new Vector3(0f, 0f, 3f), new Vector3(0.14f, 0.04f, 4.4f), gold); foreach (int side in new[] { -1, 1 }) { GameObject h = Part(PrimitiveType.Cube, "Head", arrow, new Vector3(side * 0.25f, 0f, 5f), new Vector3(0.14f, 0.04f, 0.85f), gold); h.transform.localRotation = Quaternion.Euler(0f, side * -40f, 0f); }

            Vector3 eye = lane.TransformPoint(new Vector3(0f, 5.2f, -6.5f)), look = lane.TransformPoint(new Vector3(0f, 0f, 11f)); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 2.5f, -0.5f); area.size = new Vector3(Wide + 3f, 5f, 8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<BowlGame>(), ("session", session), ("view", view), ("lane", lane), ("ball", ball), ("arrow", arrow), ("pins", pins));

            if (s.frames == 5) l.Check(BowlRun.Count(s, 10, 10, 10, 10, 10, 10, 10) == 150 && BowlRun.Count(s, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5) == 75 && BowlRun.Count(s, 3, 4, 10, 2, 5, 0, 10, 1, 8) == 7 + 17 + 7 + 11 + 9 && BowlRun.Count(s, 9, 0, 9, 0, 9, 0, 9, 0, 9, 0) == 45, "the points: all strikes 150, all fives 75, two games in between");
            var by = new System.Text.StringBuilder(); int best = 0; for (int i = 0; i <= 24; i++) { float x = i * 0.05f; var one = new BowlRun(s); while (one.Line < x - 0.001f) one.Tick(Mathf.Min(1f / 60f, (x - one.Line) / s.stepAside), 1f, false); while (Mathf.Abs(one.Aim) > 0.06f) one.Tick(1f / 600f, 0f, false); one.Tick(0f, 0f, true); int stood = BowlRun.Pins; while (one.Rolls) { stood = one.Standing; one.Tick(1f / 60f, 0f, false); } by.Append(BowlRun.Pins - stood).Append(' '); if (stood == 0) best++; } l.Say("pins, straight down the lane from the middle outwards by 0.05: " + by); l.Check(best >= 3, "there are lines that strike");
            string[] names = { "aims at the pocket, a steady hand", "aims at the pocket, 0.05 s off", "aims at the pocket, 0.12 s off", "aims at the middle, 0.12 s off", "bowls at any moment" }; for (int k = 0; k < names.Length; k++) { int star = 0; float n = 0f; int strikes = 0, gutters = 0; for (int seed = 0; seed < 200; seed++) { BowlRun r = Play(s, seed, k, ref strikes, ref gutters); n += r.Points / 200f; if (r.Points >= s.starPoints) star++; } l.Say($"{names[k]}: {n:F0} points, the star {star} of 200, {strikes / 200f:F1} strikes and {gutters / 200f:F1} gutters a game"); if (k == 1) l.Check(star >= 80, "a good player wins the star"); if (k == 4) l.Check(star <= 25, "chance seldom does"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, lane.TransformPoint(new Vector3(0f, 1f, BowlRun.Head)), ~0, QueryTriggerInteraction.Ignore), "the view is clear"); l.Picture("bowl_view", eye, look, s.fieldOfView);
            var show = new BowlRun(s); BowlRun.Event e = BowlRun.Event.None; float time = 0f; while (Mathf.Abs(show.Aim - 1f) > 0.2f) show.Tick(1f / 60f, 0f, false); show.Tick(0f, 0f, true); while ((e & BowlRun.Event.Hit) == 0 && time < 4f) { e = show.Tick(1f / 60f, 0f, false); time += 1f / 60f; } for (int i = 0; i < 22; i++) show.Tick(1f / 60f, 0f, false); for (int i = 0; i < pins.Length; i++) BowlGame.Pose((Transform)pins[i], show, i); ball.localPosition = new Vector3(show.BallAt.x, BowlRun.Ball, Mathf.Min(show.BallAt.y, BowlRun.Long - 0.5f)); arrow.gameObject.SetActive(false); l.Picture("bowl_hit", lane.TransformPoint(new Vector3(0f, 4f, 11f)), lane.TransformPoint(new Vector3(0f, 0.3f, 19f)), 50f);
            for (int i = 0; i < pins.Length; i++) BowlGame.Pose((Transform)pins[i], start, i); ball.localPosition = Vector3.up * BowlRun.Ball; l.Picture("bowl_room", o + new Vector3(-19f, 14f, -14f), o + new Vector3(0f, 0f, 8f), 60f); l.Finish();
        }
        private static void Bare(GameObject g) { foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c); }

        private static BowlRun Play(BowlSettings s, int seed, int kind, ref int strikes, ref int gutters)
        {
            var run = new BowlRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; float Off(float sd) => sd * Mathf.Sqrt(-2f * Mathf.Log(1f - (float)dice.NextDouble())) * Mathf.Cos(6.2831853f * (float)dice.NextDouble()); float sd = new[] { 0f, 0.05f, 0.12f, 0.12f, 0f }[kind], wait = 0.5f + (float)dice.NextDouble() * 2f, late = Off(sd), was = 0f;
            for (float time = 0f; !run.Over && time < 600f; time += Dt)
            {
                bool bowl = false; if (!run.Rolls)
                {
                    wait -= Dt; float goal = 0f; if (run.Standing == BowlRun.Pins) goal = kind < 3 ? 0.3f : 0f; else { float x = 0f; int n = 0; for (int i = 0; i < BowlRun.Pins; i++) if (!run.Gone[i] && run.Down[i] < 0f) { x += run.At[i].x; n++; } goal = x / Mathf.Max(1, n); }
                    float want = Mathf.Atan2(goal - run.Line, BowlRun.Head) * Mathf.Rad2Deg; if (kind == 4) bowl = wait <= 0f; else { float turns = (run.Aim - was) / Dt; bowl = wait <= 0f && Mathf.Abs(turns) > 1f && Mathf.Abs(run.Aim - want) < 0.25f && !Pending(ref _due, late, Dt); if (_due > 0f) { _due -= Dt; bowl = _due <= 0f; } }
                    was = run.Aim;
                }
                BowlRun.Event e = run.Tick(Dt, 0f, bowl); if ((e & BowlRun.Event.Strike) != 0) strikes++; if ((e & BowlRun.Event.Ready) != 0) { wait = 0.4f + (float)dice.NextDouble() * 2f; late = Off(sd); _due = 0f; } if (e == BowlRun.Event.None && run.Gutter && run.BallAt.y > BowlRun.Long && !_counted) { gutters++; _counted = true; } if (!run.Rolls) _counted = false;
            }
            return run;
        }
        private static float _due;
        private static bool _counted;
        /// <summary>A hand that is late bowls so much later than it meant to.</summary>
        private static bool Pending(ref float due, float late, float dt) { late = Mathf.Abs(late); if (due > 0f) return true; if (late < dt) return false; due = late; return true; }
    }
}
#endif
