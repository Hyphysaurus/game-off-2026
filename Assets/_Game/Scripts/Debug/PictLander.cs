#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands picture by numbers in the bedroom (D-0507). Re-run safe: replaces its own root.</summary>
    public static class PictLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 1.4f, High = 0.9f, Side = 3.4f;   // the room for the numbers, left and at the top

        [MenuItem("Shift Jam/Mini Games/Land Picture By Numbers (D-0507)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Pict");
            if (!l.Open("Picture By Numbers (D-0507)")) return;
            var s = l.Settings<PictSettings>(PictSettings.ResourceName); l.Cue(s, "paint", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "cross", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "picture", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Picture by numbers", "Bedroom"); const int N = PictRun.Side; float wide = N * Step + Side; l.Root.position = l.Free(new Vector3(20f, 0f, -40f), Vector2.one * (wide * 0.5f + 2.2f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material paper = l.Paint("PictPaper", new Color(0.97f, 0.96f, 0.91f), 0.1f), sheet = l.Paint("PictSheet", new Color(0.72f, 0.82f, 0.86f), 0.1f), line = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF"); l.Check(font != null, "the game's font");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform board = l.Child("Board", l.Root, o, Quaternion.identity), wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(wide + 0.9f, High - 0.2f, wide + 0.9f); Part(PrimitiveType.Cube, "Sheet", board, Vector3.up * (High - 0.15f), new Vector3(wide, 0.2f, wide), sheet); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 0.9f, High, wide + 0.9f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-wide * 0.5f + Side + Step * 0.5f, High, wide * 0.5f - Side - Step * 0.5f), Quaternion.identity); float half = (N - 1) * 0.5f * Step; Part(PrimitiveType.Cube, "Lines", corner, new Vector3(half, -0.02f, -half), new Vector3(N * Step + 0.06f, 0.03f, N * Step + 0.06f), line);
            var squares = new Object[PictRun.Cells]; var crosses = new Object[PictRun.Cells]; for (int i = 0; i < PictRun.Cells; i++)
            {
                Vector3 at = new Vector3(i % N * Step, 0f, -(i / N) * Step); squares[i] = Part(PrimitiveType.Cube, "Square " + (i + 1), corner, at, new Vector3(Step - 0.07f, 0.06f, Step - 0.07f), paper).GetComponent<MeshRenderer>();
                Transform x = l.Child("Cross", corner, corner.TransformPoint(at + Vector3.up * 0.05f), Quaternion.Euler(0f, 45f, 0f)); Part(PrimitiveType.Cube, "Bar", x, Vector3.zero, new Vector3(0.8f, 0.02f, 0.1f), red); Part(PrimitiveType.Cube, "Bar", x, Vector3.zero, new Vector3(0.1f, 0.02f, 0.8f), red); x.gameObject.SetActive(false); crosses[i] = x.gameObject;
            }
            TextMeshPro Text(string name, Vector3 at, Vector2 size, TextAlignmentOptions to) { var g = new GameObject(name); g.transform.SetParent(corner, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); var t = g.AddComponent<TextMeshPro>(); if (font != null) t.font = font; t.fontSize = 7.5f; t.alignment = to; t.lineSpacing = -22f; t.rectTransform.sizeDelta = size; t.color = new Color(0.1f, 0.1f, 0.12f); return t; }
            var rows = new Object[N]; var columns = new Object[N]; for (int i = 0; i < N; i++) { rows[i] = Text("Row " + (i + 1), new Vector3(-Step * 0.5f - Side * 0.5f - 0.15f, 0f, -i * Step), new Vector2(Side - 0.3f, Step), TextAlignmentOptions.Right); columns[i] = Text("Column " + (i + 1), new Vector3(i * Step, 0f, Step * 0.5f + Side * 0.5f + 0.1f), new Vector2(Step, Side - 0.2f), TextAlignmentOptions.Bottom); }
            GameObject cursor = Part(PrimitiveType.Cube, "Cursor", corner, Vector3.up * -0.01f, new Vector3(Step + 0.22f, 0.05f, Step + 0.22f), gold);

            Vector3 eye = o + new Vector3(0f, 19.5f, -11f), look = o + new Vector3(0f, High, -0.2f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(wide + 5f, 5f, wide + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<PictGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("squares", squares), ("crosses", crosses), ("rows", rows), ("columns", columns), ("cursor", cursor.transform), ("paper", paper.GetColor("_BaseColor")));

            foreach (PictSettings.Picture p in s.pictures) { var r = new PictRun(p.rows); bool found = r.Think(), same = Enumerable.Range(0, PictRun.Cells).All(i => r.Is(i) == (r.At[i] == PictRun.Cell.Painted)); l.Check(p.rows.Split('/').Length == N && p.rows.Split('/').All(x => x.Length == N) && found && same, $"{p.name} can be found by thinking alone, and nothing else fits"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var block = new MaterialPropertyBlock(); void Pose(PictRun r, bool half2) { for (int i = 0; i < N; i++) { ((TextMeshPro)rows[i]).text = PictGame.Words(r.Runs(true, i, false), "  "); ((TextMeshPro)columns[i]).text = PictGame.Words(r.Runs(false, i, false), "\n"); } for (int i = 0; i < PictRun.Cells; i++) { bool known = half2 && i / N < 5; block.SetColor("_BaseColor", known && r.Is(i) ? new Color(0.16f, 0.18f, 0.24f) : paper.GetColor("_BaseColor")); if (known && r.Is(i)) ((MeshRenderer)squares[i]).SetPropertyBlock(block); else ((MeshRenderer)squares[i]).SetPropertyBlock(null); ((GameObject)crosses[i]).SetActive(known && !r.Is(i)); } }
            Pose(new PictRun(s.pictures[2].rows), true); cursor.transform.localPosition = new Vector3(2 * Step, -0.01f, -6 * Step); l.Picture("pict_view", eye, look, s.fieldOfView); Pose(new PictRun(s.pictures[0].rows), false); cursor.SetActive(false); l.Picture("pict_room", o + new Vector3(-18f, 14f, -20f), o + Vector3.up, 60f); l.Finish();
        }
    }
}
#endif
