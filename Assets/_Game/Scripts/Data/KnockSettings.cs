using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What a loose thing sounds like when it is dropped, thrown, kicked or run into (D-0597): balls bounce, cushions and bears are soft, books
    /// flop, tins ring, the rest is a wooden or a plastic toy. A big one is deeper, a hard knock louder. Knocks plays them; edit the
    /// numbers on Resources/Knocks.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Knocks", fileName = "Knocks")]
    public sealed class KnockSettings : ScriptableObject
    {
        /// <summary>One knock out of a clip: many of the pack's hold several bounces.</summary>
        [Serializable]
        public struct Bit { public AudioClip clip; [Tooltip("Where in the clip it starts, and how long it lasts; 0: to its end.")] public float from, seconds; }

        [Serializable]
        public sealed class Kind
        {
            public string name = "Toy";
            [Tooltip("Parts of the thing's own name (or its material's). The first kind that fits is taken; the last one stands for everything else.")] public string[] words = new string[0];
            public Bit[] bits = new Bit[0];
            [Range(0f, 1f)] public float volume = 0.5f;
            public float pitch = 1f;
        }

        [Tooltip("OFF SWITCH: unticked, loose things are silent again.")] public bool on = true;
        [Range(0f, 1f)] public float volume = 0.7f;
        [Tooltip("The kinds, in this order.")] public Kind[] kinds = new Kind[0];
        [Tooltip("How hard it must be to be heard, and from where on it is as loud as it gets (units a second; a toy runs 12).")] public float soft = 5f, hard = 60f;
        [Tooltip("Pitch of a thing one unit big and of one as big as a chair.")] public float smallPitch = 1.18f, bigPitch = 0.78f;
        [Tooltip("Seconds until the same thing is heard again, and how many of all things at once.")] public float wait = 0.11f;
        public int atOnce = 6;
        [Tooltip("How far a knock of a small and of a big thing is heard, units.")] public float reachSmall = 60f, reachBig = 260f;
        [Tooltip("The first seconds of a scene, while everything settles, are silent.")] public float quietStart = 5f;

        public static KnockSettings Load() { var s = Resources.Load<KnockSettings>("Knocks"); return s != null && s.on && s.kinds.Length > 0 ? s : null; }
    }
}
