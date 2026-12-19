#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands stone skipping on the garden pond (D-0544). Re-run safe: replaces its own root.</summary>
    public static class SkimLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Water = "Assets/ARTnGAME/Toon Effects Maker/Sounds/water/";
        private const float BarLong = 6f;
        private static readonly Vector3 Pile = new Vector3(-3f, 0f, -1.2f), Sign = new Vector3(-4.6f, 0f, -2.6f);

        [MenuItem("Shift Jam/Mini Games/Land Stone Skipping (D-0544)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Skim");
            if (!l.Open("Stone Skipping (D-0544)")) return;
            var s = l.Settings<SkimSettings>(SkimSettings.ResourceName);
            l.Cue(s, "toss", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "skip", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "gold", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "sink", Water + "190085__tran5ient__splash3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Stone skipping", "Garden");
            Mesh torus = Thin();

            // as far as a stone goes that is thrown full and skipped clean every time
            float reach = s.pace.y * 0.7f, first = s.pace.x * 0.7f; for (float v = s.pace.y * s.keepClean; v >= s.sinks; v *= s.keepClean) reach += s.reach * v * s.air * v; l.Say($"the best stone goes {reach:F0} far");
            var pond = new PondShore(l); if (!l.Ok) { l.Finish(); return; }
            Vector3 Eye(Vector3 at, Quaternion turn) => at + turn * new Vector3(3.2f, 5.6f, -6f);
            // the whole way of a stone in view, and level ground for the pile and the flag
            bool Good(Vector3 at, Vector3 way) { Quaternion turn = Quaternion.LookRotation(way); Vector3 from = Eye(at, turn), low = new Vector3(at.x, pond.Level + 0.4f, at.z); foreach (float z in new[] { 3f, 9f, 16f, 26f, 40f }) foreach (float x in new[] { -2f, 2f }) if (!pond.Seen(from, low + turn * new Vector3(x * (1f + z * 0.06f), 0f, z))) return false; foreach (Vector3 p in new[] { Pile, Sign }) if (!Physics.Raycast(at + turn * p + Vector3.up * 10f, Vector3.down, out RaycastHit g, 20f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - at.y) > 0.8f || g.point.y < pond.Level + 0.05f) return false; return true; }
            if (!pond.Find(l, first, reach + 2f, 2f, 35f, new Vector3(440f, 0f, 190f), out Vector3 stand, out Vector3 into, Good)) { l.Fail("no stretch of shore is open enough"); l.Finish(); return; }
            Quaternion facing = Quaternion.LookRotation(into); l.Root.position = stand; l.Say($"the thrower stands at {stand:F0}, {stand.y - pond.Level:F1} over the water, looking {facing.eulerAngles.y:F0}");
            Material slate = l.Paint("SkipSlate", new Color(0.36f, 0.4f, 0.47f), 0.35f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), dark = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), wood = l.Paint("BellWood", new Color(0.5f, 0.31f, 0.18f), 0.15f), blue = l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform Hoop(string name, Transform on, float thin, Material m) { Transform t = l.Child(name, on, on.position, on.rotation); var g = new GameObject("Hoop", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(t, false); g.transform.localScale = new Vector3(1f, thin, 1f); g.GetComponent<MeshFilter>().sharedMesh = torus; g.GetComponent<MeshRenderer>().sharedMaterial = m; return t; }

            float hand = stand.y - pond.Level + 1.4f; Transform line = l.Child("Line", l.Root, new Vector3(stand.x, pond.Level, stand.z), facing);
            Transform stone = l.Child("Stone", line, line.TransformPoint(Vector3.up * hand), facing); Part(PrimitiveType.Sphere, "Body", stone, Vector3.zero, new Vector3(0.95f, 0.3f, 0.75f), slate); Part(PrimitiveType.Sphere, "Vein", stone, Vector3.up * 0.02f, new Vector3(0.97f, 0.1f, 0.3f), white);
            Transform mark = Hoop("Mark", line, 0.4f, white), ring = Hoop("Gold ring", line, 1.2f, gold); ring.GetChild(0).localScale = new Vector3(2.6f, 1.6f, 2.6f);
            Transform[] ripples = Enumerable.Range(0, 8).Select(i => Hoop("Ripple " + (i + 1), line, 0.35f, white)).ToArray();

            // the pile of stones and the flag show the place from afar; they stand beside the thrower
            Transform heap = l.Child("Heap", l.Root, stand, facing); Vector3 Down(Vector3 local) { Vector3 p = heap.TransformPoint(local); return Physics.Raycast(p + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Ignore) ? heap.InverseTransformPoint(hit.point) : local; }
            var lay = new[] { new Vector3(-0.4f, 0.12f, 0.3f), new Vector3(0.4f, 0.12f, 0.5f), new Vector3(0f, 0.12f, -0.5f), new Vector3(-0.1f, 0.4f, 0.2f), new Vector3(0.2f, 0.4f, 0f) }.Select(p => p + Pile).ToArray(); for (int i = 0; i < lay.Length; i++) Part(PrimitiveType.Sphere, "Stone " + (i + 1), heap, Down(lay[i]) + Vector3.up * lay[i].y, new Vector3(1f, 0.32f, 0.8f), i % 2 == 0 ? slate : white).transform.localRotation = Quaternion.Euler(0f, i * 67f, 0f);
            Vector3 foot = Down(Sign); Part(PrimitiveType.Cylinder, "Pole", heap, foot + Vector3.up * 1.7f, new Vector3(0.24f, 1.7f, 0.24f), wood); Part(PrimitiveType.Cube, "Flag", heap, foot + new Vector3(0.8f, 3f, 0f), new Vector3(1.6f, 0.85f, 0.08f), blue); Part(PrimitiveType.Sphere, "Flag stone", heap, foot + new Vector3(0.8f, 3f, 0f), new Vector3(0.7f, 0.3f, 0.2f), white);

            Vector3 eye = Eye(stand, facing), look = line.TransformPoint(new Vector3(0f, 0f, 14f));
            Transform gauge = l.Child("Gauge", line, line.TransformPoint(new Vector3(0f, 3.4f, 17f)), facing); Part(PrimitiveType.Cube, "Back", gauge, Vector3.zero, new Vector3(BarLong + 0.4f, 0.9f, 0.14f), dark); Transform bar = l.Child("Bar", gauge, gauge.TransformPoint(new Vector3(-BarLong * 0.5f, 0f, -0.1f)), facing); Part(PrimitiveType.Cube, "Fill", bar, Vector3.right * 0.5f, new Vector3(1f, 0.6f, 0.06f), gold);
            Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)), play = l.Child("Play", l.Root, stand, facing); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(8f, 6f, 6f); play.gameObject.AddComponent<ClawGameView>(); var session = play.gameObject.AddComponent<MiniGameSession>();
            l.Set(play.gameObject.AddComponent<SkimGame>(), ("session", session), ("view", view), ("line", line), ("stone", stone), ("mark", mark), ("ring", ring), ("ripples", ripples.Cast<Object>().ToArray()), ("bar", bar), ("gauge", gauge.gameObject), ("barLong", BarLong), ("hand", hand));
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            (string name, float off, int hammer)[] hands = { ("0.04 s off", 0.04f, 0), ("0.06 s off", 0.06f, 0), ("0.09 s off", 0.09f, 0), ("never presses", 9f, 0), ("hammers", 0f, 5), ("hammers slower", 0f, 14) };
            foreach (var h in hands)
            {
                int star = 0; float n = 0f, secs = 0f, far = 0f; for (int seed = 0; seed < 300; seed++) { SkimRun r = Play(s, seed, h.off, h.hammer, ref secs, ref far); n += r.Skips / 300f; if (r.Won) star++; }
                l.Say($"{h.name}: the star {star} of 300, {n:F1} skips, {secs / 300f:F0} s a round, farthest {far:F0}"); if (h.off == 0.04f) l.Check(star >= 240, "a good hand wins the star"); if (h.off > 1f || h.hammer > 0) l.Check(star == 0, "that does not"); l.Check(far <= reach + 2f, "every stone stays on the open water");
            }
            stone.localPosition = new Vector3(0f, 1f, 12f); mark.localPosition = new Vector3(0f, 0.08f, 14f); mark.localScale = new Vector3(2.4f, 1f, 2.4f); ring.localPosition = new Vector3(0f, 0.12f, 20f); for (int i = 0; i < ripples.Length; i++) { ripples[i].localPosition = new Vector3(0f, 0.05f, 10f - i * 3f); ripples[i].localScale = new Vector3(1f + i, 1f, 1f + i); ripples[i].gameObject.SetActive(i < 3); } bar.localScale = new Vector3(4f, 1f, 1f);
            l.Picture("skim_view", eye, look, s.fieldOfView); stone.localPosition = Vector3.up * hand; foreach (Transform t in ripples.Append(mark).Append(ring).Append(gauge)) t.gameObject.SetActive(false); bar.localScale = new Vector3(0.001f, 1f, 1f);
            l.Picture("skim_shore", line.TransformPoint(new Vector3(-12f, 10f, -16f)), stand, 60f); l.Finish();
        }

        /// <summary>A thin flat ring, 1 wide, made once.</summary>
        private static Mesh Thin()
        {
            const string At = "Assets/_Game/Art/MiniGames/SkimRing.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(At); if (m != null) return m;
            const int N = 40; m = new Mesh { name = "SkimRing" }; var v = new Vector3[N * 2]; var t = new int[N * 6];
            for (int i = 0; i < N; i++) { float a = i * 2f * Mathf.PI / N; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v[i * 2] = d * 0.43f; v[i * 2 + 1] = d * 0.5f; int n = (i + 1) % N * 2; (t[i * 6], t[i * 6 + 1], t[i * 6 + 2], t[i * 6 + 3], t[i * 6 + 4], t[i * 6 + 5]) = (i * 2, n, i * 2 + 1, i * 2 + 1, n, n + 1); }
            m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, At); return m;
        }

        private static SkimRun Play(SkimSettings s, int seed, float off, int hammer, ref float secs, ref float far)
        {
            var r = new SkimRun(s, seed); var dice = new System.Random(seed + 7); const float Dt = 1f / 60f; float N() => (float)(dice.NextDouble() + dice.NextDouble() + dice.NextDouble() - 1.5) * 2f; float miss = N() * off; int row = -1, tick = 0; float wound = 0f;
            for (float t = 0f; t < 300f && r.Now != SkimRun.State.Over; t += Dt)
            {
                bool held = false; tick++;
                if (r.Now == SkimRun.State.Ready) { wound = 0f; row = -1; held = r.Thrown == 0 || tick % 2 == 0; miss = N() * Mathf.Min(off, 0.2f); }
                else if (r.Now == SkimRun.State.Winding) { wound += Dt; held = wound < s.fill + miss; }
                else if (hammer > 0) held = tick % hammer < hammer / 2;
                else if (r.Now == SkimRun.State.Flying && off < 1f) { if (row != r.InARow) { row = r.InARow; miss = N() * off; } held = r.Touch <= miss && r.Touch > miss - 0.05f; }
                r.Tick(Dt, held); secs += Dt; far = Mathf.Max(far, r.Far);
            }
            return r;
        }
    }
}
#endif
