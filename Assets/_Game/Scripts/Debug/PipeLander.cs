#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands water the flowers in the garden (D-0505). Re-run safe: replaces its own root.</summary>
    public static class PipeLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 2f, High = 1.1f;

        [MenuItem("Shift Jam/Mini Games/Land Water The Flowers (D-0505)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Pipe");
            if (!l.Open("Water The Flowers (D-0505)")) return;
            var s = l.Settings<PipeSettings>(PipeSettings.ResourceName); l.Cue(s, "turn", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "flower", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Water the flowers", "Garden"); const int N = PipeRun.Side; float wide = N * Step; var wish = new Vector3(575f, 0f, 205f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, Vector2.one * (wide * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material soil = l.Paint("PipeSoil", new Color(0.36f, 0.24f, 0.16f), 0.1f), tile = l.Paint("PipeTile", new Color(0.5f, 0.35f, 0.23f), 0.1f), dry = l.Paint("PipeDry", new Color(0.72f, 0.74f, 0.76f), 0.5f), wet = l.Paint("PipeWet", new Color(0.12f, 0.56f, 0.95f), 0.8f), petals = l.Paint("PipePetals", new Color(0.97f, 0.42f, 0.62f), 0.2f), yolk = l.Paint("HailMat", new Color(0.95f, 0.82f, 0.38f), 0.1f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.3f); wood.localScale = new Vector3(wide + 1.2f, High + 0.4f, wide + 1.2f); Part(PrimitiveType.Cube, "Soil", board, Vector3.up * (High - 0.1f), new Vector3(wide, 0.22f, wide), soil); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 1.2f, High, wide + 1.2f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(N - 1) * 0.5f * Step, High, -(N - 1) * 0.5f * Step), Quaternion.identity); var pieces = new Object[PipeRun.Cells];
            for (int i = 0; i < PipeRun.Cells; i++)
            {
                Vector3 at = new Vector3(i % N * Step, 0f, i / N * Step); Part(PrimitiveType.Cube, "Tile", corner, at + Vector3.up * 0.03f, new Vector3(Step - 0.1f, 0.04f, Step - 0.1f), tile); Transform t = l.Child("Piece " + (i + 1), corner, corner.TransformPoint(at), Quaternion.identity); pieces[i] = t; Part(PrimitiveType.Cylinder, "Middle", t, Vector3.up * 0.22f, new Vector3(0.62f, 0.2f, 0.62f), dry);
                for (int w = 0; w < 4; w++) Part(PrimitiveType.Cube, "Arm", t, Quaternion.Euler(0f, w * 90f, 0f) * new Vector3(0f, 0.22f, Step * 0.25f), w % 2 == 0 ? new Vector3(0.42f, 0.34f, Step * 0.5f) : new Vector3(Step * 0.5f, 0.34f, 0.42f), dry);
                Transform flower = l.Child("Flower", t, t.position + Vector3.up * 0.42f, Quaternion.identity); for (int p = 0; p < 5; p++) Part(PrimitiveType.Sphere, "Petal", flower, Quaternion.Euler(0f, p * 72f, 0f) * new Vector3(0f, 0.1f, 0.42f), new Vector3(0.5f, 0.16f, 0.55f), petals); Part(PrimitiveType.Sphere, "Heart", flower, Vector3.up * 0.18f, new Vector3(0.45f, 0.3f, 0.45f), yolk);
            }
            Transform tap = l.Child("Tap", corner, corner.TransformPoint(new Vector3(PipeRun.Tap % N * Step, 0.42f, PipeRun.Tap / N * Step)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Stem", tap, Vector3.up * 0.15f, new Vector3(0.25f, 0.2f, 0.25f), dry); Part(PrimitiveType.Cube, "Handle", tap, Vector3.up * 0.4f, new Vector3(1f, 0.14f, 0.24f), red); Part(PrimitiveType.Cube, "Handle", tap, Vector3.up * 0.4f, new Vector3(0.24f, 0.14f, 1f), red); GameObject cursor = Part(PrimitiveType.Cube, "Cursor", corner, Vector3.up * 0.06f, new Vector3(Step, 0.03f, Step), gold);

            Vector3 eye = o + new Vector3(0f, 17f, -11.5f), look = o + new Vector3(0f, High, -0.3f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(wide + 5f, 5f, wide + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<PipeGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("pieces", pieces), ("dry", dry), ("wet", wet), ("cursor", cursor.transform));

            int solved = 0, whole = 0, luck = 0; float turns = 0f, flowers = 0f; for (int seed = 0; seed < 300; seed++)
            {
                var r = new PipeRun(seed); flowers += r.Flowers / 300f; int arms = r.Shape.Sum(x => Enumerable.Range(0, 4).Count(w => (x >> w & 1) != 0)); if (arms == (PipeRun.Cells - 1) * 2 && r.Shape.All(x => x != 0) && !r.Won) whole++;
                // straight pieces look the same after half a turn, so they need one turn at most
                for (int i = 0; i < PipeRun.Cells && !r.Won; i++) { int left = r.Turned[i]; if (r.Shape[i] == 5 || r.Shape[i] == 10) left %= 2; if (left == 3) r.Turn(i, 1); else for (; left > 0 && !r.Won; left--) r.Turn(i, -1); } if (r.Won) { solved++; turns += r.Turns / 300f; }
                var blind = new PipeRun(seed); var dice = new System.Random(seed); while (!blind.Won && blind.Turns < 500) blind.Turn(dice.Next(PipeRun.Cells), 1); if (blind.Won) luck++;
            }
            l.Check(solved == 300 && whole == 300, $"300 puzzles: each is one piece of pipe, none is done at the start, each can be done ({turns:F0} turns on average, {flowers:F1} flowers)"); l.Check(luck == 0, "500 turns at random never do it");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            void Pose(PipeRun r) { for (int i = 0; i < PipeRun.Cells; i++) { var t = (Transform)pieces[i]; for (int w = 0; w < 4; w++) t.GetChild(w + 1).gameObject.SetActive((r.Shape[i] >> w & 1) != 0); for (int k = 0; k < 5; k++) t.GetChild(k).GetComponent<MeshRenderer>().sharedMaterial = r.Wet[i] ? wet : dry; t.GetChild(5).gameObject.SetActive(r.Flower(i)); t.GetChild(5).localScale = Vector3.one * (r.Wet[i] ? 1f : 0.55f); t.localRotation = Quaternion.Euler(0f, r.Turned[i] * 90f, 0f); } }
            var show = new PipeRun(7); for (int i = 0; i < PipeRun.Cells; i++) if (i % N < 4) while (show.Turned[i] != 0 && !show.Won) show.Turn(i, 1); Pose(show); cursor.transform.localPosition = new Vector3(4 * Step, 0.06f, Step); l.Picture("pipe_view", eye, look, s.fieldOfView); Pose(new PipeRun(7)); cursor.SetActive(false); l.Picture("pipe_room", o + new Vector3(-18f, 13f, -20f), o + Vector3.up, 60f); l.Finish();
        }
    }
}
#endif
