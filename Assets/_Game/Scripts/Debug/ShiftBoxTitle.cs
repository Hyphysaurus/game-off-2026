#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The game is SHIFTBOX (D-0264): its title lettering, landed in one run. Shift Jam > Title > Land SHIFTBOX Title:
    /// 1. Resources/TitleSettings says SHIFTBOX (made when missing). The game's name in code (the title menu's fallback
    ///    text, the Greybox start card) reads it.
    /// 2. Art/Title/ShiftBoxTitleSprite.png (64 frames of 117 by 35, his SHIFT lettering pixel for pixel with B, O, X
    ///    added and the same light sweep) is imported as his sheet is: his importer's own settings copied (sprite,
    ///    point filter, no mip maps, uncompressed), Multiple, sliced into 64 frames with his slices' pivot.
    /// 3. Art/Title/shiftbox_title_idle.anim: the 64 frames on the Image's sprite at his clip's frame rate, binding and
    ///    loop settings (16 a second, 4 s, looping). Art/Title/ShiftBoxTitle.controller: a copy of his TitleArt.controller
    ///    whose state plays the new clip.
    /// 4. Resources/Titles/TitleMenuArt.prefab: its Image on the new sheet's first frame, its Animator on the new
    ///    controller, its box 1755 by 525 (15 canvas pixels an art pixel: 16 would be 1872, wider than the 1840 the menu
    ///    that draws itself allows at 1920 wide, and TitleArt.Fit would then shrink it by an uneven 0.983). All else kept.
    /// 5. MenuPieces.BuildNow (Shift Jam > Menu > Build Title Menu Model): the model's solid letters, S H I F T B O X,
    ///    their colour sets (Sets/shiftbox_set_1..4.png) and the flat title's room (see MenuPieces, D-0264).
    /// Back to the SHIFT Title does the same with SHIFT: his sheet's first frame, his controller, 1200 by 560, his five
    /// letters and his sets. His own files (his sheet, clip and controller) are only ever read.
    /// Re-runs replace what they made and add nothing; nothing is written to a scene. Refused in Play.
    /// </summary>
    public static class ShiftBoxTitle
    {
        private const string Tag = "[SHIFTBOX D-0264] ";
        private const string Folder = "Assets/_Game/Art/Title/";
        // His (read, never written).
        private const string HisSheet = Folder + "ShiftJamTitlePixelRiftCandySprite.png";
        private const string HisClip = Folder + "shift_title_idle.anim";
        private const string HisController = Folder + "TitleArt.controller";
        // Ours.
        private const string Sheet = MenuPieces.ShiftBoxSheet;
        private const string ClipPath = Folder + "shiftbox_title_idle.anim";
        private const string ControllerPath = Folder + "ShiftBoxTitle.controller";
        private const string SpriteName = "ShiftBoxTitleSprite_";      // + 0000..0063, as his are named
        private const string ArtPrefab = "Assets/_Game/Resources/" + TitleArt.MenuPrefabPath + ".prefab";
        private const string SettingsPath = "Assets/_Game/Resources/" + TitleSettings.ResourcePath + ".asset";

        private const int FrameWidth = MenuPieces.ShiftBoxFrameWidth, FrameHeight = 35, Frames = 64;
        private const float ArtPixels = 15f;     // canvas pixels an art pixel on the menu that draws itself (his SHIFT: 16)
        private static readonly Vector2 HisBox = new Vector2(1200f, 560f);   // D-0189: 75 by 35 at 16
        private static Vector2 OurBox => new Vector2(FrameWidth * ArtPixels, FrameHeight * ArtPixels);

        [MenuItem("Shift Jam/Title/Land SHIFTBOX Title (D-0264)")]
        public static void Land() => Debug.Log(Tag + Apply(TitleSettings.Word.ShiftBox));

        [MenuItem("Shift Jam/Title/Back to the SHIFT Title (D-0264)")]
        public static void Back() => Debug.Log(Tag + Apply(TitleSettings.Word.Shift));

        /// <summary>Lands one title; returns what it did, in words.</summary>
        public static string Apply(TitleSettings.Word word)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "in Play: nothing done.";
            var did = new List<string>();
            SetWord(word, did);

            Sprite first;
            RuntimeAnimatorController controller;
            Vector2 box;
            if (word == TitleSettings.Word.ShiftBox)
            {
                Sprite[] frames = ImportSheet(did);
                if (frames == null) return string.Join("; ", did) + ". STOPPED: the art and the letters are as they were.";
                AnimationClip clip = MakeClip(frames, did);
                controller = MakeController(clip, did);
                first = frames[0];
                box = OurBox;
            }
            else
            {
                first = FramesOf(HisSheet, 75).FirstOrDefault();
                controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HisController);
                box = HisBox;
                if (first == null || controller == null) return string.Join("; ", did) + ". STOPPED: his sheet or controller is missing (" + HisSheet + ", " + HisController + ").";
            }
            SetArtPrefab(first, controller, box, did);
            AssetDatabase.SaveAssets();

            string model = MenuPieces.BuildNow();
            return TitleSettings.NameOf(word) + ": " + (did.Count == 0 ? "the art was already so" : string.Join("; ", did))
                + ". MENU MODEL (MenuPieces): " + model;
        }

        // ------------------------------------------------------------------ 1. the setting

        private static void SetWord(TitleSettings.Word word, List<string> did)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TitleSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<TitleSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                did.Add("made " + SettingsPath);
            }
            var so = new SerializedObject(settings);
            SerializedProperty w = so.FindProperty("word");
            if (w.enumValueIndex != (int)word)
            {
                w.enumValueIndex = (int)word;
                so.ApplyModifiedPropertiesWithoutUndo();
                did.Add("TitleSettings > Word = " + word);
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ 2. the sheet

        /// <summary>The new sheet imported as his is and cut into its 64 frames, left to right; null (with the reason)
        /// when it is not there or not 64 frames of 117 by 35.</summary>
        private static Sprite[] ImportSheet(List<string> did)
        {
            if (!File.Exists(Sheet)) { did.Add("NO sheet at " + Sheet); return null; }
            var probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!probe.LoadImage(File.ReadAllBytes(Sheet))) { did.Add("the sheet could not be read"); return null; }
                if (probe.width != FrameWidth * Frames || probe.height != FrameHeight)
                {
                    did.Add("the sheet is " + probe.width + " by " + probe.height + ", not " + Frames + " frames of " + FrameWidth + " by " + FrameHeight);
                    return null;
                }
            }
            finally { Object.DestroyImmediate(probe); }

            var import = AssetImporter.GetAtPath(Sheet) as TextureImporter;
            if (import == null) { AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceSynchronousImport); import = AssetImporter.GetAtPath(Sheet) as TextureImporter; }
            if (import == null) { did.Add("Unity has no texture importer for " + Sheet); return null; }
            var his = AssetImporter.GetAtPath(HisSheet) as TextureImporter;

            // His settings, as they are (read from his importer), made Multiple; without his sheet, the same by hand.
            var want = new TextureImporterSettings();
            if (his != null) his.ReadTextureSettings(want);
            else
            {
                import.ReadTextureSettings(want);
                want.textureType = TextureImporterType.Sprite; want.spriteMeshType = SpriteMeshType.FullRect; want.spriteExtrude = 1;
                want.spritePixelsPerUnit = 100f; want.filterMode = FilterMode.Point; want.mipmapEnabled = false; want.sRGBTexture = true;
                want.alphaIsTransparency = true; want.wrapMode = TextureWrapMode.Clamp; want.npotScale = TextureImporterNPOTScale.None; want.readable = false;
            }
            want.spriteMode = (int)SpriteImportMode.Multiple;
            var now = new TextureImporterSettings();
            import.ReadTextureSettings(now);
            bool changed = false;
            if (!TextureImporterSettings.Equal(now, want)) { import.SetTextureSettings(want); changed = true; did.Add("sheet settings copied from his"); }
            // The whole sheet, uncompressed (7488 wide fits the 8192 limit; his is set the same way).
            TextureImporterPlatformSettings platform = import.GetDefaultPlatformTextureSettings();
            if (platform.maxTextureSize < 8192 || platform.textureCompression != TextureImporterCompression.Uncompressed)
            {
                platform.maxTextureSize = 8192; platform.textureCompression = TextureImporterCompression.Uncompressed;
                import.SetPlatformTextureSettings(platform);
                changed = true; did.Add("sheet: 8192 limit, uncompressed");
            }
            // Imported as a Multiple sprite sheet first, so the slices below are written to a sheet that takes them.
            if (changed) import.SaveAndReimport();

            // His slices' pivot (all his frames share one: the first is read).
            SpriteAlignment alignment = SpriteAlignment.Center;
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            if (his != null)
            {
                ISpriteEditorDataProvider hisData = factory.GetSpriteEditorDataProviderFromObject(his);
                if (hisData != null)
                {
                    hisData.InitSpriteEditorDataProvider();
                    SpriteRect[] hisRects = hisData.GetSpriteRects();
                    if (hisRects != null && hisRects.Length > 0) { alignment = hisRects[0].alignment; pivot = hisRects[0].pivot; }
                }
            }

            ISpriteEditorDataProvider data = factory.GetSpriteEditorDataProviderFromObject(import);
            if (data == null) { did.Add("no sprite data provider for " + Sheet); return null; }
            data.InitSpriteEditorDataProvider();
            SpriteRect[] old = data.GetSpriteRects() ?? new SpriteRect[0];
            var byName = new Dictionary<string, SpriteRect>();
            foreach (SpriteRect r in old) if (r != null && !string.IsNullOrEmpty(r.name)) byName[r.name] = r;
            bool same = old.Length == Frames;
            var rects = new SpriteRect[Frames];
            for (int i = 0; i < Frames; i++)
            {
                string name = SpriteName + i.ToString("0000");
                var at = new Rect(i * FrameWidth, 0f, FrameWidth, FrameHeight);
                if (byName.TryGetValue(name, out SpriteRect r))
                {
                    // Kept (its id stays, so whatever points at the frame still does); only its numbers are set.
                    if (r.rect != at || r.alignment != alignment || r.pivot != pivot || r.border != Vector4.zero) same = false;
                }
                else { r = new SpriteRect { name = name, spriteID = GUID.Generate() }; same = false; }
                r.rect = at; r.alignment = alignment; r.pivot = pivot; r.border = Vector4.zero;
                rects[i] = r;
            }
            if (!same)
            {
                data.SetSpriteRects(rects);
                var names = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
                if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
                data.Apply();
                import.SaveAndReimport();
                did.Add("sheet cut into " + Frames + " frames of " + FrameWidth + " by " + FrameHeight + " (pivot " + alignment + ")");
            }
            Sprite[] frames = FramesOf(Sheet, FrameWidth);
            if (frames.Length != Frames) { did.Add("the sheet gave " + frames.Length + " sprites, not " + Frames); return null; }
            return frames;
        }

        /// <summary>A sheet's sprites, left to right, the ones a frame wide.</summary>
        private static Sprite[] FramesOf(string path, int width) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Where(s => Mathf.RoundToInt(s.rect.width) == width).OrderBy(s => s.rect.x).ToArray();

        // ------------------------------------------------------------------ 3. the clip and the controller

        private static AnimationClip MakeClip(Sprite[] frames, List<string> did)
        {
            var his = AssetDatabase.LoadAssetAtPath<AnimationClip>(HisClip);
            float fps = his != null && his.frameRate > 0f ? his.frameRate : 16f;
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
            AnimationClipSettings settings = new AnimationClipSettings { loopTime = true };
            if (his != null)
            {
                foreach (EditorCurveBinding b in AnimationUtility.GetObjectReferenceCurveBindings(his)) if (b.propertyName == "m_Sprite") { binding = b; break; }
                settings = AnimationUtility.GetAnimationClipSettings(his);
            }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            bool fresh = clip == null;
            if (fresh) clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(ClipPath) };
            // Only the one sprite curve: anything else on it (from an earlier run) goes.
            foreach (EditorCurveBinding b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                if (b.path != binding.path || b.type != binding.type || b.propertyName != binding.propertyName) AnimationUtility.SetObjectReferenceCurve(clip, b, null);
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            clip.frameRate = fps;
            if (his != null) clip.wrapMode = his.wrapMode;
            float length = frames.Length / fps;     // the last frame shows for its own 1/16 s, as in his clip (4 s)
            settings.startTime = 0f; settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (Mathf.Abs(clip.length - length) > 1e-4f)
            {
                // The stop time did not hold: the last frame is keyed again at the end so it still shows its time.
                System.Array.Resize(ref keys, keys.Length + 1);
                keys[keys.Length - 1] = new ObjectReferenceKeyframe { time = length, value = frames[frames.Length - 1] };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                did.Add("clip: the last frame keyed again at " + length.ToString("F4") + " s (the stop time alone did not hold)");
            }
            if (fresh) { AssetDatabase.CreateAsset(clip, ClipPath); did.Add("made " + ClipPath); }
            else EditorUtility.SetDirty(clip);
            did.Add("clip " + frames.Length + " frames at " + fps.ToString("F0") + " a second, " + clip.length.ToString("F4") + " s, loop " + AnimationUtility.GetAnimationClipSettings(clip).loopTime);
            return clip;
        }

        private static RuntimeAnimatorController MakeController(AnimationClip clip, List<string> did)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                if (File.Exists(HisController) && AssetDatabase.CopyAsset(HisController, ControllerPath))
                {
                    controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
                    did.Add("made " + ControllerPath + " (a copy of his " + Path.GetFileName(HisController) + ")");
                }
                if (controller == null)
                {
                    controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(ControllerPath, clip);
                    did.Add("made " + ControllerPath + " (his controller was not there to copy)");
                }
            }
            string want = Path.GetFileNameWithoutExtension(ControllerPath);
            if (controller.name != want) { controller.name = want; EditorUtility.SetDirty(controller); }
            // Every state that plays his clip, an earlier copy of ours or nothing now plays ours, under our clip's name.
            var hisClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HisClip);
            int states = 0;
            foreach (AnimatorControllerLayer layer in controller.layers)
                foreach (ChildAnimatorState child in layer.stateMachine.states)
                {
                    AnimatorState state = child.state;
                    if (state.motion != null && state.motion != clip && state.motion != hisClip) continue;
                    states++;
                    if (state.motion == clip && state.name == clip.name) continue;
                    state.motion = clip; state.name = clip.name;
                    EditorUtility.SetDirty(state);
                    did.Add("controller state '" + clip.name + "' plays the new clip");
                }
            if (states == 0)
            {
                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                AnimatorState state = machine.AddState(clip.name);
                state.motion = clip;
                machine.defaultState = state;
                did.Add("controller: added the state '" + clip.name + "'");
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ------------------------------------------------------------------ 4. the title prefab

        private static void SetArtPrefab(Sprite first, RuntimeAnimatorController controller, Vector2 box, List<string> did)
        {
            if (!File.Exists(ArtPrefab)) { did.Add("NO " + ArtPrefab + ": the menu that draws itself shows his drawing"); return; }
            GameObject root = PrefabUtility.LoadPrefabContents(ArtPrefab);
            try
            {
                bool changed = false;
                if (root.TryGetComponent(out Image image) && image.sprite != first) { image.sprite = first; changed = true; did.Add("TitleMenuArt's Image = " + first.name); }
                if (root.TryGetComponent(out Animator animator) && animator.runtimeAnimatorController != controller) { animator.runtimeAnimatorController = controller; changed = true; did.Add("TitleMenuArt's Animator = " + controller.name); }
                if (root.transform is RectTransform rect && rect.sizeDelta != box) { rect.sizeDelta = box; changed = true; did.Add("TitleMenuArt " + box.x.ToString("F0") + " by " + box.y.ToString("F0")); }
                if (image == null || animator == null) did.Add("TitleMenuArt has no " + (image == null ? "Image" : "Animator") + " on its root");
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, ArtPrefab, out bool saved);
                    if (!saved) did.Add("TITLEMENUART DID NOT SAVE");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
#endif
