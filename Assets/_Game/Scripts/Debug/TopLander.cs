#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the spinning tops (D-0443). Re-run safe: replaces its own root.</summary>
    public static class TopLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float Thick = 1f;

        [MenuItem("Shift Jam/Mini Games/Land Tops (D-0443)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tops");
            if (!l.Open("Spinning Tops (D-0443)")) return;
            var s = l.Settings<TopSettings>(TopSettings.ResourceName);
            l.Cue(s, "knock", Sfx + "Toys/Wooden_Toy_Drop_v2.wav"); l.Cue(s, "dashed", Sfx + "Props/Globe_Spin_v1.wav"); l.Cue(s, "mine", Sfx + "UI/UI_Confirm_v2.wav");
            l.Cue(s, "its", Sfx + "UI/Error_v2.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Spinning tops", "Living Room");
            l.Root.position = l.Free(new Vector3(400f, -160f, -150f), new Vector2(18f, 18f), 30f, 240f);
            Vector3 o = l.Root.position;

            var tray = GameObject.CreatePrimitive(PrimitiveType.Cylinder); tray.name = "Tray"; Object.DestroyImmediate(tray.GetComponent<Collider>());
            tray.transform.SetParent(l.Root, false); tray.transform.localPosition = Vector3.up * (Thick * 0.5f); tray.transform.localScale = new Vector3(s.tray * 2f + 1f, Thick * 0.5f, s.tray * 2f + 1f);
            tray.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("TopTray", new Color(0.17f, 0.42f, 0.5f), 0.35f);
            var solid = tray.AddComponent<MeshCollider>(); solid.sharedMesh = tray.GetComponent<MeshFilter>().sharedMesh; solid.convex = true;
            foreach ((float r, string paint, Color c) in new[] { (s.tray, "TopRim", new Color(1f, 0.82f, 0.25f)), (s.tray * 0.35f, "TopLine", new Color(0.85f, 0.95f, 0.95f)) })
            {
                Transform ring = l.Child("Ring", l.Root, o + Vector3.up * Thick, Quaternion.Euler(90f, 0f, 0f)); ring.localScale = new Vector3(r / 9f, r / 9f, 0.25f);
                ring.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Ring.asset"); ring.gameObject.AddComponent<MeshRenderer>().sharedMaterial = l.Paint(paint, c, 0.3f);
            }
            Transform middle = l.Child("Middle", l.Root, o + Vector3.up * Thick, Quaternion.identity);
            var tops = new Object[] { Top(l, "Red top", s, o + new Vector3(0f, Thick, -0.6f * s.tray), new Color(0.9f, 0.2f, 0.2f)), Top(l, "Yellow top", s, o + new Vector3(0f, Thick, 0.6f * s.tray), new Color(1f, 0.78f, 0.15f)) };
            if (tops[0] == null || tops[1] == null) { l.Finish(); return; }

            Vector3 aim = o + new Vector3(0f, 1f, -1.5f);
            Transform view = l.Child("View", l.Root, o + new Vector3(0f, 28f, -30f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 5f; area.size = new Vector3(36f, 10f, 36f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<TopGame>(), ("session", session), ("view", view), ("tops", tops), ("middle", middle));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.up * 6f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            int good = Wins(l, s, 0, "one who steers well and dashes"), fair = Wins(l, s, 1, "one who steers late"), idle = Wins(l, s, 2, "one who does nothing"), wild = Wins(l, s, 3, "one who steers anywhere");
            l.Check(good >= 35, "steering well wins most games"); l.Check(fair >= 10 && fair <= good, "steering late wins some, not more"); l.Check(idle <= 3 && wild <= 3, "doing nothing, or anything, does not");
            l.Picture("tops_view", view.position, aim, s.fieldOfView); l.Picture("tops_near", o + new Vector3(8f, 9f, -20f), o + new Vector3(0f, 3f, -6f), 45f); l.Picture("tops_room", o + new Vector3(45f, 38f, -55f), o, 60f);
            l.Finish();
        }

        /// <summary>A wooden cone on its tip, a painted disc, a peg.</summary>
        private static Transform Top(MiniGameLanding l, string name, TopSettings s, Vector3 tip, Color c)
        {
            Transform t = l.Child(name, l.Root, tip, Quaternion.identity);
            GameObject cone = l.Place(Pack + "Prefabs/Wooden_Toys/Wooden_Cone_01.prefab", t, "Cone"), peg = l.Place(Pack + "Prefabs/Wooden_Toys/Wooden_Cylinder_01.prefab", t, "Peg"); if (cone == null || peg == null) return null;
            foreach (Collider x in t.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(x);
            cone.transform.localRotation = Quaternion.Euler(180f, 0f, 0f); Seat(cone.transform, tip, s.size * 1.9f, 2.6f);
            foreach ((string part, float wide, float high, float low, Color paint) in new[] { ("Disc", s.size * 2f, 0.9f, 2.5f, c), ("Band", s.size * 1.35f, 0.3f, 3.4f, Color.white) })
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = part; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(t, false);
                d.transform.localPosition = Vector3.up * (low + high * 0.5f); d.transform.localScale = new Vector3(wide, high * 0.5f, wide); d.GetComponent<MeshRenderer>().sharedMaterial = l.Paint("Top" + (part == "Band" ? part : name.Split(' ')[0]), paint, 0.45f);
            }
            // a stripe off the middle, so one sees it turn
            Transform stripe = l.Block("Stripe", t); stripe.localPosition = new Vector3(s.size * 0.5f, 3.45f, 0f); stripe.localScale = new Vector3(s.size * 0.9f, 0.16f, 0.5f);
            Seat(peg.transform, tip + Vector3.up * 3.6f, 0.8f, 1.8f);
            return t;
        }
        private static void Seat(Transform t, Vector3 foot, float wide, float high)
        {
            Bounds b = MiniGameLanding.Box(t); t.localScale = Vector3.Scale(t.localScale, new Vector3(wide / b.size.x, high / b.size.y, wide / b.size.z));
            b = MiniGameLanding.Box(t); t.position += foot - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        internal static int Wins(MiniGameLanding l, TopSettings s, int kind, string who)
        {
            int wins = 0, off = 0, rounds = 0; float time = 0f;
            for (int seed = 0; seed < 50; seed++)
            {
                var run = new TopRun(s, seed); var dice = new System.Random(seed + 5); Vector2 stick = Vector2.zero; bool jump = false; float next = 0f, t = 0f;
                for (; t < 600f && !run.Over; t += 1f / 60f)
                {
                    if (t >= next)
                    {
                        next = t + (kind == 0 ? 0.05f : kind == 1 ? 0.35f : 0.6f);
                        if (kind <= 1) { stick = run.Aim(0, 0f, out jump); jump &= kind == 0 || dice.Next(3) == 0; }
                        else if (kind == 3) { float a = (float)dice.NextDouble() * 6.28f; stick = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); jump = dice.Next(3) == 0; }
                    }
                    run.Tick(1f / 60f, stick, jump); jump = false;
                    if (run.RoundTo >= 0) { rounds++; if (run.Tops[1 - run.RoundTo].Spin > 0f) off++; }
                }
                time += t; if (run.Won(0) >= s.rounds) wins++;
            }
            l.Say($"{who} wins {wins} of 50 games, {time / 50f:F0} s a game; {off} of {rounds} rounds ended off the tray");
            return wins;
        }
    }
}
#endif
