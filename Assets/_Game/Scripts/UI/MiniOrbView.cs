using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// D-0369, his "a mini shift orb indicator (not the battery) but maybe a scaled down version of the orb itself, it should
    /// look dark or greyed out when theres no charge in it and lit up and pulsing when it does have a charge": the shift
    /// core's own orb (Resources/FX/ShiftOrbVisual, the look every core wears) drawn small for the HUD. Two copies stand on a
    /// hidden stage far below the house, each seen by its own little camera into its own picture: LIT (its own glow and
    /// light, breathing) and SPENT (greyed, no glow, its light out, still). The status panel's shift row shows one picture per
    /// charge (PixelStatus.Orbs). The copies are made asleep and every script and sound is taken off before they wake (the
    /// core's hum, its bolts, its billboard stay on the real cores). One for the whole game, made the first time it is asked
    /// for and kept across scenes. Off: StatusHudSettings > Live Orbs.
    /// </summary>
    public sealed class MiniOrbView : MonoBehaviour
    {
        private const int Layer = 5;                                  // UI: no house camera draws it
        private static readonly Vector3 StageAt = new Vector3(0f, -9600f, 0f);
        private const int Pixels = 128;
        private static MiniOrbView _instance;
        private static bool _failed;

        private const float LitEvery = 1f / 12f, SpentEvery = 0.5f;   // D-0570: two whole cameras every frame cost 3 ms of it; the orb breathes just as well at 12 pictures a second
        private RenderTexture _lit, _spent;
        private Camera _litCam, _spentCam;
        private float _litAt, _spentAt;
        private Transform _litOrb, _spentOrb;
        private Light _litLight;
        private float _litLightBase;
        private Vector3 _litScale;

        public static Texture Lit => Get() != null ? _instance._lit : null;
        public static Texture Spent => Get() != null ? _instance._spent : null;

        private static MiniOrbView Get()
        {
            if (_instance != null || _failed) return _instance;
            var prefab = Resources.Load<GameObject>("FX/ShiftOrbVisual");
            if (prefab == null) { _failed = true; return null; }
            var go = new GameObject("Mini Orbs (D-0369)");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MiniOrbView>();
            _instance.Build(prefab);
            return _instance;
        }

        private void Build(GameObject prefab)
        {
            _litOrb = Copy(prefab, StageAt, out _lit, out _litLight, out _litCam);
            _spentOrb = Copy(prefab, StageAt + Vector3.right * 40f, out _spent, out Light spentLight, out _spentCam);
            if (_litLight != null) _litLightBase = _litLight.intensity;
            if (spentLight != null) spentLight.enabled = false;
            _litScale = _litOrb.localScale;
            // spent: the same orb in grey, no glow
            var block = new MaterialPropertyBlock();
            foreach (Renderer r in _spentOrb.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", new Color(0.32f, 0.3f, 0.38f, 1f));
                block.SetColor("_Color", new Color(0.32f, 0.3f, 0.38f, 1f));
                block.SetColor("_EmissionColor", Color.black);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>A sleeping copy of the orb, stripped to its looks, on the hidden stage, and its camera into a picture.</summary>
        private Transform Copy(GameObject prefab, Vector3 at, out RenderTexture picture, out Light light, out Camera cam)
        {
            var asleep = new GameObject("Asleep");
            asleep.SetActive(false);
            asleep.transform.SetParent(transform, false);
            GameObject orb = Instantiate(prefab, asleep.transform);
            foreach (MonoBehaviour mb in orb.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            foreach (AudioSource a in orb.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(a);
            foreach (Collider c in orb.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (Transform t in orb.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = Layer;
                if (t.name == "Bolts" || t.name == "Halo") t.gameObject.SetActive(false);   // the bolts burst and the halo turns to the house camera: not here
            }
            light = orb.GetComponentInChildren<Light>(true);
            if (light != null) { light.cullingMask = 1 << Layer; light.shadows = LightShadows.None; }
            orb.transform.SetParent(transform, false);
            orb.transform.position = at;
            Destroy(asleep);

            Bounds b = default; bool any = false;
            foreach (Renderer r in orb.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) b = new Bounds(at, Vector3.one);
            float size = Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.y));

            picture = new RenderTexture(Pixels, Pixels, 16, RenderTextureFormat.ARGB32) { name = "Mini orb" };
            var camGo = new GameObject("Mini orb camera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = b.center + Vector3.back * size * 3f;
            camGo.transform.rotation = Quaternion.identity;
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << Layer;
            cam.orthographic = true;
            cam.orthographicSize = size * 0.62f;
            cam.nearClipPlane = size * 0.5f; cam.farClipPlane = size * 6f;
            cam.targetTexture = picture;
            cam.depth = -50f;
            UniversalAdditionalCameraData look = cam.GetUniversalAdditionalCameraData();
            look.renderShadows = false; look.renderPostProcessing = false;
            look.requiresColorOption = look.requiresDepthOption = CameraOverrideOption.Off;
            return orb.transform;
        }

        private void Update()
        {
            if (_litOrb == null) return;
            float t = Time.unscaledTime;
            _litCam.enabled = t >= _litAt; if (t >= _litAt) _litAt = t + LitEvery;   // a picture keeps what was drawn last
            _spentCam.enabled = t >= _spentAt; if (t >= _spentAt) _spentAt = t + SpentEvery;
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            _litOrb.localScale = _litScale * (1f + 0.07f * breath);
            _litOrb.Rotate(Vector3.up, 50f * Time.unscaledDeltaTime, Space.World);
            if (_litLight != null) _litLight.intensity = _litLightBase * (0.75f + 0.5f * breath);
            if (_spentOrb != null) _spentOrb.Rotate(Vector3.up, 8f * Time.unscaledDeltaTime, Space.World);
        }

        private void OnDestroy()
        {
            if (_lit != null) _lit.Release();
            if (_spent != null) _spent.Release();
            if (_instance == this) _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; _failed = false; }
    }
}
