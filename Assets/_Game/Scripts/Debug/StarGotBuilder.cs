#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0263, the gold star celebration (StarGot). Menu: Shift Jam / Objectives / Land Star Get (D-0263). It never opens
    /// or saves a scene and never changes his star or his materials. A report line starting "[StarGot D-0263] NOT "
    /// changed nothing.
    /// 1. Resources/StarGot (StarGotSettings): made when missing; when it is there only its EMPTY slots are filled (his
    ///    numbers and picks are never overwritten): his star (Art/Star/NitroStar.fbx), his star colour for each default
    ///    zone from Data/Stars (the nearest of his seven to the zone's title gradient) and Fallback Star (StarGold), the
    ///    D-0258 burst copies (MeleeStarsGold, MeleeConfetti), the fanfare (Case Portman's Level_Up_02), the chime (the
    ///    Playroom pack's Star_Light_Activate) and the kid's cheer by body (the Playroom voice pack's Celebration v1).
    /// 2. The Cheer state on both body controllers (Animation/PlayerMale and PlayerFemale): the Funny Characters pack's
    ///    Win, playback MoveSpeed, no transitions (StarGot starts and ends it through PlayerAnimation). Added only when
    ///    missing; Build Player Port adds it too when it rebuilds them.
    /// </summary>
    public static class StarGotBuilder
    {
        const string Tag = "[StarGot D-0263]";
        const string SettingsPath = "Assets/_Game/Resources/" + StarGotSettings.ResourceName + ".asset";
        const string StarModel = "Assets/_Game/Art/Star/NitroStar.fbx";   // his star, modelled in Blender (D-0068)
        const string StarLooks = "Assets/_Game/Data/Stars/";
        const string FallbackLook = "StarGold";
        const string Fx = "Assets/_Game/Prefabs/FX/Melee/";
        const string Fanfare = "Assets/_Imports/CasePortman/UI/Level_Up_02.wav";
        const string Chime = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/Star_Light_Activate.wav";
        const string Voices = "Assets/_Imports/ithappy/Playroom/Character_Voice_Pack/";
        static readonly string[] Controllers = { "Assets/_Game/Animation/PlayerMale.controller", "Assets/_Game/Animation/PlayerFemale.controller" };

        [MenuItem("Shift Jam/Objectives/Land Star Get (D-0263)")]
        public static void Land()
        {
            var report = new StringBuilder();
            Settings(report);
            foreach (string path in Controllers) AddCheer(path, report);
            Debug.Log(Tag + " done.\n" + report);
        }

        // ------------------------------------------------------------------------------------------------ 1. the settings

        static void Settings(StringBuilder report)
        {
            var s = AssetDatabase.LoadAssetAtPath<StarGotSettings>(SettingsPath);
            bool made = s == null;
            if (made)
            {
                s = ScriptableObject.CreateInstance<StarGotSettings>();
                AssetDatabase.CreateAsset(s, SettingsPath);
                report.AppendLine(Tag + " made " + SettingsPath);
            }
            var filled = new List<string>();
            if (s.starModel == null) { s.starModel = Load<GameObject>(StarModel, report); if (s.starModel != null) filled.Add("star model"); }
            if (s.fallbackStar == null) { s.fallbackStar = Load<Material>(StarLooks + FallbackLook + ".mat", report); if (s.fallbackStar != null) filled.Add("fallback star"); }
            if (s.zones != null)
                foreach (StarGotSettings.ZoneLook z in s.zones)
                {
                    if (z == null || z.star != null) continue;
                    string look = StarGotSettings.DefaultStarFor(z.zone);
                    if (look.Length == 0) continue;
                    z.star = Load<Material>(StarLooks + look + ".mat", report);
                    if (z.star != null) filled.Add(z.zone + " star " + look);
                }
            if (s.sparkle == null) { s.sparkle = LoadBurst(Fx + "MeleeStarsGold.prefab", report); if (s.sparkle != null) filled.Add("sparkle"); }
            if (s.confetti == null) { s.confetti = LoadBurst(Fx + "MeleeConfetti.prefab", report); if (s.confetti != null) filled.Add("confetti"); }
            if (s.fanfare == null) { s.fanfare = Load<AudioClip>(Fanfare, report); if (s.fanfare != null) filled.Add("fanfare"); }
            if (s.chime == null) { s.chime = Load<AudioClip>(Chime, report); if (s.chime != null) filled.Add("chime"); }
            if (s.voices == null || s.voices.Length == 0)
            {
                // PlayerBody's list order: Male first, Female second.
                var male = Load<AudioClip>(Voices + "Male/Vocal_Sounds/Celebration_Male_v1.wav", report);
                var female = Load<AudioClip>(Voices + "Female/Vocal_Sounds/Celebration_Female_v1.wav", report);
                if (male != null || female != null) { s.voices = new[] { male, female }; filled.Add("voices"); }
            }
            if (filled.Count == 0 && !made) { report.AppendLine(Tag + " NOT changed " + SettingsPath + ": every slot is already set."); return; }
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            report.AppendLine(Tag + " " + SettingsPath + ": filled " + (filled.Count > 0 ? string.Join(", ", filled) : "nothing (all empty files missing)"));
        }

        static T Load<T>(string path, StringBuilder report) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) report.AppendLine(Tag + " NOT found: " + path + " (that slot stays empty)");
            return asset;
        }

        static ParticleSystem LoadBurst(string path, StringBuilder report)
        {
            var go = Load<GameObject>(path, report);
            if (go == null) return null;
            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) report.AppendLine(Tag + " NOT used: " + path + " has no particle system on its root (run Land Melee Polish first)");
            return ps;
        }

        // ------------------------------------------------------------------------------------------------ 2. the cheer state

        static void AddCheer(string path, StringBuilder report)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) { report.AppendLine(Tag + " NOT changed " + path + ": no such controller (Build Player Port makes it)"); return; }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(StarGotSettings.CheerClipPath);
            if (clip == null) { report.AppendLine(Tag + " NOT changed " + path + ": no " + StarGotSettings.CheerClipPath); return; }
            if (!clip.humanMotion) { report.AppendLine(Tag + " NOT changed " + path + ": the cheer clip is not Humanoid, so it would not sit on the body"); return; }
            if (controller.layers.Length == 0) { report.AppendLine(Tag + " NOT changed " + path + ": it has no layers"); return; }
            bool speed = false;
            foreach (AnimatorControllerParameter p in controller.parameters) if (p.name == "MoveSpeed") speed = true;
            if (!speed) { report.AppendLine(Tag + " NOT changed " + path + ": no MoveSpeed parameter (not the player port's controller)"); return; }
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states)
                if (child.state != null && child.state.name == StarGotSettings.CheerState)
                {
                    report.AppendLine(Tag + " NOT changed " + path + ": it already has " + StarGotSettings.CheerState);
                    return;
                }
            AnimatorState state = sm.AddState(StarGotSettings.CheerState, new Vector3(600f, 520f, 0f));
            state.motion = clip;
            state.speed = 1f;
            state.writeDefaultValues = true;   // as the port's other states
            state.speedParameter = "MoveSpeed";
            state.speedParameterActive = true;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            report.AppendLine(Tag + " " + path + ": added " + StarGotSettings.CheerState + " (" + clip.name + ", " + clip.length.ToString("0.00") + " s)");
        }
    }
}
#endif
