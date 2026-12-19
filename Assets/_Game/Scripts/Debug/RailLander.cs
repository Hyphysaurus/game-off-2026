#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the rail puzzle in the bedroom (D-0472). Re-run safe: replaces its own root and its two rail meshes.</summary>
    public static class RailLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float Step = 3f, High = 0.8f;

        [MenuItem("Shift Jam/Mini Games/Land Rail Puzzle (D-0472)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Rail");
            if (!l.Open("Rail Puzzle (D-0472)")) return;
            var s = l.Settings<RailSettings>(RailSettings.ResourceName);
            l.Cue(s, "turn", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "joined", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Rail puzzle", "Bedroom"); float wide = RailRun.Side * Step;
            l.Root.position = l.Free(new Vector3(40f, 0f, -30f), new Vector2(wide * 0.5f + 6f, wide * 0.5f + 3f), 22f, 160f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform board = l.Child("Board", l.Root, o, Quaternion.identity); Material tile = l.Paint("RailTile", new Color(0.46f, 0.66f, 0.42f), 0.15f), edge = l.Paint("RailEdge", new Color(0.36f, 0.54f, 0.33f), 0.15f), dark = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), sleeper = l.Paint("RailSleeper", new Color(0.46f, 0.31f, 0.2f), 0.2f), gold = l.Glow(Art + "AimLight.mat");
            void Part(string name, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, board); t.localPosition = at; t.localScale = size; if (m != null) t.GetComponentInChildren<Renderer>().sharedMaterial = m; }
            Part("Wood", Vector3.up * (High * 0.5f - 0.1f), new Vector3(wide + 11f, High - 0.2f, wide + 1.4f), null); Part("Grass", Vector3.up * (High - 0.15f), new Vector3(wide, 0.3f, wide), tile); for (int i = 1; i < RailRun.Side; i++) { float p = (i - RailRun.Side * 0.5f) * Step; Part("Line", new Vector3(p, High, 0f), new Vector3(0.08f, 0.03f, wide), edge); Part("Line", new Vector3(0f, High, p), new Vector3(wide, 0.03f, 0.08f), edge); }
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 11f, High, wide + 1.4f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(RailRun.Side - 1) * 0.5f * Step, High + 0.03f, -(RailRun.Side - 1) * 0.5f * Step), Quaternion.identity); Mesh straight = Rails("RailStraight", false), bend = Rails("RailBend", true);
            var pieces = new Object[RailRun.Cells]; for (int i = 0; i < pieces.Length; i++) { Transform t = l.Child("Piece " + (i + 1), corner, corner.position + new Vector3(i % RailRun.Side * Step, 0f, i / RailRun.Side * Step), Quaternion.identity); var f = t.gameObject.AddComponent<MeshFilter>(); f.sharedMesh = straight; t.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { dark, sleeper }; pieces[i] = f; }
            Transform Toy(string prefab, string name, float size) { Transform t = l.Child(name, corner, corner.position, Quaternion.identity); GameObject g = l.Place(Pack + "Prefabs/Toys/" + prefab + ".prefab", t); if (g == null) return t; foreach (ParticleSystem smoke in g.GetComponentsInChildren<ParticleSystem>(true)) if (smoke != null) Object.DestroyImmediate(smoke.gameObject); foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c); Bounds b = MiniGameLanding.Box(g.transform); if (b.size.x > b.size.z) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * g.transform.rotation; b = MiniGameLanding.Box(g.transform); g.transform.localScale *= size / b.size.z; b = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z); return t; }
            Transform train = Toy("Train_Locomotive_01", "Train", 2.7f), station = Toy("Train_Station_01", "Station", 5f); train.localPosition = new Vector3(-1.1f * Step, 0.04f, 0f); station.localPosition = new Vector3((RailRun.Side + 0.15f) * Step, -0.1f, 0f);
            GameObject cursor = GameObject.CreatePrimitive(PrimitiveType.Cube); cursor.name = "Cursor"; Object.DestroyImmediate(cursor.GetComponent<Collider>()); cursor.transform.SetParent(corner, false); cursor.transform.localScale = new Vector3(Step * 0.96f, 0.02f, Step * 0.96f); cursor.transform.localPosition = Vector3.up * 0.005f; cursor.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f);

            Vector3 eye = o + new Vector3(0f, 25f, -17f), look = o + new Vector3(0f, High, -0.6f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(wide + 14f, 6f, wide + 6f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<RailGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("pieces", pieces), ("straight", straight), ("bend", bend), ("plain", dark), ("joined", gold), ("train", train), ("station", station), ("cursor", cursor.transform));

            bool good = true; string sizes = ""; foreach (int length in s.lengths) { int low = 99, high = 0; for (int seed = 0; seed < 400; seed++) { var r = new RailRun(length, seed); good &= !r.Done && r.Line.Count >= length; low = Mathf.Min(low, r.Line.Count); high = Mathf.Max(high, r.Line.Count); foreach (int c in r.Line) for (int n = r.Needs(c); n > 0 && !r.Done; n--) r.TurnOne(c); good &= r.Done; } sizes += $" {low}-{high}"; }
            l.Check(good, "1200 boards: none begins solved, every one can be solved, lines of" + sizes + " pieces");
            string[] names = { "sees the line, quick", "sees the line, slow", "turns pieces anyhow" }; float[] think = { 2.2f, 6f, 0.3f }; var won = new int[3]; for (int kind = 0; kind < 3; kind++) { float sum = 0f; for (int seed = 0; seed < 100; seed++) { float left = Play(s, seed, kind, think[kind]); if (left > 0f) { won[kind]++; sum += left; } } l.Say($"{names[kind]}: all boards in time {won[kind]} of 100" + (won[kind] > 0 ? $", {sum / won[kind]:F0} s left" : "")); }
            l.Check(won[0] >= 80 && won[1] <= 40 && won[2] <= 2, "seeing it wins the star, turning anyhow does not");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            void Show(RailRun r) { for (int i = 0; i < pieces.Length; i++) { var f = (MeshFilter)pieces[i]; f.sharedMesh = r.Bend[i] ? bend : straight; f.transform.localRotation = Quaternion.Euler(0f, r.Turn[i] * 90f, 0f); f.GetComponent<MeshRenderer>().sharedMaterials = new[] { r.Joined.Contains(i) ? gold : dark, sleeper }; } train.localPosition = new Vector3(-1.1f * Step, 0.04f, r.From * Step); train.localRotation = Quaternion.Euler(0f, 90f, 0f); station.localPosition = new Vector3(station.localPosition.x, station.localPosition.y, r.To * Step); }
            var show = new RailRun(s.lengths[1], 5); Show(show); cursor.transform.localPosition = new Vector3(2f * Step, 0.005f, 2f * Step); l.Picture("rail_start", eye, look, s.fieldOfView); foreach (int c in show.Line) for (int n = show.Needs(c); n > 0 && !show.Done; n--) show.TurnOne(c); Show(show); l.Picture("rail_done", eye, look, s.fieldOfView); Show(new RailRun(s.lengths[0], 1)); cursor.SetActive(false); l.Picture("rail_room", o + new Vector3(-26f, 20f, -28f), o, 60f);
            l.Finish();
        }

        /// <summary>Seconds left at the end, 0 if it was too late. Looks at each board first, then a moment for every press.</summary>
        private static float Play(RailSettings s, int seed, int kind, float think)
        {
            float left = s.seconds; var dice = new System.Random(seed);
            for (int b = 0; b < s.lengths.Length; b++)
            {
                var r = new RailRun(s.lengths[b], seed * 10 + b); if (kind < 2) { left -= think * 3f; foreach (int c in r.Line) { if (r.Done) break; left -= think * 0.2f; for (int n = r.Needs(c); n > 0 && !r.Done; n--) { r.TurnOne(c); left -= think * 0.12f; } } }
                else while (!r.Done && left > 0f) { r.TurnOne(dice.Next(RailRun.Cells)); left -= think; }
                if (!r.Done || left <= 0f) return 0f; left += s.more;
            }
            return left;
        }

        /// <summary>A pair of rails on sleepers, flat: straight from below to above, or a quarter circle from above to the right.</summary>
        private static Mesh Rails(string name, bool bend)
        {
            string path = Art + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool fresh = m == null; if (fresh) m = new Mesh { name = name }; else m.Clear(); const float H = Step * 0.5f, Gauge = 0.42f; const int Steps = 12;
            var v = new List<Vector3>(); var parts = new[] { new List<int>(), new List<int>() };
            // a point on the line and its right hand side; t from 0 to 1
            void At(float t, out Vector3 p, out Vector3 right) { if (!bend) { p = new Vector3(0f, 0f, Mathf.Lerp(-H, H, t)); right = Vector3.right; return; } float a = Mathf.PI + Mathf.PI * 0.5f * t; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); p = new Vector3(H, 0f, H) + d * H; right = d; }
            void Quad(int part, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int i = v.Count; v.AddRange(new[] { a, b, c, d }); bool up = Vector3.Cross(b - a, c - a).y > 0f; parts[part].AddRange(up ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 }); }
            for (int i = 0; i < Steps; i++) { At(i / (float)Steps, out Vector3 p, out Vector3 r); At((i + 1f) / Steps, out Vector3 q, out Vector3 w); foreach (int side in new[] { -1, 1 }) Quad(0, p + r * (side * Gauge - 0.09f) + Vector3.up * 0.07f, q + w * (side * Gauge - 0.09f) + Vector3.up * 0.07f, q + w * (side * Gauge + 0.09f) + Vector3.up * 0.07f, p + r * (side * Gauge + 0.09f) + Vector3.up * 0.07f); }
            int ties = bend ? 4 : 5; for (int i = 0; i < ties; i++) { At((i + 0.5f) / ties, out Vector3 p, out Vector3 r); Vector3 along = Vector3.Cross(r, Vector3.up) * 0.13f; Quad(1, p - r * 0.68f - along + Vector3.up * 0.04f, p - r * 0.68f + along + Vector3.up * 0.04f, p + r * 0.68f + along + Vector3.up * 0.04f, p + r * 0.68f - along + Vector3.up * 0.04f); }
            m.SetVertices(v); m.subMeshCount = 2; for (int i = 0; i < 2; i++) m.SetTriangles(parts[i], i); m.SetNormals(v.Select(_ => Vector3.up).ToList()); m.RecalculateBounds(); if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
        }
    }
}
#endif
