#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the parking jam (D-0447). Re-run safe: replaces its own root, keeps the boards in the settings.</summary>
    public static class JamLander
    {
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float Thick = 0.5f;
        private static readonly int[] Wanted = { 3, 5, 7, 9, 11, 14, 17, 20 };   // the fewest moves of each board

        [MenuItem("Shift Jam/Mini Games/Land Parking Jam (D-0447)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Jam");
            if (!l.Open("Parking Jam (D-0447)")) return;
            var s = l.Settings<JamSettings>(JamSettings.ResourceName);
            l.Cue(s, "take", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "move", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "stuck", Sfx + "Toys/Chess_Fall_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Parking jam", "Playroom");
            if (s.boards.Length == 0) { s.boards = Find(l); EditorUtility.SetDirty(s); }
            l.Check(s.boards.Length == Wanted.Length, s.boards.Length + " boards");
            foreach (JamSettings.Board b in s.boards) { int moves = Solve(b.cells, out List<(int, int)> way); l.Check(moves == b.best && Plays(b.cells, way), $"a board of {new JamRun(b.cells).Cars.Count} cars, solved in {moves} and played through"); }

            float side = JamRun.Size * s.cell, half = side * 0.5f;
            l.Root.position = l.Free(new Vector3(465f, 0f, -160f), new Vector2(half + 3f, half + 4f), 28f, 240f);
            Vector3 o = l.Root.position; Material ground = l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), wall = l.Paint("JamWall", new Color(0.98f, 0.78f, 0.2f), 0.3f), line = l.Paint("JamLine", new Color(0.9f, 0.9f, 0.88f), 0.1f);
            Transform Part(string name, Vector3 at, Vector3 size, Material m, bool solid)
            {
                Transform t = l.Block(name, l.Root); t.localPosition = at; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = m; if (solid) t.gameObject.AddComponent<BoxCollider>(); return t;
            }
            Part("Ground", Vector3.up * (Thick * 0.5f), new Vector3(side + 2f, Thick, side + 2f), ground, true);
            float exit = (JamRun.Size * 0.5f - JamRun.ExitRow - 0.5f) * s.cell, edge = half + 0.5f, up = Thick + 0.5f;
            Part("Wall far", new Vector3(0f, up, edge), new Vector3(side + 2f, 1f, 1f), wall, true); Part("Wall near", new Vector3(0f, up, -edge), new Vector3(side + 2f, 1f, 1f), wall, true); Part("Wall left", new Vector3(-edge, up, 0f), new Vector3(1f, 1f, side), wall, true);
            float above = half - (exit + s.cell * 0.5f), below = exit - s.cell * 0.5f + half;
            Part("Wall right far", new Vector3(edge, up, half - above * 0.5f), new Vector3(1f, 1f, above), wall, true); Part("Wall right near", new Vector3(edge, up, -half + below * 0.5f), new Vector3(1f, 1f, below), wall, true);
            for (int i = 1; i < JamRun.Size; i++) { Part("Line", new Vector3((i - 3) * s.cell, Thick, 0f), new Vector3(0.1f, 0.04f, side), line, false); Part("Line", new Vector3(0f, Thick, (i - 3) * s.cell), new Vector3(side, 0.04f, 0.1f), line, false); }
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * Thick, Quaternion.identity);
            Material gold = l.Glow(Art + "AimLight.mat");
            Transform Flat(string name, Vector3 size) { Transform t = l.Block(name, middle); t.localPosition = Vector3.up * 0.06f; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = gold; return t; }

            Transform Car(string prefab, string name, int cells)
            {
                Transform t = l.Child(name, middle, middle.position, Quaternion.identity); GameObject g = l.Place(Toys + prefab + ".prefab", t); if (g == null) return t;
                foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is MonoBehaviour || c is Light).OrderBy(c => c is Light ? 1 : 0)) if (c != null && c.gameObject.GetComponent<Light>() == null) Object.DestroyImmediate(c);
                foreach (Light lamp in g.GetComponentsInChildren<Light>()) lamp.gameObject.SetActive(false);
                Vector3 size = MiniGameLanding.Box(g.transform).size; g.transform.localScale *= Mathf.Min((cells - 0.14f) * s.cell / size.z, 0.88f * s.cell / size.x);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z); return t;
            }
            Transform first = Car("Car_01", "First", 2);
            string[] small = { "Car_02", "Car_03", "Car_04", "Car_05", "Car_06" }, big = { "Train_Logs_01", "Train_Carriage_01", "Train_Tank_01", "Train_Carriage_02" };
            int maxShort = s.boards.Max(b => new JamRun(b.cells).Cars.Skip(1).Count(c => c.Long == 2)), maxLong = s.boards.Max(b => new JamRun(b.cells).Cars.Count(c => c.Long == 3));
            Object[] shorts = Enumerable.Range(0, maxShort).Select(i => (Object)Car(small[i % small.Length], "Short " + (i + 1), 2)).ToArray(), longs = Enumerable.Range(0, Mathf.Max(1, maxLong)).Select(i => (Object)Car(big[i % big.Length], "Long " + (i + 1), 3)).ToArray();
            Transform lit = Flat("Lit", new Vector3(2f * s.cell, 0.05f, s.cell)), mark = Flat("Mark", new Vector3(s.cell, 0.07f, s.cell));

            Vector3 aim = o + new Vector3(0.8f, 0f, -0.8f);
            Transform view = l.Child("View", l.Root, o + new Vector3(0.8f, 27f, -14f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(side + 6f, 8f, side + 8f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<JamGame>(), ("session", session), ("view", view), ("middle", middle), ("first", first), ("shorts", shorts), ("longs", longs), ("mark", mark), ("lit", lit));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.up * 5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            // the scene shows the first board; the pictures also the last
            void Lay(int board)
            {
                var run = new JamRun(s.boards[board].cells); int few = 0, many = 0;
                foreach (Object t in shorts.Concat(longs)) ((Transform)t).gameObject.SetActive(false);
                for (int i = 0; i < run.Cars.Count; i++)
                {
                    JamRun.Car c = run.Cars[i]; Transform t = i == 0 ? first : (Transform)(c.Long == 2 ? shorts[few++] : longs[many++]); t.gameObject.SetActive(true);
                    float x = c.X + (c.Across ? c.Long * 0.5f : 0.5f), y = c.Y + (c.Across ? 0.5f : c.Long * 0.5f);
                    t.localPosition = new Vector3((x - 3f) * s.cell, 0f, (3f - y) * s.cell); t.localRotation = Quaternion.Euler(0f, c.Across ? 90f : 0f, 0f);
                }
                lit.localPosition = new Vector3(first.localPosition.x, 0.06f, first.localPosition.z);
            }
            mark.gameObject.SetActive(false);
            Lay(s.boards.Length - 1); l.Picture("jam_last", view.position, aim, s.fieldOfView);
            Lay(0); l.Picture("jam_first", view.position, aim, s.fieldOfView); l.Picture("jam_near", o + new Vector3(16f, 9f, -20f), o, 50f); l.Picture("jam_room", o + new Vector3(-45f, 40f, -50f), o, 60f);
            l.Finish();
        }

        private static bool Plays(string cells, List<(int, int)> way) { var run = new JamRun(cells); foreach ((int car, int by) in way) if (run.Drive(car, by) != by) return false; return run.Won && run.Moves == way.Count; }

        /// <summary>Random boards, the first that needs each wanted number of moves; the same every time.</summary>
        private static JamSettings.Board[] Find(MiniGameLanding l)
        {
            var dice = new System.Random(447); var found = new Dictionary<int, string>(); int tries = 0;
            for (; tries < 60000 && found.Count < Wanted.Length; tries++)
            {
                var cells = Enumerable.Repeat('.', 36).ToArray(); int start = dice.Next(0, 2); cells[12 + start] = cells[13 + start] = 'A'; char next = 'B';
                for (int t = 0, cars = dice.Next(7, 13); t < 60 && next - 'A' < cars; t++)
                {
                    int size = dice.Next(4) == 0 ? 3 : 2; bool across = dice.Next(2) == 0; int x = dice.Next(across ? 7 - size : 6), y = dice.Next(across ? 6 : 7 - size); if (across && y == JamRun.ExitRow) continue;
                    int[] at = Enumerable.Range(0, size).Select(i => across ? y * 6 + x + i : (y + i) * 6 + x).ToArray(); if (at.Any(i => cells[i] != '.')) continue;
                    foreach (int i in at) cells[i] = next; next++;
                }
                var board = new string(cells); int moves = Solve(board, out _); if (Wanted.Contains(moves) && !found.ContainsKey(moves)) found[moves] = board;
            }
            l.Say($"boards found in {tries} tries: " + string.Join(" ", found.Keys.OrderBy(k => k)));
            return Wanted.Where(found.ContainsKey).Select(m => new JamSettings.Board { cells = found[m], best = m }).ToArray();
        }

        /// <summary>The fewest moves by looking at every way there is, or -1.</summary>
        private static int Solve(string cells, out List<(int, int)> way)
        {
            way = new List<(int, int)>(); JamRun.Car[] cars = new JamRun(cells).Cars.ToArray(); if (cars.Length == 0 || !cars[0].Across || cars[0].Y != JamRun.ExitRow) return -1;
            int n = cars.Length; int Line(int i) => cars[i].Across ? cars[i].Y : cars[i].X;
            ulong Key(int[] at) { ulong k = 0; foreach (int v in at) k = k * 6 + (ulong)v; return k; }
            int[] first = cars.Select(c => c.Across ? c.X : c.Y).ToArray(); var from = new Dictionary<ulong, (int[] Before, int Car, int By)> { [Key(first)] = (null, 0, 0) }; var line = new Queue<int[]>(); line.Enqueue(first);
            var full = new bool[36];
            while (line.Count > 0)
            {
                int[] at = line.Dequeue();
                if (at[0] + cars[0].Long == 6) { for (int[] s = at; from[Key(s)].Before != null; s = from[Key(s)].Before) way.Insert(0, (from[Key(s)].Car, from[Key(s)].By)); return way.Count; }
                System.Array.Clear(full, 0, 36); for (int i = 0; i < n; i++) for (int j = 0; j < cars[i].Long; j++) full[cars[i].Across ? Line(i) * 6 + at[i] + j : (at[i] + j) * 6 + Line(i)] = true;
                for (int i = 0; i < n; i++) foreach (int step in new[] { 1, -1 })
                    for (int by = step; ; by += step)
                    {
                        int front = at[i] + by + (step > 0 ? cars[i].Long - 1 : 0); if (front < 0 || front > 5 || full[cars[i].Across ? Line(i) * 6 + front : front * 6 + Line(i)]) break;
                        var to = (int[])at.Clone(); to[i] += by; ulong key = Key(to); if (!from.ContainsKey(key)) { from[key] = (at, i, by); line.Enqueue(to); }
                    }
            }
            return -1;
        }
    }
}
#endif
