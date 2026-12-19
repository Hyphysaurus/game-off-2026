#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the steady hand wire in the bedroom (D-0509). Re-run safe: replaces its own root.</summary>
    public static class WireLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Steady Hand (D-0509)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Wire");
            if (!l.Open("Steady Hand (D-0509)")) return;
            var s = l.Settings<WireSettings>(WireSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "touch", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Steady hand", "Bedroom"); const float Long = 16f; l.Root.position = l.Free(new Vector3(-40f, 0f, -70f), new Vector2(Long * 0.5f + 2f, 3.5f), 16f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), copper = l.Paint("WireCopper", new Color(0.88f, 0.5f, 0.25f), 0.75f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            MeshFilter Shape(string name, Transform on, Material m) { var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshRenderer>().sharedMaterial = m; return g.AddComponent<MeshFilter>(); }
            Part(PrimitiveType.Cube, "Foot", l.Root, new Vector3(0f, 0.35f, 0f), new Vector3(Long + 1.6f, 0.7f, 2.4f), blue); Part(PrimitiveType.Cube, "Back", l.Root, new Vector3(0f, 3.8f, 1f), new Vector3(Long + 1.6f, 6.4f, 0.2f), white); var solid = l.Root.gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, 3.5f, 0.6f); solid.size = new Vector3(Long + 1.6f, 7f, 1.2f);
            Transform zero = l.Child("Wire", l.Root, o + new Vector3(-Long * 0.5f, 0.7f, -0.3f), Quaternion.identity); MeshFilter wire = Shape("Bent wire", zero, copper); foreach (Vector2 end in new[] { s.bends[0], s.bends[s.bends.Length - 1] }) Part(PrimitiveType.Cylinder, "Post", zero, new Vector3(end.x, end.y * 0.5f, 0f), new Vector3(0.3f, end.y * 0.5f + 0.1f, 0.3f), end.x > 1f ? gold : blue);
            Transform ring = l.Child("Ring", wire.transform, wire.transform.position, Quaternion.identity); MeshFilter shape = Shape("Shape", ring, red); GameObject spark = Part(PrimitiveType.Sphere, "Spark", ring, Vector3.zero, Vector3.one * 0.5f, gold);

            Vector3 eye = o + new Vector3(0f, 5.2f, -17f), look = o + new Vector3(0f, 3.8f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 2.5f, -2f); area.size = new Vector3(Long + 4f, 5f, 8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<WireGame>(), ("session", session), ("view", view), ("wire", wire), ("ring", ring), ("ringShape", shape), ("spark", spark));

            Vector2[] line = WireRun.Smooth(s.bends); float tight = float.MaxValue, low = float.MaxValue, top = 0f; for (int i = 0; i < line.Length; i++) { low = Mathf.Min(low, line[i].y); top = Mathf.Max(top, line[i].y); for (int j = i + 40; j < line.Length; j++) tight = Mathf.Min(tight, (line[i] - line[j]).magnitude); } l.Say($"the wire is {line.Length * 0.05f:F0} long, {low:F1} to {top:F1} high"); l.Check(tight > s.free * 2f + 0.5f && low > s.free + 0.3f && top < 6f, $"it is nowhere nearer than {tight:F1} to another part of itself");
            string[] names = { "a calm hand, slow", "a calm hand, quick", "a shaky hand, slow", "straight to the end" }; for (int k = 0; k < names.Length; k++) { int star = 0; float n = 0f, time = 0f; for (int seed = 0; seed < 200; seed++) { WireRun r = Play(s, seed, k); n += r.Touches / 200f; time += r.Time / 200f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} touches, {time:F0} s"); if (k == 0) l.Check(star >= 170, "a calm slow hand wins the star"); if (k == 3) l.Check(star == 0, "the straight way does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, o + new Vector3(0f, 3.8f, -0.8f), ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            wire.sharedMesh = WireRun.WireMesh(s); shape.sharedMesh = WireRun.RingMesh(s.free + 0.16f); var show = new WireRun(s); while (show.Done < 0.22f) show.Tick(1f / 60f, show.Along * 3f + (show.Line[Mathf.Min(show.Near + 4, show.Line.Length - 1)] - show.At) * 8f); WireGame.Pose(ring, show); spark.SetActive(false); l.Picture("wire_view", eye, look, s.fieldOfView); l.Picture("wire_near", o + new Vector3(-6f, 5f, -6f), o + new Vector3(-4f, 4.4f, 0f), 45f); l.Picture("wire_room", o + new Vector3(-17f, 13f, -22f), o + Vector3.up * 2f, 60f);
            WireGame.Pose(ring, new WireRun(s)); Mesh a = wire.sharedMesh, b = shape.sharedMesh; wire.sharedMesh = null; shape.sharedMesh = null; Object.DestroyImmediate(a); Object.DestroyImmediate(b); l.Finish();
        }

        private static WireRun Play(WireSettings s, int seed, int kind)
        {
            var run = new WireRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; float pace = kind == 1 ? 6f : 2.6f, shakes = kind == 2 ? 1f : 0.3f, late = 0.18f; Vector2 shake = Vector2.zero; var seen = new System.Collections.Generic.Queue<Vector2>();
            while (!run.Over && run.Time < 200f)
            {
                // the hand goes where the wire went a moment ago
                shake += new Vector2((float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f) * (shakes * 1.26f) - shake * (4f * Dt); Vector2 goal = run.Line[Mathf.Min(run.Near + 7 + Mathf.RoundToInt(pace * late / 0.05f), run.Line.Length - 1)], want = kind == 3 ? run.Line[run.Line.Length - 1] - run.At : goal - run.At; seen.Enqueue(want.normalized * pace); Vector2 go = seen.Count > Mathf.RoundToInt(late / Dt) ? seen.Dequeue() : Vector2.zero; if (run.Held) { seen.Clear(); go = Vector2.zero; } run.Tick(Dt, go + (kind == 3 ? Vector2.zero : shake));
            }
            return run;
        }
    }
}
#endif
