#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the cup shuffle (D-0441). Re-run safe: replaces its own root.</summary>
    public static class CupLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float Apart = 9f, Thick = 1f;

        [MenuItem("Shift Jam/Mini Games/Land Cups (D-0441)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Cups");
            if (!l.Open("Cup Shuffle (D-0441)")) return;
            var s = l.Settings<CupSettings>(CupSettings.ResourceName);
            l.Cue(s, "slide", Sfx + "Toys/Chess_Move_v1.wav"); l.Cue(s, "raise", Sfx + "Toys/Chess_Move_v2.wav"); l.Cue(s, "right", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "wrong", Sfx + "UI/Error_v2.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Cup shuffle", "Bedroom");
            l.Root.position = l.Free(new Vector3(-20f, 0f, -20f), new Vector2(17f, 15f), 26f, 220f);
            Vector3 o = l.Root.position;
            Transform board = l.Block("Board", l.Root); board.localPosition = Vector3.up * (Thick * 0.5f); board.localScale = new Vector3(32f, Thick, 19f); board.gameObject.AddComponent<BoxCollider>();

            var cups = new Object[CupRun.Cups]; float tall = 0f;
            for (int i = 0; i < CupRun.Cups; i++)
            {
                Transform c = l.Child("Cup " + (i + 1), l.Root, o + new Vector3((i - 1) * Apart, Thick, 0f), Quaternion.identity); cups[i] = c;
                GameObject g = l.Place(Pack + "Prefabs/Other/Paper_Glass_01.prefab", c); if (g == null) { l.Finish(); return; }
                foreach (Collider x in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(x);
                g.transform.localRotation = Quaternion.identity;   // the pack has it upside down already
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= 5.6f / Mathf.Max(b.size.x, b.size.z);
                b = MiniGameLanding.Box(g.transform); g.transform.position += c.position - new Vector3(b.center.x, b.min.y, b.center.z); tall = b.size.y;
            }
            Transform ball = l.Child("Ball", l.Root, o + Vector3.up * (Thick + 1.6f), Quaternion.identity);
            GameObject round = l.Place(Pack + "Prefabs/Toys/Ball_01.prefab", ball); if (round == null) { l.Finish(); return; }
            foreach (Component x in round.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(x);
            foreach (Component x in round.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(x);
            Bounds rb = MiniGameLanding.Box(round.transform); round.transform.localScale *= 3.2f / rb.size.y; rb = MiniGameLanding.Box(round.transform); round.transform.position += ball.position - rb.center;
            l.Check(tall > 3.4f, $"the cups are {tall:F1} tall and hide the ball");

            Transform mark = l.Child("Mark", l.Root, o + Vector3.up * (Thick + 0.1f), Quaternion.Euler(90f, 0f, 0f)); mark.localScale = Vector3.one * 0.42f;
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Ring.asset");
            var mr = mark.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = l.Glow(Art + "AimLight.mat"); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Vector3 aim = o + Vector3.up * 4f;
            Transform view = l.Child("View", l.Root, o + new Vector3(0f, 19f, -29f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 5f; area.size = new Vector3(34f, 10f, 30f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<CupGame>(), ("session", session), ("view", view), ("cups", cups), ("ball", ball), ("mark", mark));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.back * 4f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            // eyes on the ball's cup all the way; a guess every time; the cups never run into each other
            int eyes = 0, guess = 0; float close = 99f;
            for (int seed = 0; seed < 200; seed++)
            {
                for (int kind = 0; kind < 2; kind++)
                {
                    var run = new CupRun(s, seed); var dice = new System.Random(seed); int rounds = 0; float held = 0f;
                    while (run.Now != CupRun.Phase.Over && rounds < s.starRounds + 6)
                    {
                        run.Tick(1f / 60f); if (run.Now == CupRun.Phase.Shuffle || run.Now == CupRun.Phase.Show) held = run.Spot(run.Ball).x;
                        if (kind == 0) for (int a = 0; a < 3; a++) for (int b = a + 1; b < 3; b++) close = Mathf.Min(close, Vector2.Scale(run.Spot(a) - run.Spot(b), new Vector2(Apart, s.around)).magnitude);
                        if (run.Now == CupRun.Phase.Pick) { rounds++; run.Pick(kind == 0 ? Mathf.RoundToInt(held) : dice.Next(3)); }
                    }
                    if (run.Right >= s.starRounds) { if (kind == 0) eyes++; else guess++; }
                }
            }
            l.Check(eyes == 200, $"one who keeps the eyes on it wins the star {eyes} of 200"); l.Check(guess <= 4, $"one who guesses {guess} of 200");
            l.Check(close >= 5.6f, $"two cups come no closer than {close:F1} (they are 5.6 wide)");

            l.Picture("cups_view", view.position, aim, s.fieldOfView);
            ((Transform)cups[1]).position += Vector3.up * s.lift; l.Picture("cups_lift", view.position, aim, s.fieldOfView); ((Transform)cups[1]).position -= Vector3.up * s.lift;
            l.Picture("cups_room", o + new Vector3(40f, 40f, -60f), o, 60f);
            mark.gameObject.SetActive(false);
            l.Finish();
        }
    }
}
#endif
