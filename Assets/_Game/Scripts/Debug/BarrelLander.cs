#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the barrel hill (D-0539). Re-run safe: replaces its own root.</summary>
    public static class BarrelLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", MeshPath = "Assets/_Game/Art/MiniGames/BarrelLane";
        private const float Landing = 1.5f, Foot = 0.3f;

        [MenuItem("Shift Jam/Mini Games/Land Barrel Hill (D-0539)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Barrel");
            if (!l.Open("Barrel Hill (D-0539)")) return;
            var s = l.Settings<BarrelSettings>(BarrelSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bend", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            float halfX = BarrelRun.HalfX + Landing, halfZ = BarrelRun.Lanes * BarrelRun.Lane * 0.5f, lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f); (string room, Vector3 wish)[] rooms = { ("Garden", new Vector3(400f, lawn, 240f)), ("Playroom", new Vector3(560f, 0f, 60f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, new Vector2(halfX + 1f, halfZ + 1.4f), 22f, 240f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Barrel hill", room); Vector3 o = l.Root.position;

            Material road = l.Paint("BarrelRoad", new Color(0.91f, 0.74f, 0.48f), 0.05f), road2 = l.Paint("BarrelRoadTwo", new Color(0.82f, 0.62f, 0.38f), 0.05f), bend = l.Paint("BarrelBend", new Color(0.5f, 0.72f, 0.42f), 0.05f), oak = l.Paint("CraneCrate", new Color(0.72f, 0.47f, 0.25f), 0.1f), hoop = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform hill = l.Child("Hill", l.Root, o + Vector3.up * Foot, Quaternion.identity);
            // each lane is solid down to the ground, and so is the landing at its upper end; the foot has one at its start
            void Solid(string name, float xa, float ya, float xb, float yb, float z, Material m) { Mesh mesh = Wedge(name, xa, ya, xb, yb, BarrelRun.Lane); var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)); g.transform.SetParent(hill, false); g.transform.localPosition = new Vector3(0f, 0f, z); g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = m; var c = g.GetComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true; }
            for (int i = 0; i < BarrelRun.Lanes; i++) { Vector3 a = i == 0 ? BarrelRun.Bend(0) : BarrelRun.Bend(i) + Vector3.forward * BarrelRun.Lane, b = BarrelRun.Bend(i + 1); bool right = b.x > a.x; Solid("Lane " + (i + 1), right ? a.x : b.x, right ? a.y : b.y, right ? b.x : a.x, right ? b.y : a.y, b.z, i % 2 == 0 ? road : road2); float s1 = Mathf.Sign(b.x), x0 = s1 > 0f ? b.x : b.x - Landing; Solid("Bend " + (i + 1), x0, b.y, x0 + Landing, b.y, b.z, bend); if (i + 1 < BarrelRun.Lanes) Solid("Bend " + (i + 1) + " far", x0, b.y, x0 + Landing, b.y, b.z + BarrelRun.Lane, bend); } Solid("Foot", -BarrelRun.HalfX - Landing, 0f, -BarrelRun.HalfX, 0f, BarrelRun.Bend(0).z, bend);
            Vector3 top = BarrelRun.Bend(BarrelRun.Lanes); Transform flag = l.Child("Flag", hill, hill.TransformPoint(top + new Vector3(Mathf.Sign(top.x) * 1.1f, 0f, 0.9f)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Pole", flag, Vector3.up * 1.6f, new Vector3(0.12f, 1.6f, 0.12f), white); Part(PrimitiveType.Cube, "Cloth", flag, new Vector3(-0.65f, 2.75f, 0f), new Vector3(1.2f, 0.75f, 0.06f), red);
            Transform[] barrels = Enumerable.Range(0, BarrelRun.Most).Select(i => { Transform t = l.Child("Barrel " + (i + 1), hill, hill.position, Quaternion.identity); float big = BarrelRun.Big * 2f; void Round(string name, float z, float w, float wide, Material m) => Part(PrimitiveType.Cylinder, name, t, new Vector3(0f, 0f, z), new Vector3(w, wide, w), m).transform.localRotation = Quaternion.Euler(90f, 0f, 0f); Round("Wood", 0f, big * 0.94f, 0.88f, oak); foreach (float z in new[] { -0.62f, 0.62f }) Round("Hoop", z, big, 0.07f, hoop); foreach (float z in new[] { -0.88f, 0.88f }) Part(PrimitiveType.Cube, "Lid", t, new Vector3(0f, 0f, z), new Vector3(0.62f, 0.2f, 0.04f), hoop); return t; }).ToArray();

            // stand anywhere about the foot and press E
            Transform play = l.Child("Play", l.Root, o + new Vector3(-BarrelRun.HalfX + 1f, 0f, -halfZ - 0.6f), Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 1.6f; area.size = new Vector3(5.5f, 3.2f, 4.4f); Part(PrimitiveType.Cube, "Mat", play, new Vector3(-0.2f, 0.06f, -0.3f), new Vector3(3.4f, 0.1f, 1.7f), l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat")); l.Set(play.gameObject.AddComponent<BarrelGame>(), ("hill", hill), ("barrels", barrels.Cast<Object>().ToArray()));

            Physics.SyncTransforms(); bool walks = true; for (float far = 0.3f; far < BarrelRun.Length - 0.2f; far += 0.5f) { Vector3 p = hill.TransformPoint(BarrelRun.Point(far)); walks &= Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit under, 4f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(under.point.y - p.y) < 0.35f && under.collider.transform.IsChildOf(l.Root) && !Physics.CheckCapsule(p + Vector3.up * 0.95f, p + Vector3.up * 3.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore); } l.Check(walks, "the road has ground under it all the way and nothing in it");
            (string name, float off, float pace)[] hands = { ("jumps well, 0.04 s off", 0.04f, 7.75f), ("0.1 s off", 0.1f, 7.75f), ("0.1 s off, sprints", 0.1f, 12.2f), ("0.2 s off", 0.2f, 7.75f), ("never jumps", 9f, 7.75f), ("never jumps, sprints", 9f, 12.2f) }; foreach (var h in hands) { int star = 0; float left = 0f, hits = 0f; for (int seed = 0; seed < 200; seed++) { BarrelRun r = Play(s, seed, h.off, h.pace, out int n); if (r.Won) star++; left += Mathf.Max(0f, r.Seconds) / 200f; hits += n / 200f; } l.Say($"{h.name}: the star {star} of 200, {left:F0} s left, hit {hits:F1} times"); if (h.off == 0.04f) l.Check(star >= 190, "jumping well wins the star"); if (h.off > 1f) l.Check(star <= 4, "that does not"); }
            var show = new BarrelRun(s, 4); for (int i = 0; i < 300; i++) show.Tick(0.02f, Vector3.down * 99f); BarrelGame.Show(show, barrels); l.Picture("barrel_view", o + new Vector3(-3f, 11f, -20f), o + Vector3.up * 6f, 58f); l.Picture("barrel_toy", hill.TransformPoint(BarrelRun.Point(21f)) + new Vector3(5.5f, 2.6f, -0.4f), hill.TransformPoint(BarrelRun.Point(27f)) + Vector3.up, 60f); foreach (Transform b in barrels) b.gameObject.SetActive(false); l.Picture("barrel_room", o + new Vector3(-24f, 17f, -26f), o + Vector3.up * 4f, 60f); l.Finish();
        }

        /// <summary>One toy that runs up the middle of the road and jumps when the next barrel is near; it lands before it jumps again.</summary>
        private static BarrelRun Play(BarrelSettings s, int seed, float off, float pace, out int hits)
        {
            var r = new BarrelRun(s, seed); var dice = new System.Random(seed + 9); hits = 0; const float Dt = 1f / 60f; float at = 0f, high = 0f, up = 0f, wrong = 0f, stun = 0f; float[] bends = Enumerable.Range(0, BarrelRun.Lanes).Select(i => i == 0 ? 0f : i * ((BarrelRun.Length + BarrelRun.Lane) / BarrelRun.Lanes) - BarrelRun.Lane).ToArray(); bool air = false;
            while (!r.Over)
            {
                if ((stun -= Dt) < 0f) at = Mathf.Min(BarrelRun.Length, at + pace * Dt); if (air) { up -= (up > 0f ? 25f : 37.5f) * Dt; high += up * Dt; if (high <= 0f) { high = 0f; air = false; } }
                else if (off < 1f) { float near = r.At.Where(a => a > at - 0.3f).DefaultIfEmpty(99f).Min() - at; if (near < (pace + s.speed) * (0.33f + wrong)) { air = true; up = 10f; wrong = ((float)(dice.NextDouble() + dice.NextDouble()) - 1f) * 2f * off; } }
                if (r.Tick(Dt, BarrelRun.Point(at) + Vector3.up * high) == BarrelRun.Event.Hit) { hits++; at = bends[r.Bends]; high = 0f; air = false; stun = 0.35f; }
            }
            return r;
        }

        /// <summary>A solid with a sloping top from (xa, ya) to (xb, yb), straight down to the foot.</summary>
        private static Mesh Wedge(string name, float xa, float ya, float xb, float yb, float deep)
        {
            string path = MeshPath + name.Replace(" ", "") + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool made = m == null; if (made) m = new Mesh(); else m.Clear(); m.name = "Barrel" + name; float d = deep * 0.5f; var v = new List<Vector3>(); var t = new List<int>(); void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 e) { int i = v.Count; v.AddRange(new[] { a, b, c, e }); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); } Vector3 P(bool right, bool up, bool back) => new Vector3(right ? xb : xa, up ? (right ? yb : ya) : -Foot, back ? d : -d);
            Quad(P(false, true, false), P(false, true, true), P(true, true, true), P(true, true, false)); Quad(P(false, false, false), P(false, true, false), P(true, true, false), P(true, false, false)); Quad(P(true, false, true), P(true, true, true), P(false, true, true), P(false, false, true)); Quad(P(false, false, true), P(false, true, true), P(false, true, false), P(false, false, false)); Quad(P(true, false, false), P(true, true, false), P(true, true, true), P(true, false, true)); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); return m;
        }
    }
}
#endif
