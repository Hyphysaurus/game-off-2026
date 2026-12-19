#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the gear table (D-0526). Re-run safe: replaces its own root.</summary>
    public static class GearLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float High = 0.9f, Thick = 0.5f; private const int Copies = 5, Pegs = 10;

        [MenuItem("Shift Jam/Mini Games/Land Gear Table (D-0526)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Gear");
            if (!l.Open("Gear Table (D-0526)")) return;
            var s = l.Settings<GearSettings>(GearSettings.ResourceName); l.Cue(s, "take", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "put", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "round", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            const float Wide = GearRun.HalfX * 2f + 1f, Deep = GearRun.HalfY * 2f + 5.2f; l.Star(s.star, "Gear table", "Bedroom"); l.Root.position = l.Free(new Vector3(30f, 0f, 20f), new Vector2(Wide * 0.5f + 2f, Deep * 0.5f + 2f), 22f, 220f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material blue = l.Paint("GearBoard", new Color(0.16f, 0.33f, 0.42f), 0.15f), dark = l.Paint("GearTray", new Color(0.11f, 0.22f, 0.3f), 0.15f), peg = l.Paint("PourPeg", new Color(0.94f, 0.82f, 0.62f), 0.2f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), yellow = l.Paint("GearYellow", new Color(0.98f, 0.76f, 0.2f), 0.4f), green = l.Paint("GearGreen", new Color(0.36f, 0.75f, 0.38f), 0.4f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), orange = l.Paint("GearOrange", new Color(0.96f, 0.5f, 0.2f), 0.4f), gold = l.Glow(Art + "AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform table = l.Child("Table", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High, Deep); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            float middle = Deep * 0.5f - GearRun.HalfY - 0.4f; Transform board = l.Child("Board", l.Root, o + new Vector3(0f, High, middle), Quaternion.identity); var tray = new Vector2(-6.4f, -GearRun.HalfY - 2.35f); Part(PrimitiveType.Cube, "Plate", board, Vector3.down * 0.06f, new Vector3(GearRun.HalfX * 2f, 0.1f, GearRun.HalfY * 2f), blue); Part(PrimitiveType.Cube, "Tray", board, new Vector3(0f, -0.06f, tray.y), new Vector3(GearRun.HalfX * 2f, 0.1f, 3.7f), dark);

            Mesh[] shapes = GearRun.Radius.Select((r, i) => Gear("Gear" + (i + 1), r)).ToArray(); Transform Make(string name, int size, Material m) { Transform t = l.Child(name, board, board.position, Quaternion.identity); var g = new GameObject("Body"); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = shapes[size]; g.AddComponent<MeshRenderer>().sharedMaterial = m; Part(PrimitiveType.Cylinder, "Cap", t, Vector3.up * (Thick + 0.02f), new Vector3(0.5f, 0.05f, 0.5f), white); return t; }
            Material[] looks = { yellow, green, orange }; Transform motor = Make("Motor", GearRun.MotorSize, red), wheel = Make("Wheel", GearRun.WheelSize, white); Part(PrimitiveType.Cylinder, "Knob", motor, Vector3.up * (Thick + 0.15f), new Vector3(0.9f, 0.16f, 0.9f), red);
            var gears = new List<Transform>(); for (int k = 0; k < looks.Length; k++) for (int c = 0; c < Copies; c++) gears.Add(Make($"Gear {k + 1} {c + 1}", k, looks[k])); Transform[] pegs = Enumerable.Range(0, Pegs).Select(i => Part(PrimitiveType.Cylinder, "Peg " + (i + 1), board, Vector3.up * 0.1f, new Vector3(0.42f, 0.18f, 0.42f), peg).transform).ToArray(); GameObject cursor = Part(PrimitiveType.Cylinder, "Cursor", board, Vector3.up * 0.012f, new Vector3(1.5f, 0.012f, 1.5f), gold);
            // a spinning top sits on the last gear
            GameObject sat = l.Place(Pack + "Toys/Pinwheel_01.prefab", wheel); if (sat == null) { l.Finish(); return; } foreach (Component c in sat.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Rigidbody || c is Animator || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c); foreach (Renderer r in sat.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("Handle")).ToArray()) Object.DestroyImmediate(r.gameObject);
            Bounds b = MiniGameLanding.Box(sat.transform); if (b.size.y > b.size.z) sat.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * sat.transform.localRotation; b = MiniGameLanding.Box(sat.transform); sat.transform.localScale *= 2f / Mathf.Max(b.size.x, b.size.z); b = MiniGameLanding.Box(sat.transform); sat.transform.position += wheel.position + Vector3.up * (Thick + 0.1f) - new Vector3(b.center.x, b.min.y, b.center.z);

            Vector3 look = o + new Vector3(0f, High, 0.1f), eye = look + new Vector3(0f, 18.5f, -8f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 4f, 5f, Deep + 4f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<GearGame>(), ("session", session), ("view", view), ("board", board), ("motor", motor), ("wheel", wheel), ("gears", gears.Cast<Object>().ToArray()), ("pegs", pegs.Cast<Object>().ToArray()), ("cursor", cursor.transform), ("tray", tray), ("trayStep", 3.2f));

            int good = 0, few = int.MaxValue, lone = 0; const int Games = 200; for (int seed = 0; seed < Games; seed++) { var r = new GearRun(s, seed); bool ok = true; while (!r.Won && ok) { ok &= r.Size.Count == s.gears[r.Round] && r.Pegs.Count <= Pegs && r.Size.GroupBy(x => x).All(g => g.Count() <= Copies); few = Mathf.Min(few, r.Pegs.Count - r.Size.Count - s.spare[r.Round]); if (r.Round == s.gears.Length - 1) lone += Ways(r) == 1 ? 1 : 0; for (int g = 0; g < r.Size.Count; g++) { r.Choose(r.Pegs.Count + g); r.Choose(r.Answer[g]); } ok &= r.WheelSpin != 0f; r.Next(); } if (ok) good++; } l.Check(good == Games, $"{good} of {Games} games can be solved in every round"); l.Say($"pegs missing at worst: {-few}; the last round has one answer only in {lone} of {Games}");
            int any = 0; float reached = 0f; for (int seed = 0; seed < Games; seed++) { var r = new GearRun(s, seed); var dice = new System.Random(seed); for (int n = 0; n < 600 && !r.Won; n++) { r.Choose(dice.Next(r.Spots)); r.Next(); } reached += r.Round / (float)Games; if (r.Won) any++; } l.Say($"600 presses anywhere: all rounds in {any} of {Games}, {reached:F1} rounds on average"); l.Check(any <= Games / 10, "pressing anything seldom does it");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.8f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            void Lay(GearRun r, bool solved) { foreach (Transform g in gears) g.gameObject.SetActive(false); var used = new int[3]; motor.localPosition = new Vector3(r.MotorAt.x, 0f, r.MotorAt.y); wheel.localPosition = new Vector3(r.WheelAt.x, 0f, r.WheelAt.y); if (solved) wheel.localRotation = GearGame.Turned(r.Angle(GearRun.Wheel, 0f)); for (int i = 0; i < pegs.Length; i++) { pegs[i].gameObject.SetActive(i < r.Pegs.Count); if (i < r.Pegs.Count) pegs[i].localPosition = new Vector3(r.Pegs[i].x, 0.1f, r.Pegs[i].y); } for (int i = 0; i < r.Size.Count; i++) { Transform t = gears[r.Size[i] * Copies + used[r.Size[i]]++]; t.gameObject.SetActive(true); Vector2 p = r.On[i] >= 0 ? r.Pegs[r.On[i]] : tray + Vector2.right * (i * 3.2f); t.localPosition = new Vector3(p.x, 0f, p.y); t.localRotation = r.On[i] >= 0 ? GearGame.Turned(r.Angle(i, 0f)) : Quaternion.identity; } cursor.transform.localPosition = new Vector3(tray.x, 0.012f, tray.y); }
            var show = new GearRun(s, 5); while (show.Round < 4) { for (int g = 0; g < show.Size.Count; g++) { show.Choose(show.Pegs.Count + g); show.Choose(show.Answer[g]); } show.Next(); } Lay(show, false); l.Picture("gear_start", eye, look, s.fieldOfView); for (int g = 0; g < show.Size.Count; g++) { show.Choose(show.Pegs.Count + g); show.Choose(show.Answer[g]); } Lay(show, true); l.Picture("gear_done", eye, look, s.fieldOfView); Lay(new GearRun(s, 3), false); cursor.SetActive(false); l.Picture("gear_room", o + new Vector3(-17f, 13f, -19f), o + Vector3.up, 60f); l.Finish();
        }

        /// <summary>In how many ways the last gear turns, up to two.</summary>
        private static int Ways(GearRun r)
        {
            int found = 0; var on = Enumerable.Repeat(-1, r.Size.Count).ToArray(); bool Meet(Vector2 a, float ra, Vector2 b, float rb) => Mathf.Abs((a - b).magnitude - ra - rb) <= GearRun.Mesh; bool Over(Vector2 a, float ra, Vector2 b, float rb) => (a - b).magnitude < ra + rb - GearRun.Mesh;
            void Go(Vector2 at, float ra) { if (found > 1) return; if (Meet(at, ra, r.WheelAt, GearRun.Radius[GearRun.WheelSize])) { found++; return; } var tried = new HashSet<(int, int)>(); for (int g = 0; g < on.Length; g++) { if (on[g] >= 0) continue; float rb = GearRun.Radius[r.Size[g]]; for (int p = 0; p < r.Pegs.Count; p++) { if (on.Contains(p) || !tried.Add((r.Size[g], p)) || !Meet(at, ra, r.Pegs[p], rb) || Over(r.Pegs[p], rb, r.WheelAt, GearRun.Radius[GearRun.WheelSize]) || Over(r.Pegs[p], rb, r.MotorAt, GearRun.Radius[GearRun.MotorSize])) continue; bool bad = false; for (int k = 0; k < on.Length; k++) bad |= on[k] >= 0 && Over(r.Pegs[p], rb, r.Pegs[on[k]], GearRun.Radius[r.Size[k]]); if (bad) continue; on[g] = p; Go(r.Pegs[p], rb); on[g] = -1; } } }
            Go(r.MotorAt, GearRun.Radius[GearRun.MotorSize]); return found;
        }

        /// <summary>A flat gear with ten teeth to a unit of radius, a tooth's middle at angle 0.</summary>
        private static Mesh Gear(string name, float r)
        {
            string path = Art + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old != null) return old; int teeth = Mathf.RoundToInt(r * 10f); const float Tall = 0.13f; float[] at = { -0.36f, -0.16f, 0.16f, 0.36f }, far = { r - Tall, r + Tall * 0.75f, r + Tall * 0.75f, r - Tall }; var ring = new List<Vector2>(); for (int t = 0; t < teeth; t++) for (int i = 0; i < 4; i++) { float a = (t + at[i]) * Mathf.PI * 2f / teeth; ring.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far[i]); }
            var v = new List<Vector3>(); var tri = new List<int>(); int n = ring.Count; v.Add(Vector3.up * Thick); foreach (Vector2 p in ring) v.Add(new Vector3(p.x, Thick, p.y)); for (int i = 0; i < n; i++) tri.AddRange(new[] { 0, 1 + (i + 1) % n, 1 + i }); for (int i = 0; i < n; i++) { Vector2 a = ring[i], b = ring[(i + 1) % n]; int k = v.Count; v.Add(new Vector3(a.x, 0f, a.y)); v.Add(new Vector3(b.x, 0f, b.y)); v.Add(new Vector3(b.x, Thick, b.y)); v.Add(new Vector3(a.x, Thick, a.y)); tri.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 }); }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
#endif
