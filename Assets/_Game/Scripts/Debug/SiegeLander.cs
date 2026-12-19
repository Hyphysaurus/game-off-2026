#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Lands the cannon and its forts in the kitchen (D-0453) and shoots them down with real physics in a scene of their
    /// own. Re-run safe: replaces its own root.</summary>
    public static class SiegeLander
    {
        private const string Pack = "Assets/_Imports/ithappy/", Toys = Pack + "Playroom/Prefabs/", Sfx = Pack + "Playroom/Playroom_Sound_FX/";
        private const float Away = 34f, Floor = 0.5f;

        [MenuItem("Shift Jam/Mini Games/Land Cannon Forts (D-0453)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Siege");
            if (!l.Open("Cannon Forts (D-0453)")) return;
            var s = l.Settings<SiegeSettings>(SiegeSettings.ResourceName);
            l.Cue(s, "fire", Sfx + "Toys/Toy_Tank_Shot_v1.wav"); l.Cue(s, "knock", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "down", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Cannon forts", "Downstairs");
            var wish = new Vector3(590f, 0f, -240f); wish.y = l.TopOf(new Vector3(wish.x, -135f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(15f, 33f), 32f, 220f); Vector3 o = l.Root.position;

            Transform ground = l.Block("Ground", l.Root); Vector3 mid = o + Vector3.forward * (Away * 0.5f); ground.position = mid + Vector3.up * (Floor * 0.5f); ground.localScale = new Vector3(28f, Floor, 20f); ground.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("StatueMat", new Color(0.36f, 0.55f, 0.42f), 0.1f); ground.gameObject.AddComponent<BoxCollider>();
            var forts = new Object[3]; for (int i = 0; i < 3; i++) { forts[i] = Fort(l, i, mid + Vector3.up * Floor); if (!l.Ok) { l.Finish(); return; } }

            Vector3 at = o + Vector3.back * (Away * 0.5f); Transform barrel = l.Child("Barrel", l.Root, at + Vector3.up * 3.4f, Quaternion.identity);
            GameObject gun = l.Place(Pack + "Battle_Stadium/Prefabs/Other/cannon_002.prefab", barrel); if (gun == null) { l.Finish(); return; }
            Bare(gun); gun.transform.localScale *= 0.85f; Bounds b = MiniGameLanding.Box(gun.transform); gun.transform.position += barrel.position - b.center;
            Transform muzzle = l.Child("Muzzle", barrel, barrel.position + Vector3.forward * (b.size.z * 0.5f + 0.6f), Quaternion.identity);
            foreach (int side in new[] { -1, 1 }) { Transform stand = l.Block("Stand", l.Root); stand.position = at + new Vector3(side * 2.9f, 1.6f, 0f); stand.localScale = new Vector3(0.8f, 3.2f, 2.4f); stand.gameObject.AddComponent<BoxCollider>(); }
            Material iron = l.Paint("SiegeBall", new Color(0.16f, 0.17f, 0.2f), 0.6f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            var balls = new Object[s.balls]; for (int i = 0; i < balls.Length; i++) { GameObject ball = Sphere("Ball " + (i + 1), l.Root, 2.2f, iron); ball.AddComponent<SphereCollider>(); var rb = ball.AddComponent<Rigidbody>(); rb.mass = s.weight; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate; ball.transform.position = muzzle.position; balls[i] = rb; }
            var dots = new Object[9]; for (int i = 0; i < dots.Length; i++) { GameObject dot = Sphere("Dot", l.Root, 0.5f - i * 0.03f, gold); float t = s.dotSeconds * (i + 1f) / dots.Length; Vector3 way = Quaternion.Euler(-10f, 0f, 0f) * Vector3.forward; dot.transform.position = muzzle.position + way * (s.speed * t) + Physics.gravity * (0.5f * t * t); dots[i] = dot.transform; }

            Vector3 eye = at + new Vector3(0f, 12f, -13f), aim = mid + Vector3.up * 4f; Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(aim - eye));
            Transform spot = l.Child("Play", l.Root, at + Vector3.back * 3f, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(14f, 8f, 12f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<SiegeGame>(), ("session", session), ("view", view), ("barrel", barrel), ("muzzle", muzzle), ("balls", balls), ("forts", forts), ("dots", dots));

            Try(l, s, ground, forts.Cast<SiegeFort>().ToArray(), muzzle.position, barrel.position);

            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, mid + new Vector3(0f, 14f, -9f), ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            foreach (Object x in balls) ((Rigidbody)x).gameObject.SetActive(false);
            for (int i = 2; i >= 0; i--) { for (int j = 0; j < 3; j++) ((SiegeFort)forts[j]).gameObject.SetActive(i == j); l.Picture("siege_" + i, i == 0 ? eye : mid + new Vector3(-16f, 12f, -24f), aim, s.fieldOfView); }
            foreach (Object x in dots) ((Transform)x).gameObject.SetActive(false); l.Picture("siege_room", o + new Vector3(-45f, 38f, -60f), o, 60f);
            l.Finish();
        }

        private static GameObject Sphere(string name, Transform on, float size, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localScale = Vector3.one * size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
        private static void Bare(GameObject g) { foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c); }

        // ---- the forts: blocks by their middle (x), bottom (y), depth (z) and size; soldiers by where they stand
        private static SiegeFort Fort(MiniGameLanding l, int which, Vector3 at)
        {
            Transform root = l.Child("Fort " + (which + 1), l.Root, at, Quaternion.identity); var men = new List<Rigidbody>(); var blocks = new List<Rigidbody>();
            void B(float x, float y, float z, float sx, float sy, float sz, int wood = 1)
            {
                Transform t = l.Child("Block", root, at + new Vector3(x, y + sy * 0.5f, z), Quaternion.identity); if (l.Fit($"{Toys}Wooden_Toys/Wooden_Cube_0{wood}.prefab", t, new Vector3(sx, sy, sz)) == null) return;
                t.gameObject.AddComponent<BoxCollider>().size = new Vector3(sx, sy, sz); blocks.Add(Body(t, sx * sy * sz * 0.12f));
            }
            void M(float x, float y, float z)
            {
                Transform t = l.Child("Soldier", root, at + new Vector3(x, y, z), Quaternion.identity); GameObject g = l.Place($"{Toys}Army/Army_Soldier_0{new[] { 4, 5, 6, 3 }[men.Count % 4]}.prefab", t); if (g == null) return; Bare(g);
                g.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * g.transform.rotation; Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= 3.2f / b.size.y; b = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z);
                var box = t.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.up * 1.6f; box.size = new Vector3(1.2f, 3.2f, 1.2f); men.Add(Body(t, 0.7f));
            }
            if (which == 0)
            {
                B(-3.5f, 0f, 0f, 2f, 5f, 2f); B(3.5f, 0f, 0f, 2f, 5f, 2f); B(0f, 5f, 0f, 10f, 1f, 3f, 2);
                M(0f, 6f, 0f); M(0f, 0f, 1f); M(-8f, 0f, 0f); M(8f, 0f, 0f);
            }
            else if (which == 1)
            {
                foreach (float x in new[] { -3.4f, 3.4f }) foreach (float z in new[] { -1.4f, 1.4f }) B(x, 0f, z, 1.4f, 4.2f, 1.4f); B(0f, 4.2f, 0f, 9f, 0.8f, 4.6f, 2);
                foreach (float x in new[] { -2.4f, 2.4f }) B(x, 5f, 0f, 1.4f, 3.8f, 2.6f); B(0f, 8.8f, 0f, 7f, 0.8f, 3.4f, 2);
                M(0f, 9.6f, 0f); M(0f, 5f, 0f); M(0f, 0f, 0f); M(-9f, 2.5f, 1f); B(-9f, 0f, 1f, 2.5f, 2.5f, 2.5f, 2);
            }
            else
            {
                foreach (float x in new[] { -7f, 7f }) { for (int i = 0; i < 3; i++) B(x, i * 2.6f, 1f, 2.6f, 2.6f, 2.6f, 1 + i % 2); M(x, 7.8f, 1f); }
                B(0f, 7.8f, 3.4f, 16f, 0.01f + 0.7f, 2f, 2); foreach (float x in new[] { -6.6f, 6.6f }) B(x, 0f, 3.6f, 1.2f, 7.8f, 1.6f); M(0f, 8.51f, 3.4f);
                for (int i = -2; i <= 2; i++) { B(i * 2.2f, 0f, -4f, 2.1f, 2.1f, 2.1f, 1 + (i + 2) % 2); if (i > -2) B(i * 2.2f - 1.1f, 2.1f, -4f, 2.1f, 2.1f, 2.1f, 1 + (i + 3) % 2); } M(-2f, 0f, -1.2f); M(2f, 0f, -1.2f);
            }
            var fort = root.gameObject.AddComponent<SiegeFort>(); l.Set(fort, ("bodies", men.Concat(blocks).Cast<Object>().ToArray()), ("soldiers", men.Count)); return fort;
        }

        private static Rigidbody Body(Transform t, float mass) { var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = Mathf.Max(0.3f, mass); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate; return rb; }

        // ---- the check: the same forts, floor and ball in a scene of their own, stepped by hand
        private static void Try(MiniGameLanding l, SiegeSettings s, Transform ground, SiegeFort[] forts, Vector3 muzzle, Vector3 barrel)
        {
            Scene room = EditorSceneManager.NewPreviewScene(); PhysicsScene physics = room.GetPhysicsScene();
            try
            {
                GameObject Copy(GameObject g) { GameObject c = Object.Instantiate(g, g.transform.position, g.transform.rotation); c.transform.localScale = g.transform.lossyScale; SceneManager.MoveGameObjectToScene(c, room); c.SetActive(true); return c; }
                Copy(ground.gameObject); var floor = new GameObject("floor"); SceneManager.MoveGameObjectToScene(floor, room); floor.transform.position = ground.position + Vector3.down * (Floor * 0.5f + 5f); floor.AddComponent<BoxCollider>().size = new Vector3(300f, 10f, 300f);
                var ball = new GameObject("ball"); SceneManager.MoveGameObjectToScene(ball, room); ball.AddComponent<SphereCollider>().radius = 1.1f; var rb = ball.AddComponent<Rigidbody>(); rb.mass = s.weight; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                float reach = Vector3.Distance(muzzle, barrel);
                for (int f = 0; f < forts.Length; f++)
                {
                    SiegeFort fort = Copy(forts[f].gameObject).GetComponent<SiegeFort>(); rb.isKinematic = true; rb.position = ball.transform.position = muzzle + Vector3.back * 80f; fort.Build(true); int alone = 0;
                    for (int i = 0; i < 250; i++) physics.Simulate(0.02f); alone = fort.Standing(s); l.Check(alone == fort.Soldiers, $"fort {f + 1} stands by itself with {alone} of {fort.Soldiers} soldiers");
                    string told = ""; var fell = new int[3]; const int Games = 20;
                    for (int kind = 0; kind < 3; kind++)
                    {
                        float shots = 0f;
                        for (int seed = 0; seed < Games; seed++)
                        {
                            var dice = new System.Random(seed * 31 + kind); float R(float by) => ((float)dice.NextDouble() * 2f - 1f) * by; fort.Build(true); rb.isKinematic = true; int used = 0;
                            while (used < s.balls && fort.Standing(s) > 0)
                            {
                                used++; float yaw = R(s.widest), up = 5f + (R(0.5f) + 0.5f) * 25f;
                                if (kind < 2)
                                {
                                    // at one that still stands, a little under his middle
                                    var left = Enumerable.Range(0, fort.Soldiers).Where(i => !fort.Down(i, s)).ToArray(); Vector3 to = fort.SoldierAt(left[dice.Next(left.Length)]) - barrel; float off = kind == 0 ? 0.6f : 2.2f;
                                    yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + R(off); float far = new Vector2(to.x, to.z).magnitude - reach, v2 = s.speed * s.speed, g = -Physics.gravity.y, root = v2 * v2 - g * (g * far * far + 2f * to.y * v2); up = Mathf.Atan((v2 - Mathf.Sqrt(Mathf.Max(0f, root))) / (g * far)) * Mathf.Rad2Deg + R(off);
                                }
                                Quaternion turn = Quaternion.Euler(-Mathf.Clamp(up, s.up.x, s.up.y), Mathf.Clamp(yaw, -s.widest, s.widest), 0f);
                                rb.isKinematic = false; ball.transform.position = rb.position = barrel + turn * Vector3.forward * reach; rb.angularVelocity = Vector3.zero; rb.linearVelocity = turn * Vector3.forward * s.speed;
                                for (float t = 0f; t < s.wait; t += 0.02f) { physics.Simulate(0.02f); if (t > 1f && fort.Still()) break; }
                            }
                            if (fort.Standing(s) == 0) { fell[kind]++; shots += used; }
                        }
                        told += $"; {new[] { "a good shot", "a fair one", "anyhow" }[kind]} {fell[kind]}" + (fell[kind] > 0 ? $" ({shots / fell[kind]:F1} shots)" : "");
                    }
                    l.Say($"fort {f + 1}, of {Games}{told}"); l.Check(fell[0] >= 10 && fell[2] <= fell[0] / 2, "falls to good aim, seldom to luck"); Object.DestroyImmediate(fort.gameObject);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(room); }
        }
    }
}
#endif
