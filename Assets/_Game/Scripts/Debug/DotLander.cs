#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands matchstick boxes in the kitchen (D-0477). Re-run safe: replaces its own root.</summary>
    public static class DotLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Step = 3f, High = 0.6f, Wide = DotRun.W * Step + 2.4f, Deep = DotRun.H * Step + 2.4f;

        [MenuItem("Shift Jam/Mini Games/Land Matchstick Boxes (D-0477)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Dot");
            if (!l.Open("Matchstick Boxes (D-0477)")) return;
            var s = l.Settings<DotSettings>(DotSettings.ResourceName);
            l.Cue(s, "lay", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "box", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Matchstick boxes", "Downstairs");
            l.Root.position = l.Free(new Vector3(570f, -160f, -200f), new Vector2(Wide * 0.5f + 6f, Deep * 0.5f + 3f), 18f, 160f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform board = l.Child("Board", l.Root, o, Quaternion.identity); Transform wood = l.Block("Wood", board); wood.localPosition = Vector3.up * (High * 0.5f); wood.localScale = new Vector3(Wide, High, Deep); var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Material dark = l.Paint("PegHole", new Color(0.3f, 0.19f, 0.12f), 0.2f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f);
            Transform corner = l.Child("Corner", l.Root, o + new Vector3(-DotRun.W * 0.5f * Step, High, -DotRun.H * 0.5f * Step), Quaternion.identity);
            GameObject Flat(PrimitiveType kind, string name, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(corner, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            for (int y = 0; y <= DotRun.H; y++) for (int x = 0; x <= DotRun.W; x++) Flat(PrimitiveType.Cylinder, "Dot", new Vector3(x * Step, 0.02f, y * Step), new Vector3(0.55f, 0.02f, 0.55f), dark);
            var boxes = new Object[DotRun.Boxes]; for (int i = 0; i < boxes.Length; i++) boxes[i] = Flat(PrimitiveType.Cube, "Box " + (i + 1), new Vector3((i % DotRun.W + 0.5f) * Step, 0.01f, (i / DotRun.W + 0.5f) * Step), new Vector3(Step * 0.8f, 0.04f, Step * 0.8f), i % 2 == 0 ? blue : red).GetComponent<MeshRenderer>();
            Transform Match(string name, Transform on, Vector3 at, float turn, string prefab, float length)
            {
                Transform t = l.Child(name, on, on.TransformPoint(at), Quaternion.identity); GameObject g = l.Place(Pack + "Prefabs/Stationery/" + prefab + ".prefab", t); if (g == null) return t; foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
                Vector3 b = MiniGameLanding.Box(g.transform).size; if (b.y > b.x && b.y > b.z) g.transform.rotation = Quaternion.Euler(0f, 0f, 90f) * g.transform.rotation; else if (b.z > b.x) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * g.transform.rotation;
                g.transform.localScale *= length / MiniGameLanding.Box(g.transform).size.x; Bounds c2 = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(c2.center.x, c2.min.y, c2.center.z); t.localRotation = Quaternion.Euler(0f, turn, 0f); return t;
            }
            var matches = new Object[DotRun.Lines]; for (int i = 0; i < matches.Length; i++) { Vector2 m = DotRun.Middle(i) * Step; matches[i] = Match("Match " + (i + 1), corner, new Vector3(m.x, 0.04f, m.y), (i < DotRun.Across ? 0f : 90f) + (i % 2 == 0 ? 0f : 180f), "Match_0" + (i % 2 + 1), Step * 0.9f); }
            // a few spare ones beside the board
            for (int i = 0; i < 5; i++) Match("Spare", l.Root, new Vector3(Wide * 0.5f + 2.2f + i * 0.35f, 0.03f, -2f + i * 0.7f), 70f + i * 23f, "Match_01", Step * 0.9f);
            GameObject cursor = new GameObject("Cursor"); cursor.transform.SetParent(corner, false); Vector2 first = DotRun.Middle(12) * Step; cursor.transform.localPosition = new Vector3(first.x, 0.06f, first.y); GameObject bar = Flat(PrimitiveType.Cube, "Bar", Vector3.zero, Vector3.one, gold); bar.transform.SetParent(cursor.transform, false); bar.transform.localScale = new Vector3(Step * 0.85f, 0.05f, 0.5f);

            Vector3 eye = o + new Vector3(0f, 20f, -14f), look = o + new Vector3(0f, High, -0.5f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(Wide + 5f, 6f, Deep + 5f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<DotGame>(), ("session", session), ("view", view), ("corner", corner), ("step", Step), ("matches", matches), ("boxes", boxes), ("yours", blue), ("its", red), ("cursor", cursor.transform));

            string[] names = { "careful", "closes boxes, looks no further", "anyhow" }; var won = new int[3]; bool fine = true; for (int k = 0; k < 3; k++) { for (int seed = 0; seed < 300; seed++) { var dice = new System.Random(seed); var r = new DotRun(); int laid = 0; while (!r.Over && laid < 100) { laid++; fine &= r.Lay(r.Turn == 1 ? r.Computer(s.careless, dice) : k == 0 ? r.Careful(dice) : k == 1 ? r.Greedy(dice) : r.Any(dice), out _); } fine &= r.Over && laid == DotRun.Lines && r.Count(0) + r.Count(1) == DotRun.Boxes; if (r.Count(0) > r.Count(1)) won[k]++; } l.Say($"{names[k]}: won {won[k]} of 300"); }
            l.Check(fine, $"every game ends after {DotRun.Lines} matches with all {DotRun.Boxes} boxes closed"); l.Check(won[0] >= 165 && won[1] <= 90 && won[2] <= 6, "care wins the star, others seldom do"); Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var show = new DotRun(); var d2 = new System.Random(4); for (int i = 0; i < 26; i++) show.Lay(show.Careful(d2), out _); for (int i = 0; i < matches.Length; i++) ((Transform)matches[i]).gameObject.SetActive(show.Laid[i]); for (int i = 0; i < boxes.Length; i++) { var r = (MeshRenderer)boxes[i]; r.gameObject.SetActive(show.Owner[i] >= 0); r.sharedMaterial = show.Owner[i] == 0 ? blue : red; }
            int free = System.Array.FindIndex(show.Laid, x => !x); Vector2 f = DotRun.Middle(free) * Step; cursor.transform.localPosition = new Vector3(f.x, 0.06f, f.y); cursor.transform.localRotation = Quaternion.Euler(0f, free < DotRun.Across ? 0f : 90f, 0f);
            l.Picture("dot_view", eye, look, s.fieldOfView); foreach (Object m in matches) ((Transform)m).gameObject.SetActive(false); foreach (Object b in boxes) ((MeshRenderer)b).gameObject.SetActive(false); cursor.SetActive(false); l.Picture("dot_kitchen", o + new Vector3(-22f, 15f, -24f), o, 60f); l.Finish();
        }
    }
}
#endif
