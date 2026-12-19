#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the statues game in the kitchen (D-0452). Re-run safe: replaces its own root.</summary>
    public static class StatueLander
    {
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Long = 62f, Wide = 16f, Tall = 13f;

        [MenuItem("Shift Jam/Mini Games/Land Statues (D-0452)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Statue");
            if (!l.Open("Statues (D-0452)")) return;
            var s = l.Settings<StatueSettings>(StatueSettings.ResourceName);
            l.Cue(s, "tick", Sfx + "Props/Keyboard_Click_v1.wav"); l.Cue(s, "turnSound", Sfx + "Toys/SoftToy_Rustle_v1.wav"); l.Cue(s, "caught", Sfx + "UI/Defeat.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Statues", "Downstairs");
            var wish = new Vector3(580f, 0f, -110f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(Wide * 0.5f + 1f, Long * 0.5f + 8f), 30f, 220f); Vector3 o = l.Root.position, line = o + Vector3.back * (Long * 0.5f), end = o + Vector3.forward * (Long * 0.5f);
            Material white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), mat = l.Paint("StatueMat", new Color(0.36f, 0.55f, 0.42f), 0.1f);
            Transform Part(string name, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, l.Root); t.position = at; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = m; return t; }
            Part("Runner", o + Vector3.up * 0.03f, new Vector3(Wide, 0.05f, Long + 12f), mat); Part("Line", line + new Vector3(0f, 0.07f, 3f), new Vector3(Wide, 0.05f, 0.8f), white); Part("Start here", line + Vector3.up * 0.07f, new Vector3(6f, 0.05f, 4f), gold);
            for (int i = 1; i < 4; i++) Part("Stripe", Vector3.Lerp(line, end, i / 4f) + Vector3.up * 0.07f, new Vector3(Wide, 0.04f, 0.25f), white);
            Transform bear = l.Child("Bear", l.Root, end, Quaternion.Euler(0f, 180f, 0f)); GameObject g = l.Place(Toys + "Toy_Bear_02.prefab", bear); if (g == null) { l.Finish(); return; }
            foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Tall / b.size.y; b = MiniGameLanding.Box(g.transform); g.transform.position += bear.position - new Vector3(b.center.x, b.min.y, b.center.z);
            var body = bear.gameObject.AddComponent<CapsuleCollider>(); body.center = Vector3.up * (Tall * 0.5f); body.height = Tall; body.radius = 3.6f; l.Check(body.radius + 0.3f < s.reach, "he can be reached before he is in the way");
            GameObject Lamp(string name, Color c)
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.name = name; Object.DestroyImmediate(ball.GetComponent<Collider>()); ball.transform.SetParent(l.Root, false); ball.transform.position = end + Vector3.up * (Tall + 3f); ball.transform.localScale = Vector3.one * 3f;
                Material m = l.Paint(name.Replace(" ", ""), c, 0.4f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 0.35f); EditorUtility.SetDirty(m); ball.GetComponent<MeshRenderer>().sharedMaterial = m; return ball;
            }
            GameObject green = Lamp("Statue Green", new Color(0.2f, 0.85f, 0.35f)), red = Lamp("Statue Red", new Color(0.95f, 0.2f, 0.18f));
            Transform spot = l.Child("Play", l.Root, line, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(Wide, 6f, 6f);
            l.Set(spot.gameObject.AddComponent<StatueGame>(), ("bear", bear), ("green", green), ("red", red));

            string[] names = { "a careful toy", "a late one", "one who never stops" };
            for (int wins = 0; wins < 4; wins++)
            {
                string told = ""; var won = new int[3]; float time = 0f;
                for (int kind = 0; kind < 3; kind++) { for (int seed = 0; seed < 200; seed++) if (Walk(s, wins, seed, kind, out float t)) { won[kind]++; if (kind == 0) time += t; } told += $"; {names[kind]} {won[kind]}"; }
                l.Say($"reached {wins} times before, of 200{told}; the careful one takes {time / Mathf.Max(1, won[0]):F0} s"); if (wins < s.starWins) l.Check(won[0] >= 180 && won[1] < won[0] && won[2] < 10, "stopping in time wins, not stopping does not");
            }
            red.SetActive(false); l.Picture("statue_toy", line + new Vector3(1f, 4f, -9f), end + Vector3.up * 6f, 55f); l.Picture("statue_room", o + new Vector3(-45f, 40f, -60f), o, 60f);
            l.Finish();
        }

        /// <summary>Walks 7 a second and needs 0.12 s to stop; kind 0 sees the turn after 0.25 s, 1 after up to 0.9 s, 2 never.</summary>
        private static bool Walk(StatueSettings s, int wins, int seed, int kind, out float t)
        {
            var run = new StatueRun(s, wins, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; float z = Long - 3f, speed = 0f, seen = 0f, react = 0.25f; var was = run.Now; t = 0f; bool go = true;
            for (; !run.Over; t += Dt)
            {
                if (run.Now != was) { was = run.Now; if (was != StatueRun.Phase.Looking) { seen = 0f; react = kind == 1 ? 0.3f + 0.6f * (float)dice.NextDouble() : 0.25f; } }
                seen += Dt; if (kind < 2 && seen > react) go = run.Now == StatueRun.Phase.Away;
                speed = Mathf.MoveTowards(speed, go ? 7f : 0f, 7f / 0.12f * Dt); z -= speed * Dt; run.Tick(Dt, Vector3.back * z);
            }
            return run.Now == StatueRun.Phase.Won;
        }
    }
}
#endif
