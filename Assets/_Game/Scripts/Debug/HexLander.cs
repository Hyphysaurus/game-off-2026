#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands bridges in the garden (D-0516). Re-run safe: replaces its own root.</summary>
    public static class HexLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", MeshPath = "Assets/_Game/Art/MiniGames/HexCell.asset";
        private const float Cell = 1.7f, High = 0.9f;

        [MenuItem("Shift Jam/Mini Games/Land Bridges (D-0516)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Hex");
            if (!l.Open("Bridges (D-0516)")) return;
            var s = l.Settings<HexSettings>(HexSettings.ResourceName); l.Cue(s, "put", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Bridges", "Garden"); const int N = HexRun.Side; const float Wide = (N + (N - 1) * 0.5f) * Cell + 2.6f, Deep = N * Cell * 0.866f + 2.8f; var wish = new Vector3(400f, 0f, 230f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(Wide * 0.5f + 2.5f, Deep * 0.5f + 2.5f), 18f, 160f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material sand = l.Paint("HexSand", new Color(0.93f, 0.86f, 0.68f), 0.1f), bed = l.Paint("HexBed", new Color(0.42f, 0.33f, 0.26f), 0.1f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Mesh six = SixSided();
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            GameObject Six(string name, Transform on, Vector3 at, float size, float tall, Material m) { var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = new Vector3(size, tall, size); g.GetComponent<MeshFilter>().sharedMesh = six; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.3f); wood.localScale = new Vector3(Wide + 0.9f, High + 0.2f, Deep + 0.9f); Part(PrimitiveType.Cube, "Bed", board, Vector3.up * (High - 0.15f), new Vector3(Wide, 0.3f, Deep), bed); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide + 0.9f, High, Deep + 0.9f);
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * High, Quaternion.identity); var cells = Enumerable.Range(0, HexRun.Cells).Select(i => Six("Cell", middle, HexRun.At(i, Cell), Cell * 0.94f, 0.2f, sand).GetComponent<MeshRenderer>()).ToArray(); GameObject cursor = Six("Cursor", middle, Vector3.up * 0.01f, Cell * 1.14f, 0.16f, gold);
            // the sides to join, in their colours
            void Edge(Vector3 a, Vector3 b, Material m) { Transform t = Part(PrimitiveType.Cube, "Side", middle, (a + b) * 0.5f + Vector3.up * 0.1f, new Vector3(0.45f, 0.3f, (b - a).magnitude), m).transform; t.localRotation = Quaternion.LookRotation(b - a); }
            Vector3 c0 = HexRun.At(0, Cell), c1 = HexRun.At(N - 1, Cell), c2 = HexRun.At(N * (N - 1), Cell), c3 = HexRun.At(N * N - 1, Cell), left = Vector3.left * Cell * 0.86f, down = Vector3.back * Cell * 0.88f; Edge(c0 + left, c2 + left, red); Edge(c1 - left, c3 - left, red); Edge(c0 + down, c1 + down, blue); Edge(c2 - down, c3 - down, blue);

            Vector3 eye = o + new Vector3(0f, 22f, -11f), look = o + new Vector3(0f, High, -0.2f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 5f, 5f, Deep + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<HexGame>(), ("session", session), ("view", view), ("middle", middle), ("cells", cells.Cast<Object>().ToArray()), ("empty", sand), ("red", red), ("blue", blue), ("cursor", cursor.transform), ("wide", Cell));

            string[] names = { "plays as well as the board can", "plays like the board", "misjudges by two steps", "only goes straight across", "puts stones anywhere" }; float[] off = { 0f, s.mistakes, 2f }; bool ended = true; double slowest = 0; for (int k = 0; k < names.Length; k++) { int won = 0; const int Games = 40; float stones = 0f; for (int seed = 0; seed < Games; seed++) { var run = new HexRun(); var dice = new System.Random(seed); int row = dice.Next(2, 5); while (run.Winner == 0 && run.Stones < HexRun.Cells) { int c; if (run.Turn == 2) { var clock = System.Diagnostics.Stopwatch.StartNew(); c = run.Think(s.mistakes, dice); slowest = System.Math.Max(slowest, clock.Elapsed.TotalMilliseconds); } else if (k < 3) c = run.Think(off[k], dice); else { c = k == 3 ? Enumerable.Range(0, N).Select(x => row * N + x).Where(i => run.Is[i] == 0).DefaultIfEmpty(-1).First() : -1; while (c < 0 || run.Is[c] != 0) c = dice.Next(HexRun.Cells); } run.Put(c); } if (run.Winner == 0) ended = false; if (run.Winner == 1) won++; stones += run.Stones / (float)Games; } l.Say($"{names[k]}: wins {won} of {Games}, {stones:F0} stones"); if (k == 0) l.Check(won >= 20, "good play can win"); if (k > 2) l.Check(won <= 4, "that does not win"); }
            l.Check(ended, "every game ends with one side across"); l.Say($"the longest thought took {slowest:F0} ms in the editor");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); cursor.SetActive(false); l.Picture("hex_room", o + new Vector3(-18f, 14f, -20f), o + Vector3.up, 60f);
            var show = new HexRun(); var d2 = new System.Random(4); while (show.Stones < 14 && show.Winner == 0) show.Put(show.Think(0.6f, d2)); for (int i = 0; i < cells.Length; i++) cells[i].sharedMaterial = show.Is[i] == 0 ? sand : show.Is[i] == 1 ? red : blue; cursor.SetActive(true); Vector3 c9 = HexRun.At(System.Array.FindIndex(show.Is, 20, i => i == 0), Cell); cursor.transform.localPosition = new Vector3(c9.x, 0.01f, c9.z); l.Picture("hex_view", eye, look, s.fieldOfView); foreach (MeshRenderer c in cells) c.sharedMaterial = sand; l.Finish();
        }

        /// <summary>A six-sided block, one unit from flat side to flat side along x, standing on its pivot.</summary>
        private static Mesh SixSided()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath); if (mesh != null) return mesh; var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>(); Vector3 P(int i, float y) { float a = (i * 60f + 30f) * Mathf.Deg2Rad; const float R = 0.57735f; return new Vector3(Mathf.Cos(a) * R, y, Mathf.Sin(a) * R); }
            v.Add(Vector3.up); for (int i = 0; i < 6; i++) v.Add(P(i, 1f)); for (int i = 0; i < 6; i++) t.AddRange(new[] { 0, 1 + (i + 1) % 6, 1 + i }); for (int i = 0; i < 6; i++) { int n = v.Count; v.AddRange(new[] { P(i, 0f), P(i, 1f), P(i + 1, 1f), P(i + 1, 0f) }); t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
            mesh = new Mesh { name = "HexCell" }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, MeshPath); return mesh;
        }
    }
}
#endif
