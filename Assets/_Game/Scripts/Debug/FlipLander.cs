#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands Reversi downstairs (D-0466). Re-run safe: replaces its own root.</summary>
    public static class FlipLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 2.2f, High = 1.2f;

        [MenuItem("Shift Jam/Mini Games/Land Reversi (D-0466)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Flip");
            if (!l.Open("Reversi (D-0466)")) return;
            var s = l.Settings<FlipSettings>(FlipSettings.ResourceName);
            l.Cue(s, "put", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Reversi", "Downstairs"); float wide = FlipRun.Side * Step;
            var wish = new Vector3(345f, 0f, -90f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(wide * 0.5f + 4f, wide * 0.5f + 4f), 22f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform board = l.Child("Board", l.Root, o, Quaternion.identity); Material green = l.Paint("FlipGreen", new Color(0.16f, 0.5f, 0.32f), 0.2f), line = l.Paint("FlipLine", new Color(0.07f, 0.24f, 0.16f), 0.2f);
            void Part(string name, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, board); t.localPosition = at; t.localScale = size; if (m != null) t.GetComponentInChildren<Renderer>().sharedMaterial = m; }
            Part("Wood", Vector3.up * (High * 0.5f - 0.1f), new Vector3(wide + 2f, High - 0.2f, wide + 2f), null); Part("Cloth", Vector3.up * (High - 0.15f), new Vector3(wide, 0.3f, wide), green);
            for (int i = 0; i <= FlipRun.Side; i++) { float p = (i - FlipRun.Side * 0.5f) * Step; Part("Line", new Vector3(p, High, 0f), new Vector3(0.09f, 0.04f, wide), line); Part("Line", new Vector3(0f, High, p), new Vector3(wide, 0.04f, 0.09f), line); }
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 2f, High, wide + 2f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(FlipRun.Side - 1) * 0.5f * Step, High, -(FlipRun.Side - 1) * 0.5f * Step), Quaternion.identity);

            Material black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Round(string name, Transform parent, float across, float thick, float high, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localScale = new Vector3(across, thick * 0.5f, across); g.transform.localPosition = Vector3.up * high; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            var discs = new Object[FlipRun.Cells]; for (int i = 0; i < discs.Length; i++) { GameObject d = Round("Disc " + (i + 1), corner, Step * 0.82f, 0.3f, 0.18f, black); d.transform.localPosition += new Vector3(i % FlipRun.Side * Step, 0f, i / FlipRun.Side * Step); discs[i] = d.GetComponent<MeshRenderer>(); }
            GameObject cursor = GameObject.CreatePrimitive(PrimitiveType.Cube); cursor.name = "Cursor"; Object.DestroyImmediate(cursor.GetComponent<Collider>()); cursor.transform.SetParent(corner, false); cursor.transform.localScale = new Vector3(Step * 0.97f, 0.05f, Step * 0.97f); cursor.transform.localPosition = Vector3.up * 0.04f; cursor.GetComponent<MeshRenderer>().sharedMaterial = gold;
            var marks = new Object[20]; for (int i = 0; i < marks.Length; i++) marks[i] = Round("May go here", corner, Step * 0.26f, 0.06f, 0.08f, black).transform;

            Vector3 eye = o + new Vector3(0f, 24f, -17f), look = o + new Vector3(0f, High, -0.6f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(wide + 8f, 6f, wide + 8f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<FlipGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("discs", discs), ("black", black), ("white", white), ("cursor", cursor.transform), ("marks", marks));

            long[] known = { 4, 12, 56, 244, 1396, 8200 }; bool rules = true; for (int i = 0; i < known.Length; i++) rules &= new FlipRun().Games(i + 1) == known[i]; l.Check(rules, "the rules: as many games of 1 to 6 moves as Reversi has (4, 12, 56, 244, 1396, 8200)");
            int random = Wins(s, 0), one = Wins(s, 1), strong = Wins(s, 5); l.Say($"of 60 games a random player wins {random}, one who looks 1 move ahead {one}, one who looks 5 ahead {strong}"); l.Check(random <= 6 && one >= 8 && strong >= 25, "it can be beaten, not by accident");
            var clock = System.Diagnostics.Stopwatch.StartNew(); int asked = 0; var long1 = new FlipRun(); var dice = new System.Random(1); while (!long1.Over) { asked++; long1.Play(long1.Choose(s.looksAhead, dice)); } l.Say($"the computer thinks {clock.ElapsedMilliseconds / (float)asked:F1} ms a move in the editor");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            void Lay(FlipRun r) { for (int i = 0; i < discs.Length; i++) { var d = (MeshRenderer)discs[i]; d.gameObject.SetActive(r.At(i) != 0); d.sharedMaterial = r.At(i) == 1 ? black : white; } }
            var show = new FlipRun(); dice = new System.Random(4); for (int i = 0; i < 18; i++) show.Play(show.Choose(2, dice)); Lay(show); var may = show.Moves(show.Turn); for (int i = 0; i < marks.Length; i++) { var m = (Transform)marks[i]; m.gameObject.SetActive(i < may.Count); if (i < may.Count) m.localPosition = new Vector3(may[i] % FlipRun.Side * Step, m.localPosition.y, may[i] / FlipRun.Side * Step); } if (may.Count > 0) cursor.transform.localPosition = new Vector3(may[0] % FlipRun.Side * Step, 0.04f, may[0] / FlipRun.Side * Step);
            l.Picture("flip_view", eye, look, s.fieldOfView); Lay(new FlipRun()); foreach (Object m in marks) ((Transform)m).gameObject.SetActive(false); cursor.SetActive(false); l.Picture("flip_room", o + new Vector3(-30f, 24f, -36f), o + Vector3.up * 2f, 60f);
            l.Finish();
        }

        private static int Wins(FlipSettings s, int ahead)
        {
            int wins = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var run = new FlipRun(); var dice = new System.Random(seed);
                while (!run.Over) { if (run.Turn == -1) run.Play(run.Choose(dice.NextDouble() < s.careless ? 1 : s.looksAhead, dice)); else if (ahead > 0) run.Play(run.Choose(ahead, dice)); else { var all = run.Moves(1); run.Play(all[dice.Next(all.Count)]); } }
                if (run.Count(1) > run.Count(-1)) wins++;
            }
            return wins;
        }
    }
}
#endif
