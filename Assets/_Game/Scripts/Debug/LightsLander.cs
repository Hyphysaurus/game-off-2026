#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the floor lights in the kitchen (D-0457). Re-run safe: replaces its own root.</summary>
    public static class LightsLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Side = 3f, High = 0.3f;

        [MenuItem("Shift Jam/Mini Games/Land Floor Lights (D-0457)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Lights");
            if (!l.Open("Floor Lights (D-0457)")) return;
            var s = l.Settings<LightsSettings>(LightsSettings.ResourceName);
            l.Cue(s, "click", Sfx + "Toys/Star_Light_On.wav"); l.Cue(s, "done", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lost", Sfx + "UI/Error_v1.wav");
            l.Star(s.star, "Floor lights", "Downstairs");
            const int N = LightsRun.Across; float half = N * Side * 0.5f; var wish = new Vector3(602f, 0f, -178f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, Vector2.one * (half + 1.5f), 12f, 60f); Vector3 o = l.Root.position; var plates = new Object[LightsRun.Count]; var lights = new Object[LightsRun.Count];
            Material dark = l.Paint("LightsOff", new Color(0.2f, 0.22f, 0.3f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            for (int i = 0; i < LightsRun.Count; i++)
            {
                Transform t = l.Child("Plate " + i, l.Root, o + new Vector3((i % N + 0.5f) * Side - half, 0f, (i / N + 0.5f) * Side - half), Quaternion.identity), b = l.Block("Wood", t); plates[i] = t;
                b.localPosition = Vector3.up * (High * 0.5f); b.localScale = new Vector3(Side - 0.15f, High, Side - 0.15f); var box = t.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.up * (High * 0.5f); box.size = new Vector3(Side, High, Side);
                GameObject Disc(string name, float size, float y, Material m) { var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = name; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(t, false); d.transform.localPosition = Vector3.up * y; d.transform.localScale = new Vector3(size, 0.02f, size); d.GetComponent<MeshRenderer>().sharedMaterial = m; return d; }
                Disc("Off", 2.1f, High, dark); lights[i] = Disc("On", 2f, High + 0.02f, gold);
            }
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(half * 2f + 2f, 6f, half * 2f + 2f);
            l.Set(play.gameObject.AddComponent<LightsGame>(), ("plates", plates), ("lights", lights), ("side", Side));

            byte[] least = LightsRun.Least; l.Say("boards by fewest presses: " + string.Join(", ", Enumerable.Range(1, 16).Select(n => (n, of: least.Count(x => x == n))).Where(x => x.of > 0).Select(x => $"{x.n}: {x.of}")));
            for (int b = 0; b < s.boards.Length; b++)
            {
                int best = 0, luck = 0; bool right = true; const int Games = 200;
                for (int seed = 0; seed < Games; seed++)
                {
                    var run = new LightsRun(s.boards[b], s.spare, seed); right &= least[run.Lit] == s.boards[b]; int presses = 0;
                    while (!run.Cleared && !run.Lost) { int at = Enumerable.Range(0, LightsRun.Count).First(i => least[run.Lit ^ LightsRun.Mask(i)] < least[run.Lit]); run.Press(at); presses++; } if (run.Cleared && presses == s.boards[b]) best++;
                    run.Again(); var dice = new System.Random(seed); while (!run.Cleared && !run.Lost) run.Press(dice.Next(LightsRun.Count)); if (run.Cleared) luck++;
                }
                l.Say($"board {b + 1}, {s.boards[b]} presses, of {Games}: thought out {best}, pressing anywhere {luck}"); l.Check(right && best == Games, "every board can be done in its number"); l.Check(luck <= Games / 10, "luck seldom does it");
            }
            for (int i = 0; i < lights.Length; i++) ((GameObject)lights[i]).SetActive((i + i / N) % 2 == 0);
            l.Picture("lights_toy", o + new Vector3(2f, 7f, -14f), o, 55f); l.Picture("lights_room", o + new Vector3(16f, 26f, -24f), o, 65f);
            l.Finish();
        }
    }
}
#endif
