#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands five dice in the garden (D-0511). Re-run safe: replaces its own root.</summary>
    public static class FiveLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 0.9f, Die = 1.5f, Wide = 14f, Deep = 11f;

        [MenuItem("Shift Jam/Mini Games/Land Five Dice (D-0511)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Five");
            if (!l.Open("Five Dice (D-0511)")) return;
            var s = l.Settings<FiveSettings>(FiveSettings.ResourceName); l.Cue(s, "dice", Sfx + "Toys/Dice_Roll.wav"); l.Cue(s, "keep", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "write", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Five dice", "Garden"); var wish = new Vector3(600f, 0f, 235f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(Wide * 0.5f + 2.5f, Deep * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material felt = l.Paint("FiveFelt", new Color(0.13f, 0.42f, 0.33f), 0.05f), sheet = l.Paint("PictPaper", new Color(0.97f, 0.96f, 0.91f), 0.1f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform table = l.Child("Table", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.3f); wood.localScale = new Vector3(Wide + 0.9f, High + 0.2f, Deep + 0.9f); Part(PrimitiveType.Cube, "Felt", table, Vector3.up * (High - 0.15f), new Vector3(Wide, 0.3f, Deep), felt); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide + 0.9f, High, Deep + 0.9f);
            Transform top = l.Child("Top", l.Root, o + Vector3.up * High, Quaternion.identity); var spots = new Object[FiveRun.Dice + 1 + FiveRun.Rows]; Transform Spot(int i, Vector3 at, Vector2 size) { Transform t = l.Child("Spot " + (i + 1), top, top.TransformPoint(at), Quaternion.identity); t.localScale = new Vector3(size.x, 1f, size.y); spots[i] = t; return t; }
            TextMeshPro Text(string name, Vector3 at, Vector2 size, float font2, TextAlignmentOptions to, Color c) { var g = new GameObject(name); g.transform.SetParent(top, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.fontSize = font2; t.alignment = to; t.rectTransform.sizeDelta = size; t.color = c; t.sortingOrder = 1; return t; }
            Vector2[] four = { new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f) }; Vector2[][] pips = { new[] { Vector2.zero }, four.Take(2).ToArray(), four.Take(2).Append(Vector2.zero).ToArray(), four, four.Append(Vector2.zero).ToArray(), four.Append(new Vector2(-1f, 0f)).Append(new Vector2(1f, 0f)).ToArray() };
            var dice = new Object[FiveRun.Dice]; var kept = new Object[FiveRun.Dice]; const float DiceZ = 3.6f; for (int d = 0; d < FiveRun.Dice; d++)
            {
                var at = new Vector3(-5.7f + d * 2.2f, 0f, DiceZ); Spot(d, at, new Vector2(2.1f, 2.5f)); kept[d] = Part(PrimitiveType.Cube, "Kept", top, at + Vector3.up * 0.03f, new Vector3(1.95f, 0.05f, 2.3f), blue); ((GameObject)kept[d]).SetActive(false); Transform die = l.Child("Die " + (d + 1), top, top.TransformPoint(at + Vector3.up * (Die * 0.5f + 0.06f)), Quaternion.identity); dice[d] = die; Part(PrimitiveType.Cube, "Cube", die, Vector3.zero, Vector3.one * Die, white);
                for (int f = 0; f < 6; f++) { Quaternion turn = Quaternion.FromToRotation(Vector3.up, PigGame.Faces[f]); foreach (Vector2 p in pips[f]) Part(PrimitiveType.Cylinder, "Pip", die, turn * new Vector3(p.x * Die * 0.26f, Die * 0.5f, p.y * Die * 0.26f), new Vector3(Die * 0.19f, 0.015f, Die * 0.19f), black).transform.localRotation = turn; } die.localRotation = FiveGame.Up(d + 2);
            }
            var buttonAt = new Vector3(5.5f, 0f, DiceZ); Spot(FiveRun.Dice, buttonAt, new Vector2(2.6f, 2.5f)); Part(PrimitiveType.Cube, "Roll button", top, buttonAt + Vector3.up * 0.12f, new Vector3(2.3f, 0.24f, 1.9f), red); TextMeshPro roll = Text("Roll", buttonAt + Vector3.up * 0.26f, new Vector2(2.3f, 1.9f), 7.5f, TextAlignmentOptions.Center, Color.white); roll.text = s.roll;
            Part(PrimitiveType.Cube, "Sheet", top, new Vector3(0f, 0.01f, -1.75f), new Vector3(Wide - 0.6f, 0.05f, 6.9f), sheet); var rows = new Object[FiveRun.Rows]; for (int i = 0; i < FiveRun.Rows; i++) { var at = new Vector3(i % 2 == 0 ? -3.35f : 3.35f, 0f, 0.8f - i / 2 * 1.68f); Spot(FiveRun.Dice + 1 + i, at, new Vector2(6.5f, 1.6f)); TextMeshPro t = Text("Row " + (i + 1), at + Vector3.up * 0.09f, new Vector2(5.9f, 1.5f), 7f, TextAlignmentOptions.Left, black.GetColor("_BaseColor")); t.text = FiveGame.Line(s.rows[i], -1); rows[i] = t; if (i >= 2) Part(PrimitiveType.Cube, "Line", top, at + new Vector3(0f, 0.05f, 0.84f), new Vector3(6.3f, 0.02f, 0.05f), black); }
            GameObject cursor = Part(PrimitiveType.Cube, "Cursor", top, Vector3.up * 0.045f, new Vector3(2f, 0.03f, 2f), gold);

            Vector3 eye = o + new Vector3(0f, 21f, -6.5f), look = o + new Vector3(0f, High, -0.1f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 5f, 5f, Deep + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<FiveGame>(), ("session", session), ("view", view), ("spots", spots), ("dice", dice), ("kept", kept), ("rows", rows), ("roll", roll), ("cursor", cursor.transform));

            int W(FiveRun.Row row, params int[] f) => FiveRun.Worth(f, (int)row, s.fixedPoints); l.Check(W(FiveRun.Row.Fours, 4, 4, 1, 4, 6) == 12 && W(FiveRun.Row.ThreeAlike, 2, 2, 2, 5, 6) == 17 && W(FiveRun.Row.ThreeAlike, 2, 2, 3, 5, 6) == 0 && W(FiveRun.Row.FullHouse, 3, 3, 5, 5, 5) == s.fixedPoints[0] && W(FiveRun.Row.FullHouse, 3, 3, 3, 3, 5) == 0 && W(FiveRun.Row.FourInARow, 1, 2, 3, 4, 6) == s.fixedPoints[1] && W(FiveRun.Row.FourInARow, 1, 2, 3, 5, 6) == 0 && W(FiveRun.Row.FiveInARow, 6, 5, 4, 3, 2) == s.fixedPoints[2] && W(FiveRun.Row.FiveAlike, 6, 6, 6, 6, 6) == s.fixedPoints[3], "what each row is worth");
            bool up = true; for (int f = 1; f <= 6; f++) up &= Vector3.Dot(FiveGame.Up(f) * PigGame.Faces[f - 1], Vector3.up) > 0.99f; l.Check(up, "the dice show the face that counts");
            string[] names = { "weighs its chances", "keeps what it has most of", "never rolls again" }; for (int k = 0; k < 3; k++) { var all = new int[200]; for (int seed = 0; seed < all.Length; seed++) all[seed] = Play(s, seed, k); System.Array.Sort(all); int star = all.Count(n => n >= s.starPoints); l.Say($"{names[k]}: {all.Average():F0} points, the middle game {all[100]}, the star {star} of 200"); if (k == 0) l.Check(star >= 90 && star <= 180, "a good player often wins the star"); if (k == 2) l.Check(star <= 10, "the first roll alone does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            ((GameObject)kept[1]).SetActive(true); ((GameObject)kept[2]).SetActive(true); cursor.transform.localPosition = new Vector3(-3.35f, 0.045f, -0.88f); cursor.transform.localScale = new Vector3(6.5f, 0.03f, 1.6f); int[] show = { 2, 3, 4, 5, 6 }; for (int i = 0; i < rows.Length; i++) { var t = (TextMeshPro)rows[i]; t.text = FiveGame.Line(s.rows[i], FiveRun.Worth(show, i, s.fixedPoints)); t.alpha = i % 3 == 0 || i == 2 ? 1f : 0.6f; } l.Picture("five_view", eye, look, s.fieldOfView);
            for (int i = 0; i < rows.Length; i++) { var t = (TextMeshPro)rows[i]; t.text = FiveGame.Line(s.rows[i], -1); t.alpha = 1f; } foreach (Object k in kept) ((GameObject)k).SetActive(false); cursor.SetActive(false); l.Picture("five_room", o + new Vector3(-18f, 13f, -20f), o + Vector3.up, 60f); l.Finish();
        }

        private static int Play(FiveSettings s, int seed, int kind)
        {
            var run = new FiveRun(s.fixedPoints, seed); var dice = new System.Random(seed + 5); float[] par = { 10f, 12f, 15f, 18f, 14f, 20f, 12f, 4f };   // what a row brings in an ordinary game
            float Best(int[] f) { float most = -99f; for (int r = 0; r < FiveRun.Rows; r++) if (run.Wrote[r] < 0) most = Mathf.Max(most, FiveRun.Worth(f, r, s.fixedPoints) - par[r]); return most; }
            while (!run.Over)
            {
                while (kind < 2 && run.Left > 0)
                {
                    int keep = 0; if (kind == 1) { int f = run.Face.GroupBy(x => x).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).First().Key; for (int i = 0; i < 5; i++) if (run.Face[i] == f) keep |= 1 << i; }
                    else { float most = float.MinValue; for (int bits = 0; bits < 32; bits++) { float sum = 0f; int tries = bits == 31 ? 1 : 50; var f = new int[5]; for (int n = 0; n < tries; n++) { for (int i = 0; i < 5; i++) f[i] = (bits >> i & 1) != 0 ? run.Face[i] : dice.Next(1, 7); sum += Best(f) / tries; } if (sum > most) { most = sum; keep = bits; } } }
                    if (keep == 31) break; for (int i = 0; i < 5; i++) if (run.Kept[i] != ((keep >> i & 1) != 0)) run.Keep(i); run.Roll();
                }
                int row = -1; float value = -999f; for (int r = 0; r < FiveRun.Rows; r++) if (run.Wrote[r] < 0) { float v = run.Worth(r) - (kind == 0 ? par[r] : 0f); if (v > value) { value = v; row = r; } } run.Write(row);
            }
            return run.Points;
        }
    }
}
#endif
