using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Each area's own sound (D-0314, his "soft visual and sound polish"): a music track and an ambience bed for each zone
    /// on ObjectiveSet > Zones, and now and then a short sound over the bed (birds in the garden). CourseAudio reads it:
    /// the zone the player is in picks the track (crossfaded as before, and taken up again where it was left when the
    /// player comes back) and the bed (faded across). An area missing here, or with no clip, keeps the house's own track
    /// and bed (CourseSounds). Lives at Resources/AreaSounds; without the asset nothing changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Area Sound Settings", fileName = "AreaSounds")]
    public sealed class AreaSoundSettings : ScriptableObject
    {
        public const string ResourcePath = "AreaSounds";

        /// <summary>D-0553: one track of a rotation, with its own volume (the packs are not equally loud).</summary>
        [System.Serializable]
        public sealed class Song { public AudioClip clip; [Range(0f, 1f)] public float volume = 0.3f; }

        /// <summary>D-0553: a part of a zone with its own sound (the kitchen in Downstairs, the woods in the garden): a box in the world.</summary>
        [System.Serializable]
        public sealed class Part
        {
            [Tooltip("The zone it is in (its id on ObjectiveSet > Zones).")] public string inZone = "";
            [Tooltip("World units: middle and size.")] public Vector3 middle, size = Vector3.one * 100f;
            [Tooltip("Its sound. Its zone name here is only a label, different from every other.")] public Area sound = new Area();
        }

        [System.Serializable]
        public sealed class Area
        {
            [Tooltip("The zone's id on ObjectiveSet > Zones (bedroom, hallway, playroom, wardrobe, window, garden, downstairs).")]
            public string zone = "";
            [Tooltip("The area's track. Empty = the house's track (CourseSounds > Music).")]
            public AudioClip music;
            [Range(0f, 1f)] public float musicVolume = 0.4f;
            [Tooltip("D-0553: more tracks for this area. They take turns with Music, with a quiet moment between (Quiet, below).")]
            public Song[] more = new Song[0];
            [Tooltip("The area's ambience bed. Empty = the house's (CourseSounds > Ambience).")]
            public AudioClip ambience;
            [Range(0f, 1f)] public float ambienceVolume = 0.5f;
            [Tooltip("Short sounds played now and then over the bed, one picked at random each time (birds). Empty = none.")]
            public AudioClip[] sprinkles = new AudioClip[0];
            [Range(0f, 1f)] public float sprinkleVolume = 0.35f;
            [Tooltip("Seconds between two of them: a random time between these.")]
            public Vector2 sprinkleGap = new Vector2(6f, 14f);
        }

        [Tooltip("Off: one track and one bed everywhere, as before.")]
        public bool on = true;
        [Min(0f), Tooltip("Seconds the bed takes to fade across when the area changes.")]
        public float ambienceFade = 1.5f;
        [Tooltip("A track left and come back to plays on from where it was (else from its start).")]
        public bool resumeTracks = true;
        public Area[] areas = new Area[0];

        [Header("Taking turns (D-0553)")]
        [Tooltip("Parts of zones with their own sound. The smallest box the player is in counts.")] public Part[] parts = new Part[0];
        [Tooltip("Seconds of quiet between two tracks of an area (a random time between these): only the room is heard.")] public Vector2 quiet = new Vector2(8f, 20f);
        [Min(0f), Tooltip("An area's track fades out over its last seconds.")] public float songEnd = 2.5f;
        [Tooltip("Music while the player sits at a mini game (not the game book), taking turns without a quiet moment. Empty = the room's music goes on.")] public Song[] miniGames = new Song[0];

        private static AreaSoundSettings _loaded;

        /// <summary>The asset, or an empty copy (nothing changes) when there is none.</summary>
        public static AreaSoundSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<AreaSoundSettings>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<AreaSoundSettings>();
            return _loaded;
        }

        /// <summary>D-0553: the part of <paramref name="zone"/> at a place, else the zone's own area, or null.</summary>
        public Area At(string zone, Vector3 at)
        {
            if (!on || string.IsNullOrEmpty(zone)) return null;
            Area best = null; float least = float.MaxValue;
            if (parts != null) foreach (Part p in parts)
            {
                if (p == null || p.inZone != zone || p.sound == null || !new Bounds(p.middle, p.size).Contains(at)) continue;
                float big = p.size.x * p.size.y * p.size.z; if (big < least) { least = big; best = p.sound; }
            }
            return best ?? For(zone);
        }

        /// <summary>The area for <paramref name="zone"/>, or null.</summary>
        public Area For(string zone)
        {
            if (!on || string.IsNullOrEmpty(zone) || areas == null) return null;
            foreach (Area a in areas) if (a != null && a.zone == zone) return a;
            return null;
        }
    }
}
