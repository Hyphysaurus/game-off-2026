#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the mirror picture (D-0538). Re-run safe: replaces its own root.</summary>
    public static class MirrorLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Apart = 1.3f;

        [MenuItem("Shift Jam/Mini Games/Land Mirror Picture (D-0538)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Mirror");
            if (!l.Open("Mirror Picture (D-0538)")) return;
            var s = l.Settings<MirrorSettings>(MirrorSettings.ResourceName); l.Cue(s, "put", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "round", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float High = 0.9f, Wide = MirrorRun.Wide * Apart + 1.6f, Deep = MirrorRun.Rows * Apart + 1.6f; float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f); (string room, Vector3 wish)[] rooms = { ("Bedroom", new Vector3(-45f, 0f, 45f)), ("Playroom", new Vector3(440f, 0f, -60f)), ("Garden", new Vector3(450f, lawn, 170f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, new Vector2(Wide * 0.5f + 1.5f, Deep * 0.5f + 1.5f), 18f, 200f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Mirror picture", room); Vector3 o = l.Root.position;

            Material white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), grey = l.Paint("MirrorHalf", new Color(0.8f, 0.84f, 0.88f), 0.3f), hole = l.Paint("MirrorHole", new Color(0.55f, 0.58f, 0.63f), 0.1f), glass = l.Paint("MirrorGlass", new Color(0.6f, 0.86f, 0.95f), 0.9f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Material[] colours = { l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("GearYellow", new Color(0.98f, 0.76f, 0.2f), 0.4f), l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform table = l.Child("Table", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High, Deep); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Transform board = l.Child("Board", l.Root, o + Vector3.up * High, Quaternion.identity); float w = MirrorRun.Half * Apart, d = MirrorRun.Rows * Apart + 0.2f; Part(PrimitiveType.Cube, "Shown half", board, new Vector3(-w * 0.5f, -0.04f, 0f), new Vector3(w, 0.1f, d), grey); Part(PrimitiveType.Cube, "Other half", board, new Vector3(w * 0.5f, -0.04f, 0f), new Vector3(w, 0.1f, d), white); Part(PrimitiveType.Cube, "Mirror", board, new Vector3(0f, 0.12f, 0f), new Vector3(0.1f, 0.34f, d + 0.3f), glass);
            Vector3 At(int i) => new Vector3((i % MirrorRun.Wide - (MirrorRun.Wide - 1) * 0.5f) * Apart, 0f, (i / MirrorRun.Wide - (MirrorRun.Rows - 1) * 0.5f) * Apart); int all = MirrorRun.Wide * MirrorRun.Rows; for (int i = 0; i < all; i++) Part(PrimitiveType.Cylinder, "Hole", board, At(i) + Vector3.up * 0.012f, new Vector3(0.5f, 0.006f, 0.5f), hole); MeshRenderer[] pegs = Enumerable.Range(0, all).Select(i => Part(PrimitiveType.Cylinder, "Peg " + (i + 1), board, At(i) + Vector3.up * 0.17f, new Vector3(0.98f, 0.16f, 0.98f), colours[0]).GetComponent<MeshRenderer>()).ToArray(); GameObject cursor = Part(PrimitiveType.Cube, "Cursor", board, Vector3.up * 0.018f, new Vector3(Apart - 0.06f, 0.012f, Apart - 0.06f), gold);

            Vector3 look = o + Vector3.up * High, eye = look + new Vector3(0f, 13.2f, -5.2f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(Wide + 3f, 5f, Deep + 3f); play.gameObject.AddComponent<ClawGameView>(); var session = play.gameObject.AddComponent<MiniGameSession>();
            l.Set(play.gameObject.AddComponent<MirrorGame>(), ("session", session), ("view", view), ("board", board), ("pegs", pegs.Cast<Object>().ToArray()), ("colours", colours.Cast<Object>().ToArray()), ("cursor", cursor.transform), ("apart", Apart));

            // a peg takes a hand so many seconds; a wrong one is found and put right at the end
            (string name, float each, float wrong, bool knows)[] hands = { ("2 s a peg", 2f, 0.05f, true), ("2.8 s a peg, one in ten wrong", 2.8f, 0.1f, true), ("4 s a peg", 4f, 0.1f, true), ("2 s a peg, never turns it", 2f, 0f, false) }; foreach (var h in hands) { int star = 0; float left = 0f, rounds = 0f; for (int seed = 0; seed < 200; seed++) { MirrorRun r = Play(s, seed, h.each, h.wrong, h.knows); if (r.Won) star++; left += Mathf.Max(0f, r.Seconds) / 200f; rounds += r.Round / 200f; } l.Say($"{h.name}: the star {star} of 200, {rounds:F1} pictures, {left:F0} s left"); if (h.each == 2f) l.Check(h.knows ? star >= 190 : star == 0, h.knows ? "a good hand wins the star" : "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); var show = new MirrorRun(s, 3); int put = 0; for (int i = 0; i < all && put < 4; i++) { int x = i % MirrorRun.Wide, y = i / MirrorRun.Wide; if (x >= MirrorRun.Half && show.Wanted(x, y) > 0) { show.Put(x, y, show.Wanted(x, y)); put++; cursor.transform.localPosition = At(i + MirrorRun.Wide) + Vector3.up * 0.018f; } } MirrorGame.Show(show, pegs, colours); l.Picture("mirror_view", eye, look, s.fieldOfView); cursor.SetActive(false); l.Picture("mirror_room", o + new Vector3(-14f, 11f, -16f), o + Vector3.up, 60f); l.Finish();
        }

        private static MirrorRun Play(MirrorSettings s, int seed, float each, float wrong, bool knows)
        {
            var r = new MirrorRun(s, seed); var dice = new System.Random(seed);
            while (!r.Over) { bool any = false; for (int x = MirrorRun.Half; x < MirrorRun.Wide && !r.Clear && !r.Over; x++) for (int y = 0; y < MirrorRun.Rows && !r.Clear && !r.Over; y++) { int want = knows ? r.Wanted(x, y) : r.At[MirrorRun.Wide - 1 - x, y]; if (r.At[x, y] == want) continue; any = true; r.Tick(each); if (r.Over) break; r.Put(x, y, dice.NextDouble() < wrong ? dice.Next(MirrorRun.Colours + 1) : want); } if (r.Clear) r.Next(); else if (!any) r.Tick(5f); }
            return r;
        }
    }
}
#endif
