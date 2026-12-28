#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Makes the Device Lab: the scene where new moves and devices are tried (DeviceLab.unity), the settings of the moves on trial, and the horse.
    /// Menu: Shift Jam / Device Lab. Build again puts a fresh "Lab" in the scene and leaves everything else in it alone; settings that are there are
    /// never written over, so what was tuned stays. The scene is not in Build Settings: it never ships.
    /// </summary>
    public static class DeviceLabBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/" + DeviceLab.SceneName + ".unity";
        private const string TemplatePath = "Assets/_Game/Scenes/Raceway.unity", Res = "Assets/_Game/Resources/", Mats = "Assets/_Game/Data/", PackModel = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Backpack/Backpack_022.prefab", HorsePath = "Assets/_Game/Prefabs/Pieces/Vehicles/Horse.prefab", MovesPath = "Assets/_Game/Animation/Horse.controller";
        private const string Room = "Assets/_Imports/ithappy/Playroom/Prefabs/", Farm = "Assets/Toon Series/Toon Farm Pack/", FarmLit = "Assets/_Game/Art/Garden/Materials/TFP_Atlas_1A_Lit.mat", Sounds = "Assets/_Game/Audio/";
        private static Transform _root; private static StringBuilder _log;

        [MenuItem("Shift Jam/Device Lab/Open", priority = 20)]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Device Lab: stop Play first."); return; }
            if (!File.Exists(ScenePath)) Debug.Log(Make()); if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Shift Jam/Device Lab/Build Again", priority = 21)]
        private static void Again()
        {
            if (EditorUtility.DisplayDialog("Device Lab", "Makes everything under \"Lab\" new. What you moved or added in there goes. The settings stay as you tuned them.", "Build again", "Leave it")) Debug.Log(Make());
        }

        /// <summary>All of it. Says what it made, and what was missing.</summary>
        public static string Make()
        {
            _log = new StringBuilder("Device Lab: "); if (EditorApplication.isPlayingOrWillChangePlaymode) return "Device Lab: stop Play first; nothing was changed.";
            Settings(); GameObject horse = Horse(); AssetDatabase.SaveAssets();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null && !AssetDatabase.CopyAsset(TemplatePath, ScenePath)) return _log.Append("could not copy ").Append(TemplatePath).ToString();
            Scene was = SceneManager.GetActiveScene(), lab = SceneManager.GetSceneByPath(ScenePath); bool own = !lab.isLoaded; if (own) lab = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(lab);
                foreach (GameObject g in lab.GetRootGameObjects()) if (g.name == "Raceway" || g.name == "Hub_DoorHome" || g.name == "Lab") Object.DestroyImmediate(g);
                _root = new GameObject("Lab").transform; PlayerMotor player = lab.GetRootGameObjects().Select(g => g.GetComponentInChildren<PlayerMotor>(true)).First(m => m != null);
                player.transform.SetPositionAndRotation(new Vector3(0f, 0.1f, -88f), Quaternion.identity); PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                _root.gameObject.AddComponent<DeviceLab>().Fit(player); Ground(); WallCourse(); Jumps(); Climbs(); Rails(); Bars(); Pack(); Lattice(); Drums(); Flips(); Track(horse); EditorSceneManager.MarkSceneDirty(lab); _log.Append(EditorSceneManager.SaveScene(lab) ? "scene saved" : "SCENE NOT SAVED");
            }
            finally { if (was.IsValid() && was.isLoaded) SceneManager.SetActiveScene(was); if (own && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(lab, true); _root = null; }
            return _log.ToString();
        }

        // ---------- the settings ----------

        private static T Load<T>(string path) where T : Object { var o = AssetDatabase.LoadAssetAtPath<T>(path); if (o == null) _log.Append("MISSING ").Append(path).Append("; "); return o; }
        private static AudioClip[] Clips(params string[] names) => names.Select(n => Load<AudioClip>(Sounds + n + ".wav")).Where(c => c != null).ToArray();
        private static AnimationClip Clip(string path, string name = null) { AnimationClip c = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__") && (name == null || a.name == name)); if (c == null) _log.Append("MISSING clip ").Append(path).Append(' ').Append(name).Append("; "); return c; }

        private static void New<T>(string name, System.Action<T> fill) where T : ScriptableObject
        {
            string path = Res + name + ".asset"; if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return; T s = ScriptableObject.CreateInstance<T>(); fill(s); AssetDatabase.CreateAsset(s, path); _log.Append("new ").Append(name).Append("; ");
        }

        /// <summary>Something a later version needs, put into settings that are there already; nothing else in them is touched.</summary>
        private static void Adds<T>(string name, System.Predicate<T> lacks, System.Action<T> fill) where T : ScriptableObject { T s = Load<T>(Res + name + ".asset"); if (s == null || !lacks(s)) return; fill(s); EditorUtility.SetDirty(s); _log.Append("added to ").Append(name).Append("; "); }
        private const string CuePath = "Assets/Polygon Arsenal/Prefabs/Combat/Nova/EnergyNova/EnergyNovaYellow.prefab";

        private static void Settings()
        {
            DragonSettings dragon = Load<DragonSettings>(Res + "DragonSettings.asset"); StepSettings feet = Load<StepSettings>(Res + "Steps.asset"); ParticleSystem dust = dragon != null ? dragon.dust : null;
            New<WallRunSettings>("WallRun", s => { s.dust = dust; s.steps = feet != null ? Wooden(feet) : new AudioClip[0]; s.kicks = Clips("Hookshot/Hook_Vault_Whoosh", "Hookshot/Hook_Swing_Whoosh_05", "Hookshot/Hook_Swing_Whoosh_06"); });
            New<GrindSettings>("Grind", s =>
            {
                s.stance = Clip("Assets/_Imports/Mixamo/Moves/Skateboarding.fbx"); GameObject sparks = Load<GameObject>("Assets/Polygon Arsenal/Prefabs/Environment/Sparks/Explosion/SparkDirectionalSmall.prefab"); s.sparks = sparks != null ? sparks.GetComponentInChildren<ParticleSystem>() : null;
                string roll = AssetDatabase.FindAssets("Skateboard_Roll_v1 t:AudioClip").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(); s.rolls = roll != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(roll) : null; if (s.rolls == null) _log.Append("MISSING Skateboard_Roll_v1; ");
                s.lands = Clips("Hookshot/Hook_Latch_Metal_01", "Hookshot/Hook_Latch_Metal_02", "Hookshot/Hook_Latch_Metal_03"); s.jumps = Clips("Hookshot/Hook_Swing_Whoosh_07", "Hookshot/Hook_Swing_Whoosh_08");
            });
            New<AcrobatSettings>("Acrobat", s => { s.dust = dust; s.jumps = Clips("Hookshot/Hook_Swing_Whoosh_07", "Hookshot/Hook_Swing_Whoosh_08", "Hookshot/Hook_Vault_Whoosh"); });
            New<ClimbSettings>("Climb", s => { s.clip = ClimbClip(out float rise); if (rise > 0f) s.clipRise = rise; });
            New<BarSettings>("Bars", s =>
            {
                s.clip = Clip("Assets/_Imports/Mixamo/Moves/Hanging Idle.fbx"); s.aim = Look("BarAim", new Color(0.62f, 1f, 0.85f), 0f, 0f, "Universal Render Pipeline/Unlit");
                s.grabs = Clips("Hookshot/Hook_Latch_Metal_04", "Hookshot/Hook_Latch_Metal_05"); s.hands = Clips("Hookshot/Hook_Latch_Metal_01", "Hookshot/Hook_Latch_Metal_02", "Hookshot/Hook_Latch_Metal_03"); s.throws = Clips("Hookshot/Hook_Swing_Whoosh_05", "Hookshot/Hook_Swing_Whoosh_06", "Hookshot/Hook_Vault_Whoosh");
            });
            New<TrellisSettings>("Trellis", s =>
            {
                BarSettings bars = Load<BarSettings>(Res + "Bars.asset"); ClimbSettings climb = Load<ClimbSettings>(Res + "Climb.asset"); s.climbs = climb != null ? climb.clip : null; s.hangs = bars != null ? bars.clip : null;   // borrowed from the wall and the bars
                s.grabs = Clips("Hookshot/Hook_Latch_Metal_04", "Hookshot/Hook_Latch_Metal_05"); s.hands = feet != null ? Wooden(feet) : new AudioClip[0]; s.leaps = Clips("Hookshot/Hook_Swing_Whoosh_05", "Hookshot/Hook_Swing_Whoosh_06");
            });
            New<JetpackSettings>("Jetpack", s =>
            {
                s.model = Load<GameObject>(PackModel); ParticleSystem Jet(string n) { GameObject j = Load<GameObject>("Assets/Polygon Arsenal/Prefabs/Interactive/Jets/" + n + ".prefab"); return j != null ? j.GetComponent<ParticleSystem>() : null; } s.jet = Jet("Jet01/Jet01Yellow"); s.pilot = Jet("JetIdle/JetIdleYellow"); s.dust = dust;
                s.burst = Load<AudioClip>("Assets/Polygon Arsenal/Sound/Wav/poly_explosion_rocket.wav"); s.dry = Toy("Light_Switch_v1"); s.refilled = Toy("Light_Switch_v2"); s.puts = Toy("Backpack_Zipper_v1"); s.takes = Toy("Backpack_Zipper_v2");
            });
            New<PoundSettings>("Pound", s =>
            {
                s.dust = dust; s.flips = Clips("Hookshot/Hook_Swing_Whoosh_07", "Hookshot/Hook_Swing_Whoosh_08"); s.leaps = Clips("Hookshot/Hook_Vault_Whoosh", "Hookshot/Hook_Swing_Whoosh_05", "Hookshot/Hook_Swing_Whoosh_06");
                s.slams = Clips("Hookshot/Hook_Thud_01", "Hookshot/Hook_Thud_02", "Hookshot/Hook_Thud_03", "Hookshot/Hook_Thud_04");
            });
            New<SpinSettings>("Spin", s => { s.dust = dust; s.spins = Clips("Hookshot/Hook_Swing_Whoosh_07", "Hookshot/Hook_Swing_Whoosh_08"); });
            New<BallSettings>("Ball", s => { s.dust = dust; s.rolls = Clips("Hookshot/Hook_Swing_Whoosh_05", "Hookshot/Hook_Swing_Whoosh_06"); });
            Adds<AcrobatSettings>("Acrobat", s => s.skid == null, s => s.skid = Load<AudioClip>(Res + "GeneratedAudio/Skid.wav"));
            Adds<PoundSettings>("Pound", s => s.cue == null, s => { GameObject c = Load<GameObject>(CuePath); s.cue = c != null ? c.GetComponentInChildren<ParticleSystem>() : null; });
            New<HorseSettings>("HorseSettings", s => { s.dust = dust; s.hooves = Clips("Own/Dragon_Step_01", "Own/Dragon_Step_02", "Own/Dragon_Step_03"); s.lands = Clips("Own/Dragon_Land_01"); s.jumpsOff = Clips("Hookshot/Hook_Swing_Whoosh_05", "Hookshot/Hook_Swing_Whoosh_06"); });
        }

        /// <summary>One of the Playroom's sounds.</summary>
        private static AudioClip Toy(string name) { string p = AssetDatabase.FindAssets(name + " t:AudioClip").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x => Path.GetFileNameWithoutExtension(x) == name); if (p == null) { _log.Append("MISSING ").Append(name).Append("; "); return null; } return AssetDatabase.LoadAssetAtPath<AudioClip>(p); }

        private static AudioClip[] Wooden(StepSettings feet)
        {
            StepSettings.Ground g = feet.grounds.FirstOrDefault(x => x.name.ToLowerInvariant().Contains("wood") && x.steps.Length > 0) ?? feet.grounds.FirstOrDefault(x => x.steps.Length > 0); return g != null ? g.steps : new AudioClip[0];
        }

        /// <summary>The Playroom's ladder climb, made to go round on the spot (ClimbWall moves the body). A bought clip: the copy stays in the folder git leaves
        /// out, beside the ledge's clips. <paramref name="rise"/>: how far up one round takes a toy.</summary>
        private static AnimationClip ClimbClip(out float rise)
        {
            rise = 0f; const string To = "Assets/_Imports/ShiftJam/LedgeClips/Wall_Climb.anim"; AnimationClip from = Clip(Room.Replace("Prefabs/", "Animations/Other_Animations/") + "Character_02/Climb_Ladder.anim"); if (from == null) return null;
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(To); if (c == null) { c = Object.Instantiate(from); AssetDatabase.CreateAsset(c, To); } else EditorUtility.CopySerialized(from, c); c.name = "Wall_Climb";
            EditorCurveBinding high = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y"); AnimationCurve y = AnimationUtility.GetEditorCurve(c, high); if (y == null) { _log.Append("Climb_Ladder HAS NO RootT; "); return null; }
            float up = y.Evaluate(c.length) - y.Evaluate(0f), each = up / c.length; Keyframe[] keys = y.keys; for (int i = 0; i < keys.Length; i++) { keys[i].value -= each * keys[i].time; keys[i].inTangent -= each; keys[i].outTangent -= each; } y.keys = keys; AnimationUtility.SetEditorCurve(c, high, y);
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(c); s.loopTime = true; s.loopBlend = false; s.loopBlendOrientation = s.keepOriginalOrientation = true; s.loopBlendPositionY = s.keepOriginalPositionY = true; s.heightFromFeet = false; s.loopBlendPositionXZ = s.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(c, s); EditorUtility.SetDirty(c); rise = up * 0.955f;   // the body's own human scale
            return c;
        }

        // ---------- the horse ----------

        private static GameObject Horse()
        {
            GameObject model = Load<GameObject>(Farm + "Prefabs/Animals/Horses/TFP_Horse_01A.prefab"); if (model == null) return null; AnimatorController moves = Moves();
            var root = new GameObject("Horse"); root.hideFlags = HideFlags.DontSave;
            try
            {
                var cc = root.AddComponent<CharacterController>(); cc.center = new Vector3(0f, 1.15f, 0f); cc.height = 2.2f; cc.radius = 0.75f; cc.slopeLimit = 45f; cc.stepOffset = 0.45f; cc.skinWidth = 0.05f;
                var leans = new GameObject("Leans").transform; leans.SetParent(root.transform, false); var m = (GameObject)PrefabUtility.InstantiatePrefab(model); m.name = "Model"; m.transform.SetParent(leans, false); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; Lit(m);
                foreach (Collider c in m.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                Animator a = m.GetComponentInChildren<Animator>(true); a.runtimeAnimatorController = moves; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms; Transform Bone(string n) => m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
                root.AddComponent<HorseRide>().Fit(a, leans, Bone("Def_Chest"), Bone("Def_Rein"), "the horse", 1f); root.hideFlags = HideFlags.None; if (Bone("Def_Chest") == null || Bone("Def_Rein") == null) _log.Append("HORSE BONES MISSING; ");
                return PrefabUtility.SaveAsPrefabAsset(root, HorsePath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static AnimatorController Moves()
        {
            var had = AssetDatabase.LoadAssetAtPath<AnimatorController>(MovesPath); if (had != null) return had; const string From = Farm + "Models/TFP_Horse_01.fbx";
            AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(MovesPath); c.AddParameter(new AnimatorControllerParameter { name = "Pace", type = AnimatorControllerParameterType.Float, defaultFloat = 1f }); c.AddParameter("Share", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = c.layers[0].stateMachine; AnimatorState State(string name, string clip) { AnimatorState s = sm.AddState(name); s.motion = Clip(From, "RIG_Horse_01_" + clip); s.speedParameter = "Pace"; s.speedParameterActive = true; s.writeDefaultValues = true; return s; }
            sm.defaultState = State("Idle", "Idle_01"); State("Eat", "Eating_01"); State("Walk", "Walk"); State("Trot", "Trot"); State("Gallop", "Galop");
            AnimatorState jump = State("Jump", "Jump"); jump.speedParameterActive = false; jump.timeParameter = "Share"; jump.timeParameterActive = true; EditorUtility.SetDirty(c); return c;
        }

        /// <summary>The farm pack's own shader is not drawn by this game's renderer: the game's Lit copy of its one material instead.</summary>
        private static void Lit(GameObject g)
        {
            Material lit = Load<Material>(FarmLit); foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) { Material[] all = r.sharedMaterials; for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].name == "TFP_Atlas_1A") all[i] = lit; r.sharedMaterials = all; }
        }

        // ---------- pieces ----------

        private static Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(_root, false); return t; }

        private static GameObject Put(string path, Transform under, Vector3 at, Quaternion turn, Vector3 size)
        {
            GameObject p = Load<GameObject>(path); if (p == null) return new GameObject("MISSING " + Path.GetFileNameWithoutExtension(path)); var g = (GameObject)PrefabUtility.InstantiatePrefab(p, under); g.transform.SetPositionAndRotation(at, turn); g.transform.localScale = size; return g;
        }

        private static Material Look(string name, Color colour, float smooth, float metal, string shader = "Universal Render Pipeline/Lit")
        {
            string path = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m; m = new Material(Shader.Find(shader)); m.SetColor("_BaseColor", colour); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); AssetDatabase.CreateAsset(m, path); return m;
        }

        private static Material RailLook => Look("LabRail", new Color(1f, 0.72f, 0.16f), 0.6f, 0.35f);
        private static Material WallLook => Look("LabWall", new Color(0.13f, 0.62f, 0.66f), 0.25f, 0f);

        /// <summary>A block with a plain box to stand on; <paramref name="at"/> is the middle of its floor.</summary>
        private static GameObject Block(string name, Transform under, Vector3 at, Vector3 size, Quaternion turn, Material look = null, bool dark = false)
        {
            GameObject g = Put(Room + "Wooden_Toys/Wooden_Cube_0" + (dark ? 2 : 1) + ".prefab", under, at, turn, size / 5f); g.name = name; foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 2.5f, 0f); b.size = Vector3.one * 5f; if (look != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(look, r.sharedMaterials.Length).ToArray(); return g;
        }

        /// <summary>A sloped way whose top goes from one place to another.</summary>
        private static void Ramp(string name, Transform under, Vector3 from, Vector3 to, float wide) { Quaternion turn = Quaternion.LookRotation(to - from); Block(name, under, (from + to) * 0.5f - turn * Vector3.up, new Vector3(wide, 1f, Vector3.Distance(from, to) + 0.3f), turn, dark: true); }

        private static void Sign(string title, string words, Transform under, Vector3 at, float yaw)
        {
            var s = new GameObject("Sign_" + title).transform; s.SetParent(under, false); s.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var card = GameObject.CreatePrimitive(PrimitiveType.Cube); card.name = "Card"; card.transform.SetParent(s, false); card.transform.localPosition = new Vector3(0f, 2.9f, 0.12f); card.transform.localScale = new Vector3(7.4f, 3.2f, 0.2f); card.GetComponent<MeshRenderer>().sharedMaterial = SignLook.PlateLook; Object.DestroyImmediate(card.GetComponent<Collider>());   // read, not run on
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.name = "Post"; post.transform.SetParent(s, false); post.transform.localPosition = new Vector3(0f, 0.7f, 0.12f); post.transform.localScale = new Vector3(0.35f, 1.4f, 0.18f); post.GetComponent<MeshRenderer>().sharedMaterial = SignLook.PlateLook;
            var t = new GameObject("Words").AddComponent<TextMeshPro>(); t.transform.SetParent(s, false); t.transform.localPosition = new Vector3(0f, 2.9f, 0f); t.rectTransform.sizeDelta = new Vector2(6.9f, 2.9f); t.font = SignLook.Font; t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = true; t.fontSizeMin = 1f; t.fontSizeMax = 6f; t.color = PixelKit.Cream;
            t.text = "<size=130%><color=#" + ColorUtility.ToHtmlStringRGB(PixelKit.Gold) + ">" + title + "</color></size>\n" + words;
        }

        /// <summary>The hands can catch the edge from <paramref name="a"/> to <paramref name="b"/>; the body hangs on the <paramref name="outward"/> side.</summary>
        private static void Grip(Transform under, Vector3 a, Vector3 b, Vector3 outward) { var e = new GameObject("Grip").AddComponent<GripEdge>(); e.transform.SetParent(under, false); e.Shape(a, b, outward, GripEdge.Sizes.Toy); }

        /// <summary>The edges of a platform's top, by the side they are on: any of "lrbf" (left, right, back, front).</summary>
        private static void Grips(Transform under, float x0, float x1, float z0, float z1, float top, string sides)
        {
            Vector3 P(float x, float z) => new Vector3(x, top, z);
            if (sides.Contains('l')) Grip(under, P(x0, z0), P(x0, z1), Vector3.left); if (sides.Contains('r')) Grip(under, P(x1, z0), P(x1, z1), Vector3.right);
            if (sides.Contains('b')) Grip(under, P(x0, z0), P(x1, z0), Vector3.back); if (sides.Contains('f')) Grip(under, P(x0, z1), P(x1, z1), Vector3.forward);
        }

        // ---------- the room ----------

        private static void Ground()
        {
            Transform g = Group("Room"); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) Put(Room + FloorPath, g, new Vector3(x * 65f, 0f, z * 65f), Quaternion.identity, Vector3.one);
            for (int side = 0; side < 4; side++) for (int i = -1; i <= 1; i++) { Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f); Put(Room + WallPath, g, turn * new Vector3(i * 65f, 0f, 100f), turn, new Vector3(1f, 0.14f, 1f)); }
            Sign("Device Lab", "Left: the jetpack, big jumps, then climbing.\nFar left: wall running, then the ground pound.\nAhead: rails, monkey bars, far back the trellis.\nRight: rolling, spin and flips, then the horse", g, new Vector3(0f, 0f, -79f), 0f);
        }

        private static string FloorPath => Under("Floor_01"); private static string WallPath => Under("Wall_01");
        private static string Under(string name) { string p = AssetDatabase.FindAssets(name + " t:Prefab", new[] { Room.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x => Path.GetFileNameWithoutExtension(x) == name); return p != null ? p.Substring(Room.Length) : name + ".prefab"; }

        // ---------- the wall run ----------

        /// <summary>Walls for running on are marked for it and not climbed: a run met too straight must stay a miss there, or the course tests two things at once.</summary>
        private static void OnlyRun(Transform g) { foreach (Transform t in g) if (t.name.StartsWith("Wall ") || t.name == "Bend") { t.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); t.gameObject.AddComponent<RunWall>(); } }

        private const float WallX = -63f, Lane = 5.5f, Top = 3f;

        private static void WallCourse()
        {
            Transform g = Group("Wall run"); float mid = WallX + Lane * 0.5f; void Stand(string n, float z0, float z1) => Block(n, g, new Vector3(mid, 0f, (z0 + z1) * 0.5f), new Vector3(Lane, Top, z1 - z0), Quaternion.identity);
            void Left(float z0, float z1) => Block("Wall left", g, new Vector3(WallX - 0.5f, 0f, (z0 + z1) * 0.5f), new Vector3(1f, 12f, z1 - z0), Quaternion.identity, WallLook); void Right(float z0, float z1) => Block("Wall right", g, new Vector3(WallX + Lane + 0.5f, 0f, (z0 + z1) * 0.5f), new Vector3(1f, 12f, z1 - z0), Quaternion.identity, WallLook);
            Sign("Wall running", "Only on blue-green walls. Sprint, <b>jump</b> at one\nat a slant and keep going.\n<b>Jump</b> again kicks off it.", g, new Vector3(mid + 6.5f, 0f, -70f), 0f);
            Ramp("Way up", g, new Vector3(mid, 0f, -76f), new Vector3(mid, Top, -66f), Lane); Stand("Start", -66f, -56f); Grips(g, WallX, WallX + Lane, -66f, -56f, Top, "rf");
            Left(-58f, -42f); Stand("After one wall", -40f, -33f); Grips(g, WallX, WallX + Lane, -40f, -33f, Top, "rbf"); Grips(g, WallX, WallX + Lane, -40f, -35f, Top, "l");
            Left(-35f, -21f); Right(-27f, -5f); Left(-11f, 13f); Stand("After three walls", 15f, 24f); Grips(g, WallX, WallX + Lane, 15f, 24f, Top, "rbf"); Grips(g, WallX, WallX + Lane, 15f, 22f, Top, "l");
            // round a bend: the wall turns in front of you
            const float R = 9f; Vector3 c = new Vector3(WallX + R, 0f, 26f); Left(22f, 26f);
            for (int i = 0; i < 9; i++) { float a = (175f - i * 10f) * Mathf.Deg2Rad; Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Block("Bend", g, c + o * (R + 0.5f), new Vector3(2f * (R + 1f) * Mathf.Tan(5f * Mathf.Deg2Rad), 12f, 1f), Quaternion.LookRotation(o), WallLook); }
            Block("After the bend", g, new Vector3(c.x + 5f, 0f, c.z + R - 3f), new Vector3(8f, Top, 6f), Quaternion.identity); Grips(g, c.x + 1f, c.x + 9f, c.z + R - 6f, c.z + R, Top, "lbf"); Ramp("Way down", g, new Vector3(c.x + 19f, 0f, c.z + R - 3f), new Vector3(c.x + 9f, Top, c.z + R - 3f), 6f); OnlyRun(g);
        }

        // ---------- the big jumps ----------

        /// <summary>A step only the third jump gets up on, a gap only a long jump clears, then a long jump into a wall run.</summary>
        private static void Jumps()
        {
            Transform g = Group("Big jumps"); const float X0 = -42f, X1 = -34f, High = 3.4f, Mid = (X0 + X1) * 0.5f;
            void Stand(string n, float z0, float z1, string sides) { Block(n, g, new Vector3(Mid, 0f, (z0 + z1) * 0.5f), new Vector3(X1 - X0, High, z1 - z0), Quaternion.identity); Grips(g, X0, X1, z0, z1, High, sides); }
            Sign("Big jumps", "Sprint. <b>Three jumps in a row</b>, each as you land:\nthe third gets you up there.\n<b>Crouch, then Jump</b>: a long jump.", g, new Vector3(-47f, 0f, -80f), 0f);
            Stand("Third jump", -56f, -42f, "f"); Stand("After the long jump", -31f, -19f, "lrbf");   // no grip at the back of the first: there the third jump is the way up
            Block("Wall left", g, new Vector3(X0 - 0.5f, 0f, -11f), new Vector3(1f, 12f, 20f), Quaternion.identity, WallLook); Stand("After the wall", 1f, 12f, "lrb");
            Ramp("Way down", g, new Vector3(Mid, 0f, 22f), new Vector3(Mid, High, 12f), X1 - X0); OnlyRun(g);
        }

        // ---------- climbing ----------

        /// <summary>Two walls side by side, wood and tiles, and behind the wood one twice as high: more than one breath, so its foot is the rest.</summary>
        private static void Climbs()
        {
            Transform g = Group("Climbing"); Sign("Climbing", "<b>Jump straight at it</b>, or push against it.\nWood holds. Tiles are too slick.\n<b>Space</b> leaps, <b>C</b> lets go.", g, new Vector3(-49.5f, 0f, 58f), 0f);
            Block("Wood wall", g, new Vector3(-40f, 0f, 66f), new Vector3(8f, 14f, 8f), Quaternion.identity); Block("Tile wall", g, new Vector3(-32f, 0f, 66f), new Vector3(8f, 14f, 8f), Quaternion.identity, Look("LabTile", new Color(0.62f, 0.84f, 0.93f), 0.95f, 0.1f));
            Block("High wood wall", g, new Vector3(-40f, 0f, 74f), new Vector3(8f, 28f, 8f), Quaternion.identity, dark: true); MarkClimbs(g);
        }

        /// <summary>D-0633: only what is marked is climbed; these are.</summary>
        private static int MarkClimbs(Transform g)
        {
            int n = 0; foreach (Transform t in g) if (t.name == "Wood wall" || t.name == "Tile wall" || t.name == "High wood wall") { if (!t.TryGetComponent(out ClimbFace face)) face = t.gameObject.AddComponent<ClimbFace>(); face.Set(t.name == "Tile wall" ? ClimbFace.Kind.Slick : ClimbFace.Kind.Holds); EditorUtility.SetDirty(face); n++; } return n;
        }

        /// <summary>The marks put on the walls that stand in the lab, everything else in it as it is.</summary>
        [MenuItem("Shift Jam/Device Lab/Mark The Climbing Walls (D-0633)")]
        public static void MarkLand()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; Scene lab = SceneManager.GetSceneByPath(ScenePath); if (lab.isLoaded && lab.isDirty) { Debug.LogWarning("Device Lab: it has unsaved changes; nothing was done."); return; } bool own = !lab.isLoaded; if (own) lab = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            int n = lab.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Climbing").Sum(MarkClimbs); if (n > 0) { EditorSceneManager.MarkSceneDirty(lab); EditorSceneManager.SaveScene(lab); } if (own && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(lab, true); Debug.Log($"Device Lab: {n} climbing walls marked.");
        }

        // ---------- the rails ----------

        private static GrindRail Rail(string name, Transform under, bool loops, params Vector3[] way)
        {
            var g = new GameObject(name); g.transform.SetParent(under, false); g.transform.position = way[0]; var r = g.AddComponent<GrindRail>(); g.GetComponent<MeshRenderer>().sharedMaterial = RailLook;
            for (int i = 0; i < way.Length; i++) { var k = new GameObject("Point " + (i + 1)).transform; k.SetParent(g.transform, false); k.position = way[i]; }
            r.Set(loops, false, 0.17f); Transform posts = new GameObject(name + " posts").transform; posts.SetParent(under, false);
            for (float at = 2f; at < r.Length - 1f; at += 9f) { Vector3 p = r.Point(at, out _); if (p.y < 0.4f) continue; GameObject post = Put(Room + "Wooden_Toys/Wooden_Cylinder_02.prefab", posts, new Vector3(p.x, 0f, p.z), Quaternion.identity, new Vector3(0.05f, (p.y - 0.1f) / 10f, 0.05f)); foreach (Collider c in post.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); }
            _log.Append(name).Append(' ').Append(r.Length.ToString("F0")).Append(" long; "); return r;
        }

        private static void Rails()
        {
            Transform g = Group("Rails"); Sign("Rail grinding", "Jump onto a rail. <b>Jump</b> hops off,\nto a side if you hold it. <b>Sprint</b> pushes.", g, new Vector3(9.5f, 0f, -70f), 0f);
            Ramp("Way up", g, new Vector3(1f, 0f, -76f), new Vector3(1f, 8f, -61f), 6f); Block("Tower", g, new Vector3(1f, 0f, -57.5f), new Vector3(18f, 8f, 7f), Quaternion.identity); Grips(g, -8f, 10f, -61f, -54f, 8f, "lrf");
            Rail("Long rail", g, false, new Vector3(-4f, 8.5f, -57f), new Vector3(-4f, 8.1f, -48f), new Vector3(-10f, 6f, -36f), new Vector3(-20f, 4.2f, -26f), new Vector3(-24f, 3.2f, -12f), new Vector3(-17f, 3f, 0f), new Vector3(-9f, 5.5f, 11f), new Vector3(-12f, 3.4f, 24f), new Vector3(-20f, 2.2f, 34f));
            Rail("Hop 1", g, false, new Vector3(6f, 8.5f, -57f), new Vector3(6f, 7.8f, -46f), new Vector3(6f, 7f, -28f)); Rail("Hop 2", g, false, new Vector3(10f, 7.2f, -40f), new Vector3(10f, 6.4f, -24f), new Vector3(10f, 5.6f, -8f)); Rail("Hop 3", g, false, new Vector3(6f, 5.6f, -18f), new Vector3(6f, 4.8f, 0f), new Vector3(6f, 3.8f, 16f));
            var ring = new List<Vector3>(); for (int i = 0; i < 12; i++) { float a = i * 30f * Mathf.Deg2Rad; ring.Add(new Vector3(12f + 14f * Mathf.Cos(a), 2.6f - 1.4f * Mathf.Cos(2f * a), 44f + 14f * Mathf.Sin(a))); } Rail("Round and round", g, true, ring.ToArray());
        }

        // ---------- the monkey bars ----------

        /// <summary>A row of bars on posts. <paramref name="every"/>: from bar to bar; 0: each point is one.</summary>
        private static void Row(string name, Transform under, float every, params Vector3[] way)
        {
            const float Wide = 2f, Thick = 0.07f; var g = new GameObject(name); g.transform.SetParent(under, false); g.transform.position = way[0]; g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>().sharedMaterial = RailLook; var row = g.AddComponent<MonkeyBars>();
            for (int i = 0; i < way.Length; i++) { var k = new GameObject((every > 0f ? "Point " : "Bar ") + (i + 1)).transform; k.SetParent(g.transform, false); k.position = way[i]; }
            row.Set(every, Wide, Thick, true); Transform posts = new GameObject(name + " posts").transform; posts.SetParent(under, false); Vector3 last = Vector3.one * 1e5f;
            for (int i = 0; i < row.Count; i++)
            {
                Vector3 p = row.At(i); if (i != 0 && i != row.Count - 1 && (Vector3.Distance(p, last) < 5.5f || Vector3.Distance(p, row.At(row.Count - 1)) < 3f)) continue; last = p;
                for (int side = -1; side <= 1; side += 2) { Vector3 at = p + row.Across(i) * (side * (Wide * 0.5f + 0.05f)); GameObject post = Put(Room + "Wooden_Toys/Wooden_Cylinder_02.prefab", posts, new Vector3(at.x, 0f, at.z), Quaternion.identity, new Vector3(0.04f, at.y / 10f, 0.04f)); foreach (Collider c in post.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); }
            }
            _log.Append(name).Append(' ').Append(row.Count).Append(" bars; ");
        }

        /// <summary>North along x 18: even gaps, then wider and wider ones; up and round a bend; and south again into a wall to run along.</summary>
        private static void Bars()
        {
            Transform g = Group("Monkey bars"); const float X = 18f, High = 5.5f, Stand = 3f; Vector3 P(float z, float y = High, float x = X) => new Vector3(x, y, z);
            Sign("Monkey bars", "Jump at a bar and hold <b>forward</b>.\n<b>Jump</b> at the front of a swing\nthrows you to the lit bar. <b>C</b> lets go.", g, new Vector3(24.5f, 0f, -76f), 0f);
            Ramp("Bars way up", g, new Vector3(X, 0f, -81f), new Vector3(X, Stand, -73f), 5f); Block("Stand 1", g, new Vector3(X, 0f, -70f), new Vector3(6f, Stand, 6f), Quaternion.identity); Grips(g, X - 3f, X + 3f, -73f, -67f, Stand, "lrf");
            Row("Even row", g, 1.5f, P(-65.8f), P(-56.8f), P(-47.8f)); Block("Stand 2", g, new Vector3(X, 0f, -43.6f), new Vector3(6f, Stand, 5f), Quaternion.identity); Grips(g, X - 3f, X + 3f, -46.1f, -41.1f, Stand, "lrbf");
            var wider = new List<Vector3>(); float z = -39.8f; wider.Add(P(z)); foreach (float gap in new[] { 1.4f, 1.6f, 2f, 2.4f, 3f, 3.6f, 4.2f, 4.8f, 5.2f }) wider.Add(P(z += gap)); Row("Wider and wider", g, 0f, wider.ToArray());
            Block("Stand 3", g, new Vector3(X, 0f, -7.2f), new Vector3(6f, Stand, 5f), Quaternion.identity); Grips(g, X - 3f, X + 3f, -9.7f, -4.7f, Stand, "lrbf");
            Row("Up and round", g, 1.5f, P(-3.4f), P(3f, 7f), P(9f, 8.6f), P(14f, 9f), P(18.6f, 9f, 20.2f), P(20.4f, 9f, 24.2f), P(18.6f, 9f, 28.2f), P(14f, 9f, 30.4f), P(6f, 9f, 30.4f), P(1f, 9f, 30.4f));
            GameObject wall = Block("Wall after the bars", g, new Vector3(32.2f, 0f, -19f), new Vector3(1.6f, 14f, 32f), Quaternion.identity, WallLook); wall.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); wall.AddComponent<RunWall>(); Block("Stand 4", g, new Vector3(30f, 0f, -42f), new Vector3(6f, Stand, 9f), Quaternion.identity); Grips(g, 27f, 33f, -46.5f, -37.5f, Stand, "lrbf");
        }

        // ---------- the jetpack ----------

        /// <summary>North along x -28.5, each only with the burst: a step 5.5 high, a gap of 15, then 4.5 up across a gap of 12. No climbing up the sides.</summary>
        private static void Pack()
        {
            Transform g = Group("Jetpack"); const float X = -28.5f, Wide = 6f; void Stand(string n, float z0, float z1, float high, string sides) { Block(n, g, new Vector3(X, 0f, (z0 + z1) * 0.5f), new Vector3(Wide, high, z1 - z0), Quaternion.identity).AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); Grips(g, X - Wide * 0.5f, X + Wide * 0.5f, z0, z1, high, sides); }
            Sign("Jetpack", "Take it off the stand. <b>Jump</b> again\nin the air: up. <b>Hold on</b>: it hovers.\nThe ground fills it.", g, new Vector3(-20f, 0f, -73f), 0f);
            Stand("Pack step", -70f, -60f, 5.5f, "f"); Stand("Pack gap", -45f, -37f, 5.5f, "bf"); Stand("Pack step and gap", -25f, -17f, 10f, "bf"); Stand("Pack hover gap", 16f, 25f, 8f, "bf");   // 33 across: by the motor's sums a sprint and the burst make 28.7 at the very best, with the hover 40
            var stand = new GameObject("Jetpack stand"); stand.transform.SetParent(g, false); stand.transform.position = new Vector3(-20f, 0f, -77.5f); var near = stand.AddComponent<BoxCollider>(); near.isTrigger = true; near.size = new Vector3(3.8f, 3f, 3.8f); near.center = new Vector3(0f, 1.3f, 0f);
            Block("Foot", stand.transform, stand.transform.position, new Vector3(2f, 0.9f, 1.7f), Quaternion.identity, dark: true); GameObject shown = Put(PackModel, stand.transform, stand.transform.position + new Vector3(0f, 0.9f - 0.53f * 1.7f, 0.15f), Quaternion.identity, Vector3.one * 1.7f); shown.name = "Shown"; stand.AddComponent<JetpackStand>().Fit(shown);
            // the same thing found in a chest, to try the moment out: opens every time, saves nothing
            TreasureItem held = Load<TreasureItem>(Res + "Treasure/jetpack.asset"); if (held == null) return; var chest = new GameObject("Treasure chest (jetpack)"); chest.transform.SetParent(g, false); chest.transform.SetPositionAndRotation(new Vector3(-13.5f, 0f, -77.5f), Quaternion.LookRotation(Vector3.back)); chest.AddComponent<TreasureChest>().Fit(held, tryOut: true);
        }

        // ---------- the trellis ----------

        /// <summary>North at x -12: in under a roof of lattice to its foot, up, round the bend and back overhead, round the holes, to a leap onto the stand.</summary>
        internal static readonly TrellisShape.Hole[] LatticeHoles = { new TrellisShape.Hole { at = new Vector2(4.2f, 1.5f), size = new Vector2(1.8f, 1.8f) }, new TrellisShape.Hole { at = new Vector2(14.4f, 0f), size = new Vector2(1.8f, 3f) }, new TrellisShape.Hole { at = new Vector2(19.8f, 2.4f), size = new Vector2(1.8f, 3.6f) }, new TrellisShape.Hole { at = new Vector2(24.6f, -2.4f), size = new Vector2(1.8f, 3.6f) } };

        /// <summary>The curve: a wall at <paramref name="foot"/>, facing back, a bend of <paramref name="round"/> and a roof that comes back so far.</summary>
        internal static Vector3[] LatticeWay(Vector3 foot, float wall, float round, float back)
        {
            var way = new List<Vector3> { foot, foot + Vector3.up * (wall * 0.5f), foot + Vector3.up * wall }; for (int i = 1; i <= 4; i++) { float a = i * 22.5f * Mathf.Deg2Rad; way.Add(foot + new Vector3(0f, wall + round * Mathf.Sin(a), -round * (1f - Mathf.Cos(a)))); }
            for (int i = 1; i <= 4; i++) way.Add(foot + new Vector3(0f, wall + round, -round - back * i / 4f)); return way.ToArray();
        }

        private static void Lattice()
        {
            Transform g = Group("Trellis"); const float X = -12f, Wide = 7.2f, Stand = 5.6f; var foot = new Vector3(X, 0.3f, 88f); Vector3[] way = LatticeWay(foot, 6.2f, 3f, 19f);
            Sign("Trellis", "Go in under it. <b>Jump at the lattice</b> and push on:\nup, round the bend and back overhead.\n<b>Space</b> leaps, <b>C</b> lets go.", g, new Vector3(X + 7.5f, 0f, 58f), 0f);
            var o = new GameObject("Trellis up and over"); o.transform.SetParent(g, false); o.transform.position = foot; o.AddComponent<MeshFilter>(); o.AddComponent<MeshRenderer>().sharedMaterial = RailLook; o.AddComponent<MeshCollider>(); o.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); var t = o.AddComponent<Trellis>();
            for (int i = 0; i < way.Length; i++) { var k = new GameObject("Point " + (i + 1)).transform; k.SetParent(o.transform, false); k.position = way[i]; } t.Set(Wide, 0.6f, 0.06f, LatticeHoles);
            for (int side = -1; side <= 1; side += 2) foreach (float z in new[] { 88.2f, 77f, 66.2f }) { GameObject post = Put(Room + "Wooden_Toys/Wooden_Cylinder_02.prefab", g, new Vector3(X + side * (Wide * 0.5f + 0.2f), 0f, z), Quaternion.identity, new Vector3(0.05f, (z > 88f ? 6.6f : 9.5f) / 10f, 0.05f)); post.name = "Post"; foreach (Collider c in post.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); }
            Block("Trellis stand", g, new Vector3(X, 0f, 57f), new Vector3(7f, Stand, 7f), Quaternion.identity); Grips(g, X - 3.5f, X + 3.5f, 53.5f, 60.5f, Stand, "lrbf"); _log.Append("trellis ").Append(t.Shape != null ? t.Shape.Length.ToString("F1") : "MISSING").Append(" long; ");
        }

        // ---------- the ground pound and the dive ----------

        /// <summary>North along x -80: blocks to break, a step for the high jump out of a pound (the third of three jumps goes 3.8; a backflip with a spin and a dive just gets there too, D-0633), a gap for a jump and a dive, and one
        /// for a long jump and a dive. The edges cannot be caught, or a jump too short would do; a ramp beside each stand leads back up to try again.</summary>
        internal const float PoundStep = 4.3f, DiveGap = 14f, LongDiveGap = 18.5f;
        private static void Drums()
        {
            Transform g = Group("Ground pound"); const float X = -80f, Wide = 8f, High = PoundStep, A = -60f, Long = 14f; float b = A + Long + DiveGap, c = b + Long + LongDiveGap;
            void Stand(string n, float z0, float z1) => Block(n, g, new Vector3(X, 0f, (z0 + z1) * 0.5f), new Vector3(Wide, High, z1 - z0), Quaternion.identity).AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not);
            Sign("Ground pound", "<b>C</b> in the air: slam down.\n<b>Jump</b> as you land: up on the step.\n<b>Jump</b> in the flip: dive over the gap.", g, new Vector3(-71.5f, 0f, -70f), 0f);
            Stand("Pound step", A, A + Long); Stand("After the dive", b, b + Long); Stand("After the long dive", c, c + 9f); Ramp("Way down", g, new Vector3(X, 0f, c + 20f), new Vector3(X, High, c + 9f), Wide);
            foreach (float z in new[] { A + 4f, b + 4f }) Ramp("Way back up", g, new Vector3(X - Wide * 0.5f - 11f, 0f, z), new Vector3(X - Wide * 0.5f, High, z), 5f);
            for (int i = 0; i < 3; i++) { GameObject box = Block("Block to break", g, new Vector3(-83.6f + i * 3.2f, 0f, -70f), Vector3.one * 1.7f, Quaternion.Euler(0f, 8f * (i - 1), 0f), dark: i == 1); box.AddComponent<Damageable>().Configure(60f, 0.1f); box.AddComponent<Breakable>(); }
        }

        // ---------- the rolling ball, the spin and the flips ----------

        /// <summary>To the right of the start, east along three lanes: a hill to roll down and a gap at its foot; a gap a sprint jump just misses and the spin makes; and two towers, one for
        /// the backflip off a stand too small to run on, one for the side flip.</summary>
        internal const float BallGap = 13.4f, SpinGap = 10.2f, BackStand = 1.5f, BackStep = 3.4f, SideStep = 3.3f;
        private static void Flips()
        {
            Transform g = Group("Rolling, spin and flips"); const float Hill = 6f, Low = 1.5f, Z = -88f, SpinZ = -76f, High = 2.4f, FlipZ = -65f;
            GameObject Stand(string n, float x0, float x1, float z, float wide, float high) { GameObject b = Block(n, g, new Vector3((x0 + x1) * 0.5f, 0f, z), new Vector3(x1 - x0, high, wide), Quaternion.identity); b.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); return b; }
            Sign("Rolling", "<b>Roll</b> at a run, and again near the end of each roll.\nDown the hill it gathers speed:\n<b>Jump</b> out of it over the gap.", g, new Vector3(27f, 0f, -80.6f), 90f);
            Ramp("Hill up", g, new Vector3(28f, 0f, Z), new Vector3(40f, Hill, Z), 6f); Stand("Hill top", 40f, 46f, Z, 6f, Hill); Ramp("Hill down", g, new Vector3(64f, Low, Z), new Vector3(46f, Hill, Z), 6f);
            Stand("Hill foot", 64f, 69f, Z, 6f, Low); Stand("After the roll", 69f + BallGap, 92f, Z, 6f, Low);
            Sign("Spin", "Sprint, jump, and <b>Roll in the air</b>:\na spin, once in each jump. It stops\nthe fall for a moment.", g, new Vector3(41f, 0f, -69.4f), 90f);
            Ramp("Spin way up", g, new Vector3(42f, 0f, SpinZ), new Vector3(50f, High, SpinZ), 5f); Stand("Before the spin", 50f, 60f, SpinZ, 5f, High); Stand("After the spin", 60f + SpinGap, 78f, SpinZ, 5f, High);
            Sign("Backflip", "Up on the small stand, back to the tower.\nHold <b>C</b>, then <b>Jump</b>.", g, new Vector3(52.5f, 0f, -58.6f), 90f); Stand("Backflip stand", 54f, 57.6f, FlipZ, 4f, BackStand); Stand("Backflip tower", 57.6f, 64f, FlipZ, 6f, BackStand + BackStep);
            Sign("Side flip", "Run away from the step, turn right round\nand <b>Jump</b> at once.", g, new Vector3(73.4f, 0f, -58.6f), 90f); Stand("Side flip step", 76f, 82f, FlipZ, 6f, SideStep);
        }

        // ---------- the horse's track ----------

        private static void Fence(Transform under, Vector3 from, Vector3 to)
        {
            Vector3 way = to - from; int n = Mathf.Max(1, Mathf.RoundToInt(way.magnitude / 4f)); float each = way.magnitude / n; for (int i = 0; i < n; i++) Lit(Put(Farm + "Prefabs/Props/Fence Kits/TFP_Fence_02A_Module_" + (i % 5 + 1) + ".prefab", under, from + way.normalized * (each * i), Quaternion.LookRotation(way), new Vector3(1f, 1f, each / 4f)));
        }

        private static void Track(GameObject horse)
        {
            Transform g = Group("Horse track"); Vector3 c = new Vector3(65f, 0f, 0f); Sign("The horse", "<b>E</b> gets on and off. <b>Sprint</b> gallops,\n<b>Jump</b> clears a fence.", g, new Vector3(38f, 0f, -62f), 0f);
            if (horse != null) { var h = (GameObject)PrefabUtility.InstantiatePrefab(horse, g); h.transform.SetPositionAndRotation(new Vector3(45f, 0.05f, -60f), Quaternion.identity); }
            const int Sides = 20; Vector3 Edge(int i) { float a = i * Mathf.PI * 2f / Sides; return c + new Vector3(11f * Mathf.Cos(a), 0f, 36f * Mathf.Sin(a)); } for (int i = 0; i < Sides; i++) Fence(g, Edge(i), Edge(i + 1));
            void Across(float x, float z) => Fence(g, new Vector3(x - 6f, 0f, z), new Vector3(x + 6f, 0f, z));
            Across(45f, -30f); Across(85f, -24f); Across(85f, 0f); Across(85f, 2.5f);
            for (int i = 0; i < 6; i++) Lit(Put(Farm + "Prefabs/Vegetation/Hay/TFP_Wrapped_Hay_Bale_01A.prefab", g, new Vector3(79.6f + i * 2.15f, 0f, 26f), Quaternion.identity, Vector3.one));
            Ramp("Hill up", g, new Vector3(45f, 0f, -14f), new Vector3(45f, 3.5f, -2f), 11f); Block("Hill", g, new Vector3(45f, 0f, 3f), new Vector3(11f, 3.5f, 10f), Quaternion.identity, dark: true); Grips(g, 39.5f, 50.5f, -2f, 8f, 3.5f, "lr"); Ramp("Hill down", g, new Vector3(45f, 0f, 20f), new Vector3(45f, 3.5f, 8f), 11f);
        }
    }
}
#endif
