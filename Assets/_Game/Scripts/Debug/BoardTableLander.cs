#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the chess and checkers board on the living room floor (D-0422). Re-run safe: replaces its own root.</summary>
    public static class BoardTableLander
    {
        private const string RootName = "Board Table (D-0422)";
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Free = "Assets/ithappy/Chess_Pack_Free/Prefabs/Props/";
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        public const string GlowPath = "Assets/_Game/Art/MiniGames/SquareGlow.mat";
        private const float Scale = 1.6f, Square = 2.174f, FloorY = -160f, Sunk = 1.15f;   // sunk into the floor, so the toy can step up onto it
        private static readonly Vector3 Middle = new Vector3(405f, FloorY, -75f);

        [MenuItem("Shift Jam/Mini Games/Land Board Table (D-0422)")]
        public static void Land()
        {
            var l = new MiniGameLanding("BoardTable");
            if (!l.Open(RootName)) return;
            var s = l.Settings<BoardTableSettings>(BoardTableSettings.ResourceName);
            l.Cue(s, "pick", Sfx + "Toys/Chess_Move_v2.wav");
            l.Cue(s, "place", Sfx + "Toys/Chess_Move_v1.wav");
            l.Cue(s, "take", Sfx + "Toys/Chess_Fall_v1.wav");
            l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Cue(s, "lose", Sfx + "UI/Error_v2.wav");
            l.Star(s.puzzleStar, "Checkmate in one", "Living room");

            bool clear = true;
            foreach (Collider c in Physics.OverlapBox(Middle + Vector3.up * 30f, new Vector3(34f, 29f, 34f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) { clear = false; l.Say("in the way: " + c.name); }
            l.Check(clear, "the floor round the board is free");

            Transform root = l.Root;
            root.position = Middle;
            Transform board = l.Child("Board", root, Middle + Vector3.down * Sunk, Quaternion.identity);
            board.localScale = Vector3.one * Scale;
            GameObject a = l.Place(Toys + "Chesspad_01.prefab", board), b = l.Place(Toys + "Chesspad_02.prefab", board);
            if (a == null || b == null) { l.Finish(); return; }
            Physics.SyncTransforms();
            float top = l.TopOf(Middle + new Vector3(Square * 0.5f * Scale, 20f, Square * 0.5f * Scale), 30f);
            l.Check(top > FloorY + 0.3f && top < FloorY + 1.95f, $"the toy can hop onto the board: its top is {top - FloorY:F2} over the floor");
            Transform corner = l.Child("Square a1", board, new Vector3(Middle.x - 3.5f * Square * Scale, top + 0.01f, Middle.z - 3.5f * Square * Scale), Quaternion.identity);

            // the play spot: the whole board and a step round it
            root.gameObject.layer = 2;
            var spot = root.gameObject.AddComponent<BoxCollider>(); spot.isTrigger = true;
            spot.center = new Vector3(0f, 3f, 0f); spot.size = new Vector3(19f * Scale + 5f, 7f, 19f * Scale + 5f);

            Transform view = l.Child("View", root, Middle + new Vector3(0f, 39f, -30f), Quaternion.LookRotation(new Vector3(0f, -39f, 28.5f)));
            root.gameObject.AddComponent<ClawGameView>();
            var session = root.gameObject.AddComponent<MiniGameSession>();
            var table = root.gameObject.AddComponent<BoardTable>();
            string[] kinds = { "Pawn", "Hoss", "Bishop", "Rook", "Queen", "King" };
            Object[] Set(string side) => kinds.Select(k => (Object)AssetDatabase.LoadAssetAtPath<GameObject>(Toys + "Chess_" + side + "_" + k + "_01.prefab")).ToArray();
            Object[] light = Set("White"), dark = Set("Black");
            l.Check(light.All(o => o != null) && dark.All(o => o != null), "all twelve chess pieces");
            l.Set(table, ("session", session), ("view", view), ("corner", corner), ("square", Square), ("lightPieces", light), ("darkPieces", dark),
                ("lightChecker", AssetDatabase.LoadAssetAtPath<GameObject>(Free + "Checker_Piece_White_01.prefab")),
                ("darkChecker", AssetDatabase.LoadAssetAtPath<GameObject>(Free + "Checker_Piece_Black_01.prefab")),
                ("checkerScale", 39.5f), ("glow", l.Glow(GlowPath)));

            // the clock: which game is on the board
            GameObject clock = l.Place(Free + "Chess_Clock_01.prefab", root, "Game clock (changes the game)");
            if (clock != null)
            {
                clock.transform.localScale = Vector3.one * 60f;
                clock.transform.SetPositionAndRotation(Middle + new Vector3(-24.5f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
                Bounds cb = MiniGameLanding.Box(clock.transform);
                clock.transform.position += Vector3.up * (FloorY - cb.min.y);
                var box = clock.AddComponent<BoxCollider>();
                cb = MiniGameLanding.Box(clock.transform);
                box.center = clock.transform.InverseTransformPoint(cb.center);
                Vector3 size = clock.transform.InverseTransformVector(cb.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                l.Set(clock.AddComponent<BoardSwitch>(), ("table", table));
                l.Say($"clock {cb.size} at {cb.center}");
            }

            // pictures with the pieces out, then the pieces are taken away again (they are made at run time)
            table.Build();
            l.Picture("board_adult", view.position, view.position + view.forward * 10f, s.fieldOfView);
            l.Picture("board_room", Middle + new Vector3(-70f, 70f, -80f), Middle, 50f);
            l.Picture("board_toy", Middle + new Vector3(-3f, 3.5f, -14f), Middle + new Vector3(2f, 1.5f, 6f), 60f);
            table.NextGame(null); 
            l.Picture("board_puzzle", view.position, view.position + view.forward * 10f, s.fieldOfView);
            table.NextGame(null);
            l.Picture("board_checkers", view.position, view.position + view.forward * 10f, s.fieldOfView);
            string wrong = table.Check(12, out int moves);
            l.Check(wrong.Length == 0 && moves > 100, $"whole games of all three, {moves} moves, pieces always where the rules say {wrong}");
            foreach (Transform t in corner.Cast<Transform>().ToList()) Object.DestroyImmediate(t.gameObject);
            l.Finish();
        }
    }
}
#endif
