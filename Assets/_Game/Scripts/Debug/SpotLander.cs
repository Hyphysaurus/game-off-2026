#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands spot the difference in the bedroom (D-0523). Re-run safe: replaces its own root.</summary>
    public static class SpotLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 0.9f, Step = 2.2f, Wide = 20f, Deep = 7.4f;

        [MenuItem("Shift Jam/Mini Games/Land Spot The Difference (D-0523)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Spot");
            if (!l.Open("Spot The Difference (D-0523)")) return;
            var s = l.Settings<SpotSettings>(SpotSettings.ResourceName); l.Cue(s, "found", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "round", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Spot the difference", "Bedroom"); l.Root.position = l.Free(new Vector3(20f, 0f, 60f), new Vector2(Wide * 0.5f + 2f, Deep * 0.5f + 2.2f), 18f, 220f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material cloth = l.Paint("SpotCloth", new Color(0.86f, 0.9f, 0.82f), 0.05f), blue = l.Paint("SpotTray", new Color(0.3f, 0.52f, 0.62f), 0.2f), green = l.Paint("ChickGo", new Color(0.25f, 0.85f, 0.35f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High, Deep); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Transform top = l.Child("Top", l.Root, o + Vector3.up * (High - 0.06f), Quaternion.identity); Transform Tray(string name, float x) { Part(PrimitiveType.Cube, name, top, new Vector3(x, 0.02f, 0f), new Vector3(Step * 4f + 0.3f, 0.08f, Step * 3f + 0.3f), blue); Part(PrimitiveType.Cube, name + " cloth", top, new Vector3(x, 0.05f, 0f), new Vector3(Step * 4f, 0.06f, Step * 3f), cloth); return l.Child(name + " corner", top, top.TransformPoint(new Vector3(x - Step * 1.5f, 0.09f, -Step)), Quaternion.identity); }
            Transform left = Tray("Left tray", -4.85f), right = Tray("Right tray", 4.85f);
            // some kinds are nearly alike on purpose
            string[] kinds = { "Wooden_Toys/Wooden_Whale_01", "Wooden_Toys/Wooden_Rocket_01", "Wooden_Toys/Wooden_Fir_01", "Wooden_Toys/Wooden_Yacht_01", "Wooden_Toys/Wooden_Skittle_01", "Wooden_Toys/Wooden_Skittle_02", "Wooden_Toys/Wooden_Cone_01", "Wooden_Toys/Wooden_Cone_02", "Wooden_Toys/Wooden_Sphere_01", "Toys/Cube_Alphabet_01", "Toys/Cube_Alphabet_02", "Toys/Toy_Rabbit_01" };
            var things = new Transform[kinds.Length * SpotGame.Copies]; for (int k = 0; k < kinds.Length; k++) for (int c = 0; c < SpotGame.Copies; c++)
            {
                Transform t = l.Child(kinds[k].Split('/')[1] + " " + (c + 1), top, top.position, Quaternion.Euler(0f, 160f, 0f)); GameObject g = l.Place(Pack + kinds[k] + ".prefab", t); if (g == null) { l.Finish(); return; } foreach (Component x in g.GetComponentsInChildren<Component>(true).Where(x => x is Collider || x is Rigidbody || x is MonoBehaviour).OrderBy(x => x is Rigidbody ? 1 : 0).ToList()) if (x != null) Object.DestroyImmediate(x);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(1.75f / b.size.y, 1.65f / Mathf.Max(b.size.x, b.size.z)); b = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z); things[k * SpotGame.Copies + c] = t;
            }
            Transform[] marks = Enumerable.Range(0, 3).Select(i => Part(PrimitiveType.Cylinder, "Found " + (i + 1), top, Vector3.up * 0.09f, new Vector3(2f, 0.01f, 2f), green).transform).ToArray(); GameObject cursor = Part(PrimitiveType.Cube, "Cursor", top, Vector3.up * 0.075f, new Vector3(Step - 0.05f, 0.04f, Step - 0.05f), gold);

            Vector3 eye = o + new Vector3(0f, 14.5f, -15f), look = o + new Vector3(0f, High + 0.4f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 4f, 5f, Deep + 4.4f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<SpotGame>(), ("session", session), ("view", view), ("left", left), ("right", right), ("things", things.Cast<Object>().ToArray()), ("marks", marks.Cast<Object>().ToArray()), ("cursor", cursor.transform), ("step", Step));

            bool right2 = true; int most = 0; for (int seed = 0; seed < 500; seed++) { var r = new SpotRun(s, kinds.Length, seed); while (!r.Over) { int d = Enumerable.Range(0, SpotRun.Places).Count(i => r.Left[i] != r.Right[i]); right2 &= d == s.rounds[r.Round] && d == r.ToFind; for (int k = 0; k < kinds.Length; k++) most = Mathf.Max(most, r.Left.Count(x => x == k) + r.Right.Count(x => x == k)); int now = r.Round; for (int i = 0; i < SpotRun.Places && r.Round == now && !r.Over; i++) if (r.Left[i] != r.Right[i]) r.Choose(i); } right2 &= r.Won; } l.Check(right2, "every round differs in as many places as it says"); l.Check(most <= SpotGame.Copies, $"at most {most} of one kind are needed, {SpotGame.Copies} are there");
            (string name, float look, float miss)[] eyes = { ("looks at a pair in 0.3 s", 0.3f, 0.05f), ("in 0.45 s", 0.45f, 0.05f), ("in 0.6 s", 0.6f, 0.1f), ("chooses anything", 0f, 1f) }; foreach (var e in eyes) { int star = 0; float n = 0f, sec = 0f; for (int seed = 0; seed < 200; seed++) { var r = new SpotRun(s, kinds.Length, seed); var dice = new System.Random(seed); int i = 0; while (!r.Over) { if (e.miss >= 1f) { r.Tick(0.5f); r.Choose(dice.Next(SpotRun.Places)); continue; } r.Tick(e.look); int at = i++ % SpotRun.Places; if (r.Over || r.Found[at] || r.Left[at] == r.Right[at] || dice.NextDouble() < e.miss) continue; r.Tick(0.7f); int round = r.Round; r.Choose(at); if (r.Round != round) i = 0; } n += r.Round / 200f; sec += Mathf.Max(0f, r.Seconds) / 200f; if (r.Won) star++; } l.Say($"{e.name}: the star {star} of 200, {n:F1} rounds, {sec:F0} s left"); if (e.look == 0.45f) l.Check(star >= 120, "steady looking wins the star"); if (e.miss >= 1f) l.Check(star <= 4, "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); var used = new int[kinds.Length]; var show = new SpotRun(s, kinds.Length, 7); SpotGame.Set(show, things, left, right, Step, used); foreach (Transform m in marks) m.gameObject.SetActive(false); cursor.transform.localPosition = new Vector3(right.localPosition.x + Step, 0.075f, right.localPosition.z + Step); l.Picture("spot_view", eye, look, s.fieldOfView); cursor.SetActive(false); l.Picture("spot_room", o + new Vector3(-20f, 14f, -20f), o + Vector3.up, 60f); l.Finish();
        }
    }
}
#endif
