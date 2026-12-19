#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the fruit catch in the garden (D-0454). Re-run safe: replaces its own root.</summary>
    public static class FruitLander
    {
        private const string Props = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Fruit Catch (D-0454)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Fruit");
            if (!l.Open("Fruit Catch (D-0454)")) return;
            var s = l.Settings<FruitSettings>(FruitSettings.ResourceName);
            l.Cue(s, "caught", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bomb", Sfx + "Toys/Toy_Tank_Shot_v1.wav"); l.Cue(s, "drop", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Fruit catch", "Garden");
            var wish = new Vector3(540f, 0f, 150f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f);
            l.Root.position = l.Free(wish, new Vector2(s.half + 2f, s.half + 2f), 30f, 260f); Vector3 o = l.Root.position;
            // a picnic cloth: squares of two colours, flat on the lawn
            Material red = l.Paint("DominoA", new Color(0.93f, 0.3f, 0.27f), 0.35f), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f); const int Squares = 8; float side = (s.half + 1f) * 2f / Squares;
            for (int x = 0; x < Squares; x++) for (int z = 0; z < Squares; z++) { Transform t = l.Block("Cloth", l.Root); t.localPosition = new Vector3((x - Squares / 2 + 0.5f) * side, 0.12f, (z - Squares / 2 + 0.5f) * side); t.localScale = new Vector3(side, 0.1f, side); t.GetComponentInChildren<Renderer>().sharedMaterial = (x + z) % 2 == 0 ? red : white; }
            var floor = l.Child("Solid", l.Root, o, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); floor.center = Vector3.up * 0.08f; floor.size = new Vector3(side * Squares, 0.18f, side * Squares);

            string[] props = { "apple_001", "berries_001", "diamond_001", "bomb_001" }; var things = new Object[props.Length];
            for (int i = 0; i < props.Length; i++)
            {
                Transform t = l.Child(s.kinds[i].name, l.Root, o + new Vector3(i * 4f - 6f, 6f, 0f), Quaternion.identity); things[i] = t; GameObject g = l.Place(Props + props[i] + ".prefab", t); if (g == null) { l.Finish(); return; }
                foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= (i == 3 ? 2.4f : 1.9f) / Mathf.Max(b.size.x, b.size.y, b.size.z); g.transform.position += t.position - MiniGameLanding.Box(g.transform).center;
            }
            Transform Disc(string name, Color c)
            {
                Material m = l.Glow("Assets/_Game/Art/MiniGames/" + name + ".mat"); m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = name; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(l.Root, false);
                d.transform.localPosition = Vector3.up * 0.2f; d.transform.localScale = new Vector3(3f, 0.01f, 3f); var r = d.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return d.transform;
            }
            Transform shadow = Disc("FruitShadow", new Color(0.05f, 0.08f, 0.2f, 0.55f)), warning = Disc("FruitWarning", new Color(0.1f, 0.02f, 0.02f, 0.85f));
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(side * Squares, 6f, side * Squares);
            l.Set(play.gameObject.AddComponent<FruitGame>(), ("things", things), ("shadow", shadow), ("warning", warning));

            string[] names = { "a quick toy that minds the bombs", "one that minds nothing", "one that stands still", "one that wanders" }; var stars = new int[names.Length];
            for (int kind = 0; kind < names.Length; kind++) { float points = 0f; for (int seed = 0; seed < 200; seed++) { int got = Play(s, seed, kind); points += got / 200f; if (got >= s.starPoints) stars[kind]++; } l.Say($"{names[kind]}: {points:F0} points, the star {stars[kind]} of 200"); }
            l.Check(stars[0] >= 130, "a quick toy wins the star"); l.Check(stars[1] < stars[0], "minding the bombs pays"); l.Check(stars[2] + stars[3] == 0, "standing or wandering never");

            warning.localPosition += new Vector3(6f, 0f, 0f); l.Picture("fruit_toy", o + new Vector3(0f, 9f, -24f), o + Vector3.up * 3f, 55f); l.Picture("fruit_garden", o + new Vector3(-45f, 35f, -50f), o, 60f);
            foreach (Object x in things) ((Transform)x).gameObject.SetActive(false); shadow.gameObject.SetActive(false); warning.gameObject.SetActive(false);
            l.Finish();
        }

        /// <summary>Runs at 7 a second and sees a new thing after 0.3 s.</summary>
        private static int Play(FruitSettings s, int seed, int kind)
        {
            var run = new FruitRun(s, seed); var dice = new System.Random(seed); Vector2 toy = Vector2.zero, to = Vector2.zero; const float Dt = 1f / 60f, Speed = 7f; float wander = 0f;
            while (!run.Over)
            {
                if (kind == 3) { if ((wander -= Dt) <= 0f) { wander = 1.5f; to = new Vector2((float)dice.NextDouble() * 26f - 13f, (float)dice.NextDouble() * 26f - 13f); } }
                else if (kind < 2)
                {
                    float best = 0f; to = toy; Vector2 flee = Vector2.zero;
                    foreach (FruitRun.Thing t in run.Falling)
                    {
                        if (t.Whole - t.Left < 0.3f) continue; float far = (t.At - toy).magnitude; int worth = s.kinds[t.Kind].points;
                        if (worth < 0) { if (kind == 0 && t.Left < 0.8f && far < s.blast + 0.8f) flee = (toy - t.At + new Vector2(0.01f, 0.02f)).normalized * 4f; continue; }
                        if (far - s.reach > Speed * t.Left) continue; float value = worth / (0.4f + t.Left); if (value > best) { best = value; to = t.At; }
                    }
                    if (flee != Vector2.zero) to = toy + flee;
                }
                toy = Vector2.MoveTowards(toy, to, Speed * Dt); run.Tick(Dt, toy);
            }
            return run.Points;
        }
    }
}
#endif
