#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sea battle downstairs (D-0469). Re-run safe: replaces its own root.</summary>
    public static class SeaLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Step = 1.8f, High = 0.9f, Gap = 2f;

        [MenuItem("Shift Jam/Mini Games/Land Sea Battle (D-0469)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Sea");
            if (!l.Open("Sea Battle (D-0469)")) return;
            var s = l.Settings<SeaSettings>(SeaSettings.ResourceName);
            l.Cue(s, "shot", Sfx + "Toys/Toy_Gun_v1.wav"); l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "water", Sfx + "Toys/SoftToy_Rustle_v1.wav"); l.Cue(s, "sinks", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Sea battle", "Downstairs"); float wide = SeaRun.Side * Step;
            var wish = new Vector3(600f, 0f, -100f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(wide + Gap * 0.5f + 2.5f, wide * 0.5f + 3f), 24f, 260f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material sea = l.Paint("SeaBlue", new Color(0.16f, 0.42f, 0.68f), 0.5f), line = l.Paint("SeaLine", new Color(0.45f, 0.68f, 0.86f), 0.3f), red = l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            var corners = new Object[2]; var pegs = new Object[SeaRun.Cells * 2]; var ships = new Object[s.ships.Length * 2];
            for (int side = 0; side < 2; side++)
            {
                Transform board = l.Child(side == 0 ? "The player's sea" : "Their sea", l.Root, o + Vector3.right * ((side == 0 ? -1f : 1f) * (wide + Gap) * 0.5f), Quaternion.identity);
                void Part(string name, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, board); t.localPosition = at; t.localScale = size; if (m != null) t.GetComponentInChildren<Renderer>().sharedMaterial = m; }
                Part("Wood", Vector3.up * (High * 0.5f - 0.1f), new Vector3(wide + 1.2f, High - 0.2f, wide + 1.2f), null); Part("Water", Vector3.up * (High - 0.15f), new Vector3(wide, 0.3f, wide), sea);
                for (int i = 0; i <= SeaRun.Side; i++) { float p = (i - SeaRun.Side * 0.5f) * Step; Part("Line", new Vector3(p, High, 0f), new Vector3(0.07f, 0.03f, wide), line); Part("Line", new Vector3(0f, High, p), new Vector3(wide, 0.03f, 0.07f), line); }
                var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(wide + 1.2f, High, wide + 1.2f);
                Transform corner = l.Child("Corner", board, board.position + new Vector3(-(SeaRun.Side - 1) * 0.5f * Step, High, -(SeaRun.Side - 1) * 0.5f * Step), Quaternion.identity); corners[side] = corner;
                for (int i = 0; i < SeaRun.Cells; i++) { GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere); p.name = "Peg"; Object.DestroyImmediate(p.GetComponent<Collider>()); p.transform.SetParent(corner, false); p.transform.localScale = Vector3.one * 0.62f; p.transform.localPosition = new Vector3(i % SeaRun.Side * Step, 0.95f, i / SeaRun.Side * Step); p.GetComponent<MeshRenderer>().sharedMaterial = white; pegs[side * SeaRun.Cells + i] = p.GetComponent<MeshRenderer>(); }
                for (int i = 0; i < s.ships.Length; i++)
                {
                    Transform t = l.Child("Ship of " + s.ships[i], board, corner.position, Quaternion.identity); GameObject g = l.Place(Pack + "Prefabs/Wooden_Toys/Wooden_Ship_01.prefab", t); if (g == null) { l.Finish(); return; }
                    foreach (Component x in g.GetComponentsInChildren<Component>().Where(x => x is Collider || x is Rigidbody).OrderBy(x => x is Rigidbody ? 1 : 0)) Object.DestroyImmediate(x);
                    if (MiniGameLanding.Box(g.transform).size.x > MiniGameLanding.Box(g.transform).size.z) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * g.transform.rotation;
                    // as long as its squares; a holder stretches it, whichever way the model itself is turned
                    Bounds b = MiniGameLanding.Box(g.transform); Transform holder = l.Child("Stretch", t, t.position, Quaternion.identity); g.transform.SetParent(holder, true); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z); holder.localScale = new Vector3(1.15f / b.size.x, 1.5f / b.size.y, s.ships[i] * Step * 0.88f / b.size.z); ships[side * s.ships.Length + i] = t;
                }
            }
            GameObject Mark(string name, PrimitiveType kind, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(l.Root, false); g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            GameObject cursor = Mark("Cursor", PrimitiveType.Cube, new Vector3(Step * 0.95f, 0.1f, Step * 0.95f), gold), shell = Mark("Shell", PrimitiveType.Sphere, Vector3.one * 0.7f, l.Paint("DartAim", new Color(0.1f, 0.12f, 0.16f), 0.4f));

            Vector3 eye = o + new Vector3(0f, 25f, -18f), look = o + new Vector3(0f, High, -0.8f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(wide * 2f + Gap + 5f, 6f, wide + 6f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<SeaGame>(), ("session", session), ("view", view), ("corners", corners), ("step", Step), ("ships", ships), ("pegs", pegs), ("hit", red), ("water", white), ("cursor", cursor.transform), ("shell", shell.transform));

            int squares = s.ships.Sum(); bool fair = true; for (int seed = 0; seed < 300; seed++) { var sea1 = new SeaRun(s.ships, new System.Random(seed)); int lying = 0; for (int c = 0; c < SeaRun.Cells; c++) { int n = sea1.ShipAt(c); if (n < 0) continue; lying++; fair &= SeaRun.Round(c).All(r => sea1.ShipAt(r) < 0 || sea1.ShipAt(r) == n); } fair &= lying == squares; for (int c = 0; c < SeaRun.Cells; c++) sea1.Shoot(c); fair &= sea1.Afloat == 0 && sea1.Shoot(3) == -1; }
            l.Check(fair, "300 seas: all ships lie on the board, none touch, all can be sunk, no square twice");
            string[] names = { "shoots with sense", "finishes what is hit, else anywhere", "shoots anywhere" }; var won = new int[3]; for (int kind = 0; kind < 3; kind++) { for (int seed = 0; seed < 300; seed++) if (Wins(s, seed, kind)) won[kind]++; l.Say($"{names[kind]}: won {won[kind]} of 300"); }
            l.Check(won[0] >= 170 && won[1] >= 60 && won[2] <= 15, "sense wins the star, luck hardly ever");
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            var dice = new System.Random(5); for (int side = 0; side < 2; side++)   // a game half way, for the picture
            {
                var now = new SeaRun(s.ships, dice); for (int i = 0; i < 24; i++) now.Shoot(now.Aim(dice, 0.2)); var corner = (Transform)corners[side]; Vector3 At(int c) => corner.TransformPoint(new Vector3(c % SeaRun.Side * Step, 0f, c / SeaRun.Side * Step));
                for (int c = 0; c < SeaRun.Cells; c++) { var p = (MeshRenderer)pegs[side * SeaRun.Cells + c]; p.gameObject.SetActive(now.Shot[c]); p.sharedMaterial = now.Hit(c) ? red : white; }
                for (int i = 0; i < s.ships.Length; i++) { SeaRun.Ship w = now.Ships[i]; var t = (Transform)ships[side * s.ships.Length + i]; t.gameObject.SetActive(side == 0 || w.Sunk); t.SetPositionAndRotation((At(w.First) + At(w.Cell(w.Length - 1))) * 0.5f - Vector3.up * (w.Sunk ? 0.35f : 0f), Quaternion.Euler(0f, w.Up ? 0f : 90f, w.Sunk ? 24f : 0f)); }
            }
            cursor.transform.position = ((Transform)corners[1]).TransformPoint(new Vector3(3f * Step, 0f, 3f * Step)); shell.SetActive(false); l.Picture("sea_view", eye, look, s.fieldOfView); l.Picture("sea_low", o + new Vector3(-20f, 10f, -18f), o + new Vector3(-5f, 1f, 0f), 55f);
            foreach (Object p in pegs) ((MeshRenderer)p).gameObject.SetActive(false); cursor.SetActive(false);
            for (int i = 0; i < ships.Length; i++) { var t = (Transform)ships[i]; int side = i / s.ships.Length, n = i % s.ships.Length; t.gameObject.SetActive(side == 0); t.SetPositionAndRotation(((Transform)corners[side]).TransformPoint(new Vector3((n * 2 + 0.5f) * Step, 0f, 3.5f * Step)), Quaternion.identity); }
            l.Picture("sea_room", o + new Vector3(-34f, 24f, -34f), o, 60f); l.Finish();
        }

        private static bool Wins(SeaSettings s, int seed, int kind)
        {
            var dice = new System.Random(seed); var mine = new SeaRun(s.ships, dice); var theirs = new SeaRun(s.ships, dice); bool turn = seed % 2 == 0;
            while (mine.Afloat > 0 && theirs.Afloat > 0) { if (turn) { bool open = theirs.Ships.Any(x => x.Hits > 0 && !x.Sunk); theirs.Shoot(theirs.Aim(dice, kind == 0 ? 0.08 : kind == 1 ? (open ? 0.1 : 1.0) : 1.0)); } else mine.Shoot(mine.Aim(dice, s.careless)); turn = !turn; }
            return theirs.Afloat == 0;
        }
    }
}
#endif
