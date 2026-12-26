#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0596: Resources/Steps, the grounds and what they sound like (the steps of Gaia's Book of the Dead set and of Ambient Sounds). What is
    /// there keeps its numbers; Shift Jam > Player > Steps, fresh writes all of it again. Measures where in the run each foot comes down.</summary>
    public static class StepsLander
    {
        private const string At = "Assets/_Game/Resources/Steps.asset", Dead = "Assets/Procedural Worlds/Packages - Install/Book of The Dead/Audio/CHAR/PLAYER_steps_", Ambient = "Assets/Procedural Worlds/Ambient Sounds/Audio/Sounds/Character/sfx-character-footstep_";
        private static StringBuilder _log;

        [MenuItem("Shift Jam/Player/Steps (D-0596)")] public static void FromMenu() => Debug.Log(Land(false));
        [MenuItem("Shift Jam/Player/Steps, fresh (D-0596)")] public static void Fresh() => Debug.Log(Land(true));

        public static string Land(bool fresh)
        {
            _log = new StringBuilder("[Steps] "); var s = AssetDatabase.LoadAssetAtPath<StepSettings>(At); if (s == null) { s = ScriptableObject.CreateInstance<StepSettings>(); AssetDatabase.CreateAsset(s, At); fresh = true; }
            if (fresh) { var clean = ScriptableObject.CreateInstance<StepSettings>(); EditorUtility.CopySerialized(clean, s); s.name = "Steps"; Object.DestroyImmediate(clean); }
            if (fresh || s.grounds.Length == 0)
            {
                s.grounds = new[]
                {
                    Ground("Grass", "Grass Lawn Meadow Moss Bush Hedge Leaf Leaves Hay", Set("grass/PLAYER_steps_grass_fast", 10), Set("grass/PLAYER_steps_grass_jump", 5), 0.2f, new Color(0.52f, 0.56f, 0.34f), 0.8f),
                    Ground("Sand", "Sand Beach Dune", Set("sand_fine/PLAYER_steps_sand_fine_fast", 10), Set("sand_fine/PLAYER_steps_sand_fine_jump", 3), 0.2f, new Color(0.72f, 0.61f, 0.41f), 1.6f),
                    Ground("Metal", "Metal Steel Sink Oven Stove Fridge Pan_ Kettle Washer Dryer Boiler Grill Minivan Microwave Radiator Pipe", Loud("metal_0_", 5), null, 0.34f, new Color(0.6f, 0.62f, 0.65f), 0.2f),
                    Ground("Stone", "Tile Garage Road Concrete Stone Brick Pavement Asphalt Driveway Marble Hearth Boulder Rock_ Rocks Kerb Ceramic", Set("stone/PLAYER_steps_stone_fast", 10), Set("stone/PLAYER_steps_stone_jump", 5), 0.3f, new Color(0.62f, 0.59f, 0.54f), 0.7f),
                    Ground("Earth", "Dirt Earth Soil Mud Gravel Path JamGround", Set("dirt/PLAYER_steps_dirt_hard", 10), Set("dirt/PLAYER_steps_dirt_jump", 5), 0.22f, new Color(0.5f, 0.38f, 0.26f), 1.3f),
                    Ground("Carpet", "Floor_Floor|Carpet|Rug|Sofa|Couch|Pillow|Cushion|Mattress|MatBed|Mat_|Blanket|Duvet|Towel|Curtain|Cloth|Cardboard|Plush|Bear", Loud("wood_0_", 5), null, 0.95f, new Color(0.62f, 0.62f, 0.68f), 0.45f),
                    Ground("Wood", "Plank Board Deck Wood Stair Step Shelf Table Desk Crate Door Bench Fence Porch Trunk Bookcase Cabinet", Set("wood_coat/PLAYER_steps_wood_coat_fast", 10), Set("wood_coat/PLAYER_steps_wood_coat_jump", 3), 0.27f, new Color(0.68f, 0.62f, 0.54f), 0.5f),
                    Ground("Everything else", "", Set("wood_coat/PLAYER_steps_wood_coat_fast", 10), Set("wood_coat/PLAYER_steps_wood_coat_jump", 3), 0.22f, new Color(0.66f, 0.63f, 0.58f), 0.4f),
                };
                s.grounds.First(g => g.name == "Carpet").words = "Floor Floor|Carpet|Rug|Sofa|Couch|Pillow|Cushion|Mattress|MatBed|Mat_|Blanket|Duvet|Towel|Curtain|Cloth|Cardboard|Plush|Bear".Split('|');
            }
            s.puffShape = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); s.puff = Coat();
            _log.Append(Phases(s)); EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
            return _log.Append("\n" + string.Join(", ", s.grounds.Select(g => $"{g.name} {g.steps.Length}+{g.lands.Length}")) + $"; feet down at {s.left:F2} and {s.right:F2}; puff {(s.puff != null ? s.puff.name : "NONE")}").ToString();
        }

        /// <summary>The puffs' coat: plain, and lit like everything round it. The colour comes from the ground.</summary>
        private static Material Coat()
        {
            const string path = "Assets/_Game/Art/FX/StepPuff.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); Shader lit = Shader.Find("Universal Render Pipeline/Particles/Simple Lit"); if (lit == null) { _log.Append("NO particle shader. "); return m; }
            if (m == null) { Directory.CreateDirectory("Assets/_Game/Art/FX"); AssetDatabase.Refresh(); m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit; m.SetFloat("_Surface", 0f); m.SetFloat("_ColorMode", 0f); m.SetColor("_BaseColor", Color.white); m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.SetFloat("_ReceiveShadows", 1f); EditorUtility.SetDirty(m); return m;
        }

        private static StepSettings.Ground Ground(string name, string words, AudioClip[] steps, AudioClip[] lands, float volume, Color dust, float up) => new StepSettings.Ground { name = name, words = words.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries), steps = steps, lands = lands ?? new AudioClip[0], volume = volume, dust = dust, kicksUp = up };
        private static AudioClip[] Set(string name, int many) => Enumerable.Range(1, many).Select(i => Clip($"{Dead}{name}/{name.Split('/')[1]}_{i:00}.wav")).Where(c => c != null).ToArray();
        private static AudioClip[] Loud(string name, int many) => Enumerable.Range(0, many).Select(i => Clip($"{Ambient}{name}{i}.wav")).Where(c => c != null).ToArray();
        private static AudioClip Clip(string path) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (c == null) _log.Append("NO " + Path.GetFileName(path) + ". "); return c; }

        /// <summary>The run, a fiftieth of its cycle at a time: where each foot has just come down.</summary>
        private static string Phases(StepSettings s)
        {
            PlayerBody body = Object.FindObjectsByType<PlayerBody>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(b => b.GetComponent<PlayerMotor>() != null); PlayerBodySettings set = PlayerBodySettings.Load(); if (body == null || set == null) return "no player to measure"; var log = new StringBuilder();
            float left = 0f, right = 0f; int n = 0;
            foreach (PlayerBodySettings.Body b in set.bodies)
            {
                Transform child = body.transform.Find(b.child); if (child == null) continue; GameObject g = Object.Instantiate(child.gameObject); g.hideFlags = HideFlags.HideAndDontSave; g.transform.SetPositionAndRotation(new Vector3(0f, 7000f, 0f), Quaternion.identity); g.SetActive(true);
                try
                {
                    Animator a = g.GetComponent<Animator>(); a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.applyRootMotion = false; a.Rebind(); Transform l = a.GetBoneTransform(HumanBodyBones.LeftFoot), r = a.GetBoneTransform(HumanBodyBones.RightFoot); const int Of = 50; var hl = new float[Of]; var hr = new float[Of];
                    for (int i = 0; i < Of; i++) { a.SetFloat("MoveX", 0f); a.SetFloat("MoveZ", 12f); a.SetFloat("Pace", 1f); a.Play("Locomotion", 0, i / (float)Of); a.Update(0f); hl[i] = l.position.y - g.transform.position.y; hr[i] = r.position.y - g.transform.position.y; }
                    float Down(float[] h) { float low = h.Min(), high = h.Max(), line = low + (high - low) * 0.12f; for (int i = 0; i < Of; i++) if (h[i] <= line && h[(i + Of - 1) % Of] > line) return i / (float)Of; return 0f; }
                    float dl = Down(hl), dr = Down(hr); log.Append($"\n{b.name}: left {dl:F2} right {dr:F2}; left foot {string.Join(" ", hl.Where((x, i) => i % 5 == 0).Select(x => (x * 100f).ToString("F0")))}, right {string.Join(" ", hr.Where((x, i) => i % 5 == 0).Select(x => (x * 100f).ToString("F0")))}");
                    if (hl.Max() - hl.Min() < 0.02f) { log.Append(" (did not move)"); continue; }
                    if (n == 0) { left = dl; right = dr; } n++;
                }
                finally { Object.DestroyImmediate(g); }
            }
            if (n > 0) { s.left = left; s.right = right; } return log.ToString();
        }
    }
}
#endif
