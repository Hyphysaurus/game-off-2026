using UnityEngine;

namespace ShiftJam
{
    /// <summary>What flying looks like (D-0573): the air rushing past on the paper plane, the parachute, the grappling hook, a rope and in a
    /// long fall. One asset: Resources/AirFx. Every part is off at 0. OFF SWITCH: On.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Air Fx", fileName = "AirFx")]
    public sealed class AirFxSettings : ScriptableObject
    {
        public bool on = true;
        [Header("Ribbons of wind, drawn in the air as the toy goes by; some of them curl")]
        [Range(0f, 1f)] public float ribbons = 0.75f;
        [Range(0f, 1f), Tooltip("How many of them curl.")] public float curls = 0.4f;
        [Tooltip("Own units (the toy is 1.8 tall).")] public float ribbonWidth = 0.09f;
        [Tooltip("Seconds between two of them, going slow and at full speed.")] public Vector2 ribbonEvery = new Vector2(0.34f, 0.055f);
        [Header("Streaks round the edge of the screen, near full speed")]
        [Range(0f, 1f)] public float streaks = 0.32f;
        [Header("A ring, as something opens, bites or dives")]
        [Range(0f, 1f)] public float ring = 0.7f;
        [Header("Scraps of paper off the plane")]
        public int bitsOpen = 16, bitsFold = 7, bitsDive = 3;
        [Header("Looks")]
        [Tooltip("Soft and see-through (the wing tips' trail).")] public Material ribbonMaterial;
        public Material bitMaterial;
        [ColorUsage(false, true)] public Color air = new Color(1f, 1f, 1f);
        public Color spark = new Color(1f, 0.84f, 0.45f);

        private static AirFxSettings _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;
        public static AirFxSettings Load() { if (_loaded == null) _loaded = Resources.Load<AirFxSettings>("AirFx"); return _loaded != null && _loaded.on ? _loaded : null; }
    }
}
