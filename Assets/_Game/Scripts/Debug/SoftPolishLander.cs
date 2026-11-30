#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0314..D-0316, his "do a soft visual and sound polish": the data side, run once (again is safe).
    /// - D-0314 each area's own track and bed: Resources/AreaSounds made with the picks (a pick already set is kept).
    /// - D-0315 sounds: the monsters' three squeaks from three different takes (the deflating balloon for a knock-down);
    ///   the window's own sound (the toy castle gate creaking open, used nowhere else).
    /// - D-0316 looks: the player's Ember light from inside the head (1.3 up) to over it (2.6 up), on Player.prefab and
    ///   every player in Greybox, so it lights round the toy in the dark rooms without blowing its face out to white; the
    ///   ground fog a touch warmer; the weapon stands' pedestals warm gold like the coins and glints (they were cyan).
    /// Run headless: -executeMethod ShiftJam.SoftPolishLander.Land
    /// </summary>
    public static class SoftPolishLander
    {
        private const string Tag = "[SoftPolish]";
        private const string Music = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Music/";
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/";
        private const string Props = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Props/";
        private const string Gaia = "Assets/Procedural Worlds/Ambient Sounds/Audio/Sounds/";
        private const string AreaPath = "Assets/_Game/Resources/AreaSounds.asset";
        private const float EmberUp = 2.6f;

        [MenuItem("Shift Jam/Polish/Land Soft Polish (D-0314..D-0316)")]
        public static void Land()
        {
            var log = new StringBuilder();
            var missing = new List<string>();
            AudioClip Clip(string path) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (c == null) missing.Add(path); return c; }

            // D-0314: the areas
            var areas = AssetDatabase.LoadAssetAtPath<AreaSoundSettings>(AreaPath);
            bool made = areas == null;
            if (made) { areas = ScriptableObject.CreateInstance<AreaSoundSettings>(); AssetDatabase.CreateAsset(areas, AreaPath); }
            var list = new List<AreaSoundSettings.Area>(areas.areas ?? new AreaSoundSettings.Area[0]);
            void Area(string zone, string music, float musicVolume, string bed = null, float bedVolume = 0.5f, string[] sprinkles = null, float sprinkleVolume = 0.3f)
            {
                AreaSoundSettings.Area a = list.Find(x => x != null && x.zone == zone);
                if (a == null) { a = new AreaSoundSettings.Area { zone = zone }; list.Add(a); }
                if (a.music == null && music != null) { a.music = Clip(Music + music); a.musicVolume = musicVolume; }
                if (a.ambience == null && bed != null) { a.ambience = Clip(bed); a.ambienceVolume = bedVolume; }
                if ((a.sprinkles == null || a.sprinkles.Length == 0) && sprinkles != null)
                {
                    var s = new List<AudioClip>();
                    foreach (string p in sprinkles) { AudioClip c = Clip(p); if (c != null) s.Add(c); }
                    a.sprinkles = s.ToArray(); a.sprinkleVolume = sprinkleVolume;
                }
                log.AppendLine($"{Tag} area '{zone}': music {(a.music != null ? a.music.name : "(the house's)")} at {a.musicVolume:F2}, bed {(a.ambience != null ? a.ambience.name : "(the house's)")}, {a.sprinkles?.Length ?? 0} sprinkles");
            }
            Area("bedroom", "Toy_Box.wav", 0.3f);
            Area("hallway", "Quiet_Walk.wav", 0.3f);
            Area("downstairs", "Treasure_Hunt_Time.wav", 0.28f);
            Area("playroom", "Happy_Day.wav", 0.28f);
            Area("wardrobe", "Short_Journey.wav", 0.28f);
            Area("garden", "A_Secret_Garden_Of_Light_v1.wav", 0.32f, Gaia + "Ambient/sfx-ambient-wind_0-0_lp.wav", 0.3f,
                new[] { Gaia + "Birds/sfx-birds-sparrow_0-0.wav", Gaia + "Birds/sfx-birds-sparrow_0-2.wav", Gaia + "Birds/sfx-birds-sparrow_0-4.wav",
                        Gaia + "Birds/sfx-birds-mixed_0-1.wav", Gaia + "Birds/sfx-birds-mixed_0-3.wav" }, 0.25f);
            areas.areas = list.ToArray();
            EditorUtility.SetDirty(areas);
            log.AppendLine($"{Tag} {(made ? "made" : "filled")} {AreaPath}");

            // D-0315: the monsters' squeaks and the window
            var monsters = Resources.Load<MonsterSettings>("MonsterSettings");
            if (monsters != null)
            {
                var so = new SerializedObject(monsters);
                void Squeak(string field, string path)
                {
                    SerializedProperty p = so.FindProperty(field + ".clip");
                    if (p == null) { missing.Add("MonsterSettings." + field + ".clip"); return; }
                    p.objectReferenceValue = Clip(path);
                    log.AppendLine($"{Tag} monsters' {field}: {System.IO.Path.GetFileName(path)}");
                }
                Squeak("squeak", Toys + "Toy_Squeak_Single_v2.wav");
                Squeak("spotSqueak", Toys + "Toy_Squeak_v1.wav");
                Squeak("downSqueak", Props + "Balloon_Deflation_Squeak_v1.wav");
                SerializedProperty downPitch = so.FindProperty("downPitch");
                if (downPitch != null) downPitch.floatValue = 1f;   // the deflating balloon is low already
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else missing.Add("Resources/MonsterSettings");
            var juice = Resources.Load<MomentJuiceSettings>(MomentJuiceSettings.ResourcePath);
            if (juice != null)
            {
                juice.windowCue = Clip(Toys + "Castle_Gate_v2.wav");
                EditorUtility.SetDirty(juice);
                log.AppendLine($"{Tag} window cue: Castle_Gate_v2");
            }
            else missing.Add("Resources/MomentJuiceSettings");

            // D-0316: the looks
            var fog = Resources.Load<GroundFogSettings>("GroundFogSettings");
            if (fog != null) { fog.colour = new Color(0.56f, 0.53f, 0.62f); EditorUtility.SetDirty(fog); log.AppendLine($"{Tag} fog colour warmer (0.56, 0.53, 0.62)"); }
            var world = Resources.Load<WorldPassSettings>("WorldPassSettings");
            Color gold = new Color(1f, 0.78f, 0.5f);
            if (world != null) { world.pedestalColour = gold; EditorUtility.SetDirty(world); }
            var pedestal = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/WorldPass/Pedestal.mat");
            if (pedestal != null) { pedestal.SetColor("_EmissionColor", gold * 0.6f); EditorUtility.SetDirty(pedestal); log.AppendLine($"{Tag} pedestals warm gold"); }

            int embers = 0;
            const string playerPrefab = "Assets/_Game/Prefabs/Player/Player.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(playerPrefab);
            if (root != null)
            {
                Transform e = root.transform.Find("Ember");
                if (e != null) { e.localPosition = Vector3.up * EmberUp; embers++; }
                PrefabUtility.SaveAsPrefabAsset(root, playerPrefab);
                PrefabUtility.UnloadPrefabContents(root);
            }
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            foreach (PlayerMotor motor in Object.FindObjectsByType<PlayerMotor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform e = motor.transform.Find("Ember");
                if (e == null) continue;
                e.localPosition = Vector3.up * EmberUp;
                EditorUtility.SetDirty(e);
                embers++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{Tag} Ember over the head ({EmberUp} up) on {embers} player(s) (prefab + Greybox)");

            AssetDatabase.SaveAssets();
            if (missing.Count > 0) log.AppendLine($"{Tag} MISSING: {string.Join(", ", missing)}");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(missing.Count == 0 ? 0 : 1);
        }
    }
}
#endif
