#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the block tower downstairs (D-0431). Re-run safe: replaces its own root.</summary>
    public static class StackLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private static readonly Vector3 Middle = new Vector3(262f, -160f, -305f);
        private static readonly Color[] Paints = { new Color(0.93f, 0.36f, 0.33f), new Color(0.97f, 0.66f, 0.25f), new Color(0.98f, 0.85f, 0.35f), new Color(0.42f, 0.78f, 0.45f), new Color(0.33f, 0.66f, 0.92f), new Color(0.62f, 0.47f, 0.86f) };

        [MenuItem("Shift Jam/Mini Games/Land Stack (D-0431)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Stack");
            if (!l.Open("Block Stack (D-0431)")) return;
            var s = l.Settings<StackSettings>(StackSettings.ResourceName);
            l.Cue(s, "drop", Sfx + "Toys/Wooden_Toy_Drop_v1.wav");
            l.Cue(s, "exactDrop", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "fall", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Block stack", "Living Room");
            float floor = l.TopOf(Middle + Vector3.up * 20f, 40f);
            l.Check(Mathf.Abs(floor + 160f) < 0.5f, $"the floor is under it (y {floor:F2})");
            foreach (Collider c in Physics.OverlapBox(new Vector3(Middle.x, floor + 45.1f, Middle.z), new Vector3(s.swing + s.width * 0.5f, 45f, s.swing + s.width * 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                l.Fail("in the way: " + c.name + " " + c.bounds);
            l.Root.position = new Vector3(Middle.x, floor, Middle.z);
            Transform foot = l.Child("Foot", l.Root, l.Root.position, Quaternion.identity);

            var paints = new Object[Paints.Length];
            for (int i = 0; i < Paints.Length; i++)
            {
                string path = $"Assets/_Game/Art/MiniGames/Block{i + 1}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", Paints[i]); m.SetFloat("_Smoothness", 0.25f); AssetDatabase.CreateAsset(m, path); }
                paints[i] = m;
            }
            // the pack's wooden cube, made exactly one unit in every direction with its pivot in the middle
            Transform block = l.Child("Block", foot, foot.position, Quaternion.identity);
            GameObject cube = l.Place(Pack + "Prefabs/Wooden_Toys/Wooden_Cube_01.prefab", block);
            if (cube == null) { l.Finish(); return; }
            foreach (Component c in cube.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Bounds b = MiniGameLanding.Box(cube.transform);
            cube.transform.localScale = new Vector3(cube.transform.localScale.x / b.size.x, cube.transform.localScale.y / b.size.y, cube.transform.localScale.z / b.size.z);
            cube.transform.position += block.position - MiniGameLanding.Box(cube.transform).center;
            b = MiniGameLanding.Box(cube.transform);
            l.Check((b.size - Vector3.one).magnitude < 0.02f && (b.center - block.position).magnitude < 0.02f, "a block is one unit across, its pivot in its middle");

            Transform idle = l.Child("Idle tower", foot, foot.position, Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                Transform t = Object.Instantiate(block, idle); t.name = "Block " + (i + 1);
                t.localScale = new Vector3(s.width, s.height, s.width); t.localPosition = new Vector3(0f, (i + 0.5f) * s.height, 0f); t.localRotation = Quaternion.Euler(0f, new[] { 0f, 9f, -7f, 14f }[i], 0f);
                t.GetComponentInChildren<MeshRenderer>().sharedMaterial = (Material)paints[i];
                t.gameObject.AddComponent<BoxCollider>();
            }
            Transform view = l.Child("View", l.Root, l.Root.position + new Vector3(24f, 25f, 27f), Quaternion.identity);
            view.rotation = Quaternion.LookRotation(l.Root.position + Vector3.up * 6f - view.position);
            Transform spot = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 5f; box.size = new Vector3(20f, 10f, 20f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<StackGame>(), ("session", session), ("view", view), ("foot", foot), ("block", block), ("paints", paints), ("idle", idle.gameObject));

            // players whose press is off by so many hundredths of a second
            foreach (float late in new[] { 0.02f, 0.05f, 0.09f })
            {
                float all = 0f; int most = 0, star = 0;
                for (int seed = 1; seed <= 60; seed++)
                {
                    var run = new StackRun(s); var dice = new System.Random(seed);
                    while (!run.Over && run.Count < 200)
                    {
                        // each block starts at the far side; the press comes as it crosses the middle, off by the player's error
                        float wait = Mathf.Max(0f, s.swing / run.Speed + Roll(dice, late));
                        for (; wait > 0f; wait -= 0.01f) run.Tick(Mathf.Min(wait, 0.01f));
                        run.Drop();
                    }
                    all += run.Count; most = Mathf.Max(most, run.Count); if (run.Count >= s.starBlocks) star++;
                }
                l.Say($"a player off by about {late:F2} s: {all / 60f:F1} blocks on average, most {most}, the star in {star} of 60 games");
                if (late == 0.02f) l.Check(star >= 40, "a precise player gets the star"); if (late == 0.09f) l.Check(star <= 20, "a clumsy player does not get it for nothing");
            }
            l.Picture("stack_idle", l.Root.position + new Vector3(30f, 16f, 34f), l.Root.position + Vector3.up * 5f, 50f);
            l.Picture("stack_view", view.position, l.Root.position + Vector3.up * 6f, s.fieldOfView);
            block.gameObject.SetActive(false);
            l.Finish();
        }

        private static float Roll(System.Random d, float size)
        {
            double g = System.Math.Sqrt(-2.0 * System.Math.Log(1.0 - d.NextDouble())) * System.Math.Cos(2.0 * System.Math.PI * d.NextDouble());
            return (float)g * size;
        }
    }
}
#endif
