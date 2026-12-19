#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the colour belt in the hallway (D-0483). Re-run safe: replaces its own root.</summary>
    public static class SortLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 1.2f, Clock = 5f;

        [MenuItem("Shift Jam/Mini Games/Land Colour Belt (D-0483)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Sort");
            if (!l.Open("Colour Belt (D-0483)")) return;
            var s = l.Settings<SortSettings>(SortSettings.ResourceName);
            l.Cue(s, "right", Sfx + "Toys/Chess_Drop_In_Box.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "swapped", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "done", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Colour belt", "Hallway");
            l.Root.position = l.Free(new Vector3(0f, 0f, -151f), new Vector2(7f, 6f), 12f, 60f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material dark = l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), black = l.Paint("FlipBlack", new Color(0.07f, 0.08f, 0.1f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); var colours = new Object[] { l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), l.Paint("FourBlue", new Color(0.16f, 0.36f, 0.8f), 0.45f), l.Paint("FourYellow", new Color(1f, 0.82f, 0.18f), 0.4f) };
            Transform belt = l.Block("Belt", l.Root); belt.localPosition = new Vector3(0f, High * 0.5f, 2f); belt.localScale = new Vector3(2.4f, High, 7.4f); Transform cloth = l.Block("Belt top", l.Root); cloth.localPosition = new Vector3(0f, High, 2f); cloth.localScale = new Vector3(2f, 0.1f, 7.4f); cloth.GetComponentInChildren<Renderer>().sharedMaterial = dark;
            var solid = l.Child("Solid", l.Root, o + new Vector3(0f, High * 0.5f, 2f), Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(2.4f, High, 7.4f);
            var boxes = new Object[3]; Vector3[] at = { new Vector3(-3.9f, 0.9f, -0.6f), new Vector3(0f, 0.9f, -4.1f), new Vector3(3.9f, 0.9f, -0.6f) };
            for (int i = 0; i < 3; i++) { Transform b = l.Child("Box " + (i + 1), l.Root, o + at[i], Quaternion.identity); Transform body = l.Block("Body", b); body.localScale = new Vector3(2.8f, 1.8f, 2.4f); foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = (Material)colours[i]; GameObject hole = GameObject.CreatePrimitive(PrimitiveType.Cube); hole.name = "Dark"; Object.DestroyImmediate(hole.GetComponent<Collider>()); hole.transform.SetParent(b, false); hole.transform.localPosition = Vector3.up * 0.9f; hole.transform.localScale = new Vector3(2.1f, 0.06f, 1.7f); hole.GetComponent<MeshRenderer>().sharedMaterial = black; b.gameObject.AddComponent<BoxCollider>().size = new Vector3(2.8f, 1.8f, 2.4f); boxes[i] = b; }
            float top = High + 0.75f; Transform front = l.Child("Front", l.Root, o + new Vector3(0f, top, -0.9f), Quaternion.identity), back = l.Child("Back", l.Root, o + new Vector3(0f, top, 6.1f), Quaternion.identity);
            var pieces = new Object[SortRun.Ahead + 1]; string[] shapes = { "Wooden_Cube_01", "Wooden_Cylinder_01", "Wooden_Pyramid_01" }; for (int i = 0; i < pieces.Length; i++) { Transform p = l.Child("Piece " + (i + 1), l.Root, Vector3.Lerp(front.position, back.position, i / (float)SortRun.Ahead), Quaternion.identity); for (int k = 0; k < 3; k++) { Transform c = l.Child(shapes[k], p, p.position, Quaternion.identity); l.Fit(Wood + shapes[k] + ".prefab", c, Vector3.one * 1.3f); foreach (Renderer r in c.GetComponentsInChildren<Renderer>()) r.sharedMaterial = (Material)colours[(i + 1) % 3]; c.gameObject.SetActive(k == i % 3); } pieces[i] = p; if (i == SortRun.Ahead) p.gameObject.SetActive(false); }
            Transform clock = l.Child("Time left", l.Root, o + new Vector3(0f, 0.06f, -6f), Quaternion.identity); GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.name = "Bar"; Object.DestroyImmediate(bar.GetComponent<Collider>()); bar.transform.SetParent(clock, false); bar.GetComponent<MeshRenderer>().sharedMaterial = gold; clock.localScale = new Vector3(Clock, 0.1f, 0.4f);

            Vector3 eye = o + new Vector3(0f, 12.5f, -11.5f), look = o + new Vector3(0f, 0.8f, -0.6f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(13f, 6f, 13f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<SortGame>(), ("session", session), ("view", view), ("boxes", boxes), ("front", front), ("back", back), ("pieces", pieces), ("colours", colours), ("clock", clock), ("clockWide", Clock));

            // the hallway is narrow: turned so that one looks along it
            l.Root.rotation = Quaternion.Euler(0f, 90f, 0f); eye = view.position; look = view.position + view.forward * (look - (o + new Vector3(0f, 12.5f, -11.5f))).magnitude;
            string[] names = { "quick and sure", "half a second, now and then wrong", "slow", "anyhow", "always the same box" }; float[] think = { 0.4f, 0.55f, 1.1f, 0.3f, 0.3f }, slip = { 0.01f, 0.04f, 0.04f, 1f, 1f }; var won = new int[5];
            for (int k = 0; k < 5; k++) { float sum = 0f; for (int seed = 0; seed < 200; seed++) { int n = Play(s, seed, think[k], slip[k], k == 4); sum += n / 200f; if (n >= s.starPieces) won[k]++; } l.Say($"{names[k]}: {sum:F0} sorted on average, the star {won[k]} of 200"); }
            l.Check(won[0] >= 180 && won[1] >= 100, "quick eyes win the star"); l.Check(won[2] <= 60 && won[3] + won[4] == 0, "slow ones seldom, pressing anyhow never"); Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look + Vector3.up * 1.5f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            l.Picture("sort_view", eye, look, s.fieldOfView); l.Picture("sort_hall", o + new Vector3(-17f, 11f, 2f), o, 60f); l.Finish();
        }

        private static int Play(SortSettings s, int seed, float think, float slip, bool same)
        {
            var run = new SortRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; float wait = think;
            while (!run.Over && run.Sorted < 200)
            {
                int box = -1; if (!run.Waits && (wait -= Dt) <= 0f) { box = same ? 0 : dice.NextDouble() < slip ? dice.Next(3) : System.Array.IndexOf(run.Box, run.Colour[0]); wait = think * (0.75f + (float)dice.NextDouble() * 0.5f); }
                SortRun.Event e = run.Tick(Dt, box); if (e == SortRun.Event.Late) wait = think; else if (e == SortRun.Event.Swap) wait = think * 1.5f;
            }
            return run.Sorted;
        }
    }
}
#endif
