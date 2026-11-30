using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Scene-local landing feedback for the three authored BlanketFort cushions. Only render proxies move.</summary>
    [DisallowMultipleComponent]
    internal sealed class FortPillowLanding : MonoBehaviour
    {
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        // 30 Nov: the zones refactor (29 Nov) moved the fort from Room/Course/Downstairs to Environment/Zones/Downstairs;
        // the old path found nothing, so the cushions and the pennant had stopped. The new place first, the old as a fallback.
        private static readonly string[] FortPaths = { "Environment/Zones/Downstairs/BlanketFort", "Room/Course/Downstairs/BlanketFort" };
        private const float BindInterval = 1f;
        private const float FullImpactSpeed = 16f;
        private const float LightSquash = 0.035f;
        private const float HeavySquash = 0.085f;
        private const float SideSpread = 0.4f;
        private const float PressSeconds = 0.06f;
        private const float ReleaseSeconds = 0.26f;
        private const float RepeatSeconds = 0.2f;
        private const float QuietVolume = 0.22f;
        private const float StrongVolume = 0.38f;
        internal const float MinimumImpactSpeed = 3.5f;

        private static readonly string[] PillowNames = { "Green doorstep pillow", "Cushion nook", "Cushion nook backrest" };
        private readonly Dictionary<Collider, Pillow> _surfaces = new();
        private readonly List<Pillow> _pillows = new();
        private readonly List<FortPillowContact> _contacts = new();
        private readonly List<FirstPersonMode> _firstPersonModes = new();
        private float _nextBind;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBinding() => SceneManager.sceneLoaded -= OnSceneLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) BindScene(SceneManager.GetSceneAt(i));
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindScene(scene);

        /// <summary>The blanket fort in <paramref name="scene"/>, or null.</summary>
        internal static Transform FindFort(Scene scene)
        {
            foreach (string path in FortPaths) { Transform fort = Objectives.Resolve(scene, path); if (fort != null) return fort; }
            return null;
        }

        private static void BindScene(Scene scene)
        {
            if (!scene.isLoaded || scene.path != ScenePath) return;
            foreach (Transform fort in new[] { FindFort(scene) })
            {
                if (fort != null && !fort.TryGetComponent(out FortPillowLanding _))
                    fort.gameObject.AddComponent<FortPillowLanding>();
            }
        }

        private void Awake()
        {
            foreach (string pillowName in PillowNames)
            {
                Transform root = transform.Find(pillowName);
                if (root == null || !root.TryGetComponent(out MeshCollider surface) || surface.isTrigger) continue;
                MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length != 1 || !renderers[0].TryGetComponent(out MeshFilter filter) ||
                    filter.sharedMesh == null || filter.sharedMesh != surface.sharedMesh) continue;

                var pillow = new Pillow(renderers[0], filter.sharedMesh);
                _surfaces.Add(surface, pillow);
                _pillows.Add(pillow);
            }
            if (_pillows.Count == 0) enabled = false;
        }

        private void Start() => BindPlayers();

        private void BindPlayers()
        {
            _contacts.RemoveAll(contact => contact == null);
            _firstPersonModes.RemoveAll(mode => mode == null);
            _nextBind = Time.unscaledTime + BindInterval;
            foreach (PlayerMotor motor in FindObjectsByType<PlayerMotor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (motor.gameObject.scene != gameObject.scene) continue;
                BindContact(motor.gameObject, motor, null);
                if (motor.TryGetComponent(out FirstPersonMode mode) && !_firstPersonModes.Contains(mode))
                    _firstPersonModes.Add(mode);
            }
        }

        private void BindContact(GameObject body, PlayerMotor motor, FirstPersonBody firstPerson)
        {
            if (body.TryGetComponent(out FortPillowContact _)) return;
            var contact = body.AddComponent<FortPillowContact>();
            contact.Bind(this, motor, firstPerson);
            _contacts.Add(contact);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= _nextBind) BindPlayers();
            foreach (FirstPersonMode mode in _firstPersonModes)
            {
                if (mode == null || mode.gameObject.scene != gameObject.scene) continue;
                FirstPersonBody body = mode.Body;
                if (body != null && !body.Riding && body.gameObject.scene == gameObject.scene)
                    BindContact(body.gameObject, null, body);
            }
            foreach (Pillow pillow in _pillows) pillow.Tick(Time.time);
        }

        private void OnDisable()
        {
            foreach (Pillow pillow in _pillows) pillow.ResetFeedback();
        }

        private void OnDestroy()
        {
            foreach (FortPillowContact contact in _contacts)
            {
                if (contact == null) continue;
                contact.enabled = false;
                Destroy(contact);
            }
            foreach (Pillow pillow in _pillows) pillow.Dispose();
        }

        /// <summary>Play feedback only when the best supporting contact is one of this fort's existing colliders.</summary>
        internal void Land(Collider support, float speed)
        {
            if (!isActiveAndEnabled || support == null || speed < MinimumImpactSpeed ||
                !_surfaces.TryGetValue(support, out Pillow pillow)) return;
            pillow.Land(Mathf.InverseLerp(MinimumImpactSpeed, FullImpactSpeed, speed), Time.time);
        }

        private sealed class Pillow
        {
            private readonly MeshRenderer _original;
            private readonly Mesh _mesh;
            private readonly Vector3 _bottom;
            private MeshRenderer _proxy;
            private GameObject _soundObject;
            private AudioSource _source;
            private float _pressedAt = float.NegativeInfinity;
            private float _amount;
            private float _startingCompression;
            private int _nextClip;
            private bool _showingProxy;

            private bool OriginalVisible => _original != null && _original.enabled && _original.gameObject.activeInHierarchy;

            internal Pillow(MeshRenderer original, Mesh mesh)
            {
                _original = original;
                _mesh = mesh;
                Bounds bounds = mesh.bounds;
                _bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }

            internal void Land(float strength, float now)
            {
                if (!OriginalVisible || now - _pressedAt < RepeatSeconds ||
                    (!_showingProxy && _original.forceRenderingOff)) return;
                if (_proxy == null) MakeProxy();
                // A second landing during recovery presses from the current shape, without a pop.
                _startingCompression = _showingProxy ? Compression(now) : 0f;
                _amount = Mathf.Max(_startingCompression, Mathf.Lerp(LightSquash, HeavySquash, strength));
                _pressedAt = now;
                _original.forceRenderingOff = true;
                _proxy.enabled = true;
                _showingProxy = true;
                Tick(now);
                PlayRustle(strength);
            }

            internal void Tick(float now)
            {
                if (!_showingProxy) return;
                if (!OriginalVisible || _proxy == null || now - _pressedAt >= PressSeconds + ReleaseSeconds)
                {
                    Restore();
                    return;
                }
                float squash = Compression(now);
                float spread = 1f + squash * SideSpread;
                Vector3 scale = new Vector3(spread, 1f - squash, spread);
                _proxy.transform.localScale = scale;
                _proxy.transform.localPosition = _bottom - Vector3.Scale(_bottom, scale);
            }

            private float Compression(float now)
            {
                float age = now - _pressedAt;
                return age < PressSeconds
                    ? Mathf.SmoothStep(_startingCompression, _amount, age / PressSeconds)
                    : Mathf.SmoothStep(_amount, 0f, (age - PressSeconds) / ReleaseSeconds);
            }

            private void MakeProxy()
            {
                var visual = new GameObject("Fort pillow render only") { layer = _original.gameObject.layer };
                visual.transform.SetParent(_original.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _proxy = visual.AddComponent<MeshRenderer>();
                _proxy.enabled = false;
                _proxy.sharedMaterials = _original.sharedMaterials;
                _proxy.shadowCastingMode = _original.shadowCastingMode;
                _proxy.receiveShadows = _original.receiveShadows;
                _proxy.lightProbeUsage = _original.lightProbeUsage;
                _proxy.reflectionProbeUsage = _original.reflectionProbeUsage;
                _proxy.probeAnchor = _original.probeAnchor;
                _proxy.renderingLayerMask = _original.renderingLayerMask;
            }

            private void PlayRustle(float strength)
            {
                MeleeFeelSettings settings = MeleeFeelSettings.Load();
                AudioClip[] clips = settings.hitFeather;
                if (settings.soundVolume <= 0f || clips == null || clips.Length == 0) return;
                AudioClip clip = clips[_nextClip];
                _nextClip = (_nextClip + 1) % clips.Length;
                if (clip == null) return;
                if (_soundObject == null)
                {
                    _soundObject = new GameObject("Fort pillow rustle");
                    _soundObject.transform.SetParent(_original.transform, false);
                    _soundObject.transform.localPosition = _mesh.bounds.center;
                }
                PieceSound.Play(_soundObject, ref _source, clip, settings.soundVolume * Mathf.Lerp(QuietVolume, StrongVolume, strength));
            }

            private void Restore()
            {
                if (!_showingProxy) return;
                if (_original != null) _original.forceRenderingOff = false;
                if (_proxy != null) _proxy.enabled = false;
                _showingProxy = false;
            }

            internal void ResetFeedback()
            {
                Restore();
                _pressedAt = float.NegativeInfinity;
                _amount = 0f;
                if (_source != null) _source.Stop();
            }

            internal void Dispose()
            {
                ResetFeedback();
                if (_proxy != null) Destroy(_proxy.gameObject);
                if (_soundObject != null) Destroy(_soundObject);
            }
        }
    }
}
