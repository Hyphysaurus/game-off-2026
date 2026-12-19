#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the keyboard run in the front hall downstairs (D-0480). Re-run safe: replaces its own root.</summary>
    public static class TypeLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        /// <summary>The pack's keys by number, A to Z, read off a picture of the keyboard.</summary>
        private static readonly int[] Keys = { 55, 42, 44, 87, 76, 88, 89, 90, 81, 91, 92, 93, 39, 41, 82, 83, 49, 77, 54, 78, 80, 43, 50, 45, 79, 47 };

        [MenuItem("Shift Jam/Mini Games/Land Keyboard Run (D-0480)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Type");
            if (!l.Open("Keyboard Run (D-0480)")) return;
            var s = l.Settings<TypeSettings>(TypeSettings.ResourceName);
            l.Cue(s, "key", Sfx + "Props/Keyboard_Click_v1.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "word", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Keyboard run", "Downstairs");
            l.Root.position = l.Free(new Vector3(86f, -160f, 35f), new Vector2(19.5f, 8.5f), 14f, 90f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            // turned so that the letters are read from the near side
            Transform holder = l.Child("Keyboard", l.Root, o, Quaternion.Euler(0f, 180f, 0f)); GameObject board = l.Place(Pack + "Prefabs/Other/Keyboard_01.prefab", holder); if (board == null) { l.Finish(); return; }
            foreach (Component c in board.GetComponentsInChildren<Component>().Where(c => c is Rigidbody || c is MonoBehaviour)) Object.DestroyImmediate(c); Bounds b = MiniGameLanding.Box(board.transform); board.transform.position += o - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (Renderer r in board.GetComponentsInChildren<Renderer>()) if (r.name != "Keyboard_01") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // the board's own shadow is enough
            var all = board.GetComponentsInChildren<Renderer>().ToDictionary(r => r.name); var letters = new Object[26]; for (int i = 0; i < 26; i++) { if (!all.TryGetValue("Keyboard_Key_" + Keys[i].ToString("00"), out Renderer r)) { l.Fail("no key " + Keys[i]); l.Finish(); return; } letters[i] = r; }
            foreach (string row in new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" }) for (int i = 1; i < row.Length; i++) { Vector3 d = ((Renderer)letters[row[i] - 'A']).bounds.center - ((Renderer)letters[row[i - 1] - 'A']).bounds.center; if (!l.Check(d.x > 1.4f && d.x < 1.6f && Mathf.Abs(d.z) < 0.01f, $"{row[i]} is right of {row[i - 1]}")) { l.Finish(); return; } }
            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); GameObject light = GameObject.CreatePrimitive(PrimitiveType.Cube); light.name = "Next key"; Object.DestroyImmediate(light.GetComponent<Collider>()); light.transform.SetParent(l.Root, false); light.transform.localScale = new Vector3(1.2f, 0.04f, 1.2f); light.GetComponent<MeshRenderer>().sharedMaterial = gold;
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(b.size.x + 4f, 6f, b.size.z + 4f);
            l.Set(play.gameObject.AddComponent<TypeGame>(), ("letters", letters), ("light_", light.transform));

            Physics.SyncTransforms(); bool solid = letters.Cast<Renderer>().All(r => Physics.Raycast(r.bounds.center + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.gameObject == r.gameObject && hit.point.y > r.bounds.max.y - 0.35f); l.Check(solid, "every letter can be stood on");
            float lowest = letters.Cast<Renderer>().Min(r => r.bounds.max.y) - o.y, highest = letters.Cast<Renderer>().Max(r => r.bounds.max.y) - o.y; l.Check(highest < 2.4f, $"the keys are {lowest:F1} to {highest:F1} high"); l.Check(s.words.All(w => w.Length > 1 && w.All(c => c >= 'A' && c <= 'Z')), "the words have only letters on it");
            string[] names = { "sprints, knows the keys", "sprints, waits for the light", "only walks, knows the keys", "presses any key" }; float[] speed = { 12.2f, 12.2f, 7.75f, 12.2f }, think = { 0.5f, s.helpAfter + 0.3f, 0.5f, 0f }; var won = new int[4];
            for (int k = 0; k < 4; k++) { float left = 0f, words = 0f; for (int seed = 0; seed < 100; seed++) { TypeRun r = Play(s, letters.Cast<Renderer>().Select(x => x.bounds.center).ToArray(), o, seed, speed[k], think[k], k == 3); words += r.Word / 100f; if (r.Done) { won[k]++; left += r.Left; } } l.Say($"{names[k]}: the star {won[k]} of 100, {words:F1} words" + (won[k] > 0 ? $", {left / won[k]:F0} s left" : "")); }
            l.Check(won[0] >= 95 && won[3] == 0 && won[1] <= 40, "knowing the keys wins the star, waiting for the light seldom");
            light.transform.position = ((Renderer)letters['H' - 'A']).bounds.center + Vector3.up * 0.42f; l.Picture("type_view", o + new Vector3(-6f, 8f, -13f), o + new Vector3(0f, 1f, 0f), 60f); light.SetActive(false); l.Picture("type_hall", o + new Vector3(-30f, 20f, -30f), o, 60f); l.Finish();
        }

        private static TypeRun Play(TypeSettings s, Vector3[] keys, Vector3 from, int seed, float speed, float think, bool anyhow)
        {
            var run = new TypeRun(s, seed); var dice = new System.Random(seed); Vector3 at = from;
            while (!run.Over) { char c = anyhow ? (char)('A' + dice.Next(26)) : run.Next; Vector3 to = keys[c - 'A']; float way = new Vector2(to.x - at.x, to.z - at.z).magnitude; run.Tick(think + Mathf.Max(0.75f, way / speed)); if (run.Over) break; run.Press(c); at = to; }   // a jump takes at least three quarters of a second
            return run;
        }
    }
}
#endif
