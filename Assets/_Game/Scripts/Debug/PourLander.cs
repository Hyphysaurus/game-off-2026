#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands ring sorting in the bedroom (D-0519). Re-run safe: replaces its own root.</summary>
    public static class PourLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", MeshPath = "Assets/_Game/Art/MiniGames/PourRing.asset";
        private const float High = 0.9f, Wide = 15.6f, Deep = 3.6f, Apart = 2.1f;

        [MenuItem("Shift Jam/Mini Games/Land Ring Sorting (D-0519)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Pour");
            if (!l.Open("Ring Sorting (D-0519)")) return;
            var s = l.Settings<PourSettings>(PourSettings.ResourceName); l.Cue(s, "take", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "put", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "board", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Ring sorting", "Bedroom"); l.Root.position = l.Free(new Vector3(0f, 0f, 30f), new Vector2(Wide * 0.5f + 2.5f, Deep * 0.5f + 2.5f), 18f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material[] colours = { l.Paint("FloodRed", new Color(0.9f, 0.25f, 0.27f), 0.3f), l.Paint("FloodYellow", new Color(0.98f, 0.82f, 0.27f), 0.3f), l.Paint("FloodGreen", new Color(0.22f, 0.6f, 0.32f), 0.3f), l.Paint("FloodBlue", new Color(0.18f, 0.33f, 0.78f), 0.3f), l.Paint("FloodSky", new Color(0.72f, 0.9f, 0.97f), 0.3f) }; Material pale = l.Paint("PourPeg", new Color(0.94f, 0.82f, 0.62f), 0.2f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Mesh ring = Ring();
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High + 0.2f, Deep); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Transform top = l.Child("Top", l.Root, o + Vector3.up * High, Quaternion.identity); Transform[] pegs = Enumerable.Range(0, PourRun.MostPegs).Select(i => { Transform t = l.Child("Peg " + (i + 1), top, top.TransformPoint(new Vector3((i - (PourRun.MostPegs - 1) * 0.5f) * Apart, 0f, 0.2f)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Stick", t, Vector3.up * 1.2f, new Vector3(0.42f, 1.2f, 0.42f), pale); Part(PrimitiveType.Sphere, "Tip", t, Vector3.up * 2.4f, Vector3.one * 0.42f, pale); return t; }).ToArray();
            Transform[] rings = Enumerable.Range(0, PourRun.MostColours * PourRun.Holds).Select(i => { var g = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(top, false); g.GetComponent<MeshFilter>().sharedMesh = ring; g.GetComponent<MeshRenderer>().sharedMaterial = colours[i / PourRun.Holds]; return g.transform; }).ToArray(); GameObject cursor = Part(PrimitiveType.Cube, "Cursor", top, new Vector3(0f, 0.14f, 0.2f), new Vector3(Apart - 0.1f, 0.06f, 2.2f), gold);

            Vector3 eye = o + new Vector3(0f, 8.5f, -19f), look = o + new Vector3(0f, High + 1.5f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 5f, 5f, Deep + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<PourGame>(), ("session", session), ("view", view), ("pegs", pegs.Cast<Object>().ToArray()), ("rings", rings.Cast<Object>().ToArray()), ("cursor", cursor.transform), ("apart", Apart));

            foreach (int colours2 in s.boards) { int ok = 0, luck = 0; float way = 0f; double slow = 0; for (int seed = 0; seed < 100; seed++) { var clock = System.Diagnostics.Stopwatch.StartNew(); var r = new PourRun(colours2, seed); slow = System.Math.Max(slow, clock.Elapsed.TotalMilliseconds); var plan = r.Solve(40000); if (plan != null) { foreach (var m in plan) r.Move(m.from, m.to); if (r.Done) ok++; way += plan.Count / 100f; } r.Again(); var dice = new System.Random(seed); for (int t = 0; t < 400 && !r.Done && !r.Stuck; t++) r.Move(dice.Next(r.Pegs), dice.Next(r.Pegs)); if (r.Done) luck++; } l.Say($"{colours2} colours: a way of {way:F0} moves on average, at random done {luck} of 100, a board takes at most {slow:F0} ms to make in the editor"); l.Check(ok == 100, "each of 100 boards can be done"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var show = new PourRun(5, 3); var used = new int[PourRun.MostColours]; for (int p = 0; p < show.Pegs; p++) for (int i = 0; i < show.On[p].Count; i++) { int c = show.On[p][i]; rings[c * PourRun.Holds + used[c]++].localPosition = pegs[p].localPosition + Vector3.up * (p == 1 && i == 3 ? 2.9f : 0.35f + i * 0.5f); } cursor.transform.localPosition = new Vector3(pegs[1].localPosition.x, 0.14f, 0.2f); l.Picture("pour_view", eye, look, s.fieldOfView); cursor.SetActive(false); l.Picture("pour_room", o + new Vector3(-18f, 14f, -20f), o + Vector3.up, 60f); l.Finish();
        }

        /// <summary>A round ring lying flat, its middle at the pivot.</summary>
        private static Mesh Ring()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath); if (mesh != null) return mesh; const int Around = 24, Thick = 10; const float Big = 0.6f, Small = 0.25f; var v = new Vector3[Around * Thick]; var n = new Vector3[v.Length]; var t = new int[v.Length * 6];
            for (int a = 0; a < Around; a++) for (int b = 0; b < Thick; b++) { float u = a * 2f * Mathf.PI / Around, w = b * 2f * Mathf.PI / Thick; var side = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u)); int i = a * Thick + b; n[i] = side * Mathf.Cos(w) + Vector3.up * Mathf.Sin(w); v[i] = side * Big + n[i] * Small; int a2 = (a + 1) % Around * Thick, b2 = (b + 1) % Thick, k = i * 6; t[k] = i; t[k + 1] = a * Thick + b2; t[k + 2] = a2 + b; t[k + 3] = a2 + b; t[k + 4] = a * Thick + b2; t[k + 5] = a2 + b2; }
            mesh = new Mesh { name = "PourRing", vertices = v, normals = n, triangles = t }; mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, MeshPath); return mesh;
        }
    }
}
#endif
