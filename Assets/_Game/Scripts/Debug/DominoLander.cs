#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the domino line (D-0445). Re-run safe: replaces its own root.</summary>
    public static class DominoLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float Thick = 0.6f;

        [MenuItem("Shift Jam/Mini Games/Land Dominoes (D-0445)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Domino");
            if (!l.Open("Domino Line (D-0445)")) return;
            var s = l.Settings<DominoSettings>(DominoSettings.ResourceName);
            l.Cue(s, "lay", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "pass", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "fall", Sfx + "Toys/Chess_Move_v2.wav");
            l.Cue(s, "pawn", Sfx + "Toys/Chess_Fall_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav"); l.Cue(s, "lost", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Domino line", "Bedroom");
            l.Root.position = l.Free(new Vector3(40f, 0f, -150f), new Vector2(s.half.x + 2f, s.half.y + 3f), 34f, 160f);
            Vector3 o = l.Root.position;
            Transform board = l.Block("Board", l.Root); board.localPosition = Vector3.up * (Thick * 0.5f); board.localScale = new Vector3(s.half.x * 2f, Thick, s.half.y * 2f); board.gameObject.AddComponent<BoxCollider>();
            board.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("DominoBoard", new Color(0.2f, 0.45f, 0.42f), 0.2f);
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * Thick, Quaternion.identity);

            Transform domino = l.Child("Domino", l.Root, middle.position, Quaternion.identity);
            Transform body = l.Block("Body", domino); body.localPosition = new Vector3(0f, 1.2f, -0.2f); body.localScale = new Vector3(1.25f, 2.4f, 0.4f);
            Object[] paints = { l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), l.Paint("DominoB", new Color(1f, 0.8f, 0.25f), 0.35f), l.Paint("DominoC", new Color(0.3f, 0.62f, 0.95f), 0.35f), l.Paint("DominoD", new Color(0.95f, 0.95f, 0.92f), 0.35f) };
            var pawns = new Object[s.pawns];
            for (int i = 0; i < pawns.Length; i++)
            {
                Transform p = l.Child("Pawn " + (i + 1), l.Root, middle.position, Quaternion.identity); pawns[i] = p;
                GameObject g = l.Place(Pack + "Prefabs/Toys/Chess_Black_Pawn_01.prefab", p); if (g == null) { l.Finish(); return; }
                foreach (Component c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (Component c in g.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(c);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= 2.8f / b.size.y; b = MiniGameLanding.Box(g.transform); g.transform.position += p.position - new Vector3(b.center.x, b.min.y, b.center.z);
            }
            Transform head = l.Child("Head", l.Root, middle.position, Quaternion.identity); Material gold = l.Glow(Art + "AimLight.mat");
            foreach ((Vector3 at, Vector3 size, float turn) in new[] { (new Vector3(0f, 0.15f, 1.6f), new Vector3(0.35f, 0.08f, 2.4f), 0f), (new Vector3(0.45f, 0.15f, 2.4f), new Vector3(0.35f, 0.08f, 1.3f), -45f), (new Vector3(-0.45f, 0.15f, 2.4f), new Vector3(0.35f, 0.08f, 1.3f), 45f) })
            { Transform b = l.Block("Arrow", head); b.localPosition = at; b.localScale = size; b.localRotation = Quaternion.Euler(0f, turn, 0f); b.GetComponentInChildren<Renderer>().sharedMaterial = gold; }

            Vector3 aim = o + new Vector3(0f, 0f, -1.5f);
            Transform view = l.Child("View", l.Root, o + new Vector3(0f, 33f, -29f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(s.half.x * 2f + 4f, 8f, s.half.y * 2f + 6f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<DominoGame>(), ("session", session), ("view", view), ("middle", middle), ("domino", domino), ("pawns", pawns), ("head", head), ("paints", paints));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.up * 5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            int good = 0, fair = 0, none = 0, most = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                if (Boards(s, seed, 0, ref most) >= s.starBoards) good++; if (Boards(s, seed, 1, ref most) >= s.starBoards) fair++; if (Boards(s, seed, 2, ref most) >= 1) none++;
            }
            l.Say($"never more than {most} dominoes lie on the board"); l.Say($"steering late wins the star {fair} of 200");
            l.Check(good >= 150, $"steering well wins the star {good} of 200"); l.Check(fair < good, "steering late less often"); l.Check(none == 0, "straight on never clears a board");

            // a board half way, half fallen
            var show = new DominoRun(s, 0, 3); show.Begin(); while (show.Now == DominoRun.Phase.Laying) show.Tick(1f / 60f, show.Robot(0f));
            for (int i = 0; i < pawns.Length; i++) ((Transform)pawns[i]).position = middle.position + new Vector3(show.Pawns[i].x, 0f, show.Pawns[i].y);
            var temporary = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < show.Pieces.Count; i++)
            {
                DominoRun.Piece p = show.Pieces[i]; Transform d = Object.Instantiate(domino, l.Root); temporary.Add(d.gameObject); d.GetComponentInChildren<Renderer>().sharedMaterial = (Material)paints[i / 4 % paints.Length];
                d.SetPositionAndRotation(middle.position + new Vector3(p.At.x, 0f, p.At.y), Quaternion.Euler(0f, p.Way, 0f) * Quaternion.Euler(i < show.Pieces.Count / 2 ? 68f : 0f, 0f, 0f));
            }
            domino.gameObject.SetActive(false); head.SetPositionAndRotation(middle.position + new Vector3(-s.half.x + 2.5f, 0f, -s.half.y + 2.5f), Quaternion.Euler(0f, 45f, 0f));
            l.Picture("domino_view", view.position, aim, s.fieldOfView); l.Picture("domino_near", o + new Vector3(0f, 10f, -24f), o + Vector3.up, 50f); l.Picture("domino_room", o + new Vector3(55f, 45f, -65f), o, 60f);
            foreach (GameObject g in temporary) Object.DestroyImmediate(g);
            for (int i = 0; i < pawns.Length; i++) ((Transform)pawns[i]).position = middle.position + new Vector3((i - 2) * 7f, 0f, 4f);
            head.gameObject.SetActive(false);
            l.Finish();
        }

        private static int Boards(DominoSettings s, int seed, int kind, ref int most)
        {
            for (int board = 0; board < s.starBoards; board++)
            {
                var run = new DominoRun(s, board, seed * 31 + board); run.Begin(); float steer = 0f, next = 0f;
                for (float t = 0f; run.Now == DominoRun.Phase.Laying && t < 60f; t += 1f / 60f)
                {
                    if (kind < 2 && t >= next) { next = t + (kind == 0 ? 0.03f : 0.14f); steer = run.Robot(kind == 0 ? 0f : 8f); }
                    run.Tick(1f / 60f, steer);
                }
                most = Mathf.Max(most, run.Pieces.Count); if (!run.Won) return board;
            }
            return s.starBoards;
        }
    }
}
#endif
