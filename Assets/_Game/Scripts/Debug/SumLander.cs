#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sum run in the playroom (D-0491). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class SumLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Sum Run (D-0491)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Sum");
            if (!l.Open("Sum Run (D-0491)")) return;
            var s = l.Settings<SumSettings>(SumSettings.ResourceName);
            l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "right", Sfx + "Props/Pencil_Writing_v1.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Sum run", "Playroom");
            l.Root.position = l.Free(new Vector3(500f, 0f, -70f), new Vector2(8.5f, 8f), 12f, 220f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material slate = l.Paint("SumSlate", new Color(0.13f, 0.27f, 0.23f), 0.1f); var paints = new[] { l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f), l.Paint("SumPlum", new Color(0.5f, 0.25f, 0.65f), 0.4f) }; var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            TextMeshPro Text(string name, Transform on, Vector3 at, Quaternion turn, string words, float size, Vector2 room) { var g = new GameObject(name); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localRotation = turn; var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.text = words; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.rectTransform.sizeDelta = room; t.textWrappingMode = TextWrappingModes.NoWrap; return t; }
            Transform frame = l.Block("Frame", l.Root); frame.localPosition = new Vector3(0f, 3f, 6.6f); frame.localScale = new Vector3(10.6f, 5f, 0.6f); GameObject dark = GameObject.CreatePrimitive(PrimitiveType.Cube); dark.name = "Slate"; Object.DestroyImmediate(dark.GetComponent<Collider>()); dark.transform.SetParent(l.Root, false); dark.transform.localPosition = new Vector3(0f, 3f, 6.28f); dark.transform.localScale = new Vector3(9.8f, 4.2f, 0.1f); dark.GetComponent<MeshRenderer>().sharedMaterial = slate; foreach (float x in new[] { -4f, 4f }) { Transform leg = l.Block("Leg", l.Root); leg.localPosition = new Vector3(x, 0.3f, 6.6f); leg.localScale = new Vector3(0.7f, 0.6f, 1.8f); }
            var solid = l.Child("Solid", l.Root, o, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.center = new Vector3(0f, 2.75f, 6.6f); solid.size = new Vector3(10.6f, 5.5f, 0.6f); TextMeshPro board = Text("Sum", l.Root, new Vector3(0f, 3f, 6.2f), Quaternion.identity, "7 x 8", 26f, new Vector2(9.6f, 4f));
            var pads = new Object[4]; var answers = new Object[4]; for (int i = 0; i < 4; i++) { Vector3 at = new Vector3(i % 2 == 0 ? -4.8f : 4.8f, 0f, i < 2 ? 2.2f : -5f); Transform pad = l.Child("Pad " + (i + 1), l.Root, o + at, Quaternion.identity); GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = "Disc"; Object.DestroyImmediate(disc.GetComponent<Collider>()); disc.transform.SetParent(pad, false); disc.transform.localPosition = Vector3.up * 0.04f; disc.transform.localScale = new Vector3(4.2f, 0.04f, 4.2f); disc.GetComponent<MeshRenderer>().sharedMaterial = paints[i]; pads[i] = pad; answers[i] = Text("Answer", pad, Vector3.up * 0.1f, Quaternion.Euler(90f, 0f, 0f), new[] { "54", "56", "48", "66" }[i], 22f, new Vector2(4f, 4f)); }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 2.5f, -0.5f); area.size = new Vector3(15f, 5f, 13.5f); l.Set(play.gameObject.AddComponent<SumGame>(), ("board", board), ("answers", answers), ("pads", pads), ("reach", 1.9f));

            bool fine = true; for (int seed = 0; seed < 300; seed++) { var r = new SumRun(s, seed); while (!r.Won) { string[] w = r.Text.Split(' '); int a = int.Parse(w[0]), b = int.Parse(w[2]), v = w[1] == "+" ? a + b : w[1] == "-" ? a - b : a * b; fine &= r.Answers[r.Right] == v && r.Answers.Distinct().Count() == 4 && r.Answers.All(x => x > 0); int was = r.Right; r.Step(r.Right); fine &= r.Won || r.Right != was; } } l.Check(fine, "3000 sums: the answer is right, the others are not, and it is always on another pad");
            string[] names = { "quick at sums", "has to count", "quick, but walks", "runs anywhere" }; float[] think = { 1.1f, 3.6f, 1.1f, 0.1f }, speed = { 12.2f, 12.2f, 7.75f, 12.2f }; Vector3[] where = pads.Select(p => ((Transform)p).localPosition).ToArray();
            for (int k = 0; k < 4; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 200; seed++) { var run = new SumRun(s, seed); var dice = new System.Random(seed + 1); Vector3 at = Vector3.zero; while (!run.Over) { int to = k == 3 ? dice.Next(4) : run.Right; run.Tick(think[k] * (0.7f + 0.6f * (float)dice.NextDouble()) + Mathf.Max(0f, (where[to] - at).magnitude - 1.9f) / speed[k] + 0.15f); at = where[to]; run.StandsOn(-1); run.Step(to); } n += run.Done / 200f; if (run.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} sums"); if (k == 0) l.Check(star >= 190, "knowing the sums wins the star"); if (k == 3) l.Check(star <= 2, "guessing does not"); }
            l.Picture("sum_view", o + new Vector3(0f, 7f, -14f), o + new Vector3(0f, 1.2f, 1f), 60f); l.Picture("sum_room", o + new Vector3(-22f, 13f, -20f), o, 60f); foreach (Object a in answers) ((TextMeshPro)a).text = ""; l.Finish();
        }
    }
}
#endif
