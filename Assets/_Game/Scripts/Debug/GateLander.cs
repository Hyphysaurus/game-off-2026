#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the hallway run (D-0474): walks the floor, sets the gates on it and measures the way. Re-run safe.</summary>
    public static class GateLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Step = 2f, Open = 2.4f;
        private static readonly Rect Hall = Rect.MinMaxRect(-58f, -194f, 279f, -142f);

        [MenuItem("Shift Jam/Mini Games/Land Hallway Run (D-0474)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Gate");
            if (!l.Open("Hallway Run (D-0474)")) return;
            var s = l.Settings<GateSettings>(GateSettings.ResourceName);
            l.Cue(s, "start", Sfx + "Toys/Locomotive_Whistle_v1.wav"); l.Cue(s, "through", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Hallway run", "Hallway");
            l.Root.position = l.Free(new Vector3(0f, 0f, -168f), new Vector2(4f, 4f), 12f, 60f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;
            var floor = new Dictionary<Vector2Int, Vector3>(); foreach (Vector3 p in l.Walk(o, Step, 330f, 0.5f, 0.6f)) if (Hall.Contains(new Vector2(p.x, p.z))) floor[Cell(o, p)] = p;
            if (!l.Check(floor.Count > 400, floor.Count + " places of the hallway's floor can be walked to")) { l.Finish(); return; }
            // room for a gate: free all round it
            var roomy = floor.Where(f => { for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (!floor.ContainsKey(f.Key + new Vector2Int(x, z))) return false; return true; }).Select(f => f.Value).ToList();
            float east = roomy.Max(p => p.x); l.Say($"the floor goes from x {roomy.Min(p => p.x):F0} to {east:F0}");
            var at = new List<Vector3>(); float[] share = { 0.2f, 0.45f, 0.7f, 0.97f, 0.75f, 0.5f, 0.22f }; for (int i = 0; i < share.Length; i++) { var want = new Vector3(Mathf.Lerp(o.x, east, share[i]), o.y, i % 2 == 0 ? Hall.yMin + 8f : Hall.yMax - 8f); at.Add(roomy.OrderBy(p => (p - want).sqrMagnitude).First()); } at.Add(o);

            var way = new List<Vector3> { o }; float length = 0f; for (int i = 0; i < at.Count; i++) { List<Vector3> leg = Way(floor, o, i == 0 ? o : at[i - 1], at[i]); if (!l.Check(leg != null, $"gate {i + 1} at ({at[i].x:F0}, {at[i].z:F0}) can be reached")) { l.Finish(); return; } way.AddRange(leg.Skip(1)); } for (int i = 1; i < way.Count; i++) length += (way[i] - way[i - 1]).magnitude; l.Say($"the way round is {length:F0} long; the star's time is {GateRun.StarTime(s, length):F0} s");

            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f);
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pad.name = "Pad"; Object.DestroyImmediate(pad.GetComponent<Collider>()); pad.transform.SetParent(l.Root, false); pad.transform.localPosition = Vector3.up * 0.04f; pad.transform.localScale = new Vector3(5f, 0.04f, 5f); pad.GetComponent<MeshRenderer>().sharedMaterial = gold;
            // beside the pad at all times, so that it is found
            foreach (int side in new[] { -1, 1 }) { Transform flag = l.Child("Flag", l.Root, o + new Vector3(0f, 0f, side * 3.4f), Quaternion.identity); Transform pole = l.Block("Pole", flag); pole.localPosition = Vector3.up * 2.6f; pole.localScale = new Vector3(0.25f, 5.2f, 0.25f); Transform cloth = l.Block("Cloth", flag); cloth.localPosition = new Vector3(0.95f, 4.5f, 0f); cloth.localScale = new Vector3(1.7f, 1.2f, 0.1f); cloth.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f); }
            var gates = new Object[at.Count]; for (int i = 0; i < at.Count; i++)
            {
                Vector3 along = at[i] - (i == 0 ? o : at[i - 1]); along.y = 0f; Transform g = l.Child("Gate " + (i + 1), l.Root, at[i], Quaternion.LookRotation(along)); void Part(string name, Vector3 p, Vector3 size) { Transform t = l.Block(name, g); t.localPosition = p; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = i == 0 ? gold : white; }
                Part("Post", new Vector3(-Open, 2.4f, 0f), new Vector3(0.4f, 4.8f, 0.4f)); Part("Post", new Vector3(Open, 2.4f, 0f), new Vector3(0.4f, 4.8f, 0.4f)); Part("Bar", new Vector3(0f, 4.9f, 0f), new Vector3(Open * 2f + 0.4f, 0.5f, 0.4f)); gates[i] = g;
            }
            Transform pointer = l.Child("Pointer", l.Root, at[0] + Vector3.up * 6.2f, Quaternion.identity); l.Fit(Pack + "Prefabs/Wooden_Toys/Wooden_Cone_01.prefab", pointer, new Vector3(1.1f, 1.5f, 1.1f)); foreach (Renderer r in pointer.GetComponentsInChildren<Renderer>()) r.sharedMaterial = gold; pointer.rotation = Quaternion.Euler(180f, 0f, 0f);
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(7f, 6f, 7f);
            l.Set(play.gameObject.AddComponent<GateGame>(), ("gates", gates), ("length", length), ("pointer", pointer), ("next", gold), ("later", white));

            string[] names = { "sprints", "sprints, with pauses", "only walks", "sprints past the fourth gate" }; float[] speed = { 12.2f, 12.2f, 7.75f, 12.2f }; var run = new GateRun[4];
            for (int k = 0; k < 4; k++) { run[k] = Play(s, at.ToArray(), way, length, speed[k], k == 1, k == 3 ? 3 : -1); l.Say($"{names[k]}: {(run[k].Done ? run[k].Time.ToString("F0") + " s" : "stopped at gate " + (run[k].Next + 1))}"); }
            l.Check(run[0].InTime && run[1].InTime, "sprinting wins the star"); l.Check(!run[2].InTime && run[2].Done && !run[3].Done, "walking or leaving out a gate does not");
            l.Picture("gate_pad", o + new Vector3(-13f, 6f, -8f), o + new Vector3(6f, 2f, 0f), 55f); l.Picture("gate_hall", o + new Vector3(-14f, 22f, 0f), o + new Vector3(60f, 0f, 0f), 60f); Vector3 far = at[3]; l.Picture("gate_end", far + new Vector3(-30f, 14f, 0f), far, 55f);
            foreach (Object g in gates) ((Transform)g).gameObject.SetActive(false); pointer.gameObject.SetActive(false); l.Finish();
        }

        private static Vector2Int Cell(Vector3 o, Vector3 p) => new Vector2Int(Mathf.RoundToInt((p.x - o.x) / Step), Mathf.RoundToInt((p.z - o.z) / Step));

        /// <summary>The shortest way over the floor, pulled straight where the floor allows it.</summary>
        private static List<Vector3> Way(Dictionary<Vector2Int, Vector3> floor, Vector3 o, Vector3 from, Vector3 to)
        {
            Vector2Int a = Cell(o, from), b = Cell(o, to); var far = new Dictionary<Vector2Int, float> { [a] = 0f }; var was = new Dictionary<Vector2Int, Vector2Int>(); var open = new SortedSet<(float d, int x, int y)> { (0f, a.x, a.y) };
            while (open.Count > 0)
            {
                var (d, x, y) = open.Min; open.Remove(open.Min); var p = new Vector2Int(x, y); if (p == b) break;
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    var q = p + new Vector2Int(i, j); if (q == p || !floor.ContainsKey(q) || !floor.ContainsKey(p + new Vector2Int(i, 0)) || !floor.ContainsKey(p + new Vector2Int(0, j))) continue; float n = d + (i != 0 && j != 0 ? 1.4142f : 1f);
                    if (far.TryGetValue(q, out float old)) { if (old <= n + 0.0001f) continue; open.Remove((old, q.x, q.y)); } far[q] = n; was[q] = p; open.Add((n, q.x, q.y));
                }
            }
            if (!far.ContainsKey(b)) return null; var cells = new List<Vector2Int> { b }; while (cells[cells.Count - 1] != a) cells.Add(was[cells[cells.Count - 1]]); cells.Reverse();
            bool Clear(Vector2Int p, Vector2Int q) { float n = Mathf.Ceil((q - p).magnitude * 4f); for (int i = 0; i <= n; i++) { Vector2 m = Vector2.Lerp(p, q, i / Mathf.Max(1f, n)); if (!floor.ContainsKey(Vector2Int.RoundToInt(m))) return false; } return true; }
            var way = new List<Vector3> { floor[a] }; for (int i = 0; i < cells.Count - 1;) { int j = cells.Count - 1; while (j > i + 1 && !Clear(cells[i], cells[j])) j--; way.Add(floor[cells[j]]); i = j; }
            return way;
        }

        private static GateRun Play(GateSettings s, Vector3[] gates, List<Vector3> way, float length, float speed, bool pauses, int without)
        {
            var run = new GateRun(s, gates, length); const float Dt = 1f / 60f; int to = 1; Vector3 at = way[0];
            for (int n = 0; !run.Over; n++)
            {
                if (!pauses || n % 240 >= 60) for (float go = speed * Dt; to < way.Count && go > 0f;) { float left = (way[to] - at).magnitude, step = Mathf.Min(go, left); at = Vector3.MoveTowards(at, way[to], step); go -= step; if (left <= step + 0.0001f) to++; }
                run.Tick(Dt, without >= 0 && run.Next == without ? at + Vector3.up * 9f : at);   // over the top of that gate is not through it
            }
            return run;
        }
    }
}
#endif
