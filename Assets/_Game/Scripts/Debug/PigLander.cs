#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands push your luck in the bedroom (D-0485). Re-run safe: replaces its own root.</summary>
    public static class PigLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Long = 8f, Die = 2.2f;

        [MenuItem("Shift Jam/Mini Games/Land Push Your Luck (D-0485)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Pig");
            if (!l.Open("Push Your Luck (D-0485)")) return;
            var s = l.Settings<PigSettings>(PigSettings.ResourceName);
            l.Cue(s, "roll", Sfx + "Toys/Chess_Drop_In_Box.wav"); l.Cue(s, "bad", Sfx + "UI/Error_v3.wav"); l.Cue(s, "keep", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Push your luck", "Bedroom");
            l.Root.position = l.Free(new Vector3(-10f, 0f, 95f), new Vector2(7f, 6.5f), 14f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material felt = l.Paint("PigFelt", new Color(0.12f, 0.42f, 0.3f), 0.1f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), dark = l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), blue = l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            Transform tray = l.Block("Tray", l.Root); tray.localPosition = Vector3.up * 0.3f; tray.localScale = new Vector3(12.4f, 0.6f, 10f); var solid = l.Child("Solid", l.Root, o + Vector3.up * 0.3f, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(12.4f, 0.6f, 10f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Felt", l.Root, Vector3.up * 0.6f, new Vector3(7f, 0.06f, 9f), felt);
            Transform die = l.Child("Die", l.Root, o + Vector3.up * (0.63f + Die * 0.5f), Quaternion.identity); Transform cube = l.Block("Cube", die); cube.localPosition = Vector3.zero; cube.localScale = Vector3.one * Die; foreach (Renderer r in cube.GetComponentsInChildren<Renderer>()) r.sharedMaterial = white;
            Vector2[][] pips = { new[] { Vector2.zero }, new[] { new Vector2(-1f, -1f), new Vector2(1f, 1f) }, new[] { new Vector2(-1f, -1f), Vector2.zero, new Vector2(1f, 1f) }, Four(), Four().Append(Vector2.zero).ToArray(), Four().Append(new Vector2(-1f, 0f)).Append(new Vector2(1f, 0f)).ToArray() };
            for (int f = 0; f < 6; f++) { Quaternion turn = Quaternion.FromToRotation(Vector3.up, PigGame.Faces[f]); foreach (Vector2 p in pips[f]) { GameObject pip = Part(PrimitiveType.Cylinder, "Pip", die, turn * new Vector3(p.x * Die * 0.26f, Die * 0.5f, p.y * Die * 0.26f), new Vector3(Die * 0.19f, 0.015f, Die * 0.19f), black); pip.transform.localRotation = turn; } }
            var bars = new Object[2]; var pots = new Object[2]; for (int i = 0; i < 2; i++) { float x = i == 0 ? -4.85f : 4.85f; Part(PrimitiveType.Cube, "Track", l.Root, new Vector3(x, 0.62f, 0f), new Vector3(1.5f, 0.08f, Long + 0.3f), dark); foreach (bool pot in new[] { false, true }) { Transform bar = l.Child(pot ? "This turn" : "Kept", l.Root, o + new Vector3(x, 0.66f, -Long * 0.5f), Quaternion.identity); Part(PrimitiveType.Cube, "Bar", bar, new Vector3(0f, 0.12f, 0.5f), new Vector3(1.1f, 0.3f, 1f), pot ? gold : i == 0 ? blue : red); bar.localScale = new Vector3(1f, 1f, pot ? 0.8f : i == 0 ? 3.2f : 2f); if (pot) { bar.localPosition = ((Transform)bars[i]).localPosition + Vector3.forward * ((Transform)bars[i]).localScale.z; pots[i] = bar; } else bars[i] = bar; } }

            Vector3 eye = o + new Vector3(0f, 14f, -11f), look = o + Vector3.up * 0.6f; Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(14f, 6f, 12f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(spot.gameObject.AddComponent<PigGame>(), ("session", session), ("view", view), ("die", die), ("bars", bars), ("pots", pots), ("barLong", Long));

            for (int f = 0; f < 6; f++) { Quaternion up = Quaternion.FromToRotation(PigGame.Faces[f], Vector3.up); int n = die.GetComponentsInChildren<Transform>().Count(t => t.name == "Pip" && (up * t.localPosition).y > Die * 0.45f); if (n != f + 1) l.Fail($"face {f + 1} shows {n} pips"); }
            string[] names = { "keeps at 15 or more", "keeps at 8 or more", "keeps after every roll", "never keeps" }; int[] at = { 15, 8, 1, 999 }; var won = new int[4]; for (int k = 0; k < 4; k++) { float turns = 0f; for (int seed = 0; seed < 1000; seed++) { var run = new PigRun(s, seed * 7 + k); int rolls = 0; while (!run.Over && rolls++ < 3000) { if (run.Turn == 0 ? run.Pot >= at[k] || (k < 3 && run.Points[0] + run.Pot >= s.goal) : run.Pot > 0 && run.Keeps(1)) run.Keep(); else run.Roll(); } turns += rolls / 1000f; if (run.Winner == 0) won[k]++; } l.Say($"{names[k]}: wins {won[k]} of 1000, {turns:F0} rolls a game"); }
            l.Check(won[0] > 400 && won[0] < 650, "a sensible player wins about every other game"); l.Check(won[2] < 250 && won[3] == 0, "neither fear nor greed does"); Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            die.localRotation = Quaternion.Euler(0f, 20f, 0f) * Quaternion.FromToRotation(PigGame.Faces[4], Vector3.up); l.Picture("pig_view", eye, look, s.fieldOfView); l.Picture("pig_room", o + new Vector3(-18f, 12f, -20f), o, 60f); l.Finish();
        }
        private static Vector2[] Four() => new[] { new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f) };
    }
}
#endif
