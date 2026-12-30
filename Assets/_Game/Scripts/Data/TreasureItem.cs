using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// One thing a treasure chest can hold: its words, the model held up, the chest it comes in and its sound. A new item
    /// is a new asset in Resources/Treasure (the file's name is its console name); only a new KIND of tool needs code.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Treasure Item", fileName = "item")]
    public sealed class TreasureItem : ScriptableObject
    {
        public const string Folder = "Treasure";

        public enum Grants { Nothing, Hook, PaperPlane, SpringShoes, Jetpack, Skates }

        [Header("The card")]
        public string title = "New item";
        [TextArea] public string line = "What it does.";
        [Tooltip("The key on the card, keyboard and pad.")] public string key = "E";
        public string padKey = "X";

        [Header("What it gives")]
        public Grants grants = Grants.Nothing;

        [Header("Looks")]
        [Tooltip("Held over the head. Only its meshes are used: scripts and colliders are taken off the copy.")] public GameObject model;
        [Tooltip("The model's widest side, in the toy's heights.")] public float modelSize = 0.55f;
        public GameObject chest;
        [Tooltip("The chest's widest side, in the toy's heights.")] public float chestSize = 1.1f;
        public Color light = new Color(1f, 0.86f, 0.45f);

        [Header("Sound")]
        [Tooltip("Played as the item rises. Empty = the menu's win sound.")] public AudioClip fanfare;
        [Range(0f, 1f)] public float fanfareVolume = 0.8f;

        [Header("Timing (real seconds)")]
        [Min(0.1f)] public float lidAt = 0.8f;
        [Min(0.1f)] public float lidSeconds = 1.2f;
        [Min(0.1f)] public float riseAt = 2.1f;
        [Min(0.1f)] public float cardAt = 2.9f;
    }
}
