#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0246: Shift Jam > Monsters > Land Monster Juice (D-0246). Fills the monsters' new sound sets on
    /// Resources/MonsterSettings > Juice > Sounds from the clips landed under Assets/_Imports/MonsterSfx/ (GameBurp's
    /// 2000 Game Sound FX Collection: licensed, so git-ignored, its licence beside them), three takes for each moment. A set
    /// that already has a take (picked by hand) is kept as it is; only an empty one is filled. It makes nothing else: no
    /// asset, material, prefab or scene change, and every other number and switch on the asset is kept. Logs a plain
    /// report: each set and what it holds, and any landed file it could not find (copy the sounds in first). Editor only;
    /// not in Play.
    /// </summary>
    public static class MonsterJuiceLander
    {
        private const string Tag = "[Monster Juice D-0246]";
        private const string SettingsPath = "Assets/_Game/Resources/MonsterSettings.asset";
        private const string Folder = "Assets/_Imports/MonsterSfx/";

        /// <summary>Each set's folder under MonsterSfx and its takes (the pack's own file names).</summary>
        private static readonly (string set, string[] files)[] Picks =
        {
            ("Spotted", new[] { "VOCAL CUTE Call Attention 06.wav", "VOCAL CUTE Call Chirp 01.wav", "VOCAL CUTE Call Chirp 02.wav" }),
            ("Windup", new[] { "VOCAL CUTE Call Angry 01.wav", "VOCAL CUTE Call Angry 02.wav", "VOCAL CUTE Call Angry 03.wav" }),
            ("BumpLands", new[] { "BOUNCE Twang Spring 04.wav", "BOUNCE Twang Spring 06.wav", "BOUNCE Twang Spring 09.wav" }),
            ("Hit", new[] { "SPLAT Short 03.wav", "SPLAT Short 06.wav", "SPLAT Short 07.wav" }),
            ("Knockout", new[] { "SPLAT Squelch 05.wav", "SPLAT Squelch 11.wav", "SPLAT Squelch 02.wav" }),
            ("Dizzy", new[] { "BOUNCE Twang Spring Silly Voice 04.wav", "BOUNCE Twang Spring Silly Voice 05.wav", "BOUNCE Twang Spring Silly Voice 01.wav" }),
            ("GetsUp", new[] { "POP Brust 01.wav", "POP Brust 02.wav", "POP Brust 08.wav" }),
        };

        [MenuItem("Shift Jam/Monsters/Land Monster Juice (D-0246)")]
        public static void LandMenu()
        {
            string report = Land();
            if (report.StartsWith(Tag + " NOT ")) Debug.LogWarning(report); else Debug.Log(report);
        }

        /// <summary>Fills every empty sound set it has clips for and saves the asset. Returns the report, one fact a line; a
        /// report that starts "[Monster Juice D-0246] NOT " means nothing was changed.</summary>
        public static string Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return $"{Tag} NOT landed: this does not run in Play. Stop the game first. Nothing was changed.";
            var s = AssetDatabase.LoadAssetAtPath<MonsterSettings>(SettingsPath);
            if (s == null)
                return $"{Tag} NOT landed: no {SettingsPath} (Shift Jam > House > Land Bedroom Monsters makes it). Nothing was changed.";
            if (s.juice == null) s.juice = new MonsterSettings.Juice();

            var log = new StringBuilder();
            log.AppendLine($"{Tag} Land Monster Juice: the sound sets on {SettingsPath} > Juice > Sounds, from {Folder} (GameBurp, licensed: git-ignored; its licence is {Folder}LICENSE-GameBurp.pdf).");
            int filled = 0, kept = 0, missing = 0;
            var found = new List<AudioClip>(4);
            foreach (var (name, files) in Picks)
            {
                MonsterSettings.Sfx set = SetFor(s.juice, name);
                if (set.Any)
                {
                    kept++;
                    log.AppendLine($"{name}: KEPT as it is ({Names(set.takes)}), volume {set.volume}, pitch {set.pitch} +/- {set.pitchSpread * 100f:0}%.");
                    continue;
                }
                found.Clear();
                foreach (string file in files)
                {
                    string path = Folder + name + "/" + file;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null) found.Add(clip);
                    else { missing++; log.AppendLine($"{name}: NOT FOUND {path} (copy the sounds in first, then run this again)."); }
                }
                if (found.Count == 0) { log.AppendLine($"{name}: left EMPTY (no clip found): its D-0228 sound plays, if it has one."); continue; }
                set.takes = found.ToArray();
                filled++;
                log.AppendLine($"{name}: FILLED with {found.Count} take{(found.Count == 1 ? "" : "s")} ({Names(set.takes)}), volume {set.volume}, pitch {set.pitch} +/- {set.pitchSpread * 100f:0}%.");
            }
            if (filled > 0)
            {
                EditorUtility.SetDirty(s);
                AssetDatabase.SaveAssetIfDirty(s);
            }
            MonsterSettings.Juice j = s.juice;
            log.AppendLine($"{filled} set(s) filled, {kept} kept, {missing} file(s) not found. Nothing else was made or changed{(filled > 0 ? "; the asset is saved" : "")}.");
            log.AppendLine($"SWITCHES (Resources/MonsterSettings > Juice): Juice On {On(j.juiceOn)}; flash {On(j.flashOn)}, jiggle {On(j.jiggleOn)}, slide {On(j.slideOn)}, goo {On(j.gooOn)}, hit-stop {On(j.hitStopOn)} (offline only), knock-down pop {On(j.popOn)}, camera kick {On(j.kickOn)}, dizzy stars {On(j.starsOn)}, wobble {On(j.wobbleOn)}, bump shake {On(j.bumpShakeOn)}, edge flash {On(j.edgeOn)}, getting up {On(j.comeBackOn)}, new sounds {On(j.soundsOn)}.");
            return log.ToString();
        }

        private static MonsterSettings.Sfx SetFor(MonsterSettings.Juice j, string name)
        {
            switch (name)
            {
                case "Spotted": return j.spotted ?? (j.spotted = new MonsterSettings.Sfx(0.35f, 1f));
                case "Windup": return j.windup ?? (j.windup = new MonsterSettings.Sfx(0.6f, 1f));
                case "BumpLands": return j.bumpLands ?? (j.bumpLands = new MonsterSettings.Sfx(0.4f, 1f));
                case "Hit": return j.hit ?? (j.hit = new MonsterSettings.Sfx(0.45f, 1f));
                case "Knockout": return j.knockout ?? (j.knockout = new MonsterSettings.Sfx(0.6f, 0.92f));
                case "Dizzy": return j.dizzy ?? (j.dizzy = new MonsterSettings.Sfx(0.35f, 1f));
                default: return j.getsUp ?? (j.getsUp = new MonsterSettings.Sfx(0.35f, 1f));
            }
        }

        private static string Names(AudioClip[] clips)
        {
            var b = new StringBuilder();
            foreach (AudioClip c in clips)
            {
                if (c == null) continue;
                if (b.Length > 0) b.Append(", ");
                b.Append(c.name).Append(' ').Append(c.length.ToString("0.00")).Append(" s");
            }
            return b.ToString();
        }

        private static string On(bool on) => on ? "on" : "OFF";
    }
}
#endif
