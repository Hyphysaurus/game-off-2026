#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the toy crane (D-0537). Re-run safe: replaces its own root.</summary>
    public static class CraneLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Crane (D-0537)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Crane");
            if (!l.Open("Crane (D-0537)")) return;
            var s = l.Settings<CraneSettings>(CraneSettings.ResourceName); l.Cue(s, "hook", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "placed", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "broken", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float High = 0.5f, Wide = CraneRun.HalfX * 2f + 3.4f, Deep = 3.6f; float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f); (string room, Vector3 wish)[] rooms = { ("Bedroom", new Vector3(0f, 0f, 60f)), ("Playroom", new Vector3(440f, 0f, -60f)), ("Garden", new Vector3(450f, lawn, 170f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, new Vector2(Wide * 0.5f + 1.2f, Deep * 0.5f + 2f), 18f, 200f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Toy crane", room); Vector3 o = l.Root.position;

            Material yellow = l.Paint("GearYellow", new Color(0.98f, 0.76f, 0.2f), 0.4f), dark = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), brown = l.Paint("CraneCrate", new Color(0.72f, 0.47f, 0.25f), 0.1f), band = l.Paint("CraneBand", new Color(0.5f, 0.31f, 0.16f), 0.1f); Material[] stands = { l.Paint("GearGreen", new Color(0.36f, 0.75f, 0.38f), 0.4f), l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f), l.Paint("GearOrange", new Color(0.96f, 0.5f, 0.2f), 0.4f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            void Solid(Transform on, Vector3 at, Vector3 size) { var c = on.gameObject.AddComponent<BoxCollider>(); c.center = at; c.size = size; }
            Transform table = l.Child("Base", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High, Deep); Solid(table, Vector3.up * (High * 0.5f), new Vector3(Wide, High, Deep)); Transform board = l.Child("Board", l.Root, o + Vector3.up * High, Quaternion.identity);
            float post = CraneRun.HalfX + 1.1f; foreach (int side in new[] { -1, 1 }) { Part(PrimitiveType.Cube, "Post", board, new Vector3(side * post, CraneRun.Beam * 0.5f + 0.3f, 0f), new Vector3(0.5f, CraneRun.Beam + 0.6f, 0.5f), yellow); Solid(board, new Vector3(side * post, CraneRun.Beam * 0.5f + 0.3f, 0f), new Vector3(0.5f, CraneRun.Beam + 0.6f, 0.5f)); Part(PrimitiveType.Cube, "Foot", board, new Vector3(side * post, 0.15f, 0f), new Vector3(0.9f, 0.3f, 2.6f), dark); Part(PrimitiveType.Cube, "Brace", board, new Vector3(side * (post - 0.85f), CraneRun.Beam - 0.6f, 0f), new Vector3(0.25f, 2.3f, 0.25f), yellow).transform.localRotation = Quaternion.Euler(0f, 0f, side * -45f); } Part(PrimitiveType.Cube, "Beam", board, new Vector3(0f, CraneRun.Beam + 0.45f, 0f), new Vector3(post * 2f + 0.5f, 0.45f, 0.6f), yellow);
            Part(PrimitiveType.Cube, "Fetch mark", board, new Vector3(CraneRun.Fetch - 0.1f, 0.03f, 0f), new Vector3(1.7f, 0.06f, 2.2f), dark); for (int i = 0; i < CraneRun.Stands.Length; i++) { Vector2 p = CraneRun.Stands[i]; Transform t = l.Child("Stand " + (i + 1), board, board.TransformPoint(new Vector3(p.x, 0f, 0f)), Quaternion.identity); Part(PrimitiveType.Cube, "Body", t, Vector3.up * (p.y * 0.5f - 0.04f), new Vector3(CraneRun.StandHalf * 1.7f, p.y - 0.08f, 1.7f), stands[i]); Part(PrimitiveType.Cube, "Top", t, Vector3.up * (p.y - 0.08f), new Vector3(CraneRun.StandHalf * 2f, 0.16f, 2f), dark); Solid(t, Vector3.up * p.y * 0.5f, new Vector3(CraneRun.StandHalf * 2f, p.y, 2f)); }
            Transform Box(string name, Transform on, Vector3 at) { Transform t = l.Child(name, on, on.TransformPoint(at), on.rotation); float a = CraneRun.Half * 2f; Part(PrimitiveType.Cube, "Wood", t, Vector3.zero, Vector3.one * (a - 0.06f), brown); foreach (int y in new[] { -1, 1 }) { Part(PrimitiveType.Cube, "Band", t, new Vector3(0f, y * (CraneRun.Half - 0.1f), 0f), new Vector3(a, 0.2f, a), band); Part(PrimitiveType.Cube, "Edge", t, new Vector3(y * (CraneRun.Half - 0.1f), 0f, 0f), new Vector3(0.19f, a - 0.02f, a - 0.01f), band); } return t; }
            Transform trolley = l.Child("Trolley", board, board.TransformPoint(new Vector3(0f, CraneRun.Beam, 0f)), Quaternion.identity); Part(PrimitiveType.Cube, "Cart", trolley, Vector3.up * 0.1f, new Vector3(1.3f, 0.35f, 0.9f), red); Transform lean = l.Child("Lean", trolley, trolley.position, Quaternion.identity), rope = l.Child("Rope", lean, lean.position, Quaternion.identity); Part(PrimitiveType.Cylinder, "Line", rope, Vector3.down * 0.5f, new Vector3(0.1f, 0.5f, 0.1f), dark); Transform hook = l.Child("Hook", lean, lean.position, Quaternion.identity); Part(PrimitiveType.Cube, "Grip", hook, Vector3.up * 0.06f, new Vector3(0.7f, 0.2f, 0.7f), red); Transform crate = Box("Crate", board, Vector3.zero); Transform[] placed = Enumerable.Range(0, CraneRun.All).Select(i => { Vector2 p = CraneRun.Stands[i / CraneRun.OnEach]; return Box("Placed " + (i + 1), board, new Vector3(p.x, p.y + CraneRun.Half * (1 + i % CraneRun.OnEach * 2), 0f)); }).ToArray();

            Vector3 look = o + new Vector3(0f, High + 4.7f, 0f), eye = look + new Vector3(0f, 1.5f, -19f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(Wide + 2f, 4f, Deep + 3.6f); play.gameObject.AddComponent<ClawGameView>(); var session = play.gameObject.AddComponent<MiniGameSession>(); var game = play.gameObject.AddComponent<CraneGame>();
            l.Set(game, ("session", session), ("view", view), ("board", board), ("trolley", trolley), ("lean", lean), ("rope", rope), ("hook", hook), ("crate", crate), ("placed", placed.Cast<Object>().ToArray()));

            (string name, float gain, float off)[] hands = { ("waits until it hangs still", 1f, 0.18f), ("a little hasty", 1f, 0.35f), ("lets go at once when over it", 0f, 0.45f), ("lets go anywhere", -1f, 0f) }; foreach (var h in hands) { int star = 0; float n = 0f, left = 0f; for (int seed = 0; seed < 60; seed++) { CraneRun r = Play(s, seed, h.gain, h.off); n += r.Done / 60f; left += Mathf.Max(0f, r.Seconds) / 60f; if (r.Won) star++; } l.Say($"{h.name}: the star {star} of 60, {n:F1} crates, {left:F0} s left"); if (h.off == 0.18f) l.Check(star >= 50, "calm driving wins the star"); if (h.gain < 0f) l.Check(star == 0, "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, o + new Vector3(0f, High + 4.7f, -1f), ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            void Lay(float x, float r, float a, int there) { trolley.localPosition = new Vector3(x, CraneRun.Beam, 0f); lean.localRotation = Quaternion.Euler(0f, 0f, a); rope.localScale = new Vector3(1f, r - CraneRun.Half, 1f); hook.localPosition = Vector3.down * (r - CraneRun.Half); crate.localPosition = new Vector3(x + Mathf.Sin(a * Mathf.Deg2Rad) * r, CraneRun.Beam - Mathf.Cos(a * Mathf.Deg2Rad) * r, 0f); crate.localRotation = lean.localRotation; for (int i = 0; i < placed.Length; i++) placed[i].gameObject.SetActive(i < there); }
            Lay(5.4f, 4.6f, 12f, 3); l.Picture("crane_view", eye, look, s.fieldOfView); Lay(CraneRun.Fetch, 3f, 0f, 0); l.Picture("crane_room", o + new Vector3(-17f, 13f, -21f), o + Vector3.up * 3f, 60f); l.Finish();
        }

        private static CraneRun Play(CraneSettings s, int seed, float gain, float off)
        {
            var r = new CraneRun(s); var dice = new System.Random(seed); const float Dt = 0.01f; float aim = 0f, wait = 1f; int done = -1;
            while (!r.Over)
            {
                if (!r.Holds) { r.Tick(Dt, new Vector2(r.X > CraneRun.Fetch + 0.3f ? -1f : 0f, r.Rope > 2.4f ? 1f : 0f), false); done = -1; continue; }
                int i = System.Array.FindIndex(r.On, n => n < CraneRun.OnEach); if (done != i) { done = i; aim = ((float)dice.NextDouble() - 0.5f) * 0.3f; wait = 1f + (float)dice.NextDouble() * 3f; }
                if (gain < 0f) { r.Tick(Dt, new Vector2(0.8f, -0.2f), (wait -= Dt) < 0f); continue; }
                float to = CraneRun.Stands[i].x + aim - r.X, low = r.Crate.y - CraneRun.Half - r.Top(i); bool over = Mathf.Abs(r.Crate.x - CraneRun.Stands[i].x) < off && (gain == 0f || Mathf.Abs(r.Turning * r.Rope) < off * 3f), down = Mathf.Abs(to) < 0.8f && Mathf.Abs(r.Lean) * r.Rope < 0.9f; float clear = r.Top(i) + 1.2f; for (int k = 0; k < i; k++) if (r.X < CraneRun.Stands[k].x + 2f) clear = Mathf.Max(clear, r.Top(k) + 1.2f); clear += CraneRun.Half; float up = down ? (low > 0.5f ? -1f : 0f) : Mathf.Clamp((clear - r.Crate.y) * 2f, -1f, 1f);
                // towards it, braking early, and after the crate when it swings
                bool low2 = r.Crate.y < clear - 0.5f && Mathf.Abs(to) > 0.8f; float x = low2 ? 0f : Mathf.Clamp(to * 0.55f + gain * r.Lean * 1.6f, -1f, 1f); r.Tick(Dt, new Vector2(x, up), over && low < s.drop * 0.8f);
            }
            return r;
        }
    }
}
#endif
