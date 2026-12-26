using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0610, his "special items like the hookshot ... should have a HUD display icon", "hook shot and parachutes must be equipped to
    /// use": the item slot's rule, pictures and words. One asset, Resources/ItemSlot. The words are placeholders, his to rewrite.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Item Slot Settings", fileName = "ItemSlot")]
    public sealed class ItemSlotSettings : ScriptableObject
    {
        [Tooltip("OFF SWITCH: unticked, the hook and the parachute both work all the time, as before, and there is no slot on the screen.")] public bool mustEquip = true;
        [Tooltip("A hook just found goes straight into the slot.")] public bool newHookGoesIn = true;

        [Header("Pictures")]
        public Texture2D parachute;
        public Texture2D hook, plane;

        [Header("Words (placeholders)")]
        [Tooltip("In small letters at the foot of the slot. {0} = the key.")] public string swapNote = "{0} swap";
        [Tooltip("The same on a pad, where it is the D-pad held down.")] public string swapNotePad = "hold down";
        [Tooltip("The key of the thing that is not in the slot, pressed in the air. {0} = the key, {1} = the thing.")] public string notWorn = "<b>{0}</b> puts the {1} in your slot.";
        public string parachuteName = "parachute", hookName = "hook";
        [Tooltip("On the big AIRBORNE card, when the parachute is not in the slot.")] public string airborneSwap = "Get the parachute";
        [Tooltip("Seconds between two of those lines.")] [Min(0f)] public float notWornEvery = 15f;

        [Header("Feel")]
        [Tooltip("Seconds of the slot's pop when what is in it changes, and how much bigger.")] [Min(0.01f)] public float popSeconds = 0.18f;
        [Min(0f)] public float popSwell = 0.22f;
        [Tooltip("Seconds and pixels of its shake when the key does nothing.")] [Min(0.01f)] public float shakeSeconds = 0.3f;
        [Min(0f)] public float shakePixels = 9f;

        private static ItemSlotSettings _loaded;
        /// <summary>The project's settings (a default when the asset is missing).</summary>
        public static ItemSlotSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ItemSlotSettings>("ItemSlot");
            if (_loaded == null) _loaded = CreateInstance<ItemSlotSettings>();
            return _loaded;
        }
    }
}
