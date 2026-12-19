#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the code safe in the living room (D-0438). Its own copy: the playroom's safe is a puzzle piece and stays as
    /// it is. Re-run safe: replaces its own root.</summary>
    public static class SafeLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";

        [MenuItem("Shift Jam/Mini Games/Land Safe (D-0438)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Safe");
            if (!l.Open("Code Safe (D-0438)")) return;
            var s = l.Settings<SafeSettings>(SafeSettings.ResourceName);
            l.Cue(s, "press", Sfx + "Props/Safe_Dial_v1.wav"); l.Cue(s, "tried", Sfx + "UI/UI_Notification_v1.wav"); l.Cue(s, "refused", Sfx + "UI/Error_v3.wav");
            l.Cue(s, "open", Sfx + "Props/Safe_Open.wav"); l.Cue(s, "close", Sfx + "Props/Safe_Close_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Code safe", "Living Room");
            // room for the safe, its open door and whoever stands before it
            l.Root.position = l.Free(new Vector3(430f, -160f, -190f), new Vector2(14f, 18f), 26f, 220f);
            Transform body = l.Child("Safe", l.Root, l.Root.position + Vector3.forward * 9f, Quaternion.Euler(0f, 180f, 0f));   // its front to the near side
            GameObject safe = l.Place(Pack + "Prefabs/Other/Safe_01.prefab", body, "Code safe");
            if (safe == null) { l.Finish(); return; }
            safe.transform.localPosition = Vector3.zero; safe.transform.localRotation = Quaternion.identity;
            foreach (Rigidbody r in safe.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(r);
            Transform[] parts = safe.GetComponentsInChildren<Transform>();
            Transform door = parts.FirstOrDefault(t => t.name == "Safe_Door_01"), handle = parts.FirstOrDefault(t => t.name == "Safe_Handle_01");
            Object[] buttons = Enumerable.Range(1, 12).Select(i => (Object)parts.FirstOrDefault(t => t.name == $"Safe_Button_{i:D2}")).ToArray();
            if (!l.Check(door != null && handle != null && buttons.All(b => b != null), "the safe has its door, handle and twelve buttons")) { l.Finish(); return; }
            foreach (Collider c in door.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);   // the door swings: nothing solid on it
            bool order = true;
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = ((Transform)buttons[i]).position;
                if (i % 3 > 0) order &= p.x > ((Transform)buttons[i - 1]).position.x + 0.5f;
                if (i >= 3) order &= p.y < ((Transform)buttons[i - 3]).position.y - 0.5f;
            }
            l.Check(order, "the buttons run left to right and down, seen from the front");

            // the screen stands on top
            float top = MiniGameLanding.Box(safe.transform).max.y - l.Root.position.y;
            Transform stand = l.Child("Screen", l.Root, l.Root.position + new Vector3(0f, top + 6.2f, 4.5f), Quaternion.identity);
            Transform frame = l.Block("Frame", stand); frame.localScale = new Vector3(16f, 12.4f, 1f); frame.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("SafeFrame", new Color(0.2f, 0.22f, 0.27f), 0.4f);
            frame.gameObject.AddComponent<BoxCollider>();
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Glass"; Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(stand, false); quad.transform.localPosition = new Vector3(0f, 0f, -0.56f); quad.transform.localScale = new Vector3(14.8f, 11.1f, 1f);
            string path = Art + "SafeScreen.mat"; var look = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (look == null) { look = new Material(Shader.Find("Universal Render Pipeline/Unlit")); look.SetColor("_BaseColor", Color.white); AssetDatabase.CreateAsset(look, path); }
            var glass = quad.GetComponent<MeshRenderer>(); glass.sharedMaterial = look; glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Transform mark = l.Child("Mark", l.Root, ((Transform)buttons[4]).position, Quaternion.identity);
            Material gold = l.Glow(Art + "AimLight.mat");
            foreach (var (at, size) in new[] { (new Vector3(0f, 0.72f, -0.16f), new Vector3(1.58f, 0.14f, 0.05f)), (new Vector3(0f, -0.72f, -0.16f), new Vector3(1.58f, 0.14f, 0.05f)), (new Vector3(0.72f, 0f, -0.16f), new Vector3(0.14f, 1.3f, 0.05f)), (new Vector3(-0.72f, 0f, -0.16f), new Vector3(0.14f, 1.3f, 0.05f)) })
            {
                Transform b = l.Block("Edge", mark); b.localPosition = at; b.localScale = size; var r = b.GetComponentInChildren<Renderer>(); r.sharedMaterial = gold; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Vector3 aim = l.Root.position + new Vector3(0.8f, top * 0.5f + 5.5f, 2f);
            Transform view = l.Child("View", l.Root, aim + new Vector3(0f, 2f, -31f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, l.Root.position + Vector3.back * 4f, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 5f; box.size = new Vector3(26f, 10f, 24f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<SafeGame>(), ("session", session), ("view", view), ("door", door), ("handle", handle), ("buttons", buttons), ("mark", mark), ("screen", glass));

            // one that reasons, one that guesses
            var all = new List<int[]>();
            for (int n = 0; n < 10000; n++) { var c = new[] { n / 1000, n / 100 % 10, n / 10 % 10, n % 10 }; if (c.Distinct().Count() == 4) all.Add(c); }
            int solved = 0, lucky = 0, sum = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var run = new SafeRun(s.tries, seed); var dice = new System.Random(seed + 7); List<int[]> can = all;
                while (!run.Over)
                {
                    int[] guess = can[dice.Next(can.Count)]; foreach (int d in guess) run.Press(d); run.Enter(); SafeRun.Try t = run.Tries[run.Tries.Count - 1];
                    can = can.Where(c => { SafeRun.Judge(c, guess, out int a, out int b); return a == t.Place && b == t.Elsewhere; }).ToList();
                }
                if (run.Open) { solved++; sum += run.Tries.Count; }
                var blind = new SafeRun(s.tries, seed);
                while (!blind.Over) { foreach (int d in all[dice.Next(all.Count)]) blind.Press(d); blind.Enter(); }
                if (blind.Open) lucky++;
            }
            l.Check(solved >= 194, $"one who reasons opens {solved} of 200, in {sum / (float)Mathf.Max(1, solved):F1} tries"); l.Check(lucky <= 4, $"one who guesses opens {lucky} of 200");
            var odd = new SafeRun(3, 1); l.Check(odd.Press(5) && !odd.Press(5) && !odd.Enter(), "the same digit twice, or fewer than four, is refused");

            // the pictures: a game half way, and the open door
            var shown = new SafeRun(s.tries, 11); foreach (string g in new[] { "0123", "4567", "0418" }) { foreach (char c in g) shown.Press(c - '0'); shown.Enter(); } shown.Press(7); shown.Press(2);
            var dots = new PixelScreen(); SafeGame.Draw(dots, s, shown);
            var tex = new Texture2D(PixelScreen.Width, PixelScreen.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; tex.SetPixels32(dots.Dots); tex.Apply(false);
            var block = new MaterialPropertyBlock(); block.SetTexture("_BaseMap", tex); glass.SetPropertyBlock(block);
            l.Check(!Physics.Linecast(view.position, aim + Vector3.back * 4f, ~0, QueryTriggerInteraction.Ignore), "the view of the safe is clear");
            l.Picture("safe_view", view.position, aim, s.fieldOfView);
            l.Picture("safe_keys", ((Transform)buttons[4]).position + new Vector3(0f, 0f, -9f), ((Transform)buttons[4]).position, 45f);
            Quaternion shut = door.localRotation; door.localRotation = shut * Quaternion.Euler(0f, -s.openAngle, 0f);
            l.Picture("safe_open", l.Root.position + new Vector3(16f, 16f, -24f), l.Root.position + Vector3.up * 8f, 60f);
            door.localRotation = shut; glass.SetPropertyBlock(null); Object.DestroyImmediate(tex); mark.gameObject.SetActive(false);
            l.Finish();
        }
    }
}
#endif
