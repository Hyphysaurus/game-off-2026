#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the bull ring in the kitchen (D-0490). Re-run safe: replaces its own root.</summary>
    public static class BullLander
    {
        private const string Stadium = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Bull Ring (D-0490)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Bull");
            if (!l.Open("Bull Ring (D-0490)")) return;
            var s = l.Settings<BullSettings>(BullSettings.ResourceName);
            l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "charge", Sfx + "Cat/Cat_Running_v1.wav"); l.Cue(s, "crash", Sfx + "Toys/Block_Fall_v1.wav"); l.Cue(s, "caught", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Bull ring", "Downstairs"); const float R = BullRun.Ring;
            l.Root.position = l.Free(new Vector3(590f, -160f, -110f), Vector2.one * (R + 1.5f), 12f, 400f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material sand = l.Paint("BullSand", new Color(0.93f, 0.78f, 0.5f), 0.1f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cylinder, "Edge", l.Root, Vector3.up * 0.02f, new Vector3(R * 2f + 1.4f, 0.02f, R * 2f + 1.4f), red); Part(PrimitiveType.Cylinder, "Sand", l.Root, Vector3.up * 0.04f, new Vector3(R * 2f, 0.02f, R * 2f), sand); Part(PrimitiveType.Cylinder, "Middle", l.Root, Vector3.up * 0.05f, new Vector3(2.4f, 0.02f, 2.4f), white);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; Part(PrimitiveType.Cylinder, "Post", l.Root, new Vector3(Mathf.Sin(a) * (R + 0.7f), 0.45f, Mathf.Cos(a) * (R + 0.7f)), new Vector3(0.5f, 0.45f, 0.5f), i % 2 == 0 ? red : white); }
            Transform bull = l.Child("Bull", l.Root, o + new Vector3(0f, 0f, R - 1.2f), Quaternion.Euler(0f, 180f, 0f)); GameObject body = l.Place(Stadium + "Characters/Bull_001.prefab", bull); if (body == null) { l.Finish(); return; } body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; Bounds b = MiniGameLanding.Box(body.transform); body.transform.localScale *= 3.4f / b.size.y; b = MiniGameLanding.Box(body.transform); body.transform.position += bull.position + Vector3.up * 0.05f - new Vector3(b.center.x, b.min.y, b.center.z); l.Say($"the bull is {b.size:F1}");
            Transform aim = l.Child("Aim", l.Root, bull.position + Vector3.up * 0.07f, bull.rotation); Part(PrimitiveType.Cube, "Line", aim, new Vector3(0f, 0f, 4f), new Vector3(0.35f, 0.03f, 5f), gold); foreach (float x in new[] { -1f, 1f }) Part(PrimitiveType.Cube, "Head", aim, new Vector3(x * 0.5f, 0f, 6.1f), new Vector3(0.35f, 0.03f, 1.6f), gold).transform.localRotation = Quaternion.Euler(0f, -x * 45f, 0f);
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2.5f; area.size = new Vector3(R * 1.5f, 5f, R * 1.5f); l.Set(play.gameObject.AddComponent<BullGame>(), ("middle", l.Root), ("bull", bull), ("aim", aim));

            string[] names = { "waits, then sprints aside", "the same, a little late", "waits, then walks aside", "runs round and round", "stands still" }; for (int k = 0; k < 5; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 100; seed++) { BullRun r = Play(s, seed, k); n += r.Dodged / 100f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 100, {n:F1} dodged"); if (k == 0) l.Check(star >= 85, "dodging wins the star"); if (k == 4) l.Check(star == 0, "standing still does not"); if (k == 3) l.Check(star <= 60, "running in circles is not enough every time"); }
            l.Picture("bull_ring", o + new Vector3(-9f, 8f, -15f), o + new Vector3(0f, 1f, 1f), 60f); aim.gameObject.SetActive(false); l.Picture("bull_room", o + new Vector3(-28f, 17f, -30f), o, 60f); l.Finish();
        }

        private static BullRun Play(BullSettings s, int seed, int kind)
        {
            var run = new BullRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; Vector2 at = new Vector2(0f, -4.5f), go = Vector2.zero; float wait = 0f, speed = kind == 2 ? 7.75f : 12.2f; bool told = false;
            for (float t = 0f; t < 120f && !run.Over; t += Dt)
            {
                if (kind == 3) { float a = Mathf.Atan2(at.y, at.x) + 0.15f; Vector2 to = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.5f; go = (to - at).normalized; }
                else if (kind < 3)
                {
                    if (run.Now == BullRun.Phase.Charge) { if (!told) { told = true; wait = (kind == 1 ? 0.22f : 0.1f) + (float)dice.NextDouble() * 0.12f; } if ((wait -= Dt) <= 0f && go == Vector2.zero) { var side = new Vector2(-run.Way.y, run.Way.x); go = Vector2.Dot(side, -at) >= 0f ? side : -side; } }
                    else { told = false; Vector2 home = -run.At.normalized * 3.5f; go = (home - at).magnitude > 0.4f ? (home - at).normalized : Vector2.zero; if (run.Now == BullRun.Phase.Aim && (home - at).magnitude < 4f) go = Vector2.zero; }
                }
                at += go * speed * Dt; if (kind < 3 && at.magnitude > BullRun.Ring - 0.5f) at = at.normalized * (BullRun.Ring - 0.5f); BullRun.Event e = run.Tick(Dt, at); if (e == BullRun.Event.Hit || e == BullRun.Event.Off) { at = run.Again; go = Vector2.zero; }
            }
            return run;
        }
    }
}
#endif
