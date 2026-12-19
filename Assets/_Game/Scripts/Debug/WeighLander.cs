#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the odd ball and its scales in the living room (D-0495). Re-run safe: replaces its own root.</summary>
    public static class WeighLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Odd Ball (D-0495)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Weigh");
            if (!l.Open("Odd Ball (D-0495)")) return;
            var s = l.Settings<WeighSettings>(WeighSettings.ResourceName); l.Cue(s, "put", Sfx + "Toys/Ball_Bounce_v1.wav"); l.Cue(s, "weigh", Sfx + "Props/Safe_Dial_v1.wav"); l.Cue(s, "good", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bad", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Odd ball", "Downstairs"); l.Root.position = l.Free(new Vector3(300f, -160f, -100f), new Vector2(7.5f, 4.5f), 10f, 250f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material brass = l.Paint("WeighBrass", new Color(0.86f, 0.66f, 0.25f), 0.65f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform step = l.Block("Step", l.Root); step.localPosition = Vector3.up * 0.3f; step.localScale = new Vector3(13.5f, 0.6f, 7.5f); var solid = l.Child("Solid", l.Root, o + Vector3.up * 0.3f, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(13.5f, 0.6f, 7.5f);
            Transform scales = l.Child("Scales", l.Root, o + new Vector3(0f, 0.6f, 1.3f), Quaternion.identity); Part(PrimitiveType.Cylinder, "Foot", scales, Vector3.up * 0.12f, new Vector3(2f, 0.12f, 2f), brass); Part(PrimitiveType.Cylinder, "Post", scales, Vector3.up * 2.4f, new Vector3(0.3f, 2.4f, 0.3f), brass);
            Transform beam = l.Child("Beam", scales, scales.position + Vector3.up * 4.7f, Quaternion.identity); Part(PrimitiveType.Cube, "Bar", beam, Vector3.zero, new Vector3(7.6f, 0.24f, 0.24f), brass); Part(PrimitiveType.Sphere, "Knob", beam, Vector3.zero, Vector3.one * 0.6f, brass);
            // the pans belong to the root, as the balls do, so that both are placed in the same space
            Transform Pan(string name, float x) { Transform p = l.Child(name, l.Root, o + new Vector3(x, 1.9f, 1.3f), Quaternion.identity); Part(PrimitiveType.Cylinder, "Dish", p, Vector3.up * -0.06f, new Vector3(2.9f, 0.06f, 2.9f), brass); for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2f; Vector3 rim = new Vector3(Mathf.Cos(a) * 1.35f, 0f, Mathf.Sin(a) * 1.35f), top = new Vector3(0f, 3.4f, 0f); GameObject wire = Part(PrimitiveType.Cylinder, "Wire", p, (rim + top) * 0.5f, new Vector3(0.06f, (top - rim).magnitude * 0.5f, 0.06f), brass); wire.transform.localRotation = Quaternion.FromToRotation(Vector3.up, top - rim); } return p; } Transform left = Pan("Left pan", -3.8f), right = Pan("Right pan", 3.8f);
            var balls = new Object[WeighRun.Balls]; for (int i = 0; i < balls.Length; i++) { Transform b = l.Child("Ball " + (i + 1), l.Root, o + new Vector3((i - 4) * 1.35f, 1.12f, -2.4f), Quaternion.identity); Part(PrimitiveType.Sphere, "Looks", b, Vector3.zero, Vector3.one * 1.04f, white); var g = new GameObject("Number"); g.transform.SetParent(b, false); g.transform.localPosition = new Vector3(0f, 0.34f, -0.45f); g.transform.localRotation = Quaternion.Euler(37f, 0f, 0f); var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.text = (i + 1).ToString(); t.fontSize = 7f; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.12f, 0.16f, 0.3f); t.rectTransform.sizeDelta = Vector2.one; balls[i] = b; }
            Transform pointer = l.Child("Pointer", l.Root, o + new Vector3(0f, 2.3f, -2.4f), Quaternion.identity); Part(PrimitiveType.Cube, "Tip", pointer, Vector3.zero, new Vector3(0.36f, 0.36f, 0.1f), gold).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Vector3 eye = o + new Vector3(0f, 6f, -12.5f), look = o + new Vector3(0f, 2.7f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.8f; area.size = new Vector3(14.5f, 5.6f, 8.8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<WeighGame>(), ("session", session), ("view", view), ("balls", balls), ("beam", beam), ("left", left), ("right", right), ("pointer", pointer));

            string[] names = { "three against three, then one against one", "four against four, then two against two", "two against two twice, then guesses", "points at any" }; for (int k = 0; k < 4; k++) { int star = 0; for (int seed = 0; seed < 300; seed++) if (Play(s, seed, k)) star++; l.Say($"{names[k]}: the star {star} of 300"); if (k == 0) l.Check(star == 300, "thinking it through always wins the star"); if (k == 3) l.Check(star <= 5, "guessing does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look - Vector3.forward * 3.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); l.Picture("weigh_view", eye, look, s.fieldOfView);
            // as it looks with the right side down
            var was = balls.Select(b => ((Transform)b).localPosition).ToArray(); beam.localRotation = Quaternion.Euler(0f, 0f, -11f); float drop = Mathf.Sin(-11f * Mathf.Deg2Rad); left.localPosition += Vector3.up * (-3.8f * drop); right.localPosition += Vector3.up * (3.8f * drop); for (int i = 0; i < 8; i++) { int n = i % 4; ((Transform)balls[i]).localPosition = (i < 4 ? left : right).localPosition + new Vector3((n % 2 - 0.5f) * 1.15f, 0.52f, (n / 2 - 0.5f) * 1.15f); } l.Picture("weigh_tipped", eye, look, s.fieldOfView);
            beam.localRotation = Quaternion.identity; left.localPosition -= Vector3.up * (-3.8f * drop); right.localPosition -= Vector3.up * (3.8f * drop); for (int i = 0; i < balls.Length; i++) ((Transform)balls[i]).localPosition = was[i]; pointer.gameObject.SetActive(false); l.Picture("weigh_room", o + new Vector3(-17f, 10f, -19f), o + Vector3.up * 2f, 60f); l.Finish();
        }

        private static bool Play(WeighSettings s, int seed, int kind)
        {
            var run = new WeighRun(s, seed); var dice = new System.Random(seed + 3);
            void Put(List<int> a, List<int> b) { for (int i = 0; i < WeighRun.Balls; i++) while (run.Where[i] != (a.Contains(i) ? -1 : b.Contains(i) ? 1 : 0)) if (!run.Move(i)) break; }
            void Clear() { for (int i = 0; i < WeighRun.Balls; i++) while (run.Where[i] != 0 && run.Move(i)) { } }
            while (!run.Over)
            {
                var may = Enumerable.Range(0, WeighRun.Balls).ToList();
                while (run.Now == WeighRun.Phase.Weigh)
                {
                    int side = kind == 0 ? Mathf.Max(1, may.Count / 3) : kind == 1 ? Mathf.Max(1, may.Count / 2) : kind == 2 ? Mathf.Min(2, Mathf.Max(1, may.Count / 2)) : 1; side = Mathf.Min(side, WeighRun.Room); if (may.Count < 2) may = may.Concat(Enumerable.Range(0, WeighRun.Balls).Where(x => !may.Contains(x)).Take(1)).ToList();
                    List<int> a = may.Take(side).ToList(), b = may.Skip(side).Take(side).ToList(); Clear(); Put(a, b); int down = run.Weigh(); if (kind == 3) continue; may = down == 0 ? may.Except(a).Except(b).ToList() : down < 0 == run.Heavy ? a : b;
                }
                run.Point(may[dice.Next(may.Count)]); run.Tick(99f);
            }
            return run.Now == WeighRun.Phase.Won;
        }
    }
}
#endif
