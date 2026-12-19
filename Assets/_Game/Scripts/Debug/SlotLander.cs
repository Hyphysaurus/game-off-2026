#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the slot car track in the kitchen (D-0468). Re-run safe: replaces its own root and its road's mesh.</summary>
    public static class SlotLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Road = "Assets/_Game/Art/MiniGames/SlotRoad.asset";

        [MenuItem("Shift Jam/Mini Games/Land Slot Race (D-0468)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Slot");
            if (!l.Open("Slot Race (D-0468)")) return;
            var s = l.Settings<SlotSettings>(SlotSettings.ResourceName);
            l.Cue(s, "count", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "go", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "lap", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "flewOff", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Slot race", "Downstairs"); float width = s.points.Max(p => Mathf.Abs(p.x)) + 2.4f, deep = s.points.Max(p => Mathf.Abs(p.y)) + 2.4f;
            var wish = new Vector3(560f, 0f, -70f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(width, deep), 26f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform track = l.Child("Track", l.Root, o + Vector3.up * 0.12f, Quaternion.identity); track.gameObject.AddComponent<MeshFilter>().sharedMesh = Mesh(s);
            track.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f) };
            SlotLane one = new SlotLane(s, s.lane), two = new SlotLane(s, -s.lane); float a = Alone(s, one, 0.9f), b = Alone(s, two, 0.9f); bool left = a < b; l.Say($"the left lane is {one.Length:F0} long, a good driver needs {a:F2} s a lap; the right one {two.Length:F0}, {b:F2} s; the player gets the {(left ? "left" : "right")} one");
            SlotLane mine = left ? one : two, theirs = left ? two : one; var cars = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                Vector2 at = (i == 0 ? mine : theirs).At(0f, out Vector2 way); Transform c = l.Child(i == 0 ? "Blue car (the player)" : "Red car", l.Root, track.TransformPoint(new Vector3(at.x, 0f, at.y)), Quaternion.identity); cars[i] = c;
                GameObject g = l.Place(Car(i == 0 ? "Car_02" : "Car_06"), c); if (g == null) { l.Finish(); return; }
                foreach (Component x in g.GetComponentsInChildren<Component>().Where(x => x is Collider || x is Rigidbody).OrderBy(x => x is Rigidbody ? 1 : 0)) Object.DestroyImmediate(x);
                Bounds big = MiniGameLanding.Box(g.transform); if (big.size.x > big.size.z) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * g.transform.rotation; big = MiniGameLanding.Box(g.transform); g.transform.localScale *= 2.5f / big.size.z; big = MiniGameLanding.Box(g.transform); g.transform.position += c.position - new Vector3(big.center.x, big.min.y, big.center.z);
                c.rotation = Quaternion.LookRotation(new Vector3(way.x, 0f, way.y));
            }
            Transform line = l.Block("Start", l.Root); Vector2 start = SlotLane.Line(s.points, 0f)[0]; line.position = track.TransformPoint(new Vector3(start.x - 1.6f, 0.03f, start.y)); line.localScale = new Vector3(0.5f, 0.05f, s.lane * 4f); line.GetComponentInChildren<Renderer>().sharedMaterial = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");

            Vector3 eye = o + new Vector3(0f, 33f, -26f), look = o + new Vector3(0f, 0f, -0.5f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * 4f, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(width * 1.9f, 6f, deep * 1.5f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<SlotGame>(), ("session", session), ("view", view), ("track", track), ("cars", cars), ("left", left));

            string[] names = { "lets go in good time", "a little careful", "very careful", "never lets go", "presses on and off" }; var won = new int[names.Length];
            for (int kind = 0; kind < names.Length; kind++) { float time = 0f, falls = 0f; for (int seed = 0; seed < 100; seed++) { SlotRun r = Play(s, mine, theirs, seed, kind); time += r.Time / 100f; falls += r.Cars[0].Falls / 100f; if (r.First == 0) won[kind]++; } l.Say($"{names[kind]}: won {won[kind]} of 100, the race took {time:F1} s, flew off {falls:F1} times"); }
            l.Check(won[0] >= 70, "good driving wins the star"); l.Check(won[2] <= 10 && won[3] == 0 && won[4] <= 10, "neither creeping nor flooring it does");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            l.Picture("slot_view", eye, look, s.fieldOfView); l.Picture("slot_low", o + new Vector3(-24f, 9f, -24f), o + new Vector3(-6f, 0f, -4f), 55f);
            l.Finish();
        }

        private static string Car(string name) => AssetDatabase.FindAssets(name + " t:Prefab", new[] { Pack + "Prefabs" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith("/" + name + ".prefab")) ?? name;

        private static float Alone(SlotSettings s, SlotLane lane, float nerve) { var r = new SlotRun(s, lane, lane); for (int i = 0; i < 20000 && r.Laps(0) < s.laps && r.First < 0; i++) r.Tick(1f / 60f, SlotRun.Presses(s, lane, r.Cars[0], nerve)); return r.Time / Mathf.Max(0.01f, Mathf.Min(s.laps, r.Laps(0))); }

        /// <summary>A player's hand: sees the bend, but a moment late and never quite the same.</summary>
        private static SlotRun Play(SlotSettings s, SlotLane mine, SlotLane theirs, int seed, int kind)
        {
            var run = new SlotRun(s, mine, theirs); var dice = new System.Random(seed); var late = new Queue<bool>(); for (int i = 0; i < 7; i++) late.Enqueue(false); float nerve = 0.9f, next = 0f; bool flip = false;
            for (int i = 0; i < 30000 && run.First < 0; i++)
            {
                if ((next -= 1f / 60f) <= 0f) { next = 0.6f; float r = (float)dice.NextDouble(); nerve = kind == 0 ? 0.84f + r * 0.12f : kind == 1 ? 0.74f + r * 0.12f : 0.5f + r * 0.1f; flip = !flip; }
                late.Enqueue(kind == 3 || (kind == 4 ? flip : SlotRun.Presses(s, mine, run.Cars[0], nerve))); run.Tick(1f / 60f, late.Dequeue());
            }
            return run;
        }

        /// <summary>The road, its white edges and its two slots, laid flat along the line.</summary>
        private static Mesh Mesh(SlotSettings s)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(Road); bool fresh = m == null; if (fresh) m = new Mesh { name = "SlotRoad" }; else m.Clear();
            var v = new List<Vector3>(); var parts = new[] { new List<int>(), new List<int>(), new List<int>() }; float edge = s.lane * 2f;
            void Strip(int part, float from, float to, float high)
            {
                Vector2[] a = SlotLane.Line(s.points, to), b = SlotLane.Line(s.points, from); int n = a.Length, first = v.Count; for (int i = 0; i < n; i++) { v.Add(new Vector3(a[i].x, high, a[i].y)); v.Add(new Vector3(b[i].x, high, b[i].y)); }
                for (int i = 0; i < n; i++) { int p = first + i * 2, q = first + (i + 1) % n * 2; parts[part].AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 }); }
            }
            Strip(0, -edge, edge, 0f); Strip(1, -edge - 0.18f, -edge, 0.02f); Strip(1, edge, edge + 0.18f, 0.02f); foreach (int side in new[] { -1, 1 }) Strip(2, side * s.lane - 0.09f, side * s.lane + 0.09f, 0.02f);
            m.SetVertices(v); m.subMeshCount = 3; for (int i = 0; i < 3; i++) m.SetTriangles(parts[i], i); m.SetNormals(v.Select(_ => Vector3.up).ToList()); m.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(m, Road); else EditorUtility.SetDirty(m); return m;
        }
    }
}
#endif
