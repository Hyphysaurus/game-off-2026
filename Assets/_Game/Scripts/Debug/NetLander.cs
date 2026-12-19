#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the butterfly meadow in the garden (D-0536). Re-run safe: replaces its own root.</summary>
    public static class NetLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", MeshPath = "Assets/_Game/Art/MiniGames/NetWing.asset";

        [MenuItem("Shift Jam/Mini Games/Land Butterflies (D-0536)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Net");
            if (!l.Open("Butterflies (D-0536)")) return;
            var s = l.Settings<NetSettings>(NetSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "caught", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Butterflies", "Garden"); float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(new Vector3(560f, lawn, 250f), Vector2.one * (NetRun.Round + 0.5f), 10f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material green = l.Paint("NetMeadow", new Color(0.5f, 0.74f, 0.32f), 0.03f), edge = l.Paint("NetEdge", new Color(0.36f, 0.58f, 0.26f), 0.03f), stem = l.Paint("GearGreen", new Color(0.36f, 0.75f, 0.38f), 0.4f), dark = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f); Material[] kinds = { l.Paint("NetWhite", new Color(0.98f, 0.97f, 0.92f), 0.2f), l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f), l.Paint("NetGold", new Color(1f, 0.74f, 0.1f), 0.5f) }, petals = { l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("YarnBall3", new Color(0.86f, 0.42f, 0.66f), 0.05f), l.Paint("GearYellow", new Color(0.98f, 0.76f, 0.2f), 0.4f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cylinder, "Edge", l.Root, Vector3.up * 0.1f, new Vector3(NetRun.Round * 2f + 0.8f, 0.04f, NetRun.Round * 2f + 0.8f), edge); Part(PrimitiveType.Cylinder, "Meadow", l.Root, Vector3.up * 0.13f, new Vector3(NetRun.Round * 2f, 0.04f, NetRun.Round * 2f), green); Transform middle = l.Child("Middle", l.Root, o + Vector3.up * 0.17f, Quaternion.identity);
            var dice = new System.Random(4); for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = Mathf.Sqrt((i + 0.6f) / 26f) * (NetRun.Round - 0.7f), tall = 0.35f + (float)dice.NextDouble() * 0.35f; Transform f = l.Child("Flower " + (i + 1), middle, middle.TransformPoint(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Stem", f, Vector3.up * tall * 0.5f, new Vector3(0.07f, tall * 0.5f, 0.07f), stem); Part(PrimitiveType.Sphere, "Petals", f, Vector3.up * tall, new Vector3(0.46f, 0.16f, 0.46f), petals[i % petals.Length]); Part(PrimitiveType.Sphere, "Heart", f, Vector3.up * (tall + 0.07f), new Vector3(0.18f, 0.12f, 0.18f), kinds[2]); }
            Mesh wing = Wing(); var flyers = new Transform[NetRun.Count]; var wings = new List<Transform>(); var start = new NetRun(s, 5); for (int i = 0; i < flyers.Length; i++) { Transform t = l.Child("Butterfly " + (i + 1), middle, middle.TransformPoint(start.At[i]), Quaternion.Euler(0f, i * 73f, 0f)); int k = NetRun.Kind(i); Part(PrimitiveType.Capsule, "Body", t, Vector3.zero, new Vector3(0.13f, 0.33f, 0.13f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); foreach (int side in new[] { -1, 1 }) { Transform w = l.Child(side < 0 ? "Left" : "Right", t, t.position, t.rotation); var g = new GameObject("Wing", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(w, false); g.transform.localScale = new Vector3(side * (1f + 0.12f * k), 1f, 1f + 0.12f * k); g.GetComponent<MeshFilter>().sharedMesh = wing; g.GetComponent<MeshRenderer>().sharedMaterial = kinds[k]; w.localRotation = Quaternion.Euler(0f, 0f, side * 25f); wings.Add(w); } flyers[i] = t; }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(NetRun.Round * 2f, 4f, NetRun.Round * 2f); l.Set(play.gameObject.AddComponent<NetGame>(), ("middle", middle), ("flyers", flyers.Cast<Object>().ToArray()), ("wings", wings.Cast<Object>().ToArray()));

            (string name, int kind)[] hands = { ("sprints up, walks the last bit, the best near one", 0), ("always sprints at the nearest", 1), ("walks at the nearest", 2), ("stands still", 3), ("runs about", 4) }; foreach (var h in hands) { int star = 0; float n = 0f, left = 0f; for (int seed = 0; seed < 200; seed++) { NetRun r = Play(s, seed, h.kind); n += r.Points / 200f; left += Mathf.Max(0f, r.Seconds) / 200f; if (r.Won) star++; } l.Say($"{h.name}: the star {star} of 200, {n:F1} points, {left:F0} s left"); if (h.kind == 2) l.Check(star >= 120, "good catching wins the star"); if (h.kind == 1 || h.kind > 2) l.Check(star <= 6, "that does not"); }
            l.Picture("net_view", o + new Vector3(0f, 6f, -15f), o + new Vector3(0f, 1f, -1f), 58f); l.Picture("net_near", flyers[8].position + new Vector3(1.8f, 1.6f, -2.6f), flyers[8].position, 50f); l.Picture("net_room", o + new Vector3(-24f, 16f, -26f), o + Vector3.up, 60f); l.Finish();
        }

        private static NetRun Play(NetSettings s, int seed, int kind)
        {
            var r = new NetRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; Vector2 p = Vector2.zero, v = Vector2.zero, go = Vector2.zero; float think = 0f, top = 7.75f, wander = 0f;
            while (!r.Over)
            {
                if ((think -= Dt) <= 0f)
                {
                    think = 0.15f; go = Vector2.zero; if (kind == 4) { wander += ((float)dice.NextDouble() - 0.5f) * 1.6f; go = p.magnitude > 9f ? -p.normalized : new Vector2(Mathf.Sin(wander), Mathf.Cos(wander)); top = 12.2f; }
                    else if (kind != 3) { float best = float.MaxValue, far = 0f; for (int i = 0; i < NetRun.Count; i++) { if (!r.There(i)) continue; var a = new Vector2(r.At[i].x, r.At[i].z); float d = (a - p).magnitude, cost = kind == 0 ? (d + 1.5f) / Mathf.Sqrt(s.worth[NetRun.Kind(i)]) : d; if (cost < best) { best = cost; far = d; go = (a + r.Pace[i] * Mathf.Min(0.3f, d / 14f) - p).normalized; } } top = kind == 1 || (kind == 0 && (far > 5.5f || far < 2.5f)) ? 12.2f : 7.75f; }
                }
                v = Vector2.MoveTowards(v, go * top, 60f * Dt); p += v * Dt; r.Tick(Dt, new Vector3(p.x, 0f, p.y), v.magnitude);
            }
            return r;
        }

        /// <summary>A right wing lying flat from x = 0 out, both sides drawn: a big part ahead, a small one behind.</summary>
        private static Mesh Wing()
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath); if (old != null) return old; Vector2[] line = { new Vector2(0.03f, 0.12f), new Vector2(0.3f, 0.46f), new Vector2(0.62f, 0.5f), new Vector2(0.72f, 0.3f), new Vector2(0.58f, 0.06f), new Vector2(0.4f, -0.02f), new Vector2(0.5f, -0.16f), new Vector2(0.46f, -0.36f), new Vector2(0.28f, -0.42f), new Vector2(0.03f, -0.14f) }; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            foreach (int side in new[] { 1, -1 }) { int first = v.Count; v.Add(new Vector3(0.22f, 0f, 0.04f)); n.Add(Vector3.up * side); foreach (Vector2 p in line) { v.Add(new Vector3(p.x, 0f, p.y)); n.Add(Vector3.up * side); } for (int i = 0; i < line.Length; i++) { int a = first + 1 + i, b = first + 1 + (i + 1) % line.Length; t.Add(first); t.Add(side > 0 ? a : b); t.Add(side > 0 ? b : a); } }
            var m = new Mesh { name = "NetWing" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, MeshPath); return m;
        }
    }
}
#endif
