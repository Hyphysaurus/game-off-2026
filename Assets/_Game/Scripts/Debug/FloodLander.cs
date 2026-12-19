#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the colour flood in the bedroom (D-0515). Re-run safe: replaces its own root.</summary>
    public static class FloodLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.2f, High = 0.9f;

        [MenuItem("Shift Jam/Mini Games/Land Colour Flood (D-0515)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Flood");
            if (!l.Open("Colour Flood (D-0515)")) return;
            var s = l.Settings<FloodSettings>(FloodSettings.ResourceName); l.Cue(s, "pick", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "board", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Colour flood", "Bedroom"); const int N = FloodRun.Side; const float Wide = N * Step + 0.5f, Deep = Wide + 2.9f; l.Root.position = l.Free(new Vector3(-70f, 0f, 45f), new Vector2(Wide * 0.5f + 2.5f, Deep * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material night = l.Paint("BeamNight", new Color(0.13f, 0.15f, 0.25f), 0.35f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Material[] colours = { l.Paint("FloodRed", new Color(0.9f, 0.25f, 0.27f), 0.3f), l.Paint("FloodYellow", new Color(0.98f, 0.82f, 0.27f), 0.3f), l.Paint("FloodGreen", new Color(0.22f, 0.6f, 0.32f), 0.3f), l.Paint("FloodBlue", new Color(0.18f, 0.33f, 0.78f), 0.3f), l.Paint("FloodSky", new Color(0.72f, 0.9f, 0.97f), 0.3f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.3f); wood.localScale = new Vector3(Wide + 0.9f, High + 0.2f, Deep + 0.9f); Part(PrimitiveType.Cube, "Night", board, Vector3.up * (High - 0.15f), new Vector3(Wide, 0.3f, Deep), night); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide + 0.9f, High, Deep + 0.9f);
            Transform top = l.Child("Top", l.Root, o + Vector3.up * High, Quaternion.identity); var run = new FloodRun(11, 2); float near = -Deep * 0.5f + 2.9f + Step * 0.5f; var tiles = Enumerable.Range(0, FloodRun.Cells).Select(i => Part(PrimitiveType.Cube, "Tile", top, new Vector3((i % N - (N - 1) * 0.5f) * Step, 0.06f, near + i / N * Step), new Vector3(Step - 0.07f, 0.16f, Step - 0.07f), colours[run.Is[i]]).GetComponent<MeshRenderer>()).ToArray();
            Transform[] buttons = colours.Select((c, i) => Part(PrimitiveType.Cube, "Colour " + (i + 1), top, new Vector3((i - 2) * 2.15f, 0.12f, -Deep * 0.5f + 1.45f), new Vector3(1.75f, 0.3f, 1.75f), c).transform).ToArray(); GameObject cursor = Part(PrimitiveType.Cube, "Cursor", top, new Vector3(0f, 0.04f, -Deep * 0.5f + 1.45f), new Vector3(2.12f, 0.1f, 2.12f), gold);

            Vector3 eye = o + new Vector3(0f, 21f, -10.5f), look = o + new Vector3(0f, High, -0.3f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 5f, 5f, Deep + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<FloodGame>(), ("session", session), ("view", view), ("tiles", tiles.Cast<Object>().ToArray()), ("buttons", buttons.Cast<Object>().ToArray()), ("colours", colours.Cast<Object>().ToArray()), ("cursor", cursor.transform), ("step", Step));

            // all boards in a row without a second try
            string[] names = { "takes the most each time", "takes the most, but one turn in six is anything", "goes round the colours", "picks anything" }; for (int k = 0; k < names.Length; k++) { var won = new int[s.spare.Length]; int all = 0; float turns = 0f, plan = 0f; for (int seed = 0; seed < 200; seed++) { bool ok = true; for (int b = 0; b < s.spare.Length; b++) { var r = new FloodRun(seed * 10 + b, s.spare[b]); var dice = new System.Random(seed); for (int t = 0; !r.Done && !r.Lost && t < 400; t++) r.Pick(k == 0 || (k == 1 && dice.Next(6) != 0) ? r.Greedy() : k == 2 ? t % FloodRun.Colours : dice.Next(FloodRun.Colours)); if (r.Done) won[b]++; else ok = false; turns += r.Turns; plan += r.Plan; } if (ok) all++; } l.Say($"{names[k]}: the boards {string.Join(", ", won)} of 200, all in a row {all}, {turns / 200f / s.spare.Length:F1} turns where the plan takes {plan / 200f / s.spare.Length:F1}"); if (k == 0) l.Check(all == 200, "every board can be done"); if (k > 1) l.Check(all == 0, "that does not win"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); cursor.transform.localPosition = new Vector3(2.15f, 0.04f, -Deep * 0.5f + 1.45f); l.Picture("flood_view", eye, look, s.fieldOfView); for (int t = 0; t < 7; t++) run.Pick(run.Greedy()); for (int i = 0; i < tiles.Length; i++) tiles[i].sharedMaterial = colours[run.Is[i]]; l.Picture("flood_later", eye, look, s.fieldOfView); cursor.SetActive(false); l.Picture("flood_room", o + new Vector3(-18f, 14f, -20f), o + Vector3.up, 60f); l.Finish();
        }
    }
}
#endif
