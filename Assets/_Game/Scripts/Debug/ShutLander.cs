#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands shut the box in the bedroom (D-0497). Re-run safe: replaces its own root.</summary>
    public static class ShutLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Shut The Box (D-0497)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Shut");
            if (!l.Open("Shut The Box (D-0497)")) return;
            var s = l.Settings<ShutSettings>(ShutSettings.ResourceName); l.Cue(s, "dice", Sfx + "Toys/Dice_Roll.wav"); l.Cue(s, "flip", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "no", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Shut the box", "Bedroom"); l.Root.position = l.Free(new Vector3(-60f, 0f, 40f), new Vector2(7.5f, 5.5f), 9f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material felt = l.Paint("PigFelt", new Color(0.12f, 0.42f, 0.3f), 0.1f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            Transform Wood(string name, Transform on, Vector3 at, Vector3 size) { Transform t = l.Block(name, on); t.localPosition = at; t.localScale = size; return t; }
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Wood("Tray", l.Root, Vector3.up * 0.3f, new Vector3(13.4f, 0.6f, 9.4f)); Part(PrimitiveType.Cube, "Felt", l.Root, Vector3.up * 0.6f, new Vector3(12.2f, 0.06f, 8.2f), felt); foreach (float x in new[] { -6.4f, 6.4f }) Wood("Side", l.Root, new Vector3(x, 0.9f, 0f), new Vector3(0.6f, 0.9f, 9.4f)); Wood("Front", l.Root, new Vector3(0f, 0.8f, -4.4f), new Vector3(12.2f, 0.6f, 0.6f));
            var solid = l.Child("Solid", l.Root, o + Vector3.up * 0.3f, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(13.4f, 0.6f, 9.4f);
            var numbers = new Object[ShutRun.Numbers]; for (int i = 0; i < numbers.Length; i++) { Transform n = l.Child("Number " + (i + 1), l.Root, o + new Vector3((i - 4) * 1.3f, 0.65f, 1.3f), Quaternion.identity); Wood("Block", n, Vector3.up * 1.15f, new Vector3(1.16f, 2.3f, 0.32f)); var g = new GameObject("Figure"); g.transform.SetParent(n, false); g.transform.localPosition = new Vector3(0f, 1.25f, -0.18f); var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.text = (i + 1).ToString(); t.fontSize = 13f; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.35f, 0.1f, 0.08f); t.rectTransform.sizeDelta = new Vector2(1.1f, 2f); numbers[i] = n; }
            const float Die = 1.5f; var dice = new Object[2]; Vector2[] four = { new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f) }; Vector2[][] pips = { new[] { Vector2.zero }, four.Take(2).ToArray(), four.Take(2).Append(Vector2.zero).ToArray(), four, four.Append(Vector2.zero).ToArray(), four.Append(new Vector2(-1f, 0f)).Append(new Vector2(1f, 0f)).ToArray() };
            for (int d = 0; d < 2; d++) { Transform die = l.Child("Die " + (d + 1), l.Root, o + new Vector3(d == 0 ? -1.6f : 1.6f, 0.63f + Die * 0.5f, -1.9f), Quaternion.identity); Transform cube = Wood("Cube", die, Vector3.zero, Vector3.one * Die); foreach (Renderer r in cube.GetComponentsInChildren<Renderer>()) r.sharedMaterial = white; for (int f = 0; f < 6; f++) { Quaternion turn = Quaternion.FromToRotation(Vector3.up, PigGame.Faces[f]); foreach (Vector2 p in pips[f]) Part(PrimitiveType.Cylinder, "Pip", die, turn * new Vector3(p.x * Die * 0.26f, Die * 0.5f, p.y * Die * 0.26f), new Vector3(Die * 0.19f, 0.015f, Die * 0.19f), black).transform.localRotation = turn; Quaternion up = Quaternion.FromToRotation(PigGame.Faces[f], Vector3.up); int shows = die.GetComponentsInChildren<Transform>().Count(t => t.name == "Pip" && (up * t.localPosition).y > Die * 0.45f); if (shows != f + 1) l.Fail($"face {f + 1} shows {shows} pips"); } die.localRotation = Quaternion.Euler(0f, d * 40f - 20f, 0f) * Quaternion.FromToRotation(PigGame.Faces[5 - d], Vector3.up); dice[d] = die; }
            Transform pointer = l.Child("Pointer", l.Root, o + new Vector3(0f, 3.5f, 1.1f), Quaternion.identity); Part(PrimitiveType.Cube, "Tip", pointer, Vector3.zero, new Vector3(0.42f, 0.42f, 0.1f), gold).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Vector3 eye = o + new Vector3(0f, 9f, -12.5f), look = o + new Vector3(0f, 1.1f, 0f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(14.8f, 5f, 10.8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<ShutGame>(), ("session", session), ("view", view), ("numbers", numbers), ("dice", dice), ("pointer", pointer));

            string[] names = { "the biggest numbers first", "the smallest first", "any that fit" }; for (int k = 0; k < 3; k++) { int star = 0, shut = 0; float n = 0f; for (int seed = 0; seed < 1000; seed++) { int left = Play(seed, k); n += left / 1000f; if (left <= s.starLeft) star++; if (left == 0) shut++; } l.Say($"{names[k]}: the star {star} of 1000, shut {shut}, {n:F0} left on average"); if (k == 0) l.Check(star >= 250 && star <= 650, "a sensible player wins the star within a few games"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); foreach (int i in new[] { 8, 2 }) ((Transform)numbers[i]).localRotation = Quaternion.Euler(86f, 0f, 0f); ((Transform)numbers[4]).localRotation = Quaternion.Euler(48f, 0f, 0f); l.Picture("shut_play", eye, look, s.fieldOfView); foreach (Object n in numbers) ((Transform)n).localRotation = Quaternion.identity; l.Picture("shut_view", eye, look, s.fieldOfView); pointer.gameObject.SetActive(false); l.Picture("shut_room", o + new Vector3(-18f, 11f, -19f), o + Vector3.up, 60f); l.Finish();
        }

        private static int Play(int seed, int kind)
        {
            var run = new ShutRun(seed); var dice = new System.Random(seed + 2);
            while (!run.Over)
            {
                run.Roll(); if (run.Over) break; var ways = Enumerable.Range(1, 511).Where(w => { int sum = 0; for (int i = 0; i < 9; i++) if ((w >> i & 1) != 0) { if (run.Down[i]) return false; sum += i + 1; } return sum == run.Rolled; }).ToArray();
                // the biggest number first is the highest bit first; the smallest first has the most numbers in it
                int way = kind == 0 ? ways.Max() : kind == 1 ? ways.OrderByDescending(w => Enumerable.Range(0, 9).Count(i => (w >> i & 1) != 0)).First() : ways[dice.Next(ways.Length)]; for (int i = 0; i < 9; i++) if ((way >> i & 1) != 0) run.Pick(i);
            }
            return run.Left;
        }
    }
}
#endif
