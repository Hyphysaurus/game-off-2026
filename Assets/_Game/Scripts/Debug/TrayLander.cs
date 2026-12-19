#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the waiter in the first room with space (D-0517). Re-run safe: replaces its own root.</summary>
    public static class TrayLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Waiter (D-0517)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tray");
            if (!l.Open("Waiter (D-0517)")) return;
            var s = l.Settings<TraySettings>(TraySettings.ResourceName); l.Cue(s, "take", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "gate", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "drop", Sfx + "Toys/Toy_Soldiers_Fall.wav"); l.Cue(s, "load", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            const float Wide = 12f, Long = TrayRun.Table * 2f + 4f; float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f);
            (string room, Vector3 wish)[] rooms = { ("Garden", new Vector3(430f, lawn, 230f)), ("Hallway", new Vector3(180f, 0f, -100f)), ("Bedroom", new Vector3(0f, 0f, 0f)) }; string room = null; foreach (var r in rooms) { foreach (bool across in new[] { false, true }) { var half = new Vector2(Wide * 0.5f + 0.8f, Long * 0.5f + 0.8f); Vector3 at = l.Free(r.wish, across ? new Vector2(half.y, half.x) : half, 9f, r.room == "Garden" ? 170f : 130f, false); l.Say($"{r.room}, {(across ? "across" : "along")}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, across ? 90f : 0f, 0f)); room = r.room; break; } if (room != null) break; }
            if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Waiter", room); Transform root = l.Root; Quaternion turn = root.rotation; Vector3 W(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));

            Material floor = l.Paint("TrayFloor", new Color(0.93f, 0.9f, 0.84f), 0.2f), dark = l.Paint("TrayTile", new Color(0.32f, 0.5f, 0.52f), 0.2f), white = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), metal = l.Paint("PinMetal", new Color(0.55f, 0.58f, 0.62f), 0.6f), brass = l.Paint("WeighBrass", new Color(0.86f, 0.66f, 0.25f), 0.65f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Floor", root, Vector3.up * -0.1f, new Vector3(Wide, 0.7f, Long), floor).AddComponent<BoxCollider>(); for (int i = 0; i < 4; i++) for (int k = 0; k < 10; k++) if ((i + k) % 2 == 0) Part(PrimitiveType.Cube, "Tile", root, new Vector3((i - 1.5f) * 3f, 0.23f, (k - 4.5f) * Long / 10f), new Vector3(3f, 0.06f, Long / 10f), dark);
            Transform middle = l.Child("Middle", root, W(0f, 0.26f, 0f), turn); var tableLights = new Object[2]; for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f; Transform t = l.Child(i == 0 ? "Near table" : "Far table", root, W(0f, 0.22f, side * (TrayRun.Table + 1f)), turn); Part(PrimitiveType.Cylinder, "Top", t, Vector3.up * 1.15f, new Vector3(2.6f, 0.08f, 2.6f), white); Part(PrimitiveType.Cylinder, "Leg", t, Vector3.up * 0.55f, new Vector3(0.3f, 0.55f, 0.3f), metal); Part(PrimitiveType.Cylinder, "Foot", t, Vector3.up * 0.1f, new Vector3(1.4f, 0.06f, 1.4f), metal); var c = t.gameObject.AddComponent<CapsuleCollider>(); c.radius = 0.9f; c.height = 2.4f; c.center = Vector3.up * 0.6f;
                tableLights[i] = Part(PrimitiveType.Cylinder, "Here", middle, new Vector3(0f, 0.02f, side * TrayRun.Table), new Vector3(TrayRun.Reach * 2f, 0.01f, TrayRun.Reach * 2f), gold); ((GameObject)tableLights[i]).SetActive(false);
            }
            var gateLights = new Object[TrayRun.Gates.Length]; for (int i = 0; i < gateLights.Length; i++) { Vector2 g = TrayRun.Gates[i]; foreach (int side in new[] { -1, 1 }) { Transform cone = l.Child("Post", middle, middle.TransformPoint(new Vector3(g.x + side * TrayRun.GateHalf, 0f, g.y)), turn); Part(PrimitiveType.Cylinder, "Pole", cone, Vector3.up * 0.75f, new Vector3(0.26f, 0.75f, 0.26f), red); Part(PrimitiveType.Sphere, "Knob", cone, Vector3.up * 1.6f, Vector3.one * 0.45f, white); } gateLights[i] = Part(PrimitiveType.Cube, "Gate light", middle, new Vector3(g.x, 0.02f, g.y), new Vector3(TrayRun.GateHalf * 2f - 0.3f, 0.03f, 0.7f), gold); ((GameObject)gateLights[i]).SetActive(false); }
            Transform Cup(Transform on, int i) { Transform c = l.Child("Cup " + (i + 1), on, on.position, on.rotation); Part(PrimitiveType.Cylinder, "Saucer", c, Vector3.up * 0.03f, new Vector3(0.8f, 0.03f, 0.8f), white); Part(PrimitiveType.Cylinder, "Cup", c, Vector3.up * 0.22f, new Vector3(0.5f, 0.17f, 0.5f), i % 2 == 0 ? red : brass); return c; }
            Transform tray = l.Child("Tray", middle, middle.position, turn); Part(PrimitiveType.Cylinder, "Plate", tray, Vector3.up * 0.03f, new Vector3(1.5f, 0.04f, 1.5f), metal); Transform[] cups = Enumerable.Range(0, 2 + s.sway.Length).Select(i => Cup(tray, i)).ToArray(); Transform rest = l.Child("Waiting", root, W(0f, 1.45f, -TrayRun.Table - 1f), turn); for (int i = 0; i < 3; i++) Cup(rest, i).localPosition = Vector3.up * (i * 0.42f);
            Transform play = l.Child("Play", root, root.position, turn); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(Wide, 4f, Long); l.Set(play.gameObject.AddComponent<TrayGame>(), ("middle", middle), ("tray", tray), ("cups", cups.Cast<Object>().ToArray()), ("gateLights", gateLights), ("tableLights", tableLights));

            string[] names = { "keys, walking", "eases the stick, walking", "keys, sprinting", "eases the stick, sprinting" }; for (int k = 0; k < names.Length; k++) { int star = 0; float loads = 0f, drops = 0f, left = 0f; for (int seed = 0; seed < 100; seed++) { TrayRun r = Play(s, seed, k); loads += r.Load / 100f; drops += r.Dropped / 100f; left += Mathf.Max(0f, r.Left) / 100f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 100, {loads:F1} loads, dropped {drops:F1}, {left:F0} s left"); if (k < 2) l.Check(star >= 60, "that wins the star"); if (k == 2) l.Check(star <= 10, "sprinting with keys does not"); }
            l.Picture("tray_room", W(-20f, 15f, -26f), root.position, 60f); TrayGame.Pose(tray, cups, 4, new Vector2(0.55f, -0.2f), new Vector3(-1.2f, 2.05f, -9f), 0.42f); ((GameObject)gateLights[0]).SetActive(true); l.Picture("tray_view", W(1f, 6f, -19f), W(-0.5f, 1.2f, -4f), 60f); ((GameObject)gateLights[0]).SetActive(false); tray.gameObject.SetActive(false); l.Finish();
        }

        private static TrayRun Play(TraySettings s, int seed, int kind)
        {
            var run = new TrayRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; var p = new Vector2((float)dice.NextDouble() - 0.5f, -TrayRun.Table + 2f); Vector2 v = Vector2.zero, wish = Vector2.zero; float think = 0f;
            while (!run.Over)
            {
                float top = kind >= 2 ? 12.2f : 7.75f; bool soft = kind % 2 == 1; Vector2 goal = run.Goal; if (run.Carries && run.Passed < TrayRun.Gates.Length) goal.y += (run.Back ? -1f : 1f) * (Mathf.Abs(p.x - goal.x) < 1.2f ? 1.2f : -1.2f); Vector2 to = goal - p;
                if ((think -= Dt) <= 0f)
                {
                    think = 0.12f + (float)dice.NextDouble() * 0.1f; Vector2 want; if (soft) want = to.normalized * Mathf.Min(1f, to.magnitude / 2f + 0.3f); else { float a = Mathf.Round(Mathf.Atan2(to.x, to.y) / (Mathf.PI / 4f)) * Mathf.PI / 4f; want = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
                    wish = want;
                }
                v = Vector2.MoveTowards(v, wish * top, (soft ? 14f : wish == Vector2.zero ? 50f : 60f) * Dt); p += v * Dt; float edge = TrayRun.Table + 0.1f; p.y = Mathf.Clamp(p.y, -edge, edge); run.Tick(Dt, p);
            }
            return run;
        }
    }
}
#endif
