#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the box pushing in the kitchen (D-0460) and solves every board. Re-run safe: replaces its own root.</summary>
    public static class PushLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Box = "Assets/_Imports/ithappy/Playroom/Prefabs/Boxes/Cardboard_Box_01.prefab";
        private const float Side = 3f, High = 2.5f;   // higher than the toy jumps

        [MenuItem("Shift Jam/Mini Games/Land Box Pushing (D-0460)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Push");
            if (!l.Open("Box Pushing (D-0460)")) return;
            var s = l.Settings<PushSettings>(PushSettings.ResourceName);
            l.Cue(s, "shove", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "mark", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Box pushing", "Downstairs");
            PushRun[] boards = s.boards.Select(b => new PushRun(b)).ToArray(); PushRun first = boards[0]; int nx = first.Across, nz = first.Deep;
            l.Check(boards.All(b => b.Across == nx && b.Deep == nz && b.Door == first.Door && b.Door >= 0 && b.Wall.SequenceEqual(first.Wall)), "every board has the same walls and way in"); l.Check(boards.All(b => b.Boxes.Count == b.Mark.Count(m => m)), "a mark for every box"); if (!l.Ok) { l.Finish(); return; }
            for (int i = 0; i < boards.Length; i++) { int n = Fewest(s.boards[i], out int seen); l.Say($"board {i + 1}: {boards[i].Boxes.Count} boxes, {n} pushes at the fewest ({seen} positions looked at)"); l.Check(n > 0, "it can be done"); }

            var wish = new Vector3(628f, 0f, -290f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(nx * Side * 0.5f + 1f, nz * Side * 0.5f + 2.5f), 20f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;
            Vector3 Mid(int i) => o + new Vector3((i % nx + 0.5f - nx * 0.5f) * Side, 0f, (i / nx + 0.5f - nz * 0.5f) * Side);
            Transform mat = l.Block("Floor", l.Root); mat.position = o + Vector3.up * 0.03f; mat.localScale = new Vector3(nx * Side, 0.06f, nz * Side); mat.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("StatueMat", new Color(0.36f, 0.55f, 0.42f), 0.1f);
            for (int i = 0; i < nx * nz; i++)
            {
                if (!first.Wall[i]) continue; Transform w = l.Child("Wall", l.Root, Mid(i) + Vector3.up * (High * 0.5f), Quaternion.identity); l.Fit("Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/Wooden_Cube_0" + (1 + (i % nx + i / nx) % 2) + ".prefab", w, new Vector3(Side, High, Side)); w.gameObject.AddComponent<BoxCollider>().size = new Vector3(Side, High, Side);
            }
            int most = boards.Max(b => b.Boxes.Count); var boxes = new Object[most]; var marks = new Object[most]; Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); int[] spots = Enumerable.Range(0, nx * nz).Where(i => first.Mark[i]).ToArray();
            for (int i = 0; i < most; i++)
            {
                Transform t = l.Child("Box " + (i + 1), l.Root, i < first.Boxes.Count ? Mid(first.Boxes[i]) : o, Quaternion.identity), look = l.Child("Look", t, t.position + Vector3.up * (High * 0.5f + 0.05f), Quaternion.identity); if (l.Fit(Box, look, new Vector3(Side - 0.3f, High - 0.1f, Side - 0.3f)) == null) { l.Finish(); return; }
                foreach (Component c in look.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
                var box = t.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.up * (High * 0.5f); box.size = new Vector3(Side - 0.2f, High, Side - 0.2f); t.gameObject.SetActive(i < first.Boxes.Count); boxes[i] = t;
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = "Mark"; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(l.Root, false); d.transform.position = (i < spots.Length ? Mid(spots[i]) : o) + Vector3.up * 0.09f; d.transform.localScale = new Vector3(2.4f, 0.02f, 2.4f); d.GetComponent<MeshRenderer>().sharedMaterial = gold; d.SetActive(i < spots.Length); marks[i] = d.transform;
            }
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 3f, -1.5f); area.size = new Vector3(nx * Side, 6f, nz * Side + 3f);
            l.Set(play.gameObject.AddComponent<PushGame>(), ("boxes", boxes), ("marks", marks), ("side", Side));
            l.Picture("push_in", o + new Vector3(3f, 24f, -22f), o, 50f); l.Picture("push_room", o + new Vector3(-30f, 34f, -40f), o, 60f);
            l.Finish();
        }

        /// <summary>The fewest pushes that do it, walking only where the toy can, or -1.</summary>
        private static int Fewest(string board, out int seen)
        {
            var b0 = new PushRun(board); int cells = b0.Wall.Length; (int x, int y)[] ways = { (1, 0), (-1, 0), (0, 1), (0, -1) };
            var run = new PushRun(board);
            bool[] Reach(List<int> boxes, int from) { var r = new bool[cells]; var q = new Queue<int>(); q.Enqueue(from); r[from] = true; while (q.Count > 0) { int a = q.Dequeue(); foreach (var w in ways) { int n = run.Next(a, w.x, w.y); if (n >= 0 && !r[n] && !run.Wall[n] && !boxes.Contains(n)) { r[n] = true; q.Enqueue(n); } } } return r; }
            string Key(List<int> boxes, bool[] r) => string.Join(",", boxes.OrderBy(v => v)) + "/" + System.Array.IndexOf(r, true);
            var open = new Queue<(List<int> boxes, int at, int n)>(); open.Enqueue((new List<int>(run.Boxes), run.Door, 0)); var known = new HashSet<string> { Key(run.Boxes, Reach(run.Boxes, run.Door)) }; seen = 0;
            while (open.Count > 0)
            {
                var (boxes, at, n) = open.Dequeue(); seen++; if (boxes.All(v => run.Mark[v])) return n; bool[] r = Reach(boxes, at);
                for (int c = 0; c < cells; c++) if (r[c]) foreach (var w in ways)
                {
                    run.Boxes.Clear(); run.Boxes.AddRange(boxes); int box = run.Pushable(c, w.x, w.y, out int to); if (box < 0) continue;
                    var moved = new List<int>(boxes); int was = moved[box]; moved[box] = to; if (known.Add(Key(moved, Reach(moved, was)))) open.Enqueue((moved, was, n + 1));
                }
            }
            return -1;
        }
    }
}
#endif
