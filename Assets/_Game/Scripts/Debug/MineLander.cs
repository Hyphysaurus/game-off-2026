#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the mine field in the garden (D-0502). Re-run safe: replaces its own root.</summary>
    public static class MineLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.5f, High = 1.1f;

        [MenuItem("Shift Jam/Mini Games/Land Mine Field (D-0502)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Mine");
            if (!l.Open("Mine Field (D-0502)")) return;
            var s = l.Settings<MineSettings>(MineSettings.ResourceName); l.Cue(s, "open", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "flag", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "boom", Sfx + "Toys/Toy_Soldiers_Fall.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Mine field", "Garden"); const int N = MineRun.Side; float wide = N * Step; var wish = new Vector3(540f, 0f, 170f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, Vector2.one * (wide * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material sand = l.Paint("BullSand", new Color(0.93f, 0.78f, 0.5f), 0.1f), grass = l.Paint("KeeperGrass", new Color(0.3f, 0.62f, 0.3f), 0.1f), grassToo = l.Paint("MineGrass", new Color(0.4f, 0.72f, 0.36f), 0.1f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.3f); wood.localScale = new Vector3(wide + 1.2f, High + 0.4f, wide + 1.2f); Part(PrimitiveType.Cube, "Sand", board, Vector3.up * (High - 0.1f), new Vector3(wide, 0.22f, wide), sand); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 1.2f, High, wide + 1.2f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-(N - 1) * 0.5f * Step, High, -(N - 1) * 0.5f * Step), Quaternion.identity);
            var lids = new Object[MineRun.Cells]; var numbers = new Object[MineRun.Cells]; for (int i = 0; i < MineRun.Cells; i++)
            {
                Vector3 at = new Vector3(i % N * Step, 0f, i / N * Step); Transform lid = l.Child("Square " + (i + 1), corner, corner.TransformPoint(at), Quaternion.identity); Transform flag = l.Child("Flag", lid, lid.position, Quaternion.identity); Part(PrimitiveType.Cube, "Pole", flag, new Vector3(-0.2f, 0.75f, 0f), new Vector3(0.08f, 0.9f, 0.08f), black); Part(PrimitiveType.Cube, "Cloth", flag, new Vector3(0.1f, 1f, 0f), new Vector3(0.55f, 0.4f, 0.06f), red); flag.gameObject.SetActive(false); Part(PrimitiveType.Cube, "Grass", lid, Vector3.up * 0.16f, new Vector3(Step - 0.08f, 0.3f, Step - 0.08f), (i % N + i / N) % 2 == 0 ? grass : grassToo); lids[i] = lid;
                var g = new GameObject("Number"); g.transform.SetParent(corner, false); g.transform.localPosition = at + Vector3.up * 0.04f; g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.fontSize = 11f; t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = Vector2.one * Step; t.sortingOrder = 1; g.SetActive(false); numbers[i] = t;
            }
            var mines = new Object[14]; for (int i = 0; i < mines.Length; i++) { GameObject m = Part(PrimitiveType.Sphere, "Mine", corner, Vector3.up * 0.4f, Vector3.one * 0.95f, black); m.SetActive(false); mines[i] = m.transform; } GameObject cursor = Part(PrimitiveType.Cube, "Cursor", corner, Vector3.up * 0.34f, new Vector3(Step, 0.05f, Step), gold);

            Vector3 eye = o + new Vector3(0f, 17f, -11.5f), look = o + new Vector3(0f, High, -0.3f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(wide + 5f, 5f, wide + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<MineGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("lids", lids), ("numbers", numbers), ("mines", mines), ("cursor", cursor.transform));

            bool fair = true; for (int seed = 0; seed < 300; seed++) { var r = new MineRun(s.mines, seed); int first = seed % MineRun.Cells; r.Dig(first); int laid = Enumerable.Range(0, MineRun.Cells).Count(r.Mine); fair &= !r.Blown && laid == s.mines && r.Number(first) == 0; } l.Check(fair, "300 fields: the first square never has a mine on it or beside it, and every mine is laid");
            string[] names = { "thinks, then takes the least risk", "thinks only about one number at a time", "opens anything" }; for (int k = 0; k < 3; k++) { int won = 0; for (int seed = 0; seed < 300; seed++) if (Play(s, seed, k)) won++; l.Say($"{names[k]}: clears {won} of 300"); if (k == 0) l.Check(won >= 180, "thinking clears most fields"); if (k == 2) l.Check(won <= 3, "luck does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var show = new MineRun(s.mines, 5); show.Dig(27); for (int i = 0; i < MineRun.Cells; i++) { ((Transform)lids[i]).gameObject.SetActive(!show.Open[i]); int n = show.Open[i] ? show.Number(i) : 0; var t = (TextMeshPro)numbers[i]; t.gameObject.SetActive(n > 0); if (n > 0) { t.text = n.ToString(); t.color = s.colours[n - 1]; } else if (show.Mine(i) && i % 2 == 0) ((Transform)lids[i]).GetChild(0).gameObject.SetActive(true); } cursor.transform.localPosition = new Vector3(4 * Step, 0.01f, 2 * Step); l.Picture("mine_view", eye, look, s.fieldOfView);
            for (int i = 0; i < MineRun.Cells; i++) { ((Transform)lids[i]).gameObject.SetActive(true); ((Transform)lids[i]).GetChild(0).gameObject.SetActive(false); ((TextMeshPro)numbers[i]).gameObject.SetActive(false); } cursor.transform.localPosition = Vector3.up * 0.34f; cursor.SetActive(false); l.Picture("mine_room", o + new Vector3(-19f, 14f, -21f), o + Vector3.up, 60f); l.Finish();
        }

        private static bool Play(MineSettings s, int seed, int kind)
        {
            const int N = MineRun.Cells; var run = new MineRun(s.mines, seed); var dice = new System.Random(seed + 1); run.Dig(27);
            while (!run.Over)
            {
                var shut = Enumerable.Range(0, N).Where(i => !run.Open[i]).ToList(); if (kind == 2) { run.Dig(shut[dice.Next(shut.Count)]); continue; }
                // what each open number says about the shut squares round it
                var says = new List<(HashSet<int> on, int mines)>(); for (int i = 0; i < N; i++) if (run.Open[i] && run.Number(i) > 0) { var on = new HashSet<int>(MineRun.Round(i).Where(r => !run.Open[r])); if (on.Count > 0) says.Add((on, run.Number(i))); }
                var sure = new HashSet<int>(); var safe = new HashSet<int>(); bool more = true;
                for (int round = 0; more && round < 12; round++)
                {
                    more = false; for (int a = 0; a < says.Count; a++) { var on = new HashSet<int>(says[a].on); int m = says[a].mines - on.Count(sure.Contains); on.ExceptWith(sure); on.ExceptWith(safe); if (on.Count == 0) continue; if (m == 0) { safe.UnionWith(on); more = true; } else if (m == on.Count) { sure.UnionWith(on); more = true; } }
                    says = says.Select(x => { var on = new HashSet<int>(x.on); int m = x.mines - on.Count(sure.Contains); on.ExceptWith(sure); on.ExceptWith(safe); return (on, m); }).Where(x => x.on.Count > 0).ToList(); if (kind == 1) continue;
                    var extra = new List<(HashSet<int>, int)>(); foreach (var a in says) foreach (var b in says) if (a.on.Count < b.on.Count && a.on.IsSubsetOf(b.on)) { var rest = new HashSet<int>(b.on); rest.ExceptWith(a.on); int m = b.mines - a.mines; if ((m == 0 || m == rest.Count) && !rest.All(r => sure.Contains(r) || safe.Contains(r))) { extra.Add((rest, m)); more = true; } } says.AddRange(extra);
                }
                if (safe.Count > 0) { foreach (int i in safe) if (!run.Over) run.Dig(i); continue; }
                var maybe = shut.Where(i => !sure.Contains(i)).ToList(); float Risk(int i) { var near = says.Where(x => x.on.Contains(i)).ToList(); return near.Count == 0 ? Mathf.Max(0.05f, (run.Mines - sure.Count) / (float)Mathf.Max(1, maybe.Count)) : near.Max(x => x.mines / (float)x.on.Count); } run.Dig(maybe.OrderBy(Risk).First());
            }
            return run.Won;
        }
    }
}
#endif
