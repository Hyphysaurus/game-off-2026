#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands light and mirrors in the bedroom (D-0510). Re-run safe: replaces its own root.</summary>
    public static class BeamLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.7f, High = 0.9f;

        [MenuItem("Shift Jam/Mini Games/Land Light And Mirrors (D-0510)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Beam");
            if (!l.Open("Light And Mirrors (D-0510)")) return;
            var s = l.Settings<BeamSettings>(BeamSettings.ResourceName); l.Cue(s, "turn", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "lit", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "board", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Light and mirrors", "Bedroom"); const int N = BeamRun.Side; float wide = N * Step, all = wide + Step + 0.6f; l.Root.position = l.Free(new Vector3(-85f, 0f, 5f), Vector2.one * (all * 0.5f + 2.2f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material night = l.Paint("BeamNight", new Color(0.13f, 0.15f, 0.25f), 0.35f), tile = l.Paint("BeamTile", new Color(0.19f, 0.22f, 0.35f), 0.35f), glass = l.Paint("BeamMirror", new Color(0.82f, 0.91f, 0.97f), 0.9f), stone = l.Paint("BeamStone", new Color(0.55f, 0.58f, 0.62f), 0.6f), gem = l.Paint("BeamCrystal", new Color(0.75f, 0.5f, 0.98f), 0.85f), brass = l.Paint("WeighBrass", new Color(0.86f, 0.66f, 0.25f), 0.65f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(all + 0.9f, High - 0.2f, all + 0.9f); Part(PrimitiveType.Cube, "Night", board, Vector3.up * (High - 0.15f), new Vector3(all, 0.26f, all), night); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(all + 0.9f, High, all + 0.9f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(N - 1) * 0.5f * Step + Step * 0.5f, High, (N - 1) * 0.5f * Step), Quaternion.identity); for (int i = 0; i < BeamRun.Cells; i++) Part(PrimitiveType.Cube, "Tile", corner, new Vector3(i % N * Step, 0f, -(i / N) * Step), new Vector3(Step - 0.1f, 0.03f, Step - 0.1f), tile);
            var runs = s.boards.Select(b => new BeamRun(b)).ToList(); int Most(System.Func<BeamRun, int, bool> what) => runs.Max(r => Enumerable.Range(0, BeamRun.Cells).Count(i => what(r, i)));
            Transform[] Make(string name, int n, System.Action<Transform> build) => Enumerable.Range(0, n).Select(i => { Transform t = l.Child(name + " " + (i + 1), corner, corner.position, Quaternion.identity); build(t); return t; }).ToArray();
            Transform[] mirrors = Make("Mirror", Most((r, i) => r.Mirror(i)), t => { Part(PrimitiveType.Cylinder, "Foot", t, Vector3.up * 0.06f, new Vector3(1.15f, 0.05f, 1.15f), brass); Part(PrimitiveType.Cube, "Glass", t, Vector3.up * 0.5f, new Vector3(0.12f, 0.8f, Step * 1.02f), glass); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Frame", t, new Vector3(0f, 0.5f, side * Step * 0.53f), new Vector3(0.2f, 0.9f, 0.12f), brass); });
            Transform[] blocks = Make("Block", Most((r, i) => r.Is(i) == '#'), t => Part(PrimitiveType.Cube, "Stone", t, Vector3.up * 0.5f, new Vector3(Step * 0.8f, 1f, Step * 0.8f), stone));
            Transform[] crystals = Make("Crystal", Most((r, i) => r.Is(i) == 'o'), t => { GameObject halo = Part(PrimitiveType.Cylinder, "Lit", t, Vector3.up * 0.03f, new Vector3(1.35f, 0.02f, 1.35f), gold); halo.SetActive(false); foreach (float turn in new[] { 0f, 45f }) { GameObject g = Part(PrimitiveType.Cube, "Gem", t, Vector3.up * 0.55f, Vector3.one * 0.72f, gem); g.transform.localRotation = Quaternion.Euler(45f, turn, 35f); } });
            Transform[] rays = Enumerable.Range(0, 30).Select(i => Part(PrimitiveType.Cube, "Ray", corner, Vector3.up * 0.5f, new Vector3(0.13f, 0.13f, 1f), gold).transform).ToArray(); l.Say($"the light turns up to {runs.Max(r => r.Path.Count)} times at the start");
            Transform lamp = l.Child("Lamp", corner, corner.position, Quaternion.identity); Part(PrimitiveType.Cube, "Case", lamp, new Vector3(-0.1f, 0.5f, 0f), new Vector3(1f, 0.9f, 0.9f), red); Part(PrimitiveType.Cube, "Glow", lamp, new Vector3(0.42f, 0.5f, 0f), new Vector3(0.08f, 0.45f, 0.45f), gold); GameObject cursor = Part(PrimitiveType.Cube, "Cursor", corner, Vector3.up * 0.005f, new Vector3(Step + 0.1f, 0.03f, Step + 0.1f), gold);

            Vector3 eye = o + new Vector3(0f, 19f, -11.5f), look = o + new Vector3(0f, High, -0.2f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(all + 5f, 5f, all + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<BeamGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("mirrors", mirrors.Cast<Object>().ToArray()), ("blocks", blocks.Cast<Object>().ToArray()), ("crystals", crystals.Cast<Object>().ToArray()), ("rays", rays.Cast<Object>().ToArray()), ("lamp", lamp), ("cursor", cursor.transform));

            for (int i = 0; i < s.boards.Length; i++) { string[] rows = s.boards[i].Substring(2).Split('/'); int few = BeamRun.Fewest(s.boards[i], 14, out int ways); l.Check(rows.Length == N && rows.All(r => r.Length == N) && few == i + 2 && ways == 1, $"board {i + 1} needs {few} mirrors turned, and there is {ways} way to do it with so few"); int luck = 0; for (int seed = 0; seed < 200; seed++) { var r = new BeamRun(s.boards[i]); var dice = new System.Random(seed); int[] m = Enumerable.Range(0, BeamRun.Cells).Where(r.Mirror).ToArray(); while (!r.Done && r.Turns < 30) r.Turn(m[dice.Next(m.Length)]); if (r.Done) luck++; } l.Say($"board {i + 1}: 30 turns at random do it {luck} of 200 times"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var where = new int[BeamRun.Cells]; void Pose(int b) { BeamGame.Set(runs[b], Step, mirrors, blocks, crystals, lamp, where); BeamGame.Light(runs[b], Step, rays, crystals); } Pose(3); cursor.transform.localPosition = new Vector3(2 * Step, 0.005f, 0f); l.Picture("beam_view", eye, look, s.fieldOfView); Pose(0); cursor.SetActive(false); l.Picture("beam_room", o + new Vector3(-18f, 14f, -20f), o + Vector3.up, 60f); l.Finish();
        }
    }
}
#endif
