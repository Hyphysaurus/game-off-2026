#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the paint mixing (D-0532). Re-run safe: replaces its own root.</summary>
    public static class MixLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/Prefabs/Stationery/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Paint Mixing (D-0532)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Mix");
            if (!l.Open("Paint Mixing (D-0532)")) return;
            var s = l.Settings<MixSettings>(MixSettings.ResourceName); l.Cue(s, "drop", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "empty", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "round", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float High = 0.9f, Wide = 14.5f, Deep = 10.5f; float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f); (string room, Vector3 wish)[] rooms = { ("Garden", new Vector3(560f, lawn, 140f)), ("Playroom", new Vector3(400f, 0f, 40f)), ("Bedroom", new Vector3(60f, 0f, 60f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, new Vector2(Wide * 0.5f + 1.8f, Deep * 0.5f + 1.8f), 18f, 200f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Paint mixing", room); Vector3 o = l.Root.position;

            Material paper = l.Paint("SpotCloth", new Color(0.86f, 0.9f, 0.82f), 0.05f), plain = l.Paint("MixPaint", Color.white, 0.55f), rim = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform table = l.Child("Table", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High, Deep); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Transform top = l.Child("Top", l.Root, o + Vector3.up * (High - 0.06f), Quaternion.identity); Part(PrimitiveType.Cube, "Paper", top, new Vector3(0f, 0f, 1.9f), new Vector3(Wide - 1f, 0.12f, 5.6f), paper); MeshRenderer Dish(string name, float x, float wide) { Part(PrimitiveType.Cylinder, name + " rim", top, new Vector3(x, 0.14f, 2.2f), new Vector3(wide + 0.5f, 0.12f, wide + 0.5f), rim); return Part(PrimitiveType.Cylinder, name, top, new Vector3(x, 0.2f, 2.2f), new Vector3(wide, 0.1f, wide), plain).GetComponent<MeshRenderer>(); }
            // near together, so that the eye can hold one against the other
            MeshRenderer target = Dish("Target", -2.35f, 3.9f), bowl = Dish("Bowl", 2.35f, 3.9f); int most = s.drops.Max(); MeshRenderer[] drops = Enumerable.Range(0, most).Select(i => Part(PrimitiveType.Cylinder, "Drop " + (i + 1), top, new Vector3(2.35f + (i - (most - 1) * 0.5f) * 0.85f, 0.1f, -0.35f), new Vector3(0.66f, 0.06f, 0.66f), plain).GetComponent<MeshRenderer>()).ToArray();
            string[] kinds = { "Paint_Red_01", "Paint_Yellow_01", "Paint_Blue_01", "Paint_White_01", "Paint_Black_01" }; Transform row = l.Child("Pots", top, top.TransformPoint(new Vector3(0f, 0.04f, -3f)), Quaternion.identity); var pots = new Transform[kinds.Length]; for (int i = 0; i < kinds.Length; i++)
            {
                Transform t = l.Child(kinds[i], row, row.TransformPoint(new Vector3((i - 2) * 2.6f, 0f, 0f)), Quaternion.identity); GameObject g = l.Place(Pack + kinds[i] + ".prefab", t); if (g == null) { l.Finish(); return; } foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c); Bounds b = MiniGameLanding.Box(g.transform); if (i == 0) l.Say($"a pot is {b.size:F2} as it comes"); g.transform.localScale *= Mathf.Min(1.9f / Mathf.Max(b.size.x, b.size.z), 1.9f / b.size.y); b = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z); pots[i] = t;
            }
            GameObject cursor = Part(PrimitiveType.Cylinder, "Cursor", row, new Vector3(-5.2f, 0.06f, 0f), new Vector3(2.5f, 0.03f, 2.5f), gold);
            Vector3 look = o + new Vector3(0f, High, 0f), eye = look + new Vector3(0f, 12.5f, -9.5f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 3.6f, 5f, Deep + 3.6f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<MixGame>(), ("session", session), ("view", view), ("pots", pots.Cast<Object>().ToArray()), ("target", target), ("bowl", bowl), ("drops", drops.Cast<Object>().ToArray()), ("cursor", cursor.transform));

            List<int[]>[] ways = Enumerable.Range(0, most + 1).Select(n => All(s.paints.Length, n)).ToArray(); int wide2 = 0, deals = 0; for (int seed = 0; seed < 200; seed++) { var r = new MixRun(s, seed); while (!r.Over) { deals++; if (ways[r.Drops].Count(w => MixRun.Far(MixRun.Colour(s, w), r.Target) <= s.near) > 1) wide2++; foreach (int p in Enumerable.Range(0, r.Answer.Length).SelectMany(i => Enumerable.Repeat(i, r.Answer[i])).ToArray()) r.Drop(p); if (r.In != 0 && !r.Won) { l.Fail("an answer does not fit"); break; } } } l.Say($"{wide2} of {deals} colours can be made in more than one way");
            (string name, float off, float each)[] eyes = { ("a good eye", 0.05f, 0.8f), ("a fair eye", 0.12f, 1f), ("a poor eye", 0.3f, 1f), ("any pot", 99f, 0.5f) }; foreach (var e in eyes) { int star = 0; float n = 0f, left = 0f; for (int seed = 0; seed < 200; seed++) { MixRun r = Play(s, seed, ways, e.off, e.each); n += r.Round / 200f; left += Mathf.Max(0f, r.Seconds) / 200f; if (r.Won) star++; } l.Say($"{e.name}: the star {star} of 200, {n:F1} colours, {left:F0} s left"); if (e.off < 0.1f) l.Check(star >= 160, "a good eye wins the star"); if (e.off > 1f) l.Check(star <= 6, "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); var show = new MixRun(s, 3); var block = new MaterialPropertyBlock(); void Paint(MeshRenderer r, Color c) { block.SetColor("_BaseColor", c); r.SetPropertyBlock(block); } Paint(target, show.Target); Paint(bowl, MixRun.Colour(s, new[] { 1, 2, 0, 0, 0 })); for (int i = 0; i < drops.Length; i++) Paint(drops[i], i < 3 ? s.paints[i == 0 ? 0 : 1] : new Color(0.85f, 0.85f, 0.83f)); l.Picture("mix_view", eye, look, s.fieldOfView); cursor.SetActive(false); l.Picture("mix_room", o + new Vector3(-16f, 12f, -18f), o + Vector3.up, 60f); foreach (MeshRenderer r in drops.Concat(new[] { target, bowl })) r.SetPropertyBlock(null); l.Finish();
        }

        private static List<int[]> All(int pots, int drops) { var all = new List<int[]>(); var now = new int[pots]; void Go(int i, int left) { if (i == pots - 1) { now[i] = left; all.Add((int[])now.Clone()); return; } for (int n = 0; n <= left; n++) { now[i] = n; Go(i + 1, left - n); } } Go(0, drops); return all; }
        /// <summary>Picks the mix that looks most like the colour, seen not quite right, and takes another when it was wrong.</summary>
        private static MixRun Play(MixSettings s, int seed, List<int[]>[] ways, float off, float each)
        {
            var r = new MixRun(s, seed); var dice = new System.Random(seed + 9); float N() => (float)(dice.NextDouble() + dice.NextDouble() + dice.NextDouble() - 1.5) * 2f; int round = -1; var tried = new HashSet<int>();
            while (!r.Over) { if (r.Waits) { r.Tick(0.1f); continue; } if (round != r.Round) { round = r.Round; tried.Clear(); } r.Tick(off > 1f ? 0.2f : 2f); List<int[]> all = ways[r.Drops]; int best = dice.Next(all.Count); if (off < 1f) { float near = float.MaxValue; for (int i = 0; i < all.Count; i++) { if (tried.Contains(i)) continue; float d = MixRun.Far(MixRun.Colour(s, all[i]), r.Target) + Mathf.Abs(N()) * off; if (d < near) { near = d; best = i; } } tried.Add(best); } for (int p = 0; p < all[best].Length; p++) for (int n = 0; n < all[best][p] && !r.Over && round == r.Round; n++) { r.Tick(each); r.Drop(p); } }
            return r;
        }
    }
}
#endif
