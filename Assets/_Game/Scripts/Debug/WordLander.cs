#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands guess the word in the living room (D-0499). Re-run safe: replaces its own root.</summary>
    public static class WordLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Guess The Word (D-0499)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Word");
            if (!l.Open("Guess The Word (D-0499)")) return;
            var s = l.Settings<WordSettings>(WordSettings.ResourceName); l.Cue(s, "good", Sfx + "Props/Pencil_Writing_v1.wav"); l.Cue(s, "bad", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "done", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Guess the word", "Downstairs"); l.Root.position = l.Free(new Vector3(330f, -160f, -60f), new Vector2(9.5f, 4.5f), 9f, 300f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material slate = l.Paint("SumSlate", new Color(0.13f, 0.27f, 0.23f), 0.1f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var paints = new[] { l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f) }; var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            TextMeshPro Text(string name, Transform on, Vector3 at, Quaternion turn, string words, float size, float wide, Color c) { var g = new GameObject(name); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localRotation = turn; var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.text = words; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = c; t.rectTransform.sizeDelta = Vector2.one * wide; t.textWrappingMode = TextWrappingModes.NoWrap; return t; }
            Transform step = l.Block("Step", l.Root); step.localPosition = new Vector3(0f, 0.8f, 1f); step.localScale = new Vector3(17.5f, 1.6f, 3f); var solid = l.Child("Solid", l.Root, o + new Vector3(0f, 0.8f, 1f), Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(17.5f, 1.6f, 3f);
            var word = new Object[WordRun.Longest]; for (int i = 0; i < word.Length; i++) { Transform b = l.Child("Block " + (i + 1), l.Root, o + new Vector3((i - 4) * 1.35f, 2.25f, 1f), Quaternion.identity); Transform cube = l.Block("Cube", b); cube.localPosition = Vector3.zero; cube.localScale = Vector3.one * 1.28f; word[i] = Text("Letter", b, new Vector3(0f, 0f, -0.66f), Quaternion.identity, "", 11f, 1.3f, new Color(0.35f, 0.1f, 0.08f)); }
            var tower = new Object[7]; for (int i = 0; i < tower.Length; i++) { Transform b = l.Block("Tower block", l.Root); b.localPosition = new Vector3(7.6f + (i % 2 - 0.5f) * 0.12f, 1.6f + (6 - i + 0.5f) * 0.8f, 1f); b.localScale = new Vector3(1.1f, 0.78f, 1.1f); foreach (Renderer r in b.GetComponentsInChildren<Renderer>()) r.sharedMaterial = paints[i % 3]; tower[i] = b.gameObject; }
            // the board lies before the step, tipped towards the eye
            Transform board = l.Child("Board", l.Root, o + new Vector3(0f, 0.85f, -2.4f), Quaternion.Euler(50f, 0f, 0f)); GameObject dark = GameObject.CreatePrimitive(PrimitiveType.Cube); dark.name = "Slate"; Object.DestroyImmediate(dark.GetComponent<Collider>()); dark.transform.SetParent(board, false); dark.transform.localPosition = new Vector3(0f, 0f, 0.1f); dark.transform.localScale = new Vector3(16f, 2.7f, 0.12f); dark.GetComponent<MeshRenderer>().sharedMaterial = slate;
            var letters = new Object[WordRun.Letters]; for (int i = 0; i < letters.Length; i++) letters[i] = Text("Key", board, new Vector3((i % WordGame.Across - 6) * 1.18f, i < WordGame.Across ? 0.62f : -0.62f, 0f), Quaternion.identity, ((char)('A' + i)).ToString(), 9f, 1.15f, Color.white);
            Transform pointer = l.Child("Pointer", board, ((TextMeshPro)letters[4]).transform.position, board.rotation); foreach (float y in new[] { -0.56f, 0.56f }) { GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.name = "Edge"; Object.DestroyImmediate(bar.GetComponent<Collider>()); bar.transform.SetParent(pointer, false); bar.transform.localPosition = new Vector3(0f, y, 0f); bar.transform.localScale = new Vector3(1.1f, 0.09f, 0.04f); bar.GetComponent<MeshRenderer>().sharedMaterial = gold; } foreach (float x in new[] { -0.55f, 0.55f }) { GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.name = "Edge"; Object.DestroyImmediate(bar.GetComponent<Collider>()); bar.transform.SetParent(pointer, false); bar.transform.localPosition = new Vector3(x, 0f, 0f); bar.transform.localScale = new Vector3(0.09f, 1.1f, 0.04f); bar.GetComponent<MeshRenderer>().sharedMaterial = gold; }

            Vector3 eye = o + new Vector3(0f, 7.5f, -13.5f), look = o + new Vector3(0f, 2.1f, -0.4f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(18.5f, 5f, 8.6f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<WordGame>(), ("session", session), ("view", view), ("word", word), ("letters", letters), ("tower", tower), ("pointer", pointer));

            l.Check(s.words.All(WordRun.Fits) && s.words.Distinct().Count() == s.words.Length, s.words.Length + " words, all of them fit and none twice"); string[] names = { "thinks of things that fit", "the commonest letters first", "any letters" }; const string Common = "ETAOINSRHLDCUMFPGWYBVKXJQZ";
            for (int k = 0; k < 3; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 200; seed++) { WordRun r = Play(s, seed, k, Common); n += r.Done / 200f; if (r.Now == WordRun.Phase.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} words"); if (k == 0) l.Check(star >= 150, "thinking wins the star"); if (k == 2) l.Check(star <= 4, "any letters do not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look - Vector3.forward * 2f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            const string Shown = "PLAYROOM"; for (int i = 0; i < word.Length; i++) { var t = (TextMeshPro)word[i]; if (i < Shown.Length) { t.text = i % 3 == 1 ? "" : Shown[i].ToString(); t.transform.parent.localPosition = new Vector3((i - 3.5f) * 1.35f, 2.25f, 1f); } else t.transform.parent.gameObject.SetActive(false); } ((GameObject)tower[0]).SetActive(false); l.Picture("word_play", eye, look, s.fieldOfView); ((GameObject)tower[0]).SetActive(true);
            for (int i = 0; i < word.Length; i++) { var t = (TextMeshPro)word[i]; t.text = "GUESS IT!"[i].ToString(); t.transform.parent.gameObject.SetActive(true); t.transform.parent.localPosition = new Vector3((i - 4) * 1.35f, 2.25f, 1f); } pointer.gameObject.SetActive(false); l.Picture("word_room", o + new Vector3(-16f, 11f, -20f), o + Vector3.up, 60f); l.Finish();
        }

        private static WordRun Play(WordSettings s, int seed, int kind, string common)
        {
            var run = new WordRun(s, seed); var dice = new System.Random(seed + 6);
            while (!run.Over)
            {
                if (run.Now == WordRun.Phase.Tell) { run.Tick(99f); continue; } int pick = -1;
                // a person thinks of some of the words that fit, not of all, and tries their commonest letter
                if (kind == 0) { string w = run.Word; var fit = s.words.Where(x => x.Length == w.Length && Enumerable.Range(0, w.Length).All(i => run.Shown(i) ? x[i] == w[i] : !run.Used[x[i] - 'A'])).Where(_ => dice.NextDouble() < 0.5).ToArray(); if (fit.Length > 0) pick = Enumerable.Range(0, 26).Where(c => !run.Used[c]).OrderByDescending(c => fit.Count(x => x.IndexOf((char)('A' + c)) >= 0)).First(); }
                if (pick < 0) { if (kind == 2) do pick = dice.Next(26); while (run.Used[pick]); else pick = common.First(c => !run.Used[c - 'A']) - 'A'; } run.Try(pick);
            }
            return run;
        }
    }
}
#endif
