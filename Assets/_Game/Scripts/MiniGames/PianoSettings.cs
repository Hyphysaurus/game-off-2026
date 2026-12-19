using UnityEngine;

namespace ShiftJam
{
    /// <summary>The floor piano's tunes, numbers and words (D-0451). Words are placeholders.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Floor Piano Settings")]
    public sealed class PianoSettings : ScriptableObject
    {
        public const string ResourceName = "PianoSettings";
        [Tooltip("The off switch: the keys stay silent.")] public bool on = true;
        public bool online;
        public string star = "floor-piano";

        [System.Serializable]
        public struct Tune
        {
            public string name;
            [Tooltip("C D E F G A B and c (the high one); each - holds the note one beat more.")] public string notes;
            [Tooltip("Seconds to walk it at toy size.")] public float seconds;
        }
        [Tooltip("Old tunes that belong to nobody. All of them in one go win the star.")]
        public Tune[] tunes =
        {
            new Tune { name = "Frère Jacques", notes = "C D E C C D E C E F G- E F G-", seconds = 32f },
            new Tune { name = "London Bridge", notes = "G A G F E F G- D E F- E F G- G A G F E F G- D- G- E C-", seconds = 48f },
            new Tune { name = "Twinkle, Twinkle", notes = "C C G G A A G- F F E E D D C-", seconds = 40f },
        };

        [Header("Play")]
        [Tooltip("Beats a minute when the piano plays the tune itself.")] public float tempo = 168f;
        [Tooltip("Higher over a key than this (times the size) is in the air: the next landing plays again.")] public float air = 0.35f;
        public float sink = 0.22f;

        [Header("Words")]
        public string prompt = "Play a tune";
        public string title = "{0}   Note {1} of {2}   Tune {3} of {4}";
        public string keys = "Step on the lit key. The same key twice: hop.  <color=#8FE3FF>Walk away</color> to stop";
        public string listen = "{0}", next = "Next: {0}";
        public string late = "Out of time.";
        public string starHint = "Tunes: {0}. All {1} in one go win a star.";
        public string all = "All {0} tunes played.";

        [Header("Sounds")]
        [Tooltip("The lowest C; the other keys play it higher.")] public CourseSounds.Cue note = new CourseSounds.Cue(null, 0.8f);
        public CourseSounds.Cue done = new CourseSounds.Cue(null, 0.7f);
        public CourseSounds.Cue lost = new CourseSounds.Cue(null, 0.6f);

        private static PianoSettings _loaded;
        public static PianoSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<PianoSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<PianoSettings>();
            return _loaded;
        }

        /// <summary>The tune's keys (0 is the low C, 7 the high one) and how many beats each lasts.</summary>
        public static (int Key, int Beats)[] Read(string notes)
        {
            var read = new System.Collections.Generic.List<(int, int)>(); const string Names = "CDEFGABc";
            foreach (char c in notes ?? "")
            {
                int key = Names.IndexOf(c); if (key >= 0) read.Add((key, 1));
                else if (c == '-' && read.Count > 0) read[read.Count - 1] = (read[read.Count - 1].Item1, read[read.Count - 1].Item2 + 1);
            }
            return read.ToArray();
        }
    }
}
