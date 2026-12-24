#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0553, his "we have the same track on repeat for a majority of the game" and "start adding the free music we have in
    /// first, including the cozy music": fills Resources/AreaSounds with turns of tracks. Only tracks he owns: ithappy Playroom (M), ithappy
    /// Claw Machine (C), COZY ReSound by Sam Bowman (Z, in _Imports/COZYReSound, not in git). Chosen by name and levelled by measured
    /// loudness, not by ear. A list that is filled already is his and stays (Replace: tick nothing, empty the list first).</summary>
    public static class AreaMusicLander
    {
        private const string M = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Music/", C = "Assets/ithappy/Claw_Machine_Free/Music/", Z = "Assets/_Imports/COZYReSound/";
        private static readonly (string zone, (string from, string name, float volume)[] songs)[] Zones =
        {
            ("bedroom", new[] { (Z, "Night 01", 0.18f), (Z, "Night 02", 0.14f) }),
            ("hallway", new[] { (Z, "Wind 02", 0.3f) }),
            ("downstairs", new[] { (Z, "Quiet 01", 0.26f), (Z, "Rainy 02", 0.21f) }),
            ("playroom", new[] { (M, "Toy_Room_Menu_Music_v2", 0.27f) }),
            ("wardrobe", new[] { (Z, "Wonder 02", 0.33f) }),
            ("games-room", new[] { (Z, "Quiet 02", 0.55f) }),
            ("garage", new[] { (C, "Pixel_Quest_Journey", 0.21f), (M, "Short_Journey", 0.26f) }),
            // the new rooms (D-0567)
            ("study", new[] { (Z, "Quiet 02", 0.5f), (Z, "Rainy 01", 0.26f) }), ("tool-room", new[] { (M, "Short_Journey", 0.26f), (Z, "Sunset 01", 0.34f) }), ("attic", new[] { (Z, "Wonder 02", 0.32f), (Z, "Night 02", 0.15f) }), ("basement", new[] { (C, "Bubbly_Quests", 0.19f), (C, "Sunny_Valleywav", 0.17f), (M, "Happy_Day", 0.24f) }),
            ("garden", new[] { (M, "A_Secret_Garden_Of_Light_v2", 0.31f), (Z, "Seasons - Spring", 0.17f), (Z, "Seasons - Summer", 0.18f), (Z, "Sunset 01", 0.36f) }),
        };
        private static readonly (string name, string zone, Vector3 middle, Vector3 size, (string from, string name, float volume)[] songs)[] Parts =
        {
            ("kitchen", "downstairs", new Vector3(587.5f, -95f, -135f), new Vector3(205f, 131f, 390f), new[] { (Z, "Rainy 01", 0.28f), (M, "Short_Journey", 0.26f) }),
            ("woods", "garden", new Vector3(-280f, -60f, -1050f), new Vector3(740f, 260f, 1000f), new[] { (Z, "Wonder 01", 0.34f), (Z, "Seasons - Autumn", 0.17f), (Z, "Wind 01", 0.21f) }),
            ("fairground", "garden", new Vector3(780f, -60f, 100f), new Vector3(270f, 260f, 400f), new[] { (C, "Sunny_Overworld_Journey", 0.2f), (C, "Sunny_Valleywav", 0.17f) }),
        };
        private static readonly (string from, string name, float volume)[] Mini = { (C, "Bubbly_Quests", 0.2f), (C, "Pixel_Quest_Journey", 0.21f), (M, "Happy_Day", 0.25f) };

        [MenuItem("Shift Jam/Audio/Music Takes Turns (D-0553)")]
        public static void Land()
        {
            var s = Resources.Load<AreaSoundSettings>(AreaSoundSettings.ResourcePath); if (s == null) { Debug.LogError("[Area Music] no AreaSounds"); return; }
            int missing = 0; AreaSoundSettings.Song Song((string from, string name, float volume) t) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(t.from + t.name + ".wav"); if (c == null) { missing++; Debug.LogError("[Area Music] no " + t.from + t.name); } return new AreaSoundSettings.Song { clip = c, volume = t.volume }; }
            List<AreaSoundSettings.Area> areas = s.areas.ToList();
            foreach (var z in Zones)
            {
                AreaSoundSettings.Area a = areas.FirstOrDefault(x => x.zone == z.zone); if (a == null) { a = new AreaSoundSettings.Area { zone = z.zone, music = HouseMusic(), musicVolume = 0.3f }; areas.Add(a); }
                if (a.more == null || a.more.Length == 0) a.more = z.songs.Select(Song).ToArray();
            }
            s.areas = areas.ToArray(); List<AreaSoundSettings.Part> parts = s.parts.ToList();
            foreach (var p in Parts)
            {
                if (parts.Any(x => x.sound.zone == p.name)) continue; AreaSoundSettings.Area whole = areas.FirstOrDefault(x => x.zone == p.zone);
                parts.Add(new AreaSoundSettings.Part { inZone = p.zone, middle = p.middle, size = p.size, sound = new AreaSoundSettings.Area { zone = p.name, music = null, more = p.songs.Select(Song).ToArray(), ambience = whole?.ambience, ambienceVolume = whole?.ambienceVolume ?? 0.5f, sprinkles = whole?.sprinkles ?? new AudioClip[0], sprinkleVolume = whole?.sprinkleVolume ?? 0.35f, sprinkleGap = whole?.sprinkleGap ?? new Vector2(6f, 14f) } });
            }
            s.parts = parts.ToArray(); if (s.miniGames == null || s.miniGames.Length == 0) s.miniGames = Mini.Select(Song).ToArray();
            EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
            foreach (AreaSoundSettings.Area a in s.areas.Concat(s.parts.Select(p => p.sound))) Debug.Log($"[Area Music] {a.zone}: {string.Join(", ", new[] { a.music }.Concat(a.more.Select(m => m.clip)).Where(c => c != null).Select(c => $"{c.name} {c.length:F0}s"))}");
            Debug.Log($"[Area Music] mini games: {string.Join(", ", s.miniGames.Select(m => m.clip != null ? m.clip.name : "MISSING"))}; {missing} missing");
        }

        private static AudioClip HouseMusic() => AssetDatabase.LoadAssetAtPath<AudioClip>(M + "Calm_Adventure.wav");
    }
}
#endif
