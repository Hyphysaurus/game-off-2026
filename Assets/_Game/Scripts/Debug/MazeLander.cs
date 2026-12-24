#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the marble maze in the bedroom (D-0433). Re-run safe: replaces its own root. Needs the block paints
    /// (Land Stack, D-0431).</summary>
    public static class MazeLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private static readonly Vector3 Middle = new Vector3(10f, 0f, -100f);
        private const float High = 4.6f;

        [MenuItem("Shift Jam/Mini Games/Land Maze (D-0433)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Maze");
            if (!l.Open("Marble Maze (D-0433)")) return;
            var s = l.Settings<MazeSettings>(MazeSettings.ResourceName);
            l.Cue(s, "knock", Sfx + "Toys/Wooden_Toy_Drop_v2.wav"); l.Cue(s, "fall", Sfx + "UI/Error_v2.wav"); l.Cue(s, "done", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Marble maze", "Bedroom");
            float wide = MazeRun.Across * s.cell, deep = MazeRun.Down * s.cell; Vector3 place = l.Free(Middle, new Vector2(wide * 0.5f + 4.5f, deep * 0.5f + 4.5f), 30f, 90f); if (!l.Ok) { l.Finish(); return; } float floor = place.y;   // D-0552: MiniGamePlaces says where
            foreach (Collider c in Physics.OverlapBox(new Vector3(place.x, floor + 15.1f, place.z), new Vector3(wide * 0.5f + 3f, 15f, deep * 0.5f + 3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                l.Fail("in the way: " + c.name + " " + c.bounds);
            l.Check(Mathf.Sin(s.tilt * Mathf.Deg2Rad) * new Vector2(wide, deep).magnitude * 0.5f + 0.9f < High, "a tilted board stays off the floor");
            l.Root.position = place;

            Transform board = l.Child("Board", l.Root, l.Root.position + Vector3.up * High, Quaternion.identity);
            Transform block = Cube(l, "Block", board); if (block == null) { l.Finish(); return; }
            Transform plate = Object.Instantiate(block, board); plate.name = "Plate"; plate.localScale = new Vector3(wide, 0.8f, deep); plate.localPosition = Vector3.down * 0.4f;
            plate.GetComponentInChildren<Renderer>().sharedMaterial = Paint("MazeBoard", new Color(0.93f, 0.8f, 0.6f), 0.2f);
            Transform foot = Object.Instantiate(block, l.Root); foot.name = "Foot"; foot.localScale = new Vector3(7f, High - 0.8f, 7f); foot.localPosition = Vector3.up * ((High - 0.8f) * 0.5f);
            Transform hole = Disc("Hole", board, s.cell * 0.78f, Paint("MazeHole", new Color(0.03f, 0.03f, 0.05f), 0f));
            Transform goal = Disc("Goal", board, s.cell * 0.8f, l.Glow(Art + "AimLight.mat"));
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.name = "Marble"; Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(board, false); ball.transform.localScale = Vector3.one * (s.marble * s.cell * 2f);
            ball.GetComponent<MeshRenderer>().sharedMaterial = Paint("MazeMarble", new Color(0.15f, 0.5f, 0.95f), 0.9f);

            // solid for the toy: a slab where the board is (the board itself moves) and its foot. Under the board it walks, as it looks (D-0561)
            Transform solid = l.Child("Solid", l.Root, l.Root.position, Quaternion.identity); Solids(solid, wide, deep);
            Transform view = l.Child("View", l.Root, board.position + new Vector3(0f, 47f, -27f), Quaternion.identity);
            view.rotation = Quaternion.LookRotation(board.position + Vector3.back * 1.5f - view.position);
            Transform spot = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 5f; box.size = new Vector3(wide + 9f, 10f, deep + 9f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(session, ("leaveDistance", 40f));
            var paints = new Object[] { AssetDatabase.LoadAssetAtPath<Material>(Art + "Block2.mat"), AssetDatabase.LoadAssetAtPath<Material>(Art + "Block5.mat"), AssetDatabase.LoadAssetAtPath<Material>(Art + "Block4.mat"), AssetDatabase.LoadAssetAtPath<Material>(Art + "Block1.mat") };
            l.Check(paints.All(p => p != null), "the block paints are there");
            l.Set(spot.gameObject.AddComponent<MazeGame>(), ("session", session), ("view", view), ("board", board), ("block", block), ("hole", hole), ("goal", goal), ("marble", ball.transform), ("paints", paints));
            l.Check(!Physics.Linecast(view.position, board.position + Vector3.up * 3f, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.collider.transform == solid, "the view of the board is clear");

            Check(l, s);
            // a maze laid out for the picture, gone again after
            var run = new MazeRun(s, 7); var shown = new List<GameObject>();
            for (int y = 0; y < MazeRun.Down; y++) for (int x = 0; x < MazeRun.Across; x++)
                if (run.Wall(x, y))
                {
                    Transform t = Object.Instantiate(block, board); Vector2 at = run.At(new Vector2Int(x, y)); t.localPosition = new Vector3(at.x, s.cell * 0.3f, at.y); t.localScale = new Vector3(s.cell, s.cell * 0.6f, s.cell);
                    bool edge = x == 0 || y == 0 || x == MazeRun.Across - 1 || y == MazeRun.Down - 1; t.GetComponentInChildren<Renderer>().sharedMaterial = (Material)paints[edge ? 0 : 1]; shown.Add(t.gameObject);
                }
            foreach (Vector2Int h in run.Holes) { Transform t = Object.Instantiate(hole, board); Vector2 at = run.At(h); t.localPosition = new Vector3(at.x, 0.03f, at.y); shown.Add(t.gameObject); }
            Vector2 g = run.At(run.Goal); goal.localPosition = new Vector3(g.x, 0.03f, g.y); ball.transform.localPosition = new Vector3(run.Marble.x, s.marble * s.cell, run.Marble.y);
            block.gameObject.SetActive(false); hole.gameObject.SetActive(false);
            board.localRotation = Quaternion.Euler(3f, 0f, -s.tilt);
            l.Picture("maze_view", view.position, board.position + Vector3.back * 1.5f, s.fieldOfView);
            l.Picture("maze_room", l.Root.position + new Vector3(34f, 22f, 40f), l.Root.position + Vector3.up * 2f, 55f);
            board.localRotation = Quaternion.identity;
            foreach (GameObject o in shown) Object.DestroyImmediate(o);
            l.Finish();
        }

        internal static void Solids(Transform solid, float wide, float deep)
        {
            foreach (BoxCollider old in solid.GetComponents<BoxCollider>()) Object.DestroyImmediate(old); solid.localPosition = Vector3.zero;
            var slab = solid.gameObject.AddComponent<BoxCollider>(); slab.center = Vector3.up * High; slab.size = new Vector3(wide, 2f, deep);
            var foot = solid.gameObject.AddComponent<BoxCollider>(); foot.center = Vector3.up * (High * 0.5f); foot.size = new Vector3(7f, High, 7f);
        }

        private static void Check(MiniGameLanding l, MazeSettings s)
        {
            int least = 99, most = 0, shortest = 999, joined = 0;
            for (int seed = 0; seed < 500; seed++)
            {
                var m = new MazeRun(s, seed); least = Mathf.Min(least, m.Holes.Count); most = Mathf.Max(most, m.Holes.Count); shortest = Mathf.Min(shortest, m.Way.Count);
                bool good = true; foreach (Vector2Int c in m.Way) good &= !m.Wall(c.x, c.y) && !m.Holes.Contains(c);
                for (int i = 1; i < m.Way.Count; i++) good &= (m.Way[i] - m.Way[i - 1]).sqrMagnitude == 1;
                if (good) joined++;
            }
            l.Check(joined == 500 && least >= 3, $"500 mazes: {joined} have an open way clear of holes; {least} to {most} holes, the shortest way {shortest} cells");
            foreach (float care in new[] { 1f, 0.55f, 0.3f })
            {
                int won = 0, through = 0; float time = 0f;
                for (int go = 0; go < 40; go++)
                {
                    int left = s.marbles, maze = 0; float t = 0f;
                    while (left > 0 && maze < s.mazes && t < 900f)
                    {
                        var m = new MazeRun(s, go * 10 + maze);
                        while (!m.Done && left > 0 && t < 900f) { m.Tick(1f / 60f, m.Robot(care)); t += 1f / 60f; if (m.Fell) { left--; m.Again(); } }
                        if (m.Done) { maze++; through++; time += t; }
                    }
                    if (maze >= s.mazes) won++;
                }
                l.Say($"a player of haste {1f / care:F1}: wins {won} of 40 goes, {through} mazes");
                if (care == 1f) l.Check(won >= 30, "a careful player wins");
            }
            int wild = 0;
            for (int go = 0; go < 40; go++)
            {
                var m = new MazeRun(s, go); var dice = new System.Random(go); Vector2 stick = Vector2.zero;
                for (int i = 0; i < 60 * 60 && !m.Done && !m.Fell; i++) { if (i % 30 == 0) stick = new Vector2((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 1f); m.Tick(1f / 60f, stick); }
                if (m.Done) wild++;
            }
            l.Check(wild <= 4, $"tilting at random gets through {wild} of 40 mazes");
        }

        private static Transform Cube(MiniGameLanding l, string name, Transform parent)
        {
            Transform block = l.Child(name, parent, parent.position, Quaternion.identity);
            GameObject cube = l.Place(Pack + "Prefabs/Wooden_Toys/Wooden_Cube_01.prefab", block);
            if (cube == null) return null;
            foreach (Component c in cube.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Bounds b = MiniGameLanding.Box(cube.transform);
            cube.transform.localScale = new Vector3(cube.transform.localScale.x / b.size.x, cube.transform.localScale.y / b.size.y, cube.transform.localScale.z / b.size.z);
            cube.transform.position += block.position - MiniGameLanding.Box(cube.transform).center;
            return block;
        }

        private static Transform Disc(string name, Transform parent, float across, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = name; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localScale = new Vector3(across, 0.02f, across);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private static Material Paint(string name, Color c, float smooth)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, Art + name + ".mat"); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m);
            return m;
        }
    }
}
#endif
