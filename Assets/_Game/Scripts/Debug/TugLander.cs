#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the tug of war in the garden (D-0524). Re-run safe: replaces its own root.</summary>
    public static class TugLander
    {
        private const string Bodies = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Full_Body/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 0.5f, Wide = 21f, Deep = 4.4f, BarHalf = 4f;

        [MenuItem("Shift Jam/Mini Games/Land Tug Of War (D-0524)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tug");
            if (!l.Open("Tug Of War (D-0524)")) return;
            var s = l.Settings<TugSettings>(TugSettings.ResourceName); l.Cue(s, "pull", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "slip", Sfx + "UI/Error_v3.wav"); l.Cue(s, "team", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Tug of war", "Garden"); var wish = new Vector3(350f, 0f, 160f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(Wide * 0.5f + 1.5f, Deep * 0.5f + 2.2f), 14f, 220f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material sand = l.Paint("HexSand", new Color(0.93f, 0.86f, 0.68f), 0.1f), wood = l.Paint("BellWood", new Color(0.5f, 0.31f, 0.18f), 0.15f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), dark = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), go = l.Paint("ChickGo", new Color(0.25f, 0.85f, 0.35f), 0.4f), twine = l.Paint("TugRope", new Color(0.85f, 0.7f, 0.45f), 0.05f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Edge", l.Root, Vector3.up * (High * 0.5f - 0.3f), new Vector3(Wide, High + 0.5f, Deep), wood); Part(PrimitiveType.Cube, "Sand", l.Root, Vector3.up * (High * 0.5f), new Vector3(Wide - 0.6f, High, Deep - 0.6f), sand); var solid = l.Root.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Transform ground = l.Child("Ground", l.Root, o + Vector3.up * High, Quaternion.identity); float line = s.far * 1.1f; Part(PrimitiveType.Cube, "Middle line", ground, Vector3.up * 0.01f, new Vector3(0.18f, 0.03f, Deep - 0.8f), white); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Line", ground, new Vector3(side * line, 0.01f, 0f), new Vector3(0.18f, 0.03f, Deep - 0.8f), red);
            Transform rope = l.Child("Rope", ground, ground.position, Quaternion.identity); Part(PrimitiveType.Cylinder, "Twine", rope, Vector3.up * 0.95f, new Vector3(0.16f, 7.1f, 0.16f), twine).transform.localRotation = Quaternion.Euler(0f, 0f, 90f); Part(PrimitiveType.Cube, "Ribbon", rope, Vector3.up * 0.75f, new Vector3(0.26f, 0.7f, 0.06f), red); Part(PrimitiveType.Sphere, "Knot", rope, Vector3.up * 0.95f, Vector3.one * 0.36f, red);
            Transform Body(string who, float x, float high) { Transform t = l.Child(who, rope, rope.TransformPoint(new Vector3(x, 0f, 0f)), Quaternion.identity); GameObject g = l.Place(Bodies + who + "_001.prefab", t); if (g == null) return null; g.transform.localRotation = Quaternion.Euler(0f, x < 0f ? 115f : -115f, 0f); foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Animator || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c); Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(high / b.size.y, 2f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += Vector3.up * (t.position.y - b.min.y); t.localRotation = Quaternion.Euler(0f, 0f, x < 0f ? 12f : -12f); return t; }
            float[] places = { 2.6f, 4.5f, 6.4f }; string[][] teams = { new[] { "Flower", "Tooth", "Gift" }, new[] { "Banana", "Sausage", "Eggplant" }, new[] { "Snowman", "Crayfish", "Shark" } }; Transform[] mine = new[] { "Lego", "Action_figure", "Astronaut" }.Select((w, i) => Body(w, -places[i], 2.1f)).ToArray(), theirs = teams.SelectMany((t, n) => t.Select((w, i) => Body(w, places[i], 1.9f + n * 0.2f))).ToArray(); if (mine.Concat(theirs).Any(t => t == null)) { l.Finish(); return; }
            Transform bar = l.Child("Bar", ground, ground.position + new Vector3(0f, 4.3f, 0.6f), Quaternion.identity); Part(PrimitiveType.Cube, "Back", bar, Vector3.zero, new Vector3(BarHalf * 2f + 0.5f, 0.9f, 0.14f), dark); Transform green = Part(PrimitiveType.Cube, "Green", bar, Vector3.back * 0.06f, new Vector3(s.green.x * BarHalf * 2f, 0.6f, 0.1f), go).transform; Transform marker = Part(PrimitiveType.Cube, "Marker", bar, Vector3.back * 0.14f, new Vector3(0.2f, 1.15f, 0.1f), gold).transform; foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Post", ground, new Vector3(side * (BarHalf + 0.05f), 1.95f, 0.7f), new Vector3(0.2f, 3.9f, 0.2f), wood);

            Vector3 eye = o + new Vector3(0f, 5.4f, -18f), look = o + new Vector3(0f, 2.5f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 3f, 5f, Deep + 4.4f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<TugGame>(), ("session", session), ("view", view), ("rope", rope), ("mine", mine.Cast<Object>().ToArray()), ("theirs", theirs.Cast<Object>().ToArray()), ("marker", marker), ("green", green), ("barHalf", BarHalf));

            (string name, float off, int skip)[] hands = { ("off by 0.03 s", 0.03f, 0), ("off by 0.06 s", 0.06f, 0), ("off by 0.06 s, only every other swing", 0.06f, 1), ("off by 0.12 s", 0.12f, 0), ("pulls at any moment", 9f, 0) }; foreach (var h in hands) { int star = 0; float n = 0f, time = 0f; for (int seed = 0; seed < 200; seed++) { TugRun r = Play(s, seed, h.off, h.skip, out float t); time += t / 200f; n += (r.Won ? s.teams.Length : r.Team) / 200f; if (r.Won) star++; } l.Say($"{h.name}: the star {star} of 200, {n:F1} teams, {time:F0} s"); if (h.off == 0.03f) l.Check(star >= 180, "good timing wins the star"); if (h.off > 1f) l.Check(star <= 2, "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); for (int i = 0; i < theirs.Length; i++) theirs[i].gameObject.SetActive(i >= 6); marker.localPosition = new Vector3(1.5f, 0f, -0.14f); l.Picture("tug_view", eye, look, s.fieldOfView); marker.localPosition = Vector3.back * 0.14f; for (int i = 0; i < theirs.Length; i++) theirs[i].gameObject.SetActive(i < 3); l.Picture("tug_room", o + new Vector3(-18f, 12f, -20f), o + Vector3.up, 60f); l.Finish();
        }

        private static TugRun Play(TugSettings s, int seed, float off, int skip, out float time)
        {
            var run = new TugRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; time = 0f; float was = run.Marker, at = -1f, wait = 0f; int n = 0;
            while (!run.Over && time < 200f)
            {
                time += Dt; if (run.Rests) { run.Next(); was = run.Marker; at = -1f; } bool pull = false; if (off > 1f) { if ((wait -= Dt) <= 0f) { wait = 0.3f + (float)dice.NextDouble(); pull = true; } }
                else { float now = run.Marker, speed = (now - was) / Dt; was = now; float to = Mathf.Abs(speed) > 0.01f ? -now / speed : 9f; if (at < 0f && !run.Used && to > 0f && to < 0.2f) { float u = (float)(dice.NextDouble() + dice.NextDouble() + dice.NextDouble() - 1.5) * 2f; at = time + Mathf.Max(0f, to + u * off); if (skip > 0 && n++ % (skip + 1) != 0) at = time + 0.4f + 1000f; } if (at > time + 900f) { if (at - 1000f <= time) at = -1f; } else if (at >= 0f && time >= at) { pull = true; at = -1f; } }
                run.Tick(Dt, pull);
            }
            return run;
        }
    }
}
#endif
