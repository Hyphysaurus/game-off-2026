using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// How a place feels to be in (D-0278): its fog, its ambient light, its sky and reflections, how far the view reaches.
    /// One asset a kind of place under Data/Atmosphere (House: the dark, fogless house of before Gaia; Garden: Gaia's daylight
    /// with a light fog so the mountains read). An AtmosphereZone names a profile; the AtmosphereDirector blends the zones'
    /// profiles by where the camera on the screen is. Change a value here and the place changes, nothing else to touch.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Atmosphere Profile", fileName = "AtmosphereProfile")]
    public sealed class AtmosphereProfile : ScriptableObject
    {
        [Header("Fog")]
        [Tooltip("Fog in this place at all.")] public bool fog;
        [Tooltip("Exponential Squared keeps the near clear and closes in fast past a distance.")] public FogMode fogMode = FogMode.ExponentialSquared;
        public Color fogColor = new Color(0.54f, 0.56f, 0.575f);
        [Tooltip("Exponential fogs: how thick. 0.0015 hides things past about 1000 units; 0.00035 lets the mountains show, softened.")] [Min(0f)] public float fogDensity = 0.00035f;
        [Tooltip("Linear fog only: where it starts and where it is whole.")] public float fogStart, fogEnd = 300f;

        [Header("Ambient light")]
        public AmbientMode ambientMode = AmbientMode.Trilight;
        [ColorUsage(false, true)] public Color skyColor = new Color(0.3f, 0.3f, 0.34f);
        [ColorUsage(false, true)] public Color equatorColor = new Color(0.24f, 0.22f, 0.2f);
        [ColorUsage(false, true)] public Color groundColor = new Color(0.12f, 0.1f, 0.09f);
        [Tooltip("Skybox ambient only: how strong.")] [Min(0f)] public float ambientIntensity = 1f;

        [Header("Sky and reflections")]
        [Tooltip("The sky material. Empty: the sky stays whatever it is.")] public Material skybox;
        [Range(0f, 1f)] public float reflectionIntensity = 0.2f;

        [Header("Grade (D-0285)")]
        [Tooltip("The post-processing this place wears (tonemapping, bloom, colour, vignette). The zones' maker hangs it on a global volume whose weight is this place's share, over the project's default look. Empty: the default look only, plus whatever the place's own volumes bring.")] public VolumeProfile grade;

        [Header("View")]
        [Tooltip("How far the camera on the screen draws here (its far clip), in world units.")] [Min(10f)] public float viewDistance = 1000f;
    }
}
