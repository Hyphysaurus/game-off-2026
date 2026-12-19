#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the checkers board in the playroom (D-0501). Run GolfLander after it.
    /// Re-run safe: replaces its own root.</summary>
    public static class DraughtsLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.7f, High = 1.1f;

        [MenuItem("Shift Jam/Mini Games/Land Checkers (D-0501)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Draughts");
            if (!l.Open("Checkers (D-0501)")) return;
            var s = l.Settings<DraughtsSettings>(DraughtsSettings.ResourceName); l.Cue(s, "move", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "take", Sfx + "Toys/Chess_Drop_In_Box.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Checkers", "Playroom"); const int N = DraughtsRun.Side; float wide = N * Step; l.Root.position = l.Free(new Vector3(600f, 0f, -190f), Vector2.one * (wide * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform board = l.Child("Board", l.Root, o, Quaternion.identity); Material light = l.Paint("DraughtsLight", new Color(0.93f, 0.85f, 0.68f), 0.3f), dark = l.Paint("DraughtsDark", new Color(0.2f, 0.36f, 0.3f), 0.3f), redPaint = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), whitePaint = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), crown = l.Paint("WeighBrass", new Color(0.86f, 0.66f, 0.25f), 0.65f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(wide + 1.4f, High - 0.2f, wide + 1.4f); Part(PrimitiveType.Cube, "Light squares", board, Vector3.up * (High - 0.11f), new Vector3(wide, 0.2f, wide), light);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(N - 1) * 0.5f * Step, High, -(N - 1) * 0.5f * Step), Quaternion.identity); for (int i = 0; i < DraughtsRun.Cells; i++) if ((i % N + i / N) % 2 == 0) Part(PrimitiveType.Cube, "Dark square", corner, new Vector3(i % N * Step, 0f, i / N * Step), new Vector3(Step, 0.02f, Step), dark);
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 1.4f, High, wide + 1.4f);
            var red = new Object[12]; var white = new Object[12]; var run = new DraughtsRun(); for (int i = 0, r = 0, w = 0; i < DraughtsRun.Cells; i++) { int p = run.At(i); if (p == 0) continue; Transform t = l.Child(p > 0 ? "Red piece" : "White piece", corner, corner.TransformPoint(new Vector3(i % N * Step, 0f, i / N * Step)), Quaternion.identity); GameObject top = Part(PrimitiveType.Cylinder, "Crown", t, Vector3.up * 0.5f, new Vector3(Step * 0.45f, 0.1f, Step * 0.45f), crown); top.SetActive(false); Part(PrimitiveType.Cylinder, "Man", t, Vector3.up * 0.21f, new Vector3(Step * 0.8f, 0.2f, Step * 0.8f), p > 0 ? redPaint : whitePaint); if (p > 0) red[r++] = t; else white[w++] = t; }
            GameObject cursor = Part(PrimitiveType.Cube, "Cursor", corner, Vector3.up * 0.04f, new Vector3(Step * 0.97f, 0.05f, Step * 0.97f), gold); var marks = new Object[14]; for (int i = 0; i < marks.Length; i++) marks[i] = Part(PrimitiveType.Cylinder, "May go here", corner, Vector3.up * 0.08f, new Vector3(Step * 0.28f, 0.03f, Step * 0.28f), gold).transform;

            Vector3 eye = o + new Vector3(0f, 18f, -13f), look = o + new Vector3(0f, High, -0.4f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(wide + 5f, 5f, wide + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<DraughtsGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("red", red), ("white", white), ("cursor", cursor.transform), ("marks", marks));

            long[] known = { 7, 49, 302, 1469, 7361, 36768, 179740 }; bool rules = true; for (int i = 0; i < known.Length; i++) { long n = new DraughtsRun().Games(i + 1); if (n != known[i]) { rules = false; l.Say($"{i + 1} moves: {n} games, not {known[i]}"); } } l.Check(rules, "the rules: as many games of 1 to 7 moves as English draughts has (7, 49, 302, 1469, 7361, 36768, 179740)");
            int[] looks = { 0, 1, 3, 5 }; var won = new int[4]; var drawn = new int[4]; for (int k = 0; k < 4; k++) for (int seed = 0; seed < 40; seed++) { int who = Play(s, looks[k], seed); if (who == 1) won[k]++; else if (who == 0) drawn[k]++; } for (int k = 0; k < 4; k++) l.Say($"{(looks[k] == 0 ? "moves at random" : "looks " + looks[k] + " ahead")}: wins {won[k]} of 40, {drawn[k]} drawn"); l.Check(won[0] <= 3 && won[3] >= 18, "it can be beaten, not by accident");
            var clock = System.Diagnostics.Stopwatch.StartNew(); var dice = new System.Random(1); int asked = 0; double worst = 0; var game = new DraughtsRun(); while (!game.Over) { double was = clock.Elapsed.TotalMilliseconds; DraughtsRun.Move m = game.Choose(s.looksAhead, dice); worst = System.Math.Max(worst, clock.Elapsed.TotalMilliseconds - was); asked++; game.Play(m); } l.Say($"the computer thinks {clock.Elapsed.TotalMilliseconds / asked:F1} ms a move in the editor, {worst:F0} ms at most");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            cursor.transform.localPosition = new Vector3(2 * Step, 0.04f, 2 * Step); for (int i = 0; i < marks.Length; i++) { var m = (Transform)marks[i]; m.gameObject.SetActive(i < 2); m.localPosition = new Vector3((i == 0 ? 1 : 3) * Step, 0.08f, 3 * Step); } ((Transform)white[0]).GetChild(0).gameObject.SetActive(true); l.Picture("draughts_view", eye, look, s.fieldOfView); ((Transform)white[0]).GetChild(0).gameObject.SetActive(false); cursor.SetActive(false); foreach (Object m in marks) ((Transform)m).gameObject.SetActive(false); l.Picture("draughts_room", o + new Vector3(-20f, 15f, -23f), o + Vector3.up, 60f); l.Finish();
        }

        private static int Play(DraughtsSettings s, int ahead, int seed)
        {
            var run = new DraughtsRun(); var dice = new System.Random(seed); while (!run.Over) { if (run.Turn == -1) run.Play(run.Choose(dice.NextDouble() < s.careless ? 1 : s.looksAhead, dice)); else run.Play(ahead == 0 ? run.Moves[dice.Next(run.Moves.Count)] : run.Choose(ahead, dice)); } return run.Winner;
        }
    }
}
#endif
