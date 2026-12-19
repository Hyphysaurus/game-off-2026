#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the bell duel in the garden (D-0521). Re-run safe: replaces its own root.</summary>
    public static class BellLander
    {
        private const string Bodies = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Full_Body/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 0.6f;

        [MenuItem("Shift Jam/Mini Games/Land Bell Duel (D-0521)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Bell");
            if (!l.Open("Bell Duel (D-0521)")) return;
            var s = l.Settings<BellSettings>(BellSettings.ResourceName); l.Cue(s, "ready", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "trick", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "bell", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "beaten", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Bell duel", "Garden"); var wish = new Vector3(400f, 0f, 225f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(7.5f, 5.5f), 14f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material sand = l.Paint("HexSand", new Color(0.93f, 0.86f, 0.68f), 0.1f), wood = l.Paint("BellWood", new Color(0.5f, 0.31f, 0.18f), 0.15f), brass = l.Paint("WeighBrass", new Color(0.86f, 0.66f, 0.25f), 0.65f), dark = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f); Material[] lights = { dark, l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), l.Paint("ChickGo", new Color(0.25f, 0.85f, 0.35f), 0.4f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cylinder, "Edge", l.Root, Vector3.up * (High * 0.5f - 0.3f), new Vector3(10.6f, High * 0.5f + 0.22f, 7.6f), wood); Part(PrimitiveType.Cylinder, "Sand", l.Root, Vector3.up * (High * 0.5f - 0.25f), new Vector3(10f, High * 0.5f + 0.25f, 7f), sand); var solid = l.Root.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(8.6f, High, 5.6f);
            Transform stage = l.Child("Stage", l.Root, o + Vector3.up * High, Quaternion.identity); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Post", stage, new Vector3(side * 0.85f, 1.9f, 0.6f), new Vector3(0.28f, 3.8f, 0.28f), wood); Part(PrimitiveType.Cube, "Beam", stage, new Vector3(0f, 3.8f, 0.6f), new Vector3(2.3f, 0.3f, 0.36f), wood); MeshRenderer lamp = Part(PrimitiveType.Sphere, "Lamp", stage, new Vector3(0f, 4.75f, 0.6f), Vector3.one * 1.5f, dark).GetComponent<MeshRenderer>();
            Transform bell = l.Child("Bell", stage, stage.TransformPoint(new Vector3(0f, 3.6f, 0.6f)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Strap", bell, Vector3.down * 0.2f, new Vector3(0.12f, 0.2f, 0.12f), dark); Part(PrimitiveType.Sphere, "Crown", bell, Vector3.down * 0.75f, new Vector3(0.95f, 0.95f, 0.95f), brass); Part(PrimitiveType.Cylinder, "Body", bell, Vector3.down * 1.05f, new Vector3(1f, 0.3f, 1f), brass); Part(PrimitiveType.Cylinder, "Rim", bell, Vector3.down * 1.38f, new Vector3(1.25f, 0.07f, 1.25f), brass); Part(PrimitiveType.Sphere, "Tongue", bell, Vector3.down * 1.5f, Vector3.one * 0.3f, dark);
            Transform Body(string who, float x) { Transform t = l.Child(who, stage, stage.TransformPoint(new Vector3(x, 0f, 0.2f)), Quaternion.Euler(0f, x < 0f ? 125f : -125f, 0f)); GameObject g = l.Place(Bodies + who + "_001.prefab", t); if (g == null) return null; foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Animator || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c); Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(2.3f / b.size.y, 2.2f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += Vector3.up * (t.position.y - b.min.y); return t; }
            Transform mine = Body("Lego", -2.7f); string[] who2 = { "Snowman", "Mushroom", "Crayfish", "Ghost", "Alien" }; Transform[] rivals = who2.Select(w => Body(w, 2.7f)).ToArray(); if (mine == null || rivals.Any(r => r == null)) { l.Finish(); return; }

            Vector3 eye = o + new Vector3(0f, 5f, -12.5f), look = o + new Vector3(0f, 2.9f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(14.5f, 5f, 10.5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<BellGame>(), ("session", session), ("view", view), ("mine", mine), ("rivals", rivals.Cast<Object>().ToArray()), ("bell", bell), ("lamp", lamp), ("lights", lights.Cast<Object>().ToArray()));

            (string name, float mean, float spread, float fooled, bool mash)[] hands = { ("0.26 s", 0.26f, 0.04f, 0.1f, false), ("0.30 s", 0.3f, 0.05f, 0.1f, false), ("0.36 s", 0.36f, 0.05f, 0.1f, false), ("0.26 s, takes any light for green", 0.26f, 0.04f, 1f, false), ("hits all the time", 0f, 0f, 0f, true) }; foreach (var h in hands) { int star = 0; float beaten = 0f; for (int seed = 0; seed < 300; seed++) { BellRun r = Play(s, seed, h.mean, h.spread, h.fooled, h.mash); beaten += r.Beaten / 300f; if (r.Won) star++; } l.Say($"a hand of {h.name}: the star {star} of 300, {beaten:F1} rivals"); if (h.mean == 0.26f && h.fooled < 1f) l.Check(star >= 180, "an ordinary quick hand wins the star"); if (h.mash) l.Check(star == 0, "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); for (int i = 1; i < rivals.Length; i++) rivals[i].gameObject.SetActive(false); lamp.sharedMaterial = lights[3]; l.Picture("bell_view", eye, look, s.fieldOfView); rivals[0].gameObject.SetActive(false); rivals[4].gameObject.SetActive(true); lamp.sharedMaterial = lights[2]; l.Picture("bell_last", eye, look, s.fieldOfView); rivals[4].gameObject.SetActive(false); rivals[0].gameObject.SetActive(true); lamp.sharedMaterial = dark; l.Picture("bell_room", o + new Vector3(-14f, 10f, -16f), o + Vector3.up, 60f); l.Finish();
        }

        private static BellRun Play(BellSettings s, int seed, float mean, float spread, float fooled, bool mash)
        {
            var run = new BellRun(s, seed); var dice = new System.Random(seed + 7); const float Dt = 1f / 60f; float at = -1f, t = 0f;
            while (!run.Over) { t += Dt; bool hit = mash ? dice.Next(12) == 0 : at >= 0f && t >= at; if (hit) at = -1f; BellRun.Event e = run.Tick(Dt, hit); float Hand() { float u = (float)(dice.NextDouble() + dice.NextDouble() + dice.NextDouble() - 1.5); return t + mean + u * spread * 2f; } if (e == BellRun.Event.Green) at = Hand(); else if (e == BellRun.Event.Trick && dice.NextDouble() < fooled) at = Hand(); else if (e != BellRun.Event.None) at = -1f; } return run;
        }
    }
}
#endif
