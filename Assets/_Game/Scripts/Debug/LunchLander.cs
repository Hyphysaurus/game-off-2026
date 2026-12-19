#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sandwich stand in the garden (D-0513). Re-run safe: replaces its own root.</summary>
    public static class LunchLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 1.4f, Wide = 16f, Deep = 8f, Thick = 0.42f;

        [MenuItem("Shift Jam/Mini Games/Land Sandwich Stand (D-0513)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Lunch");
            if (!l.Open("Sandwich Stand (D-0513)")) return;
            var s = l.Settings<LunchSettings>(LunchSettings.ResourceName); l.Cue(s, "piece", Sfx + "Toys/Chess_Move.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "order", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Sandwich stand", "Garden"); var wish = new Vector3(385f, 0f, 190f); wish.y = l.TopOf(new Vector3(560f, -100f, 250f), 120f); l.Root.position = l.Free(wish, new Vector2(Wide * 0.5f + 2.5f, Deep * 0.5f + 2.5f), 18f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material cloth = l.Paint("LunchCloth", new Color(0.36f, 0.66f, 0.78f), 0.05f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), bread = l.Paint("LunchBread", new Color(0.83f, 0.58f, 0.3f), 0.15f), cheese = l.Paint("LunchCheese", new Color(1f, 0.78f, 0.18f), 0.3f), leaf = l.Paint("LunchLeaf", new Color(0.36f, 0.74f, 0.24f), 0.2f), tomato = l.Paint("LunchTomato", new Color(0.88f, 0.16f, 0.12f), 0.5f), ham = l.Paint("LunchHam", new Color(0.97f, 0.6f, 0.66f), 0.3f), grape = l.Paint("LunchOnion", new Color(0.5f, 0.25f, 0.6f), 0.4f), brass = l.Paint("WeighBrass", new Color(0.86f, 0.66f, 0.25f), 0.65f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            // the kinds differ in shape as well as in colour
            void Piece(int kind, Transform on, float up)
            {
                Transform t = l.Child(new[] { "Bread", "Cheese", "Salad", "Tomato", "Ham", "Onion" }[kind], on, on.position, Quaternion.identity); t.localPosition = Vector3.up * up; switch (kind)
                {
                    case 0: Part(PrimitiveType.Cube, "Slice", t, Vector3.up * 0.2f, new Vector3(2.1f, 0.38f, 2.1f), bread); break;
                    case 1: Part(PrimitiveType.Cube, "Slice", t, Vector3.up * 0.16f, new Vector3(2.3f, 0.16f, 2.3f), cheese).transform.localRotation = Quaternion.Euler(0f, 45f, 0f); break;
                    case 2: for (int i = 0; i < 5; i++) Part(PrimitiveType.Sphere, "Leaf", t, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.2f, 0.72f), new Vector3(1.15f, 0.36f, 1.15f), leaf); break;
                    case 3: foreach (float x in new[] { -0.55f, 0.55f }) foreach (float z in new[] { -0.55f, 0.55f }) Part(PrimitiveType.Cylinder, "Slice", t, new Vector3(x, 0.2f, z), new Vector3(1.05f, 0.16f, 1.05f), tomato); break;
                    case 4: Part(PrimitiveType.Cylinder, "Slice", t, Vector3.up * 0.2f, new Vector3(2.5f, 0.13f, 2.5f), ham); break;
                    default: foreach (float z in new[] { -0.7f, 0f, 0.7f }) Part(PrimitiveType.Cube, "Strip", t, new Vector3(0f, 0.2f, z), new Vector3(2.3f, 0.24f, 0.34f), grape); break;
                }
            }
            Transform table = l.Child("Table", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.3f); wood.localScale = new Vector3(Wide + 0.8f, High + 0.2f, Deep + 0.8f); Part(PrimitiveType.Cube, "Cloth", table, Vector3.up * (High - 0.15f), new Vector3(Wide, 0.3f, Deep), cloth); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide + 0.8f, High, Deep + 0.8f);
            Transform top = l.Child("Top", l.Root, o + Vector3.up * High, Quaternion.identity); var bins = new Object[LunchRun.Kinds]; for (int k = 0; k < bins.Length; k++) { Transform b = l.Child("Bin " + (k + 1), top, top.TransformPoint(new Vector3((k - 2.5f) * 2.6f, 0f, -2.3f)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Plate", b, Vector3.up * 0.06f, new Vector3(2.45f, 0.05f, 2.45f), white); Piece(k, b, 0.1f); b.GetChild(1).localScale = Vector3.one * 0.78f; bins[k] = b; }
            Transform[] Stack(string name, float x) { Transform plate = l.Child(name, top, top.TransformPoint(new Vector3(x, 0f, 1.7f)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Plate", plate, Vector3.up * 0.06f, new Vector3(3.6f, 0.05f, 3.6f), white); Transform pile = l.Child("Pile", plate, plate.position + Vector3.up * 0.1f, Quaternion.identity); return Enumerable.Range(0, LunchGame.Most).Select(i => { Transform t = l.Child("Place " + (i + 1), pile, pile.position, Quaternion.identity); for (int k = 0; k < LunchRun.Kinds; k++) Piece(k, t, 0f); LunchGame.Pose(t, i, -1, Thick); return t; }).ToArray(); }
            Transform[] example = Stack("Example", -3.4f), mine = Stack("Yours", 3.4f); GameObject cover = Part(PrimitiveType.Cylinder, "Cover", top, new Vector3(-3.4f, 1.95f, 1.7f), new Vector3(3.5f, 1.85f, 3.5f), brass); Part(PrimitiveType.Sphere, "Knob", cover.transform, new Vector3(0f, 1.06f, 0f), new Vector3(0.16f, 0.3f, 0.16f), brass); cover.SetActive(false); GameObject cursor = Part(PrimitiveType.Cylinder, "Cursor", top, Vector3.up * 0.03f, new Vector3(2.95f, 0.03f, 2.95f), gold);

            Vector3 eye = o + new Vector3(0f, 10.5f, -14.5f), look = o + new Vector3(0f, High + 0.9f, 0.3f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 5f, 5f, Deep + 5f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<LunchGame>(), ("session", session), ("view", view), ("bins", bins), ("example", example.Cast<Object>().ToArray()), ("mine", mine.Cast<Object>().ToArray()), ("cover", cover), ("cursor", cursor.transform), ("thick", Thick));

            string[] names = { "remembers all, 0.6 s a piece", "remembers all, 1 s a piece", "forgets one in twelve, 0.7 s a piece", "guesses a third of what is covered, 0.7 s a piece", "takes anything" }; for (int k = 0; k < names.Length; k++) { int star = 0; float n = 0f, left = 0f; for (int seed = 0; seed < 200; seed++) { LunchRun r = Play(s, seed, k); n += r.Done / 200f; left += Mathf.Max(0f, r.Left) / 200f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} orders, {left:F0} s left"); if (k == 0) l.Check(star >= 190, "a quick good memory wins the star"); if (k == 4) l.Check(star == 0, "taking anything does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 0.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            int[] show = { 0, 3, 2, 1, 5, 4, 0 }; for (int i = 0; i < LunchGame.Most; i++) { LunchGame.Pose(example[i], i, i < show.Length ? show[i] : -1, Thick); LunchGame.Pose(mine[i], i, i < 4 ? show[i] : -1, Thick); } cursor.transform.localPosition = new Vector3(2.5f * 2.6f, 0.03f, -2.3f); l.Picture("lunch_view", eye, look, s.fieldOfView); cover.SetActive(true); l.Picture("lunch_covered", eye, look, s.fieldOfView); cover.SetActive(false);
            for (int i = 0; i < LunchGame.Most; i++) { LunchGame.Pose(example[i], i, -1, Thick); LunchGame.Pose(mine[i], i, -1, Thick); } cursor.SetActive(false); l.Picture("lunch_room", o + new Vector3(-18f, 13f, -20f), o + Vector3.up, 60f); l.Finish();
        }

        private static LunchRun Play(LunchSettings s, int seed, int kind)
        {
            var run = new LunchRun(s, seed); var dice = new System.Random(seed + 9); const float Dt = 1f / 30f; float each = new[] { 0.6f, 1f, 0.7f, 0.7f, 0.5f }[kind], wait = 1f;
            while (!run.Over)
            {
                run.Tick(Dt); if ((wait -= Dt) > 0f) continue; wait = each; int want = run.Order[run.Stacked]; if (kind == 4 || (kind == 2 && dice.Next(12) == 0) || (kind == 3 && run.Covered && run.Stacked > 0 && dice.Next(3) == 0)) want = dice.Next(LunchRun.Kinds);
                LunchRun.Event e = run.Take(want); if (e == LunchRun.Event.Order) wait = each + (kind == 1 ? 1f : 0.7f);
            }
            return run;
        }
    }
}
#endif
