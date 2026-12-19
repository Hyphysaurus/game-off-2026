#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the ice slide in the playroom (D-0504). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class IceLander
    {
        private const string Figure = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Full_Body/Snowman_001.prefab", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.5f, High = 1.1f;
        private const int N = 9;

        [MenuItem("Shift Jam/Mini Games/Land Ice Slide (D-0504)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Ice");
            if (!l.Open("Ice Slide (D-0504)")) return;
            var s = l.Settings<IceSettings>(IceSettings.ResourceName); l.Cue(s, "slide", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "again", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "board", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Ice slide", "Playroom"); float wide = N * Step; l.Root.position = l.Free(new Vector3(600f, 0f, -190f), Vector2.one * (wide * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material ice = l.Paint("IceFloor", new Color(0.72f, 0.89f, 0.98f), 0.85f), line = l.Paint("IceLine", new Color(0.56f, 0.77f, 0.92f), 0.6f), cube = l.Paint("IceBlock", new Color(0.27f, 0.52f, 0.82f), 0.8f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f + 0.1f); wood.localScale = new Vector3(wide + 1.2f, High - 0.4f, wide + 1.2f); Part(PrimitiveType.Cube, "Ice", board, Vector3.up * (High - 0.2f), new Vector3(wide, 0.4f, wide), ice); for (int i = 1; i < N; i++) { float at = (i - N * 0.5f) * Step; Part(PrimitiveType.Cube, "Line", board, new Vector3(at, High, 0f), new Vector3(0.05f, 0.01f, wide), line); Part(PrimitiveType.Cube, "Line", board, new Vector3(0f, High, at), new Vector3(wide, 0.01f, 0.05f), line); }
            foreach (int side in new[] { -1, 1 }) { Part(PrimitiveType.Cube, "Edge", board, new Vector3(side * (wide * 0.5f + 0.2f), High + 0.1f, 0f), new Vector3(0.4f, 0.4f, wide + 0.8f), cube); Part(PrimitiveType.Cube, "Edge", board, new Vector3(0f, High + 0.1f, side * (wide * 0.5f + 0.2f)), new Vector3(wide + 0.8f, 0.4f, 0.4f), cube); }
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 1.2f, High, wide + 1.2f); Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(N - 1) * 0.5f * Step, High, -(N - 1) * 0.5f * Step), Quaternion.identity);
            var runs = s.boards.Select(b => new IceRun(b)).ToList(); int most = runs.Max(r => r.Blocks.Count()); var blocks = new Object[most]; for (int i = 0; i < most; i++) { Transform t = l.Child("Block", corner, corner.position, Quaternion.identity); Part(PrimitiveType.Cube, "Cube", t, Vector3.up * 0.5f, new Vector3(Step * 0.88f, 1f, Step * 0.88f), cube); t.gameObject.SetActive(false); blocks[i] = t; }
            Transform hole = l.Child("Hole", corner, corner.position + Vector3.up * 0.015f, Quaternion.identity); Part(PrimitiveType.Cylinder, "Rim", hole, Vector3.zero, new Vector3(Step * 0.92f, 0.01f, Step * 0.92f), gold); Part(PrimitiveType.Cylinder, "Dark", hole, Vector3.up * 0.01f, new Vector3(Step * 0.74f, 0.01f, Step * 0.74f), black);
            Transform figure = l.Child("Figure", corner, corner.position, Quaternion.identity); GameObject body = l.Place(Figure, figure); if (body == null) { l.Finish(); return; } foreach (Component c in body.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Animator || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c);
            Bounds box = MiniGameLanding.Box(body.transform); body.transform.localScale *= Mathf.Min(Step * 1.35f / box.size.y, Step * 0.95f / Mathf.Max(box.size.x, box.size.z)); box = MiniGameLanding.Box(body.transform); body.transform.position += figure.position - new Vector3(box.center.x, box.min.y, box.center.z); l.Say($"the figure is {box.size:F1}");

            Vector3 eye = o + new Vector3(0f, 18f, -12.5f), look = o + new Vector3(0f, High, -0.3f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(wide + 5f, 5f, wide + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<IceGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("figure", figure), ("hole", hole), ("blocks", blocks));

            int was = 0; for (int i = 0; i < runs.Count; i++) { int few = runs[i].Fewest(), known = new[] { 4, 6, 8, 10, 12 }[Mathf.Min(i, 4)]; l.Check(runs[i].Across == N && runs[i].Deep == N && few == known && few > was, $"board {i + 1} can be done with {few} slides"); was = few; l.Check(Stuck(runs[i]) == 0, $"board {i + 1}: no place it can stop at leaves no way on"); int by = 0; for (int seed = 0; seed < 200; seed++) { var r = new IceRun(s.boards[i]); var dice = new System.Random(seed); while (!r.Done && r.Slides < 40) r.Slide(IceRun.Ways[dice.Next(4)]); if (r.Done) by++; } l.Say($"board {i + 1}: 40 slides at random get in {by} of 200 times"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            int n = 0; foreach (Vector2Int b in runs[0].Blocks) { var t = (Transform)blocks[n++]; t.gameObject.SetActive(true); t.localPosition = new Vector3(b.x * Step, 0f, b.y * Step); } figure.localPosition = new Vector3(runs[0].Start.x * Step, 0f, runs[0].Start.y * Step); hole.localPosition = new Vector3(runs[0].Hole.x * Step, 0.015f, runs[0].Hole.y * Step); figure.localRotation = Quaternion.Euler(0f, 180f, 0f);
            l.Picture("ice_view", eye, look, s.fieldOfView); l.Picture("ice_room", o + new Vector3(-18f, 13f, -21f), o + Vector3.up, 60f); l.Finish();
        }

        /// <summary>How many places it can come to from which the hole cannot be reached any more (then only starting again helps).</summary>
        private static int Stuck(IceRun run)
        {
            var seen = new HashSet<Vector2Int> { run.Start }; var next = new Queue<Vector2Int>(); next.Enqueue(run.Start); while (next.Count > 0) { Vector2Int at = next.Dequeue(); if (at == run.Hole) continue; foreach (Vector2Int w in IceRun.Ways) { Vector2Int to = run.Ends(at, w); if (seen.Add(to)) next.Enqueue(to); } }
            var good = new HashSet<Vector2Int> { run.Hole }; bool more = true; while (more) { more = false; foreach (Vector2Int at in seen) if (!good.Contains(at) && IceRun.Ways.Any(w => good.Contains(run.Ends(at, w)))) { good.Add(at); more = true; } } return seen.Count(at => !good.Contains(at));
        }
    }
}
#endif
