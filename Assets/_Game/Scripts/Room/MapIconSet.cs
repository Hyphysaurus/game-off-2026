using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>What the house map marks with a small icon (D-0394). The map finds them by their own components.</summary>
    public enum MapIconKind { Fan, JumpPad, Portal, Switch, Shift, Rope }

    /// <summary>
    /// The house map's icons: for each kind, a name for the legend, a colour, and either a sprite (his Aseprite art) or,
    /// with no sprite, one letter on a round chip. One asset, Resources/Map/MapIcons (Shift Jam > Traversal > Land Map
    /// Rooms makes it). A kind missing from the list shows its built-in chip.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Map Icon Set", fileName = "MapIcons")]
    public sealed class MapIconSet : ScriptableObject
    {
        public const string ResourcePath = "Map/MapIcons";

        [Serializable]
        public sealed class Entry
        {
            public MapIconKind kind;
            [Tooltip("Its name in the map's legend.")] public string label = "";
            [Tooltip("Shown on the chip when there is no sprite. One letter.")] public string letter = "";
            public Color colour = Color.white;
            [Tooltip("His icon. Empty: the letter on a round chip.")] public Sprite sprite;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public static MapIconSet Load() => Resources.Load<MapIconSet>(ResourcePath);

        /// <summary>The entry for a kind: this asset's, else the built-in one.</summary>
        public Entry For(MapIconKind kind)
        {
            for (int i = 0; i < entries.Count; i++) if (entries[i] != null && entries[i].kind == kind) return entries[i];
            return Default(kind);
        }

        public static Entry Default(MapIconKind kind)
        {
            switch (kind)
            {
                case MapIconKind.Fan: return new Entry { kind = kind, label = "Fan", letter = "F", colour = new Color32(0x73, 0xF1, 0xFF, 0xFF) };
                case MapIconKind.JumpPad: return new Entry { kind = kind, label = "Jump pad", letter = "J", colour = new Color32(0xFF, 0x72, 0xCC, 0xFF) };
                case MapIconKind.Portal: return new Entry { kind = kind, label = "Portal", letter = "P", colour = new Color32(0xCF, 0xC3, 0xF2, 0xFF) };
                case MapIconKind.Switch: return new Entry { kind = kind, label = "Switch", letter = "S", colour = new Color32(0xFF, 0xA6, 0x4D, 0xFF) };
                case MapIconKind.Shift: return new Entry { kind = kind, label = "Shift core", letter = "C", colour = new Color32(0xF5, 0xC8, 0x4C, 0xFF) };
                default: return new Entry { kind = kind, label = "Rope", letter = "R", colour = new Color32(0xA8, 0xE0, 0x7A, 0xFF) };
            }
        }

        /// <summary>Adds the built-in entry for each kind this asset does not list yet. True when it added any.</summary>
        public bool FillDefaults()
        {
            bool added = false;
            foreach (MapIconKind kind in Enum.GetValues(typeof(MapIconKind)))
            {
                bool has = false;
                for (int i = 0; i < entries.Count; i++) if (entries[i] != null && entries[i].kind == kind) has = true;
                if (!has) { entries.Add(Default(kind)); added = true; }
            }
            return added;
        }
    }
}
