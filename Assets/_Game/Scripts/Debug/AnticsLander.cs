#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0590: sets in what the toy does by itself and with its backpack. Shift Jam > Player > Antics: (1) the Mixamo clips he downloaded
    /// (_Imports/Mixamo/Moves, not in git) as humanoid; (2) clips made from them that stand where the body stands: Antic_Flip,
    /// Antic_WallJump, Antic_Teeter, Antic_Sleep, Hook_Swing (the swing from behind the hook to ahead of it, on a bar, its time told by
    /// where the toy is) and Hook_Hang (legs straight down); (3) on both bodies' controllers the states HookSwing, Flip, WallJump, Teeter,
    /// Sleep and the layers TakeRight and TakeLeft (an arm to the backpack), replaced if they are there; (4) Resources/Antics and
    /// Resources/PlayerVoice with their sounds and the puff, numbers already there kept. Opens and saves no scene.
    /// </summary>
    public static class AnticsLander
    {
        private const string Moves = "Assets/_Imports/Mixamo/Moves/", Made = "Assets/_Imports/ShiftJam/AnticClips/";
        private const string AnticsPath = "Assets/_Game/Resources/Antics.asset", VoicePath = "Assets/_Game/Resources/PlayerVoice.asset";
        private const string RightMask = "Assets/_Game/Animation/RightArmMask.mask", LeftMask = "Assets/_Game/Animation/LeftArmMask.mask";
        private const string Voices = "Assets/_Imports/ithappy/Playroom/Character_Voice_Pack/", Sounds = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private static readonly string[] Controllers = { "Assets/_Game/Animation/PlayerMale.controller", "Assets/_Game/Animation/PlayerFemale.controller" };
        private static StringBuilder _log;

        [MenuItem("Shift Jam/Player/Antics: backpack, flips, voice (D-0590)")]
        public static void FromMenu() => Debug.Log(Land());

        public static string Land()
        {
            _log = new StringBuilder("[Antics] ");
            AnimationClip take = Human("Unarmed Equip Over Shoulder", false), front = Human("Front Flip", false), wall = Human("Jump From Wall", false), teeter = Human("Teeter", true), sleep = Human("Sleeping Idle", true), swing = Human("Swinging", false), hang = Human("Hanging Idle", true);
            Folder(Made);
            foreach (string path in Controllers)
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if (c == null) throw new Exception("no " + path);
                string who = path.Contains("Female") ? "Female" : "Male"; AnimatorStateMachine sm = c.layers[0].stateMachine;
                AnimationClip stand = Clip(sm, "Fidget"), rope = Clip(sm, "RopeHang"); if (rope == null) throw new Exception(who + " has no RopeHang");
                float height = At(rope, "RootT.y", 0f);
                AnimationClip flip = Cut(front, Made + who + "_Flip.anim", 0.45f, 1.2f, false, height, (n, v) => v), kick = Cut(wall, Made + who + "_WallJump.anim", 0.36f, 0.78f, false, height, (n, v) => v);
                AnimationClip sways = Cut(teeter, Made + who + "_Teeter.anim", 0f, teeter.length, true, float.NaN, (n, v) => v), sleeps = Cut(sleep, Made + who + "_Sleep.anim", 0f, sleep.length, true, float.NaN, (n, v) => v);
                AnimationClip swings = Swing(swing, rope, Made + who + "_HookSwing.anim", new[] { 0.02f, 0.10f, 0.17f, 0.235f, 0.30f, 0.40f }), hangs = Swing(hang, rope, Made + who + "_HookHang.anim", new[] { 0f, 0f });
                Parameter(c, "TakeRight"); Parameter(c, "TakeLeft"); Parameter(c, "SwingAt"); Parameter(c, "SwingHard");
                State(sm, "Flip", flip); State(sm, "WallJump", kick); State(sm, "Teeter", sways); State(sm, "Sleep", sleeps);
                Hook(c, sm, hangs, swings);
                Layer(c, "TakeRight", Mask(RightMask, false), take, false); Layer(c, "TakeLeft", Mask(LeftMask, true), take, true);
                EditorUtility.SetDirty(c);
                _log.Append($"{who}: standing height {height:0.000}, layers {string.Join(" ", c.layers.Select(l => l.name))}. ");
            }
            Settings(take.length); Voice();
            AssetDatabase.SaveAssets();
            return _log.ToString();
        }

        // ---------- the clips ----------

        private static AnimationClip Human(string name, bool loop)
        {
            string path = Moves + name + ".fbx"; var im = AssetImporter.GetAtPath(path) as ModelImporter; if (im == null) throw new Exception("no " + path);
            ModelImporterClipAnimation[] have = im.clipAnimations.Length > 0 ? im.clipAnimations : im.defaultClipAnimations; ModelImporterClipAnimation k = have[0];
            if (im.animationType != ModelImporterAnimationType.Human || k.name != name || k.loopTime != loop || !k.lockRootRotation || !k.lockRootHeightY || !k.lockRootPositionXZ)
            {
                im.animationType = ModelImporterAnimationType.Human; im.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; im.materialImportMode = ModelImporterMaterialImportMode.None;
                k.name = name; k.loopTime = loop; k.lockRootRotation = k.lockRootHeightY = k.lockRootPositionXZ = true; k.keepOriginalOrientation = k.keepOriginalPositionY = k.keepOriginalPositionXZ = true; im.clipAnimations = new[] { k }; im.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        }

        private static AnimationClip New(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path); if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            clip.ClearCurves(); clip.name = System.IO.Path.GetFileNameWithoutExtension(path); clip.frameRate = 30f; return clip;
        }

        private static bool Goal(string name) => name.StartsWith("LeftFootT") || name.StartsWith("LeftFootQ") || name.StartsWith("RightFootT") || name.StartsWith("RightFootQ") || name.StartsWith("LeftHandT") || name.StartsWith("LeftHandQ") || name.StartsWith("RightHandT") || name.StartsWith("RightHandQ") || name.StartsWith("MotionT") || name.StartsWith("MotionQ");

        private static float At(AnimationClip clip, string curve, float t)
        {
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(clip)) if (b.propertyName == curve) return AnimationUtility.GetEditorCurve(clip, b).Evaluate(t);
            throw new Exception(clip.name + " has no " + curve);
        }

        /// <summary>A part of a clip, over the place the body stands on; with a <paramref name="height"/>, its middle stays at that height (the
        /// motor does the going up and down).</summary>
        private static AnimationClip Cut(AnimationClip from, string path, float start, float end, bool loop, float height, Func<string, float, float> change)
        {
            AnimationClip to = New(path); int frames = Mathf.Max(2, Mathf.RoundToInt((end - start) * 30f)); float x0 = 0f, z0 = 0f;
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(from))
            {
                AnimationCurve c = AnimationUtility.GetEditorCurve(from, b); if (b.propertyName != "RootT.x" && b.propertyName != "RootT.z") continue;
                float sum = 0f; for (int i = 0; i <= frames; i++) sum += c.Evaluate(Mathf.Lerp(start, end, i / (float)frames)); if (b.propertyName == "RootT.x") x0 = sum / (frames + 1); else z0 = sum / (frames + 1);
            }
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(from))
            {
                string n = b.propertyName; if (Goal(n)) continue;
                AnimationCurve c = AnimationUtility.GetEditorCurve(from, b); var keys = new Keyframe[frames + 1];
                for (int i = 0; i <= frames; i++)
                {
                    float v = c.Evaluate(Mathf.Lerp(start, end, i / (float)frames));
                    if (n == "RootT.x") v = float.IsNaN(height) ? v - x0 : 0f; else if (n == "RootT.z") v = float.IsNaN(height) ? v - z0 : 0f; else if (n == "RootT.y" && !float.IsNaN(height)) v = height;
                    keys[i] = new Keyframe(i / 30f, change(n, v));
                }
                var made = new AnimationCurve(keys); for (int i = 0; i <= frames; i++) made.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(to, b, made);
            }
            Settle(to, loop); return to;
        }

        /// <summary>The legs and the trunk of <paramref name="from"/> at the given shares of its length, evenly over one second; the root, head and
        /// arms of the hang on a rope (the hands are put on the gun by the Carry layer).</summary>
        private static AnimationClip Swing(AnimationClip from, AnimationClip rope, string path, float[] at)
        {
            AnimationClip to = New(path); Dictionary<string, AnimationCurve> legs = AnimationUtility.GetCurveBindings(from).ToDictionary(b => b.propertyName, b => AnimationUtility.GetEditorCurve(from, b));
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(rope))
            {
                string n = b.propertyName; if (Goal(n)) continue; float still = AnimationUtility.GetEditorCurve(rope, b).Evaluate(0f);
                bool theirs = (n.Contains(" Leg ") || n.Contains(" Foot ") || n.Contains(" Toes ") || n.StartsWith("Spine ") || n.StartsWith("Chest ") || n.StartsWith("UpperChest ")) && legs.ContainsKey(n);
                var keys = new Keyframe[at.Length]; for (int i = 0; i < at.Length; i++) keys[i] = new Keyframe(i / (at.Length - 1f), theirs ? legs[n].Evaluate(at[i] * from.length) : n == "RootT.z" ? 0.02f : still);
                var made = new AnimationCurve(keys); for (int i = 0; i < keys.Length; i++) made.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(to, b, made);
            }
            Settle(to, true); return to;
        }

        private static void Settle(AnimationClip clip, bool loop)
        {
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip); s.loopTime = loop; s.loopBlend = false;
            s.loopBlendOrientation = s.loopBlendPositionY = s.loopBlendPositionXZ = true; s.keepOriginalOrientation = s.keepOriginalPositionY = s.keepOriginalPositionXZ = true; s.heightFromFeet = false;
            AnimationUtility.SetAnimationClipSettings(clip, s); EditorUtility.SetDirty(clip);
        }

        // ---------- the controllers ----------

        private static AnimationClip Clip(AnimatorStateMachine sm, string state) => sm.states.Where(s => s.state.name == state).Select(s => s.state.motion as AnimationClip).FirstOrDefault();
        private static void Parameter(AnimatorController c, string name) { if (c.parameters.All(p => p.name != name)) c.AddParameter(name, AnimatorControllerParameterType.Float); }

        private static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion)
        {
            AnimatorState s = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == name); if (s == null) s = sm.AddState(name);
            s.motion = motion; s.writeDefaultValues = true; s.speed = 1f; s.speedParameter = "MoveSpeed"; s.speedParameterActive = true; s.iKOnFeet = false; EditorUtility.SetDirty(s); return s;
        }

        /// <summary>The swing: hanging still to swinging hard (SwingHard), at the time where the toy is (SwingAt).</summary>
        private static void Hook(AnimatorController c, AnimatorStateMachine sm, AnimationClip still, AnimationClip swings)
        {
            AnimatorState s = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == "HookSwing"); BlendTree tree = s != null ? s.motion as BlendTree : null;
            if (tree == null) { tree = new BlendTree { name = "HookSwing", hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(tree, c); }
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "SwingHard"; tree.useAutomaticThresholds = false; tree.children = new ChildMotion[0]; tree.AddChild(still, 0f); tree.AddChild(swings, 1f); EditorUtility.SetDirty(tree);
            s = State(sm, "HookSwing", tree); s.speedParameterActive = false; s.timeParameter = "SwingAt"; s.timeParameterActive = true; EditorUtility.SetDirty(s);
        }

        private static void Layer(AnimatorController c, string name, AvatarMask mask, AnimationClip clip, bool mirror)
        {
            if (c.layers.All(l => l.name != name)) c.AddLayer(name);
            AnimatorControllerLayer[] layers = c.layers; AnimatorControllerLayer layer = layers.First(l => l.name == name);
            layer.avatarMask = mask; layer.blendingMode = AnimatorLayerBlendingMode.Override; layer.defaultWeight = 0f; layer.iKPass = false; layer.syncedLayerIndex = -1;
            AnimatorState s = layer.stateMachine.states.Select(x => x.state).FirstOrDefault(); if (s == null) s = layer.stateMachine.AddState("Take");
            s.motion = clip; s.mirror = mirror; s.writeDefaultValues = true; s.timeParameter = name; s.timeParameterActive = true; layer.stateMachine.defaultState = s; EditorUtility.SetDirty(s);
            c.layers = layers;
        }

        private static AvatarMask Mask(string path, bool left)
        {
            var m = AssetDatabase.LoadAssetAtPath<AvatarMask>(path); if (m != null) return m;
            m = new AvatarMask(); for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++) m.SetHumanoidBodyPartActive(part, part == (left ? AvatarMaskBodyPart.LeftArm : AvatarMaskBodyPart.RightArm) || part == (left ? AvatarMaskBodyPart.LeftFingers : AvatarMaskBodyPart.RightFingers));
            AssetDatabase.CreateAsset(m, path); return m;
        }

        // ---------- numbers and sounds ----------

        private static T Asset<T>(string path) where T : ScriptableObject { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); } return a; }
        private static AudioClip Sound(string path) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (c == null) _log.Append("NO " + path + ". "); return c; }

        private static void Settings(float length)
        {
            var a = Asset<AnticsSettings>(AnticsPath); a.clipLength = length;
            if (a.open.Length == 0) a.open = new[] { Sound(Sounds + "Props/Backpack_Zipper_v2.wav") };
            if (a.grab.Length == 0) a.grab = new[] { Sound(Sounds + "Props/Backpack_Pickup_v2.wav") };
            if (a.stow.Length == 0) a.stow = new[] { Sound(Sounds + "Props/Backpack_Pickup_v1.wav") };
            if (a.puff == null || a.puff.name == "SmokeCircleBright") { var star = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polygon Arsenal/Prefabs/Combat/Explosions/Magic/Arrow/ArrowExplosionYellow.prefab"); a.puff = star != null ? star.GetComponent<ParticleSystem>() : null; a.puffSize = 0.75f; }
            if (a.zzz == null) { var cat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Dangers/Cat.prefab"); ParticleSystem zs = cat != null ? cat.GetComponentInChildren<ParticleSystem>(true) : null; if (zs != null) a.zzz = PrefabUtility.GetCorrespondingObjectFromOriginalSource(zs); }
            if (a.zzzSize < 1.5f) a.zzzSize = 2.2f;
            var juice = AssetDatabase.LoadAssetAtPath<MiniGameJuiceSettings>("Assets/_Game/Resources/MiniGameJuice.asset"); if (juice != null && juice.open.clip == null) { juice.open = new CourseSounds.Cue(Sound("Assets/_Tools/Feel/NiceVibrations/HapticSamples/ApplicationUX/Pop1.wav"), 0.3f); EditorUtility.SetDirty(juice); }
            EditorUtility.SetDirty(a); _log.Append($"puff {(a.puff != null ? a.puff.name : "-")}, Zs {(a.zzz != null ? a.zzz.name : "-")}. ");
        }

        private static void Voice()
        {
            var v = Asset<PlayerVoiceSettings>(VoicePath);
            Fill(v.jump, "Effort_Light_Male_v1 Effort_Light_Male_v2", "Effort_Light_Female_v1 Effort_Light_Female_v2");
            Fill(v.flip, "Excited_Male Happy_Male_v1 Celebration_Male_v3", "Excited_Female Happy_Female Celebration_Female_v2");
            Fill(v.swing, "Celebration_Male_v1 Celebration_Male_v2 Excited_Male", "Celebration_Female_v2 Excited_Female");
            Fill(v.climb, "Effort_Climb_Male Effort_Pull_Male_v1 Effort_Pull_Male_v2", "Effort_Climb_Female Effort_Pull_Female_v1 Effort_Pull_Female_v2");
            Fill(v.fall, "Terrified_Male_v1 Terrified_Male_v2 Scared_Male_v2", "Terrified_Female_v2 Scared_Female_v2 Scared_Female_v1");
            Fill(v.land, "Pain_Fall_Male Effort_Heavy_Male_v2 Pain_Impact_Male_v2", "Pain_Fall_Female Effort_Heavy_Female Pain_Impact_Female_v2");
            Fill(v.hurt, "Pain_Male_v1 Pain_Impact_Male_v1 Pain_Male_v2", "Pain_Impact_Female_v1 Pain_Female_v1 Pain_Impact_Female_v2");
            Fill(v.down, "Pain_Male_v3", "Pain_Female_v2");
            Fill(v.spotted, "Startled_Male_v1 Scared_Male_v1 Surprise_Male_v1", "Startled_Female_v1 Startled_Female_v3 Scared_Female_v1");
            Fill(v.got, "Happy_Male_v2 Happy_Male_v1 Surprise_Male_v2", "Happy_Female Chuckle_Female");
            Fill(v.cheer, "Celebration_Male_v1 Celebration_Male_v2 Celebration_Male_v3 Excited_Male", "Celebration_Female_v1 Celebration_Female_v2 Excited_Female");
            Fill(v.pleased, "Happy_Male_v1 Happy_Male_v2 Chuckle_Male_v1", "Happy_Female Chuckle_Female");
            Fill(v.sulk, "Tired_Sigh_Male_v5 Tired_Sigh_Male_v6 Tired_Sigh_Male_v3", "Tired_Sigh_Female");
            Fill(v.edge, "Surprise_Male_v1 Surprise_Male_v2 Startled_Male_v1", "Startled_Female_v3 Startled_Female_v2 Scared_Female_v1");
            Fill(v.sleep, "Relaxed_Sigh_Male_v1 Relaxed_Sigh_Male_v2", "Relaxed_Sigh_Female Tired_Sigh_Female");
            Fill(v.wake, "Startled_Male_v2 Surprise_Male", "Startled_Female_v2 Surprise_Female");
            EditorUtility.SetDirty(v);
        }

        private static void Fill(PlayerVoiceSettings.Cue cue, string male, string female)
        {
            if (cue.male.Length == 0) cue.male = male.Split(' ').Select(n => Sound(Voices + "Male/Vocal_Sounds/" + n + ".wav")).Where(c => c != null).ToArray();
            if (cue.female.Length == 0) cue.female = female.Split(' ').Select(n => Sound(Voices + "Female/Vocal_Sounds/" + n + ".wav")).Where(c => c != null).ToArray();
        }

        private static void Folder(string path) { string at = ""; foreach (string part in path.TrimEnd('/').Split('/')) { string next = at == "" ? part : at + "/" + part; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(at, part); at = next; } }
    }
}
#endif
