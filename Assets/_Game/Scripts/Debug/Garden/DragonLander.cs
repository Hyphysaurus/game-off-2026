#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0588: our own dragons, made in Blender by rule (D-0588 says how): reads their models in with their moves, gives each its material, makes the one
    /// controller they share, fills Resources/DragonSettings where it is empty, and puts the Meadow dragon where the stand-in stood (switched off, kept).
    /// </summary>
    public static class DragonLander
    {
        private const string Art = "Assets/_Game/Art/Dragons/", Sounds = "Assets/_Game/Audio/Own/", RootName = "The Dragon (D-0588)", StandIn = "Dragon Saddle", Pack = "Assets/Polygon Arsenal/";
        private static readonly string[] Loops = { "Idle", "Walk", "Run", "Fly", "Hover", "Glide", "Dive" }, Once = { "TakeOff", "Land", "Breathe" };
        private const float Belly = 3.0f;   // the height it leans about
        private static MiniGameLanding _l;

        [MenuItem("Shift Jam/House/Garden/Put The Dragon In Again (D-0588)")] public static void LandMenu() => Debug.Log(Land());

        public static string Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Dragon] not while playing.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MiniGameLanding.ScenePath) { if (!Application.isBatchMode) return "[Dragon] Greybox is not the open scene: nothing done."; scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); }
            else if (scene.isDirty && !Application.isBatchMode) return "[Dragon] Greybox has unsaved changes: nothing done (save or revert them first).";
            _l = new MiniGameLanding("Dragon"); DragonSettings s = Numbers();
            AnimatorController moves = null; foreach (Kind k in Kinds) { ReadIn(Art + k.File + ".fbx"); Skin(k.File); } moves = Moves(Art + "Dragon_Meadow.fbx"); var own = new Dictionary<string, RuntimeAnimatorController> { ["Dragon_Meadow"] = moves };
            foreach (Kind k in Kinds) if (k.File != "Dragon_Meadow") own[k.File] = Overrides(k.File, moves);
            GameObject was = scene.GetRootGameObjects().FirstOrDefault(g => g.name == StandIn); if (was != null) was.SetActive(false);
            foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToList()) Object.DestroyImmediate(old);
            var root = new GameObject(RootName); SceneManager.MoveGameObjectToScene(root, scene); Physics.SyncTransforms(); var floors = Kinds.Select(k => Floor(k.At)).ToArray();
            for (int i = 0; i < Kinds.Length; i++) { GameObject dragon = Make(Kinds[i], root.transform, own[Kinds[i].File], s); dragon.transform.SetPositionAndRotation(floors[i], Quaternion.Euler(0f, Kinds[i].Yaw, 0f)); }
            Physics.SyncTransforms(); if (_l.Ok) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return "[Dragon]" + (_l.Ok ? " LANDED and saved.\n" : " FAILED, the scene was not saved.\n") + _l.Log;
        }

        /// <summary>One of them: where its element is at home in the garden, how big it is, and how it handles. The words are placeholders (his to change).</summary>
        private sealed class Kind { public string Name, Says; public Vector3 At; public float Yaw, Size = 0.7f, Wide = 1.4f, High = 5.0f, Pace = 1f, Lift = 1f, Nimble = 1f, Walks = 7.2f, Runs = 20f; public float[] TreadsWalk = { 0f, 0.5f }, TreadsRun = { 0.04f, 0.5f }; public string File => "Dragon_" + Name; }
        private static readonly Kind[] Kinds =
        {
            new Kind { Name = "Meadow", At = new Vector3(443f, -160.3f, 145f), Yaw = 20f, Says = "Grass. Steady and good-natured, the one to learn on." },
            new Kind { Name = "Ember", At = new Vector3(669f, -160.6f, -546f), Yaw = 0f, Pace = 1.15f, Nimble = 0.95f, Says = "Fire. Sleeps under the grill, and is always in a hurry." },
            new Kind { Name = "Frost", At = new Vector3(622f, -160f, -290f), Yaw = 270f, Size = 0.66f, Pace = 0.85f, Nimble = 1.3f, Says = "Ice. Round and slow, turns on the spot." },
            new Kind { Name = "Tide", At = new Vector3(668f, -161.4f, 412.5f), Yaw = 215f, Size = 0.72f, High = 4.4f, Walks = 6.6f, TreadsRun = new float[0], Pace = 1.05f, Nimble = 1.1f, Says = "Water. A river with a face." },
            new Kind { Name = "Storm", At = new Vector3(1081.3f, -18.7f, 381.3f), Yaw = 15f, Size = 0.72f, High = 5.6f, TreadsRun = new[] { 0f, 0.5f }, Pace = 1.28f, Lift = 1.1f, Nimble = 0.85f, Says = "Lightning. The fastest of them, and it does not like corners." },
            new Kind { Name = "Boulder", At = new Vector3(180f, -160.9f, -488.8f), Yaw = 30f, Size = 0.82f, Wide = 1.7f, High = 5.6f, Pace = 0.82f, Lift = 0.8f, Nimble = 0.8f, Says = "Earth. Heavy as a wall, and as patient." },
            new Kind { Name = "Gale", At = new Vector3(430f, -160.1f, -700f), Yaw = 340f, Size = 0.75f, High = 4.4f, TreadsWalk = new float[0], TreadsRun = new float[0], Pace = 1.05f, Lift = 1.25f, Nimble = 1.15f, Says = "Wind. Lives where the washing flaps." },
            new Kind { Name = "Star", At = new Vector3(717.5f, -142.4f, 427.5f), Yaw = 180f, Size = 0.72f, High = 4.4f, TreadsWalk = new float[0], TreadsRun = new float[0], Pace = 1.1f, Nimble = 1.1f, Says = "The shift. Nobody knows which box it came out of." },
        };

        /// <summary>What it stands on there.</summary>
        private static Vector3 Floor(Vector3 at)
        {
            RaycastHit[] all = Physics.RaycastAll(at + Vector3.up * 6f, Vector3.down, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray(); _l.Say("under it: " + string.Join(", ", all.Select(h => h.collider.name + " " + h.point.y.ToString("F2"))));
            return all.Length > 0 ? all[0].point : at;
        }

        /// <summary>A dragon that can be ridden: the solid, the ride, the model under what leans.</summary>
        private static GameObject Make(Kind of, Transform under, RuntimeAnimatorController moves, DragonSettings s)
        {
            string kind = of.File; float k = of.Size; var g = new GameObject(of.Name); g.transform.SetParent(under, false);
            var cc = g.AddComponent<CharacterController>(); cc.radius = of.Wide * k; cc.height = of.High * k; cc.center = new Vector3(0f, cc.height * 0.5f + 0.06f, 0f); cc.stepOffset = 0.9f; cc.slopeLimit = 52f; cc.skinWidth = 0.06f; cc.minMoveDistance = 0f;
            var reach = g.AddComponent<BoxCollider>(); reach.isTrigger = true; reach.center = new Vector3(0f, 1.6f, -0.4f * k); reach.size = new Vector3(5.4f * k, 3.2f, 9.5f * k);
            var leans = new GameObject("Leans").transform; leans.SetParent(g.transform, false); leans.localPosition = Vector3.up * (Belly * k); leans.localScale = Vector3.one * k;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + kind + ".fbx"); var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, leans); model.name = kind; model.transform.localPosition = Vector3.down * Belly;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(); if (skin == null) { _l.Fail(kind + " has no skin"); return g; } var main = AssetDatabase.LoadAssetAtPath<Material>(Art + kind + ".mat"); var veil = AssetDatabase.LoadAssetAtPath<Material>(Art + kind + "_Veil.mat");
            skin.sharedMaterials = skin.sharedMesh.subMeshCount > 1 && veil != null ? new[] { main, veil } : new[] { main }; skin.quality = SkinQuality.Bone4;
            if (!model.TryGetComponent(out Animator a)) a = model.AddComponent<Animator>(); a.runtimeAnimatorController = moves; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Transform[] all = model.GetComponentsInChildren<Transform>(); Transform B(string n) { Transform t = all.FirstOrDefault(q => q.name == n); if (t == null) _l.Fail(kind + " has no bone " + n); return t; } Transform[] Some(params string[] n) => n.Select(q => all.FirstOrDefault(t => t.name == q)).Where(t => t != null).ToArray();
            _l.Set(g.AddComponent<DragonRide>(), ("settings", s), ("body", a), ("leans", leans), ("seat", B("Seat")), ("grip", B("Grip")), ("title", of.Name), ("says", of.Says), ("size", k), ("walks", of.Walks), ("runs", of.Runs), ("treadsWalk", of.TreadsWalk), ("treadsRun", of.TreadsRun), ("pace", of.Pace), ("lift", of.Lift), ("nimble", of.Nimble), ("neck", Some("Neck1", "Neck2", "Neck3", "Head")), ("tail", Some("Tail1", "Tail2", "Tail3", "Tail4", "Tail5")), ("tips", Some("Finger1b.L", "Finger1b.R", "Finger1b_L", "Finger1b_R", "Veil1d.L", "Veil1d.R", "Veil1d_L", "Veil1d_R")));
            Bounds b = skin.bounds; _l.Say($"{kind}: {b.size.x:F1} wide, {b.size.y:F1} high, {b.size.z:F1} long, middle {g.transform.InverseTransformPoint(b.center)}, seat {g.transform.InverseTransformPoint(B("Seat").position)}, head {g.transform.InverseTransformPoint(B("Head").position)}, {skin.sharedMesh.vertexCount} corners");
            return g;
        }

        private static void ReadIn(string path)
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(path); if (m == null) { _l.Fail("no model at " + path); return; }
            ModelImporterClipAnimation[] made = m.defaultClipAnimations, had = m.clipAnimations;   // a model made anew has moves of other lengths: they are cut anew
            bool same = had.Length == made.Length && made.All(f => had.Any(c => c.takeName == f.takeName && Mathf.Abs(c.firstFrame - f.firstFrame) < 0.5f && Mathf.Abs(c.lastFrame - f.lastFrame) < 0.5f));
            if (same && m.animationType == ModelImporterAnimationType.Generic && m.materialImportMode == ModelImporterMaterialImportMode.None && m.animationCompression == ModelImporterAnimationCompression.KeyframeReduction) return;
            m.animationType = ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; m.materialImportMode = ModelImporterMaterialImportMode.None; m.importCameras = m.importLights = m.importBlendShapes = false; m.isReadable = false; m.optimizeGameObjects = false;
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; m.animationRotationError = 0.15f; m.animationPositionError = 0.15f; m.animationScaleError = 0.5f; m.SaveAndReimport();   // close to what was made: a foot that is down stays down
            ModelImporterClipAnimation[] clips = m.defaultClipAnimations; foreach (ModelImporterClipAnimation c in clips) { c.name = c.takeName.Split('|').Last(); c.loopTime = Loops.Contains(c.name); }
            m.clipAnimations = clips; m.SaveAndReimport(); _l.Say(Path.GetFileName(path) + " read in: " + string.Join(", ", clips.Select(c => c.name)));
        }

        private static void Skin(string kind)
        {
            string path = Art + kind + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            Picture(Art + kind + "_Colour.png", 1024); Picture(Art + kind + "_Glow.png", 512); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + kind + "_Colour.png")); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.42f); m.SetFloat("_Metallic", 0f); m.SetFloat("_Cull", 2f); m.doubleSidedGI = false;   // the thin skins of wings and fins have two sides of their own
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");   // or the sky shines in the folds behind a thigh
            var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + kind + "_Glow.png"); if (glow != null) { m.SetTexture("_EmissionMap", glow); m.SetColor("_EmissionColor", Color.white * 1.6f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
            m.enableInstancing = true; EditorUtility.SetDirty(m); if (kind != "Dragon_Star") return;
            string thin = Art + kind + "_Veil.mat"; var v = AssetDatabase.LoadAssetAtPath<Material>(thin); if (v == null) { v = new Material(m); AssetDatabase.CreateAsset(v, thin); }   // the veils are seen through
            v.CopyPropertiesFromMaterial(m); v.SetFloat("_Surface", 1f); v.SetFloat("_Blend", 0f); v.SetFloat("_SrcBlend", 5f); v.SetFloat("_DstBlend", 10f); v.SetFloat("_SrcBlendAlpha", 1f); v.SetFloat("_DstBlendAlpha", 10f); v.SetFloat("_ZWrite", 0f); v.SetFloat("_BlendModePreserveSpecular", 0f); v.DisableKeyword("_ALPHAPREMULTIPLY_ON"); v.SetOverrideTag("RenderType", "Transparent"); v.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); v.renderQueue = 3000; v.SetShaderPassEnabled("ShadowCaster", false); v.SetShaderPassEnabled("DepthOnly", false); var half = new Color(1f, 1f, 1f, 0.5f); v.SetColor("_BaseColor", half); v.SetColor("_Color", half);   // set the way URP would tidy it up by itself, so that it stays as it is
             v.SetColor("_EmissionColor", Color.white * 0.35f); EditorUtility.SetDirty(v);
        }

        /// <summary>The same states with this kind's own moves in them.</summary>
        private static RuntimeAnimatorController Overrides(string kind, AnimatorController moves)
        {
            string path = Art + kind + ".overrideController"; var o = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path); if (o == null) { o = new AnimatorOverrideController(moves); AssetDatabase.CreateAsset(o, path); } o.runtimeAnimatorController = moves;
            Dictionary<string, AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath(Art + kind + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name); var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(); o.GetOverrides(pairs);
            for (int i = 0; i < pairs.Count; i++) pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, clips.TryGetValue(pairs[i].Key.name, out AnimationClip c) ? c : null); o.ApplyOverrides(pairs); if (pairs.Any(p => p.Value == null)) _l.Fail(kind + " lacks a move"); EditorUtility.SetDirty(o); return o;
        }

        private static void Picture(string path, int size) { var t = AssetImporter.GetAtPath(path) as TextureImporter; if (t == null || t.maxTextureSize == size && t.streamingMipmaps) return; t.maxTextureSize = size; t.streamingMipmaps = true; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport(); }

        /// <summary>One controller for every kind: a state for each move, all at the speed the ride asks for; the ride itself says which is on. The breath lies over it, on neck and head only.</summary>
        private static AnimatorController Moves(string model)
        {
            string path = Art + "Dragon.controller"; var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(path);
            Dictionary<string, AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().Where(k => !k.name.StartsWith("__")).ToDictionary(k => k.name);
            if (!c.parameters.Any(p => p.name == "Pace")) c.AddParameter(new AnimatorControllerParameter { name = "Pace", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            AnimatorStateMachine all = c.layers[0].stateMachine;
            foreach (string n in Loops.Concat(Once.Take(2)))
            {
                if (!clips.TryGetValue(n, out AnimationClip k)) { _l.Fail("no move " + n); continue; }
                AnimatorState st = all.states.Select(q => q.state).FirstOrDefault(q => q.name == n); if (st == null) st = all.AddState(n); st.motion = k; st.speedParameter = "Pace"; st.speedParameterActive = true; st.writeDefaultValues = true; if (n == "Idle") all.defaultState = st;
            }
            if (c.layers.Length < 2 && clips.TryGetValue("Breathe", out AnimationClip breath))
            {
                var mask = new AvatarMask { name = "Neck and head" }; mask.AddTransformPath(AssetDatabase.LoadAssetAtPath<GameObject>(model).transform, true); for (int i = 0; i < mask.transformCount; i++) { string p = mask.GetTransformPath(i); mask.SetTransformActive(i, p.Contains("Neck") || p.Contains("Head")); }
                AssetDatabase.AddObjectToAsset(mask, c); var sm = new AnimatorStateMachine { name = "Breath", hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(sm, c);
                AnimatorState none = sm.AddState("None"), blows = sm.AddState("Breathe"); blows.motion = breath; sm.defaultState = none; c.AddLayer(new AnimatorControllerLayer { name = "Breath", stateMachine = sm, avatarMask = mask, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override });
            }
            EditorUtility.SetDirty(c); return c;
        }

        private static DragonSettings Numbers()
        {
            var s = _l.Settings<DragonSettings>(DragonSettings.ResourceName); GlideSettings g = GlideSettings.Load(); AudioClip[] A(string start) => AssetDatabase.FindAssets(start + " t:AudioClip", new[] { "Assets/_Game/Audio/Own" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
            if (s.wings.Length == 0) s.wings = A("Dragon_Wing"); if (s.calls.Length == 0) s.calls = A("Dragon_Call"); if (s.lands.Length == 0) s.lands = A("Dragon_Land"); if (s.steps.Length == 0) s.steps = A("Dragon_Step"); if (g != null) { if (s.wind == null) s.wind = g.windLoop; if (s.trail == null) s.trail = g.trailMaterial; if (s.dust == null && g.landPuff != null) s.dust = g.landPuff.GetComponent<ParticleSystem>(); }
            _l.Say($"sounds {s.wings.Length} {s.calls.Length} {s.lands.Length} {s.steps.Length}, wind {s.wind != null}, trail {s.trail != null}, dust {s.dust != null}"); EditorUtility.SetDirty(s); return s;
        }
    }
}
#endif
