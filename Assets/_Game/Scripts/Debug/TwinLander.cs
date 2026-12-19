#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the twin tiles (D-0531). Re-run safe: replaces its own root.</summary>
    public static class TwinLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private static readonly Vector3 Step = new Vector3(1.6f, 0.55f, 2.1f);
        private const string Signs = "ABCDEFGHKMRS";

        [MenuItem("Shift Jam/Mini Games/Land Twin Tiles (D-0531)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Twin");
            if (!l.Open("Twin Tiles (D-0531)")) return;
            var s = l.Settings<TwinSettings>(TwinSettings.ResourceName); l.Cue(s, "take", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "pair", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "deal", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float High = 0.9f; float wide = TwinRun.Layers[0].x * Step.x + 1.6f, deep = TwinRun.Layers[0].y * Step.z + 1.6f; (string room, Vector3 wish)[] rooms = { ("Hallway", new Vector3(200f, 0f, -60f)), ("Bedroom", new Vector3(-60f, 0f, -20f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, new Vector2(wide * 0.5f + 1.6f, deep * 0.5f + 1.8f), 18f, r.room == "Hallway" ? 50f : 170f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Twin tiles", room); Vector3 o = l.Root.position;

            Material cloth = l.Paint("TwinCloth", new Color(0.12f, 0.36f, 0.34f), 0.05f), free = l.Paint("TwinFree", new Color(0.97f, 0.95f, 0.88f), 0.35f), shut = l.Paint("TwinShut", new Color(0.62f, 0.6f, 0.56f), 0.2f), held = l.Paint("TwinBlue", new Color(0.55f, 0.82f, 1f), 0.35f), under = l.Paint("TwinUnder", new Color(0.83f, 0.5f, 0.28f), 0.2f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); TMP_FontAsset font = Resources.Load<TMP_FontAsset>("HUD/Fredoka SDF");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform table = l.Child("Table", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(wide, High, deep); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide, High, deep);
            Transform board = l.Child("Board", l.Root, o + Vector3.up * High, Quaternion.identity); Part(PrimitiveType.Cube, "Cloth", board, Vector3.down * 0.06f, new Vector3(wide - 0.8f, 0.1f, deep - 0.8f), cloth);
            var tiles = new Transform[TwinRun.Tiles]; var bodies = new MeshRenderer[TwinRun.Tiles]; var faces = new TMP_Text[TwinRun.Tiles]; Vector3 first = new Vector3(-(TwinRun.Layers[0].x - 1) * 0.5f * Step.x, 0f, -(TwinRun.Layers[0].y - 1) * 0.5f * Step.z);
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector3Int p = TwinRun.Place(i); Transform t = l.Child("Tile " + (i + 1), board, board.TransformPoint(first + new Vector3(p.x * Step.x, p.z * Step.y, p.y * Step.z)), Quaternion.identity); Part(PrimitiveType.Cube, "Back", t, Vector3.up * 0.1f, new Vector3(Step.x - 0.1f, 0.2f, Step.z - 0.1f), under).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bodies[i] = Part(PrimitiveType.Cube, "Body", t, Vector3.up * 0.36f, new Vector3(Step.x - 0.1f, 0.34f, Step.z - 0.1f), free).GetComponent<MeshRenderer>();
                var g = new GameObject("Sign"); g.transform.SetParent(t, false); g.transform.localPosition = Vector3.up * 0.545f; g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); var text = g.AddComponent<TextMeshPro>(); if (font != null) text.font = font; text.fontSize = 13f; text.fontStyle = FontStyles.Bold; text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(2f, 2f); text.sortingOrder = 1; tiles[i] = t; faces[i] = text;
            }
            Transform cursor = l.Child("Cursor", board, board.position, Quaternion.identity); Part(PrimitiveType.Cube, "Round it", cursor, Vector3.up * 0.3f, new Vector3(Step.x + 0.14f, 0.5f, Step.z + 0.14f), gold);
            Color[] colours = { new Color(0.85f, 0.15f, 0.18f), new Color(0.1f, 0.4f, 0.85f), new Color(0.08f, 0.55f, 0.25f), new Color(0.85f, 0.45f, 0.05f), new Color(0.5f, 0.2f, 0.7f), new Color(0.05f, 0.55f, 0.6f), new Color(0.8f, 0.15f, 0.5f), new Color(0.4f, 0.28f, 0.15f), new Color(0.15f, 0.2f, 0.45f), new Color(0.45f, 0.5f, 0.05f), new Color(0.1f, 0.1f, 0.12f), new Color(0.65f, 0.1f, 0.05f) };

            Vector3 look = o + new Vector3(0f, High + 0.3f, 0f), eye = look + new Vector3(0f, 14.6f, -6.2f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(wide + 3.2f, 5f, deep + 3.6f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>(); var game = spot.gameObject.AddComponent<TwinGame>();
            l.Set(game, ("session", session), ("view", view), ("tiles", tiles.Cast<Object>().ToArray()), ("bodies", bodies.Cast<Object>().ToArray()), ("faces", faces.Cast<Object>().ToArray()), ("free", free), ("blocked", shut), ("held", held), ("cursor", cursor)); var so = new SerializedObject(game); so.FindProperty("step").vector3Value = Step; so.FindProperty("signs").stringValue = Signs; SerializedProperty cs = so.FindProperty("colours"); cs.arraySize = colours.Length; for (int i = 0; i < colours.Length; i++) cs.GetArrayElementAtIndex(i).colorValue = colours[i]; so.ApplyModifiedPropertiesWithoutUndo();

            l.Check(Enumerable.Range(0, TwinRun.Tiles).All(i => TwinRun.TileAt(TwinRun.Place(i)) == i) && new TwinRun(s, 1).Kind.GroupBy(k => k).All(g => g.Count() == 4), "48 places, four tiles of a kind"); (string name, int kind)[] hands = { ("takes what frees the most", 0), ("takes any pair it sees", 1) }; foreach (var h in hands) { int star = 0, clean = 0; float left = 0f; for (int seed = 0; seed < 300; seed++) { TwinRun r = Play(s, seed, h.kind); if (r.Won) { star++; if (r.Deals == s.deals) clean++; } left += r.Left / 300f; } l.Say($"{h.name}: the star {star} of 300, {clean} without a new deal, {left:F1} tiles left on average"); if (h.kind == 0) l.Check(star >= 240, "good taking wins the star"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 2f, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); var show = new TwinRun(s, 4); void Lay() => TwinGame.Lay(show, tiles, bodies, faces, free, shut, held, Signs, colours); for (int n = 0; n < 5; n++) One(show, 0, new System.Random(1)); int pick = Enumerable.Range(0, TwinRun.Tiles).First(i => show.Free(i)); show.Choose(pick); Lay(); cursor.localPosition = tiles[pick].localPosition; l.Picture("twin_view", eye, look, s.fieldOfView); show = new TwinRun(s, 4); Lay(); cursor.gameObject.SetActive(false); l.Picture("twin_room", o + new Vector3(-16f, 12f, -18f), o + Vector3.up, 60f); l.Finish();
        }

        private static bool One(TwinRun r, int kind, System.Random dice)
        {
            var pairs = new List<(int, int)>(); for (int a = 0; a < TwinRun.Tiles; a++) if (r.Free(a)) for (int b = a + 1; b < TwinRun.Tiles; b++) if (r.Kind[a] == r.Kind[b] && r.Free(b)) pairs.Add((a, b)); if (pairs.Count == 0) return false; (int, int) best = pairs[dice.Next(pairs.Count)];
            if (kind == 0) { int most = -1; foreach (var p in pairs) { var gone = (bool[])r.Gone.Clone(); gone[p.Item1] = gone[p.Item2] = true; int n = 0; for (int i = 0; i < TwinRun.Tiles; i++) if (TwinRun.Free(i, gone)) n++; n = n * 4 + TwinRun.Place(p.Item1).z + TwinRun.Place(p.Item2).z; if (n > most) { most = n; best = p; } } } r.Choose(best.Item1); r.Choose(best.Item2); return true;
        }
        private static TwinRun Play(TwinSettings s, int seed, int kind) { var r = new TwinRun(s, seed); var dice = new System.Random(seed); while (!r.Over && One(r, kind, dice)) { } return r; }
    }
}
#endif
