using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A soft light on the player's own model (D-0324, his "at start, the lighting still feels a bit off, character model
    /// looks really dark"). The bedroom starts dark on purpose (D-0214); this lifts only the character: a point light set
    /// between this PC's camera and the player's chest (so it lights the side we see), its reach following the player's
    /// size, lighting nothing but the player (URP rendering layer Fill Layer: the light's mask is that one bit, and the
    /// player's renderers get the bit added). The Ember (over the head, D-0316) still lights round the toy in the dark.
    /// Made by itself for every player once a scene has loaded; numbers here (no asset: they are few and his to nudge).
    /// </summary>
    public sealed class CharacterFill : MonoBehaviour
    {
        public const int FillLayer = 2;   // URP rendering layer bit: 0 Default, 1 Cave Shade, 2 the character's fill

        [SerializeField, Tooltip("Off: no fill light (the character as lit by the room alone).")] private bool on = true;
        [SerializeField, Min(0f)] private float intensity = 1.6f;
        [SerializeField, Tooltip("Its reach in the player's heights (1.8 at toy size).")] private float reach = 4f;
        [SerializeField, Tooltip("How far toward the camera from the chest, in the player's heights.")] private float towardCamera = 1.1f;
        [SerializeField] private Color colour = new Color(1f, 0.92f, 0.82f);

        private Light _light;
        private Shifter _shifter;
        private float _maskAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded;
            Give();
        }

        private static void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Give();

        private static void Give()
        {
            foreach (PlayerBody body in FindObjectsByType<PlayerBody>(FindObjectsSortMode.None))
                if (body.GetComponent<CharacterFill>() == null) body.gameObject.AddComponent<CharacterFill>();
        }

        private void Awake()
        {
            _shifter = GetComponent<Shifter>();
            var go = new GameObject("Character Fill (D-0324)");
            go.transform.SetParent(transform, false);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.color = colour;
            _light.renderingLayerMask = 1 << FillLayer;
        }

        private void OnDisable() { if (_light != null) _light.enabled = false; }

        private void LateUpdate()
        {
            if (_light == null) return;
            Camera cam = PlayerSlot.ViewFor(this);
            _light.enabled = on && cam != null && cam.isActiveAndEnabled;
            if (!_light.enabled) return;
            float scale = _shifter != null ? Mathf.Max(1e-3f, _shifter.Scale) : 1f;
            float tall = ZoneBox.BodyHeight * scale;
            Vector3 chest = transform.position + Vector3.up * tall * 0.6f;
            Vector3 toCam = cam.transform.position - chest;
            if (toCam.sqrMagnitude < 1e-6f) toCam = -transform.forward;
            _light.transform.position = chest + toCam.normalized * Mathf.Min(towardCamera * tall, toCam.magnitude * 0.8f);
            _light.range = reach * tall;
            _light.intensity = intensity;
            // the player's renderers carry the fill's bit (looked at again now and then: a body swap, a held gun)
            if (Time.unscaledTime >= _maskAt)
            {
                _maskAt = Time.unscaledTime + 1f;
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                    if (!(r is ParticleSystemRenderer)) r.renderingLayerMask |= 1u << FillLayer;
            }
        }
    }
}
