#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands four in a row (D-0442). Re-run safe: replaces its own root.</summary>
    public static class FourLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float Step = 3f, Low = 1.2f, Deep = 0.7f;

        [MenuItem("Shift Jam/Mini Games/Land Four (D-0442)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Four");
            if (!l.Open("Four in a Row (D-0442)")) return;
            var s = l.Settings<FourSettings>(FourSettings.ResourceName);
            l.Cue(s, "drop", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Four in a row", "Playroom");
            l.Root.position = l.Free(new Vector3(340f, 0f, -60f), new Vector2(19f, 15f), 30f, 240f);
            Vector3 o = l.Root.position; float wide = FourRun.Wide * Step, high = FourRun.High * Step;

            Transform board = l.Child("Board", l.Root, o + Vector3.up * Low, Quaternion.identity);
            Material blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f);
            board.gameObject.AddComponent<MeshFilter>().sharedMesh = Panel(); board.gameObject.AddComponent<MeshRenderer>().sharedMaterial = blue;
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, high * 0.5f, 0f); solid.size = new Vector3(wide + 1.2f, high, Deep * 2f);
            foreach (var (at, size) in new[] { (new Vector3(0f, Low * 0.5f, 0f), new Vector3(wide + 1.2f, Low, 2.4f)), (new Vector3(wide * 0.5f + 0.3f, (Low + high) * 0.5f, 0f), new Vector3(0.6f, Low + high, 2f)), (new Vector3(-wide * 0.5f - 0.3f, (Low + high) * 0.5f, 0f), new Vector3(0.6f, Low + high, 2f)),
                (new Vector3(wide * 0.5f + 0.3f, 0.5f, 0f), new Vector3(1.4f, 1f, 8f)), (new Vector3(-wide * 0.5f - 0.3f, 0.5f, 0f), new Vector3(1.4f, 1f, 8f)) })
            { Transform b = l.Block("Frame", l.Root); b.localPosition = at; b.localScale = size; b.GetComponentInChildren<Renderer>().sharedMaterial = blue; b.gameObject.AddComponent<BoxCollider>(); }
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-wide * 0.5f + Step * 0.5f, Low + Step * 0.5f, 0f), Quaternion.identity);

            Material red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), yellow = l.Paint("FourYellow", new Color(1f, 0.82f, 0.18f), 0.4f);
            var discs = new Object[FourRun.Cells];
            for (int i = 0; i < discs.Length; i++)
            {
                bool mine = i < discs.Length / 2; int n = i % (discs.Length / 2);   // three piles of seven on each side; the top ones go first
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = mine ? "Red" : "Yellow"; Object.DestroyImmediate(d.GetComponent<Collider>());
                d.transform.SetParent(l.Root, false); d.transform.localScale = new Vector3(2.75f, 0.4f, 2.75f);
                d.transform.localPosition = new Vector3((mine ? -1f : 1f) * (wide * 0.5f + 3.6f), 0.42f + (6 - n / 3) * 0.82f, (n % 3 - 1) * 3.2f - 1f);
                d.GetComponent<MeshRenderer>().sharedMaterial = mine ? red : yellow; discs[i] = d.transform;
            }

            Vector3 aim = o + Vector3.up * (Low + high * 0.5f + 0.8f);
            Transform view = l.Child("View", l.Root, aim + new Vector3(0f, 4f, -34f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * 2f, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 5f; area.size = new Vector3(36f, 10f, 26f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<FourGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("discs", discs));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.back * 3f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            // the rules, then the computer against a random, a middling and a strong player
            var up = new FourRun(); for (int i = 0; i < 3; i++) { up.Drop(2, 1); up.Drop(3, -1); } up.Drop(2, 1); bool rules = up.Winner == 1;
            var slope = new FourRun(); foreach ((int c, int side) in new[] { (0, 1), (1, -1), (1, 1), (2, -1), (2, -1), (2, 1), (3, -1), (3, -1), (3, -1), (3, 1) }) slope.Drop(c, side); rules &= slope.Winner == 1;
            var block = new FourRun(); for (int i = 0; i < 3; i++) block.Drop(i, 1); rules &= block.Choose(-1, 2, new System.Random(1)) == 3;
            l.Check(rules, "four up and four on a slope win, and the computer stops a three");
            int random = Wins(s, 0), middling = Wins(s, 2), strong = Wins(s, 6);
            l.Say($"of 60 games a random player wins {random}, one who looks 2 moves ahead {middling}, one who looks 6 ahead {strong}");
            l.Check(random <= 3 && strong >= 20 && middling >= 5, "it can be beaten, not by accident");
            var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 20; i++) new FourRun().Choose(-1, s.looksAhead, new System.Random(i)); l.Say($"the computer thinks {clock.ElapsedMilliseconds / 20f:F1} ms a move in the editor");

            // a game half way for the picture
            var show = new FourRun(); int a = 0, y = discs.Length / 2; var homes = new Vector3[discs.Length]; for (int i = 0; i < discs.Length; i++) homes[i] = ((Transform)discs[i]).position; Quaternion flat = ((Transform)discs[0]).rotation;
            int turn = 1; foreach (int c in new[] { 3, 3, 2, 4, 4, 2, 5, 1, 3 }) { int cell = show.Drop(c, turn); var d = (Transform)discs[turn == 1 ? a++ : y++]; d.SetPositionAndRotation(corner.TransformPoint(new Vector3(c * Step, cell / FourRun.Wide * Step, 0f)), Quaternion.Euler(90f, 0f, 0f)); turn = -turn; }
            l.Picture("four_view", view.position, aim, s.fieldOfView); l.Picture("four_room", o + new Vector3(35f, 30f, -55f), o + Vector3.up * 8f, 60f);
            for (int i = 0; i < discs.Length; i++) ((Transform)discs[i]).SetPositionAndRotation(homes[i], flat);
            l.Picture("four_start", view.position, aim, s.fieldOfView);
            l.Finish();
        }

        private static int Wins(FourSettings s, int ahead)
        {
            int wins = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var run = new FourRun(); var dice = new System.Random(seed); int turn = seed % 2 == 0 ? 1 : -1;
                while (!run.Over)
                {
                    int c = turn == -1 ? run.Choose(-1, dice.NextDouble() < s.careless ? 1 : s.looksAhead, dice) : ahead > 0 ? run.Choose(1, ahead, dice) : dice.Next(FourRun.Wide);
                    if (run.Drop(c, turn) >= 0) turn = -turn;
                }
                if (run.Winner == 1) wins++;
            }
            return wins;
        }

        /// <summary>The board's two faces with round holes, and the holes' inner walls.</summary>
        private static Mesh Panel()
        {
            const string path = Art + "FourBoard.asset"; const int Round = 24; const float Hole = 1.22f;
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb)
            {
                int i = v.Count; v.AddRange(new[] { a, b, c, d }); n.AddRange(new[] { na, nb, nb, na });
                bool way = Vector3.Dot(Vector3.Cross(b - a, c - a), na) > 0f; t.AddRange(way ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            for (int y = 0; y < FourRun.High; y++) for (int x = 0; x < FourRun.Wide; x++)
            {
                var mid = new Vector3((x - (FourRun.Wide - 1) * 0.5f) * Step, (y + 0.5f) * Step, 0f);
                for (int i = 0; i < Round; i++)
                {
                    float p = i * 2f * Mathf.PI / Round, q = (i + 1) * 2f * Mathf.PI / Round; var dp = new Vector3(Mathf.Cos(p), Mathf.Sin(p)); var dq = new Vector3(Mathf.Cos(q), Mathf.Sin(q));
                    Vector3 op = dp / Mathf.Max(Mathf.Abs(dp.x), Mathf.Abs(dp.y)) * Step * 0.5f, oq = dq / Mathf.Max(Mathf.Abs(dq.x), Mathf.Abs(dq.y)) * Step * 0.5f;
                    foreach (float z in new[] { -Deep, Deep }) { Vector3 f = Vector3.forward * z, face = Vector3.forward * Mathf.Sign(z); Quad(mid + dp * Hole + f, mid + dq * Hole + f, mid + oq + f, mid + op + f, face, face); }
                    Quad(mid + dp * Hole + Vector3.back * Deep, mid + dq * Hole + Vector3.back * Deep, mid + dq * Hole + Vector3.forward * Deep, mid + dp * Hole + Vector3.forward * Deep, -dp, -dq);
                }
            }
            m = new Mesh { name = "FourBoard" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
