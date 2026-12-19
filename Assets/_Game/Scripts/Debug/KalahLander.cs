#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands mancala in the front hall downstairs (D-0476). Re-run safe: replaces its own root.</summary>
    public static class KalahLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 2.75f, Row = 1.6f, High = 0.9f, Marble = 0.75f, Wide = Step * 8f + 3.6f, Deep = 7.4f;

        [MenuItem("Shift Jam/Mini Games/Land Mancala (D-0476)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Kalah");
            if (!l.Open("Mancala (D-0476)")) return;
            var s = l.Settings<KalahSettings>(KalahSettings.ResourceName);
            l.Cue(s, "drop", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "extra", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Mancala", "Downstairs");
            l.Root.position = l.Free(new Vector3(86f, -160f, -35f), new Vector2(Wide * 0.5f + 2.5f, Deep * 0.5f + 3f), 18f, 90f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform board = l.Child("Board", l.Root, o, Quaternion.identity); Transform wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f); wood.localScale = new Vector3(Wide, High, Deep); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Material dark = l.Paint("PegHole", new Color(0.3f, 0.19f, 0.12f), 0.2f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f);
            GameObject Flat(PrimitiveType kind, string name, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(board, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            var holes = new Object[KalahRun.Holes]; for (int i = 0; i < holes.Length; i++)
            {
                int side = i / 7, n = i % 7; float x = (n == 6 ? 4f : n - 2.5f) * Step * (side == 0 ? 1f : -1f), z = n == 6 ? 0f : side == 0 ? -Row : Row; Material rim = side == 0 ? blue : red; holes[i] = l.Child("Hole " + i, board, board.TransformPoint(new Vector3(x, High + 0.02f, z)), Quaternion.identity);
                if (n == 6) { Flat(PrimitiveType.Cube, "Rim", new Vector3(x, High, 0f), new Vector3(2.9f, 0.03f, 5.2f), rim); Flat(PrimitiveType.Cube, "Store", new Vector3(x, High + 0.012f, 0f), new Vector3(2.6f, 0.03f, 4.9f), dark); }
                else { Flat(PrimitiveType.Cylinder, "Rim", new Vector3(x, High, z), new Vector3(2.65f, 0.015f, 2.65f), rim); Flat(PrimitiveType.Cylinder, "Hole", new Vector3(x, High + 0.012f, z), new Vector3(2.4f, 0.015f, 2.4f), dark); }
            }
            Material[] colours = { blue, red, l.Paint("FourYellow", new Color(1f, 0.82f, 0.18f), 0.4f), l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f) }; var marbles = new Object[s.each * 12]; for (int i = 0; i < marbles.Length; i++) { int h = i / s.each, k = i % s.each; Transform hole = (Transform)holes[h < 6 ? h : h + 1]; float a = k * Mathf.PI / 3f; GameObject g = Flat(PrimitiveType.Sphere, "Marble " + (i + 1), Vector3.zero, Vector3.one * Marble, colours[(i * 7 + h) % 4]); g.transform.position = hole.TransformPoint(new Vector3(Mathf.Cos(a) * Marble * 1.02f, Marble * 0.5f, Mathf.Sin(a) * Marble * 1.02f)); marbles[i] = g.transform; }
            GameObject cursor = Flat(PrimitiveType.Cylinder, "Cursor", Vector3.zero, new Vector3(2.4f, 0.012f, 2.4f), gold); cursor.transform.position = ((Transform)holes[2]).position;

            Vector3 eye = o + new Vector3(0f, 21f, -15f), look = o + new Vector3(0f, High, -0.6f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(Wide + 4f, 6f, Deep + 5f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<KalahGame>(), ("session", session), ("view", view), ("holes", holes), ("marbles", marbles), ("cursor", cursor.transform), ("marble", Marble));

            bool fine = true; var known = new KalahRun(4); known.Play(2); fine &= known.Turn == 0 && known.In[6] == 1; known.Play(5); fine &= known.Turn == 1 && known.In[6] == 2 && known.In[7] == 5;   // a known opening: the third hole goes again
            for (int seed = 0; seed < 300; seed++) { var dice = new System.Random(seed); var r = new KalahRun(s.each); var piles = (int[])r.In.Clone(); var moves = new List<(int from, int to)>(); int turns = 0; while (!r.Over && turns++ < 500) { moves.Clear(); r.Play(r.Any(dice), moves); foreach (var (f, t) in moves) { fine &= piles[f] > 0; piles[f]--; piles[t]++; } fine &= piles.SequenceEqual(r.In) && r.In.Sum() == marbles.Length; } fine &= r.Over && r.In[6] + r.In[13] == marbles.Length; }
            l.Check(fine, "300 games: the marbles moved match the rules, none is lost, every game ends");
            string[] names = { "plays anyhow", "looks one move ahead", "looks three ahead", "looks five ahead" }; int[] ahead = { 0, 1, 3, 5 }; var won = new int[4]; for (int k = 0; k < 4; k++) { for (int seed = 0; seed < 100; seed++) { var dice = new System.Random(seed + 77); var r = new KalahRun(s.each); while (!r.Over) r.Play(r.Turn == 1 ? r.Computer(s.careless, dice) : k == 0 ? r.Any(dice) : r.Best(ahead[k], dice)); if (r.In[6] > r.In[13]) won[k]++; } l.Say($"{names[k]}: won {won[k]} of 100"); }
            l.Check(won[0] <= 20 && won[1] <= won[2] && won[2] >= 60, "thinking wins the star, playing anyhow seldom"); Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            l.Picture("kalah_view", eye, look, s.fieldOfView); l.Picture("kalah_hall", o + new Vector3(-22f, 15f, -24f), o, 60f); cursor.SetActive(false); l.Finish();
        }
    }
}
#endif
