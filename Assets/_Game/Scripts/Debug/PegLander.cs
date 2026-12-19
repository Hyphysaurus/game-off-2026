#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands marble solitaire in the garden (D-0473). Re-run safe: replaces its own root.</summary>
    public static class PegLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.7f, High = 1.1f, Across = 16.4f;

        [MenuItem("Shift Jam/Mini Games/Land Marble Solitaire (D-0473)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Peg");
            if (!l.Open("Marble Solitaire (D-0473)")) return;
            var s = l.Settings<PegSettings>(PegSettings.ResourceName);
            l.Cue(s, "lift", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "jump", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Marble solitaire", "Garden");
            var wish = new Vector3(500f, 0f, 175f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f);
            l.Root.position = l.Free(wish, new Vector2(Across * 0.5f + 1.5f, Across * 0.5f + 1.5f), 20f, 140f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform board = l.Child("Board", l.Root, o + Vector3.up * (High * 0.5f - 0.1f), Quaternion.identity); l.Fit(Wood + "Wooden_Cylinder_01.prefab", board, new Vector3(Across, High + 0.2f, Across)); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(Across * 0.86f, High + 0.2f, Across * 0.86f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(PegRun.Side - 1) * 0.5f * Step, High, -(PegRun.Side - 1) * 0.5f * Step), Quaternion.identity); Material dark = l.Paint("PegHole", new Color(0.3f, 0.19f, 0.12f), 0.2f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            Material[] colours = { l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("FourYellow", new Color(1f, 0.82f, 0.18f), 0.4f), l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f) };
            GameObject Shape(PrimitiveType kind, string name, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(corner, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            var marbles = new Object[32]; int n = 0; for (int i = 0; i < PegRun.Cells; i++) { if (!PegRun.Hole(i)) continue; var at = new Vector3(i % PegRun.Side * Step, 0f, i / PegRun.Side * Step); Shape(PrimitiveType.Cylinder, "Hole", at + Vector3.up * 0.01f, new Vector3(Step * 0.6f, 0.015f, Step * 0.6f), dark); if (i != PegRun.Middle) marbles[n] = Shape(PrimitiveType.Sphere, "Marble " + (n + 1), at + Vector3.up * 0.48f, Vector3.one * (Step * 0.7f), colours[(i % PegRun.Side + i / PegRun.Side) % 4]).transform; if (i != PegRun.Middle) n++; }
            GameObject cursor = Shape(PrimitiveType.Cylinder, "Cursor", new Vector3((PegRun.Middle - 2) % PegRun.Side * Step, 0.03f, 3f * Step), new Vector3(Step * 0.98f, 0.02f, Step * 0.98f), gold);

            Vector3 eye = o + new Vector3(0f, 21f, -13f), look = o + new Vector3(0f, High, -0.5f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(Across + 5f, 6f, Across + 5f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<PegGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("marbles", marbles), ("cursor", cursor.transform));

            var first = new PegRun(); bool rules = first.All().Count == 4 && first.Left == 32; int from = PegRun.Middle - 2; rules &= first.Go(from, 1) && first.Left == 31 && !first.Full(from) && !first.Full(from + 1) && first.Full(PegRun.Middle) && first.Back(out _) && first.Left == 32 && first.All().Count == 4 && !first.Can(13, 1);
            l.Check(rules, "four first jumps, a jump takes one marble, taking back restores it");
            // anyhow; with some care (keeps the marbles together); with care and time to take back
            int anyhow = 0, careful = 0, patient = 0; float sumA = 0f, sumC = 0f; for (int seed = 0; seed < 400; seed++) { int a = Play(seed, false), c = Play(seed, true); sumA += a / 400f; sumC += c / 400f; if (a <= s.starLeft) anyhow++; if (c <= s.starLeft) careful++; } for (int g = 0; g < 40; g++) for (int t = 0; t < 30; t++) if (Play(1000 + g * 30 + t, true) <= s.starLeft) { patient++; break; }
            l.Say($"anyhow: {sumA:F1} left on average, the star {anyhow} of 400; with care {sumC:F1}, {careful} of 400; with care and up to thirty tries {patient} of 40"); l.Check(anyhow <= 40 && patient >= 30, "patience wins the star, luck seldom");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); l.Picture("peg_view", eye, look, s.fieldOfView); l.Picture("peg_garden", o + new Vector3(-24f, 18f, -28f), o, 60f); cursor.SetActive(false);
            l.Finish();
        }

        private static int Play(int seed, bool care)
        {
            var run = new PegRun(); var dice = new System.Random(seed);
            while (true)
            {
                var all = run.All(); if (all.Count == 0) return run.Left; if (!care) { var (f, w) = all[dice.Next(all.Count)]; run.Go(f, w); continue; }
                float best = float.MaxValue; (int from, int way) pick = all[0]; foreach (var j in all)
                {
                    run.Go(j.from, j.way); float far = 0f; for (int i = 0; i < PegRun.Cells; i++) if (run.Full(i)) { int x = i % PegRun.Side - 3, y = i / PegRun.Side - 3; far += x * x + y * y; bool alone = true; foreach (int k in PegRun.Ways) alone &= !run.Full(i + k); if (alone) far += 4f; }
                    run.Back(out _); far += (float)dice.NextDouble() * 6f; if (far < best) { best = far; pick = j; }
                }
                run.Go(pick.from, pick.way);
            }
        }
    }
}
#endif
