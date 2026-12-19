#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the balloon landing in the living room (D-0489). Re-run safe: replaces its own root.</summary>
    public static class BalloonLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Balloon Landing (D-0489)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Balloon");
            if (!l.Open("Balloon Landing (D-0489)")) return;
            var s = l.Settings<BalloonSettings>(BalloonSettings.ResourceName);
            l.Cue(s, "fire", Sfx + "UI/UI_Click_v2.wav"); l.Cue(s, "land", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bump", Sfx + "Toys/Spring_Boing.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Balloon landing", "Downstairs");
            l.Root.position = l.Free(new Vector3(250f, -160f, -90f), new Vector2(BalloonRun.Half + 2f, 5f), 21f, 220f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            // from whichever side nothing stands in the way
            Physics.SyncTransforms(); int Blocked(float side) { int n = 0; Vector3 from = o + new Vector3(0f, 9f, 31f * side); for (int x = -18; x <= 18; x += 4) for (int y = 1; y <= 17; y += 4) if (Physics.Linecast(from, o + new Vector3(x, y, 0f), ~0, QueryTriggerInteraction.Ignore)) n++; return n; }
            int a = Blocked(-1f), b = Blocked(1f); if (b < a) l.Root.rotation = Quaternion.Euler(0f, 180f, 0f); l.Check(Mathf.Min(a, b) <= 3, $"the view is clear: {Mathf.Min(a, b)} of 50 lines blocked"); Vector3 eye = l.Root.TransformPoint(new Vector3(0f, 9f, -31f)), look = l.Root.TransformPoint(new Vector3(0f, 8.2f, 0f)); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye));

            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), wind = l.Paint("BalloonWind", new Color(0.93f, 0.96f, 1f), 0.2f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), green = l.Paint("PegGreen", new Color(0.2f, 0.68f, 0.38f), 0.6f);
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Part(PrimitiveType.Cube, "Strip", l.Root, new Vector3(0f, 0.03f, 0f), new Vector3(BalloonRun.Half * 2f + 3f, 0.06f, 4.4f), green); Transform pad = Part(PrimitiveType.Cylinder, "Landing pad", l.Root, new Vector3(8f, 0.1f, 0f), new Vector3(s.pad * 2f, 0.05f, s.pad * 2f), gold).transform;
            Transform balloon = l.Child("Balloon", l.Root, o, l.Root.rotation); string path = AssetDatabase.FindAssets("air_balloon t:Prefab", new[] { "Assets/_Imports/ithappy/Battle_Stadium" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).First(); GameObject look_ = l.Place(path, balloon); foreach (Component c in look_.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is Animator || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Bounds box = MiniGameLanding.Box(look_.transform); l.Say($"{System.IO.Path.GetFileName(path)} is {box.size:F1}"); look_.transform.localScale *= 4.6f / box.size.y; box = MiniGameLanding.Box(look_.transform); look_.transform.position += o + Vector3.up * 0.12f - new Vector3(box.center.x, box.min.y, box.center.z);
            Transform flame = l.Child("Flame", balloon, balloon.TransformPoint(new Vector3(0f, 1.55f, 0f)), l.Root.rotation); Part(PrimitiveType.Sphere, "Glow", flame, Vector3.zero, new Vector3(0.45f, 0.95f, 0.45f), gold);
            var arrows = new Object[BalloonRun.Layers * 3]; for (int i = 0; i < arrows.Length; i++) { int layer = i / 3; Transform arrow = l.Child("Wind " + (layer + 1), l.Root, l.Root.TransformPoint(new Vector3(-BalloonRun.Half + (i % 3 + 0.3f * layer) * 12f, (layer + 0.5f) * BalloonRun.Layer, 2.4f)), l.Root.rotation); Part(PrimitiveType.Cube, "Shaft", arrow, new Vector3(-0.4f, 0f, 0f), new Vector3(1.6f, 0.12f, 0.12f), wind); foreach (float up in new[] { -1f, 1f }) Part(PrimitiveType.Cube, "Head", arrow, new Vector3(0.22f, up * 0.2f, 0f), new Vector3(0.75f, 0.12f, 0.12f), wind).transform.localRotation = Quaternion.Euler(0f, 0f, -up * 40f); arrows[i] = arrow; }
            Transform spot = l.Child("Play", l.Root, l.Root.TransformPoint(new Vector3(0f, 0f, -1f)), l.Root.rotation); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 3f, 0f); area.size = new Vector3(14f, 6f, 8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<BalloonGame>(), ("session", session), ("middle", l.Root), ("view", view), ("balloon", balloon), ("pad", pad), ("flame", flame), ("arrows", arrows));

            string[] names = { "looks where it would land", "the same, half as sharp", "only goes up and down", "presses anything" }; for (int k = 0; k < 4; k++) { int star = 0; float left = 0f, n = 0f; for (int seed = 0; seed < 100; seed++) { BalloonRun r = Play(s, seed, k); n += r.Landings / 100f; if (r.Won) { star++; left += r.Left; } } l.Say($"{names[k]}: the star {star} of 100, {n:F1} landings" + (star > 0 ? $", {left / star:F0} s left" : "")); if (k == 0) l.Check(star >= 85, "reading the wind wins the star"); if (k > 1) l.Check(star <= 5, "luck does not"); }
            balloon.position = l.Root.TransformPoint(new Vector3(-5f, 7f, 0f)); l.Picture("balloon_view", eye, look, s.fieldOfView); balloon.position = o; foreach (Object x in arrows) ((Transform)x).gameObject.SetActive(false); flame.gameObject.SetActive(false); l.Picture("balloon_room", l.Root.TransformPoint(new Vector3(-22f, 9f, -24f)), o + Vector3.up * 2f, 60f); l.Finish();
        }

        private static BalloonRun Play(BalloonSettings s, int seed, int kind)
        {
            var run = new BalloonRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 30f; float think = 0f, goal = 6f; bool down = false; int will = 0, landings = 0; float blur = kind == 1 ? 2.4f : 0.6f, miss = 0f;
            while (!run.Over)
            {
                if ((think -= Dt) <= 0f)
                {
                    think = kind == 1 ? 0.35f : 0.2f; if (kind == 3) will = dice.Next(3) - 1;
                    else if (kind == 2) { if (run.At.y <= 0.01f) goal = 4f + dice.Next(10); if (run.At.y >= goal - 0.5f) goal = 0f; will = goal > 0f ? run.Speed < 3f ? 1 : 0 : run.Descend(); }
                    else
                    {
                        if (run.Landings != landings) { landings = run.Landings; down = false; } if (run.At.y <= 0.01f) down = false; miss = (float)(dice.NextDouble() * 2 - 1) * blur; float ends = run.At.y > 2f ? run.LandsAt() + miss : run.At.x; if (run.At.y > 2f && !down && Mathf.Abs(ends - run.Pad) < s.pad * 0.6f) down = true; else if (down && run.At.y > 4f && Mathf.Abs(ends - run.Pad) > s.pad * 1.3f) down = false;
                        // the lowest layer that blows the way it still has to go
                        if (!down) { float way = Mathf.Sign(run.Pad - ends); goal = 10f; for (int i = 1; i < BalloonRun.Layers; i++) if (run.Winds[i] * way > 0f) { goal = (i + 0.5f) * BalloonRun.Layer; break; } } float gap = goal - run.At.y, want = Mathf.Clamp(gap * 0.9f, -3f, 3.2f); will = down ? run.Descend() : run.Speed < want - 0.4f ? 1 : run.Speed > want + 0.4f ? -1 : 0;
                    }
                }
                if (down && kind < 2) will = run.Descend(); run.Tick(Dt, will);
            }
            return run;
        }
    }
}
#endif
