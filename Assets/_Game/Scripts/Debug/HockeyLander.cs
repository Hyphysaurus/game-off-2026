#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the puck table in the living room (D-0435). Re-run safe: replaces its own root.</summary>
    public static class HockeyLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const float High = 1.4f, Rim = 1.6f;
        /// <summary>The way round it stands (D-0565): from the other side its seat looked past a leg of the blanket fort's chair.</summary>
        internal const float Turn = 180f;

        [MenuItem("Shift Jam/Mini Games/Land Hockey (D-0435)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Hockey");
            if (!l.Open("Puck Table (D-0435)")) return;
            var s = l.Settings<HockeySettings>(HockeySettings.ResourceName);
            l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "wall", Sfx + "Toys/Wooden_Toy_Drop_v2.wav"); l.Cue(s, "goal", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "against", Sfx + "UI/Error_v2.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Puck table", "Downstairs");
            l.Root.position = l.Free(new Vector3(350f, -160f, -200f), new Vector2(s.half.x + 6.5f, s.half.y + 7.5f), 12f, 200f);
            Transform table = l.Child("Table", l.Root, l.Root.position + Vector3.up * High, Quaternion.identity);
            Material white = l.Paint("HockeyTop", new Color(0.9f, 0.94f, 0.97f), 0.75f), red = l.Paint("HockeyLine", new Color(0.9f, 0.3f, 0.3f), 0.5f);
            Material wood = AssetDatabase.LoadAssetAtPath<Material>(Art + "Block5.mat"), gold = AssetDatabase.LoadAssetAtPath<Material>(Art + "Block2.mat"), rose = AssetDatabase.LoadAssetAtPath<Material>(Art + "Block1.mat");
            l.Check(wood != null && gold != null && rose != null, "the block paints are there");
            bool made = true;
            Transform Bar(string name, Vector3 at, Vector3 size, Material m, bool solid)
            {
                Transform t = l.Block(name, table); if (t == null) { made = false; return null; }
                t.localPosition = at; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = m;
                if (solid) t.gameObject.AddComponent<BoxCollider>();
                return t;
            }
            float w = s.half.x, d = s.half.y, t = 1.6f;
            Bar("Top", new Vector3(0f, -High * 0.5f, 0f), new Vector3(w * 2f + t * 2f, High, d * 2f + t * 2f), white, true);
            Bar("Middle line", new Vector3(0f, 0.01f, 0f), new Vector3(w * 2f, 0.03f, 0.4f), red, false);
            foreach (float x in new[] { -1f, 1f })
            {
                Bar("Side", new Vector3(x * (w + t * 0.5f), Rim * 0.5f, 0f), new Vector3(t, Rim, d * 2f + t * 2f), wood, true);
                foreach (float z in new[] { -1f, 1f })
                    Bar("End", new Vector3(x * (w + s.goalHalf) * 0.5f, Rim * 0.5f, z * (d + t * 0.5f)), new Vector3(w - s.goalHalf, Rim, t), wood, true);
            }
            foreach (float z in new[] { -1f, 1f }) Bar("Goal", new Vector3(0f, 0.02f, z * (d + t * 0.5f)), new Vector3(s.goalHalf * 2f, 0.05f, t), z < 0f ? gold : rose, false);
            if (!made) { l.Finish(); return; }
            Transform puck = l.Child("Puck", table, table.position + Vector3.up * 0.45f, Quaternion.identity);
            l.Fit(Pack + "Prefabs/Other/Bottle_Cap_01.prefab", puck, new Vector3(s.puck * 2f, 0.9f, s.puck * 2f));
            Transform Pusher(string name, Material m)
            {
                Transform p = l.Child(name, table, table.position + Vector3.up * 1.1f, Quaternion.identity);
                GameObject g = l.Fit(Pack + "Prefabs/Wooden_Toys/Wooden_HalfSphere_01.prefab", p, new Vector3(s.pusher * 2f, 2.2f, s.pusher * 2f));
                if (g != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
                return p;
            }
            Transform mine = Pusher("My pusher", gold), its = Pusher("The house's pusher", rose);
            Transform view = l.Child("View", l.Root, table.position + new Vector3(0f, 47f, -36f), Quaternion.identity);
            view.rotation = Quaternion.LookRotation(table.position + Vector3.back * 2.5f - view.position);
            Transform spot = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 4f; box.size = new Vector3(w * 2f + 12f, 8f, d * 2f + 14f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(session, ("leaveDistance", 50f));
            l.Set(spot.gameObject.AddComponent<HockeyGame>(), ("session", session), ("view", view), ("table", table), ("puck", puck), ("mine", mine), ("its", its));

            foreach (string who in new[] { "quick", "slow", "idle" })
            {
                int won = 0, lost = 0; float longest = 0f, sum = 0f; bool inside = true;
                for (int seed = 0; seed < 40; seed++)
                {
                    var run = new HockeyRun(s, seed); float at = 0f;
                    for (; at < 900f && !run.Over; at += 1f / 60f)
                    {
                        Vector2 to = run.Robot();
                        if (who == "slow") to = run.Mine + Vector2.ClampMagnitude(to - run.Mine, 0.36f);   // about 12 a second
                        if (who == "idle") to = run.Mine;
                        run.Tick(1f / 60f, Vector2.zero, to, true);
                        inside &= Mathf.Abs(run.Puck.x) <= w && Mathf.Abs(run.Puck.y) <= d + s.puck && !float.IsNaN(run.Puck.x);
                    }
                    longest = Mathf.Max(longest, at); sum += at; if (run.MyGoals >= s.goals) won++; else if (run.ItsGoals >= s.goals) lost++;
                }
                l.Say($"a {who} player: wins {won}, loses {lost} of 40, a game {sum / 40f:F0} s, the longest {longest:F0}");
                l.Check(inside, "the puck stays on the table");
                if (who == "quick") l.Check(won >= 24, "a quick player wins"); if (who == "idle") l.Check(won <= 4 && lost >= 30, "standing still loses");
            }
            puck.localPosition = new Vector3(3f, 0.45f, -4f); mine.localPosition = new Vector3(1f, 1.1f, -14f); its.localPosition = new Vector3(-2f, 1.1f, 16f);
            l.Picture("hockey_view", view.position, table.position + Vector3.back * 2.5f, s.fieldOfView);
            l.Picture("hockey_room", l.Root.position + new Vector3(36f, 20f, -40f), l.Root.position, 55f);
            l.Root.rotation = Quaternion.Euler(0f, Turn, 0f); l.Finish();
        }
    }
}
#endif
