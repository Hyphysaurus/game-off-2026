#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0418: the ledge grip's own animations. His "we need shimmy left and shimmy right as well as lift up or climb up
    /// animations". Shift Jam > Traversal > Land Ledge Animations: (1) copies three Mixamo clips from the Asset Library
    /// (Synty/Animations/Mixamo_Locomotion: Braced Hang To Crouch, Left Shimmy, Right Shimmy) into git-ignored _Imports,
    /// set up as humanoid; (2) makes four clips from them: Ledge_Hang (the climb's first frame, held), Ledge_Shimmy_Left,
    /// Ledge_Shimmy_Right and Ledge_Climb, none of which moves the body (LedgeGrip moves it); (3) adds the states
    /// LedgeHang, ShimmyLeft, ShimmyRight and LedgeClimb to both bodies' controllers (replaced if there); (4) poses the
    /// Male body in the hang and measures where its palms are, and each clip's pace, into Resources/Ledge. Opens and
    /// saves no scene. Build Player Port adds the same states (AddStates) whenever these clips exist.
    /// Batch: -executeMethod ShiftJam.LedgeAnimLander.RunBatch
    /// </summary>
    public static class LedgeAnimLander
    {
        private const string Tag = "[LedgeAnims]";
        private const string SourceFromDev = "Asset Library/3D/Synty/Animations/Mixamo_Locomotion";
        private const string ImportFolder = "Assets/_Imports/Mixamo/Ledge";
        private const string ClipFolder = "Assets/_Imports/ShiftJam/LedgeClips";
        private const string ClimbSource = "Braced Hang To Crouch", LeftSource = "Left Shimmy", RightSource = "Right Shimmy";
        public const string HangClip = "Ledge_Hang", LeftClip = "Ledge_Shimmy_Left", RightClip = "Ledge_Shimmy_Right", ClimbClip = "Ledge_Climb";
        public const string HangState = "LedgeHang", LeftState = "ShimmyLeft", RightState = "ShimmyRight", ClimbState = "LedgeClimb";
        private static readonly string[] Controllers = { "Assets/_Game/Animation/PlayerMale.controller", "Assets/_Game/Animation/PlayerFemale.controller" };
        private const string MalePrefab = "Assets/_Imports/ithappy/Playroom/Prefabs/Characters/Character_02.prefab";
        private const string LedgePath = "Assets/_Game/Resources/Ledge.asset";
        private const float OldToyClimb = 0.45f, OldLifeClimb = 0.8f;   // the first defaults: replaced, his own values kept
        private const float NewToyClimb = 0.9f, NewLifeClimb = 1.3f;

        [MenuItem("Shift Jam/Traversal/Land Ledge Animations (D-0418)")]
        public static void LandMenu()
        {
            string said = Land();
            if (said.Contains("LANDED")) Debug.Log(said); else Debug.LogError(said);
        }

        public static void RunBatch()
        {
            string said = Land();
            Debug.Log(said);
            EditorApplication.Exit(said.Contains("LANDED") ? 0 : 1);
        }

        public static string Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            var log = new StringBuilder();
            try
            {
                // (1) The sources, copied in once and set up as humanoid.
                EnsureFolder(ImportFolder);
                string dev = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
                foreach (string name in new[] { ClimbSource, LeftSource, RightSource })
                {
                    string inProject = $"{ImportFolder}/{name}.fbx";
                    if (!File.Exists(inProject))
                    {
                        string from = Path.Combine(dev, SourceFromDev, name + ".fbx");
                        if (!File.Exists(from)) return log + $"{Tag} FAILED: {from} is not there and {inProject} was never copied.";
                        File.Copy(from, inProject);
                        AssetDatabase.ImportAsset(inProject, ImportAssetOptions.ForceUpdate);
                        log.AppendLine($"{Tag} copied {name}.fbx in.");
                    }
                    var importer = AssetImporter.GetAtPath(inProject) as ModelImporter;
                    if (importer == null) return log + $"{Tag} FAILED: {inProject} has no model importer.";
                    if (importer.animationType != ModelImporterAnimationType.Human || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel
                        || !importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None)
                    {
                        importer.animationType = ModelImporterAnimationType.Human;
                        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                        importer.importAnimation = true;
                        importer.materialImportMode = ModelImporterMaterialImportMode.None;
                        importer.importCameras = false; importer.importLights = false;
                        importer.SaveAndReimport();
                    }
                    Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(inProject).OfType<Avatar>().FirstOrDefault();
                    if (avatar == null || !avatar.isHuman || !avatar.isValid) return log + $"{Tag} FAILED: {inProject} did not make a valid humanoid avatar (its bones did not map).";
                }

                // (2) The game's clips.
                EnsureFolder(ClipFolder);
                AnimationClip climb = CopyClip(ClimbSource, ClimbClip);
                AnimationClip left = CopyClip(LeftSource, LeftClip);
                AnimationClip right = CopyClip(RightSource, RightClip);
                if (climb == null || left == null || right == null) return log + $"{Tag} FAILED: a source clip has no humanoid curves (RootT).";
                // Nothing of a ledge clip moves or turns the body; its height and offset stay where the clip starts them.
                Settle(climb, loop: false, bakeY: false);   // the rise over the top goes to root motion, which is not applied: the grip lifts the body
                Settle(left, loop: true, bakeY: true);
                Settle(right, loop: true, bakeY: true);

                float leftDx = Delta(left, "RootT.x"), rightDx = Delta(right, "RootT.x");
                if (leftDx > 0f && rightDx < 0f)
                {
                    // Named the other way round (seen from the wall, not from the body): swap the files' names.
                    (left, right) = (right, left);
                    (leftDx, rightDx) = (rightDx, leftDx);
                    log.AppendLine($"{Tag} the pack's Left and Right Shimmy move the body the other way: swapped.");
                }
                if (!(leftDx < 0f && rightDx > 0f)) return log + $"{Tag} FAILED: the shimmies do not move the body left and right (Left {leftDx:F3}, Right {rightDx:F3} along its right).";
                Rename(left, LeftClip); Rename(right, RightClip);

                AnimationClip hang = HoldFirstFrame(climb, $"{ClipFolder}/{HangClip}.anim");
                AssetDatabase.SaveAssets();
                log.AppendLine($"{Tag} clips: {HangClip} (still), {left.name} {left.length:F2} s, {right.name} {right.length:F2} s, {ClimbClip} {climb.length:F2} s.");

                // (3) The states, on both bodies.
                foreach (string path in Controllers)
                {
                    var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    if (controller == null) return log + $"{Tag} FAILED: {path} is not there.";
                    int added = AddStates(controller.layers[0].stateMachine);
                    if (added != 4) return log + $"{Tag} FAILED: {path} got {added} of the 4 ledge states.";
                    EditorUtility.SetDirty(controller);
                    log.AppendLine($"{Tag} {path}: {HangState}, {LeftState}, {RightState}, {ClimbState} in.");
                }
                AssetDatabase.SaveAssets();

                // (4) Measured on the Male body (both share one skeleton and one fit), into Resources/Ledge.
                PlayerBodySettings body = AssetDatabase.LoadAssetAtPath<PlayerBodySettings>("Assets/_Game/Resources/PlayerBody.asset");
                PlayerBodySettings.Body male = body != null ? body.bodies.FirstOrDefault(b => b.name == "Male") : null;
                if (male == null || male.fit <= 0f) return log + $"{Tag} FAILED: Resources/PlayerBody has no measured Male body.";
                var controllerMale = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controllers[0]);
                if (!MeasureHang(controllerMale, male, out float high, out float forward, out float apart, out float human, out string why)) return log + $"{Tag} FAILED: {why}";
                float units = human * male.fit;   // a clip's RootT in the player's own units at toy size
                float shimmyPace = (Mathf.Abs(leftDx) / left.length + Mathf.Abs(rightDx) / right.length) * 0.5f * units;
                float rise = Delta(climb, "RootT.y") * units;

                var ledge = AssetDatabase.LoadAssetAtPath<LedgeSettings>(LedgePath);
                if (ledge == null) { ledge = ScriptableObject.CreateInstance<LedgeSettings>(); AssetDatabase.CreateAsset(ledge, LedgePath); }
                Undo.RecordObject(ledge, "Ledge animations");
                float oldHigh = ledge.handsHigh;
                ledge.handsHigh = high;
                ledge.handsForward = forward;
                ledge.shimmyClipSpeed = shimmyPace;
                ledge.climbClipSeconds = climb.length;
                string climbs = "";
                if (Mathf.Approximately(ledge.toy.climbSeconds, OldToyClimb)) { ledge.toy.climbSeconds = NewToyClimb; climbs += $" toy climb {OldToyClimb} -> {NewToyClimb} s;"; }
                if (Mathf.Approximately(ledge.lifeSize.climbSeconds, OldLifeClimb)) { ledge.lifeSize.climbSeconds = NewLifeClimb; climbs += $" life-size climb {OldLifeClimb} -> {NewLifeClimb} s;"; }
                EditorUtility.SetDirty(ledge);
                AssetDatabase.SaveAssets();
                log.AppendLine($"{Tag} measured in the hang: palms {high:F2} over the feet (was {oldHigh:F2}), {forward:F2} in front, {apart:F2} apart (the grip holds them {ledge.handsApart:F2} apart); the shimmy clips cover {shimmyPace:F2} a second (toy shimmy {ledge.toy.shimmySpeed:F2}: played at {ledge.toy.shimmySpeed / Mathf.Max(0.01f, shimmyPace):F2}x), the climb clip rises {rise:F2} in {climb.length:F2} s (played at {climb.length / ledge.toy.climbSeconds:F2}x toy, {climb.length / ledge.lifeSize.climbSeconds:F2}x life size).{climbs}");
                log.AppendLine($"{Tag} LANDED: four ledge states on both bodies, Resources/Ledge updated. No scene opened or saved.");
                return log.ToString();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return log + $"{Tag} FAILED: {e.Message}";
            }
        }

        /// <summary>Adds (or replaces) the four ledge states on a base layer, when the clips exist. Returns how many it
        /// added: 4, or 0 when the clips have not been made (Build Player Port calls this too).</summary>
        public static int AddStates(AnimatorStateMachine sm)
        {
            var hang = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{HangClip}.anim");
            var left = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{LeftClip}.anim");
            var right = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{RightClip}.anim");
            var climb = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{ClimbClip}.anim");
            if (hang == null || left == null || right == null || climb == null) return 0;
            foreach (ChildAnimatorState child in sm.states.ToArray())
                if (child.state != null && (child.state.name == HangState || child.state.name == LeftState || child.state.name == RightState || child.state.name == ClimbState))
                    sm.RemoveState(child.state);
            // Started and ended by LedgeGrip through PlayerAnimation (Play, Resume, ResumeInto): no transitions. The hang
            // is held; the shimmies and the climb run at the playback LedgeGrip asks for (MoveSpeed).
            Add(sm, HangState, hang, new Vector3(600f, 600f, 0f), paced: false);
            Add(sm, LeftState, left, new Vector3(600f, 660f, 0f), paced: true);
            Add(sm, RightState, right, new Vector3(600f, 720f, 0f), paced: true);
            Add(sm, ClimbState, climb, new Vector3(600f, 780f, 0f), paced: true);
            return 4;
        }

        private static void Add(AnimatorStateMachine sm, string name, Motion clip, Vector3 at, bool paced)
        {
            AnimatorState state = sm.AddState(name, at);
            state.motion = clip;
            state.writeDefaultValues = true;
            state.speed = paced ? 1f : 0f;
            if (!paced) return;
            state.speedParameter = "MoveSpeed";
            state.speedParameterActive = true;
        }

        private static AnimationClip CopyClip(string source, string name)
        {
            AnimationClip from = AssetDatabase.LoadAllAssetsAtPath($"{ImportFolder}/{source}.fbx").OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (from == null) return null;
            string path = $"{ClipFolder}/{name}.anim";
            var copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (copy == null) { copy = UnityEngine.Object.Instantiate(from); AssetDatabase.CreateAsset(copy, path); }
            else EditorUtility.CopySerialized(from, copy);
            copy.name = name;
            return AnimationUtility.GetEditorCurve(copy, Root("RootT.x")) != null ? copy : null;
        }

        private static void Rename(AnimationClip clip, string name)
        {
            if (clip.name == name) return;
            string path = AssetDatabase.GetAssetPath(clip), want = $"{ClipFolder}/{name}.anim";
            // Two files trading names: through a spare name.
            string spare = $"{ClipFolder}/{name}_swap.anim";
            AssetDatabase.MoveAsset(path, spare);
            if (File.Exists(want)) AssetDatabase.MoveAsset(want, path);
            AssetDatabase.MoveAsset(spare, want);
            clip.name = name;
        }

        /// <summary>No ledge clip moves or turns the body (applyRootMotion is off and LedgeGrip moves it): its turn is kept
        /// in the pose, and its offset from where the clip starts. A baked height keeps the clip's own; an unbaked one
        /// (the climb) keeps the starting height, so the rise is the grip's.</summary>
        private static void Settle(AnimationClip clip, bool loop, bool bakeY)
        {
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip);
            s.loopTime = loop;
            s.loopBlend = false;
            s.loopBlendOrientation = true; s.keepOriginalOrientation = true;
            s.loopBlendPositionY = bakeY; s.keepOriginalPositionY = true; s.heightFromFeet = false;
            s.loopBlendPositionXZ = false; s.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            EditorUtility.SetDirty(clip);
        }

        /// <summary>A still clip of every curve's first value: the hang the climb starts from, at the climb's own start offset.</summary>
        private static AnimationClip HoldFirstFrame(AnimationClip from, string path)
        {
            var hold = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (hold == null) { hold = new AnimationClip(); AssetDatabase.CreateAsset(hold, path); }
            hold.ClearCurves();
            hold.name = HangClip;
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(from))
                AnimationUtility.SetEditorCurve(hold, b, AnimationCurve.Constant(0f, 1f, AnimationUtility.GetEditorCurve(from, b).Evaluate(0f)));
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(hold);
            s.loopTime = true; s.loopBlend = false;
            s.loopBlendOrientation = true; s.keepOriginalOrientation = true;
            s.loopBlendPositionY = true; s.keepOriginalPositionY = true; s.heightFromFeet = false;
            s.loopBlendPositionXZ = true; s.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(hold, s);
            EditorUtility.SetDirty(hold);
            return hold;
        }

        private static EditorCurveBinding Root(string property) => EditorCurveBinding.FloatCurve("", typeof(Animator), property);

        private static float Delta(AnimationClip clip, string property)
        {
            AnimationCurve c = AnimationUtility.GetEditorCurve(clip, Root(property));
            return c == null ? 0f : c.Evaluate(clip.length) - c.Evaluate(0f);
        }

        /// <summary>Poses the Male body in LedgeHang in a preview scene and reads its palms (halfway from wrist to middle
        /// knuckle) against its feet: own units at toy size (the body's fit and lift, as the player draws it).</summary>
        private static bool MeasureHang(RuntimeAnimatorController controller, PlayerBodySettings.Body body, out float high, out float forward, out float apart, out float human, out string why)
        {
            high = forward = apart = human = 0f; why = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MalePrefab);
            if (prefab == null) { why = $"{MalePrefab} is not there."; return false; }
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = PrefabUtility.InstantiatePrefab(prefab, preview) as GameObject;
                Animator animator = go != null ? go.GetComponentInChildren<Animator>(true) : null;
                if (animator == null || animator.avatar == null || !animator.avatar.isHuman) { why = "the Male body has no humanoid Animator."; return false; }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.enabled = true;
                animator.Rebind();
                animator.Play(HangState, 0, 0f);
                animator.Update(0f);
                animator.Update(0.0001f);
                if (!animator.GetCurrentAnimatorStateInfo(0).IsName(HangState)) { why = $"the controller did not go into {HangState}."; return false; }
                human = animator.humanScale;
                Transform root = animator.transform;
                Vector3 Palm(HumanBodyBones wrist, HumanBodyBones knuckle)
                {
                    Transform w = animator.GetBoneTransform(wrist), k = animator.GetBoneTransform(knuckle);
                    Vector3 p = k != null ? Vector3.Lerp(w.position, k.position, 0.5f) : w.position;
                    return root.InverseTransformPoint(p);
                }
                if (animator.GetBoneTransform(HumanBodyBones.RightHand) == null || animator.GetBoneTransform(HumanBodyBones.LeftHand) == null) { why = "no hand bones."; return false; }
                Vector3 r = Palm(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal), l = Palm(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal);
                Vector3 mid = (r + l) * 0.5f;
                high = mid.y * body.fit + body.lift;
                forward = mid.z * body.fit;
                apart = Vector3.Distance(r, l) * body.fit;
                if (high < 1f || high > 3f) { why = $"the palms measured {high:F2} over the feet in the hang: not a hang (the toy is 1.8 tall)."; return false; }
                return true;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
#endif
