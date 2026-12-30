using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// A clear gold edge around the object E will use. Its thickness is in screen pixels, so a tiny switch remains
    /// readable at life size. Draws only for this player's camera and keeps the room's depth test: no outlines through
    /// walls, no changed materials or layers on the object, and no effect on the other player's view.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)]
    public sealed class InteractionOutline : MonoBehaviour
    {
        private static readonly int ColourId = Shader.PropertyToID("_OutlineColor");
        private static readonly int WidthId = Shader.PropertyToID("_OutlinePixels");
        private const int MaxParts = 16, MaxSurfaces = 24, MaxSkinnedParts = 4;

        private sealed class Part
        {
            public Renderer source;
            public Mesh mesh;
            public SkinnedMeshRenderer skin;
            public Mesh baked;
            public bool[] solid;
        }

        private Interactor _interactor;
        private PlayerInput _input;
        private PickupGuide _guide;
        private Camera _camera;
        private Transform _target;
        private Material _ink, _gold;
        private bool _loaded; private float _since;
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Part> _parts = new List<Part>();

        private void Awake()
        {
            _interactor = GetComponent<Interactor>();
            _input = GetComponent<PlayerInput>();
        }

        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            Clear();
            if (_ink != null) Destroy(_ink);
            if (_gold != null) Destroy(_gold);
        }

        private void LateUpdate()
        {
            Transform target = Chosen();
            if (_guide == null) _guide = GetComponent<PickupGuide>();
            if (target == null && _guide != null && _guide.VisibleTarget != null) target = _guide.VisibleTarget.Visual;
            if (target != null && target.TryGetComponent(out InteractionVisualTarget proxy) && proxy.Visual != null) target = proxy.Visual;
            if (target == null) { if (_target != null || _parts.Count > 0) Clear(); return; }
            if (_camera == null) _camera = PlayerSlot.ViewFor(this);
            if (_camera == null || !_camera.isActiveAndEnabled) return;
            if (target != _target) Track(target);
            if (_parts.Count == 0 || !LoadMaterials()) return;

            bool kid = _interactor.Shifter != null && _interactor.Shifter.Size == ShiftSize.Kid;
            float width = kid ? 4.5f : 3f;
            if (!PlayerOptions.StrongOutline) width *= 0.6f;
            width *= 1f + 1.1f * Mathf.Pow(1f - Mathf.Clamp01((Time.unscaledTime - _since) / 0.22f), 2f);   // D-0661: a thick edge that settles, so the eye catches what was chosen
            _gold.SetFloat(WidthId, width);
            _ink.SetFloat(WidthId, width + 1.75f);
            int surfaces = 0;
            foreach (Part part in _parts)
            {
                if (surfaces >= MaxSurfaces) break;
                Renderer source = part.source;
                if (source == null || !source.enabled || source.forceRenderingOff || !source.gameObject.activeInHierarchy) continue;
                if ((_camera.cullingMask & (1 << source.gameObject.layer)) == 0) continue;
                Mesh mesh = part.mesh;
                if (part.skin != null)
                {
                    part.skin.BakeMesh(part.baked, true);   // with its scale taken out: the matrix below puts it on, once
                    mesh = part.baked;
                }
                if (mesh == null) continue;
                Matrix4x4 matrix = source.localToWorldMatrix;
                for (int sub = 0; sub < mesh.subMeshCount && surfaces < MaxSurfaces; sub++, surfaces++)
                {
                    if (part.solid != null && !part.solid[sub]) continue;
                    Graphics.DrawMesh(mesh, matrix, _ink, source.gameObject.layer, _camera, sub, null,
                        ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                    Graphics.DrawMesh(mesh, matrix, _gold, source.gameObject.layer, _camera, sub, null,
                        ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                }
            }
        }

        private Transform Chosen()
        {
            if (_interactor != null && _interactor.Shifter != null && _interactor.Shifter.Shifting) return null;
            if (_interactor == null || _input == null || !_input.isActiveAndEnabled || Time.timeScale <= 0f ||
                PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen || GameFlow.ShowingCard ||
                GameMode.Current == GameMode.Mode.Build || Grabbable.Holds(gameObject)) return null;
            if (GameMode.Current == GameMode.Mode.FirstPerson)
            {
                var first = FirstPersonMode.Active;
                if (first == null || first.Body == null || first.Body.Owner != transform) return null;
                var hands = first.Body.GetComponent<PhysicsGrabber>();
                return hands != null && hands.isActiveAndEnabled ? hands.TargetTransform : null;
            }
            if (!_interactor.isActiveAndEnabled) return null;
            var grab = _interactor.Grab;
            if (grab != null && grab.isActiveAndEnabled)
            {
                if (grab.Holding) return null;
                if (grab.TargetTransform != null) return grab.TargetTransform;
            }
            var target = _interactor.Target;
            return !(target is IHintOnly) && target is Component part && part != null ? part.transform : null;
        }

        private void Track(Transform target)
        {
            Clear();
            _target = target; _since = Time.unscaledTime;
            target.GetComponentsInChildren(false, _renderers);
            int skinnedParts = 0;
            foreach (Renderer source in _renderers)
            {
                if (_parts.Count >= MaxParts) break;
                // Glints, labels, smoke and trails do not describe the solid object's silhouette. Transparent
                // decorations also have no depth surface to mask an inverted hull and would become a solid blob.
                if (!(source is MeshRenderer) && !(source is SkinnedMeshRenderer)) continue;
                if (source.GetComponent<TMPro.TMP_Text>() != null) continue;
                source.GetSharedMaterials(_materials);
                bool solid = false;
                foreach (Material material in _materials)
                    if (material != null && material.renderQueue <= 2500) { solid = true; break; }
                if (!solid) continue;
                if (source is SkinnedMeshRenderer skin && skin.sharedMesh != null)
                {
                    if (skinnedParts >= MaxSkinnedParts) continue;
                    var baked = new Mesh { name = "Interaction outline", hideFlags = HideFlags.HideAndDontSave };
                    baked.MarkDynamic();
                    _parts.Add(new Part { source = source, skin = skin, baked = baked, solid = SolidSurfaces(skin.sharedMesh.subMeshCount) });
                    skinnedParts++;
                }
                else
                {
                    var filter = source.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                        _parts.Add(new Part { source = source, mesh = filter.sharedMesh, solid = SolidSurfaces(filter.sharedMesh.subMeshCount) });
                }
            }
            _renderers.Clear();
            _materials.Clear();
        }

        private bool LoadMaterials()
        {
            if (_loaded) return _gold != null && _ink != null;
            _loaded = true;
            // The Resources asset keeps its shader in a player build; Shader.Find alone can be stripped.
            Material template = Resources.Load<Material>("InteractionOutline");
            if (template == null) return false;
            _ink = new Material(template) { name = "Interaction outline edge", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3001 };
            _gold = new Material(template) { name = "Interaction outline gold", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3002 };
            _ink.SetColor(ColourId, new Color(0.09f, 0.055f, 0.14f, 1f));
            _gold.SetColor(ColourId, new Color(1f, 0.78f, 0.18f, 1f));
            return true;
        }

        private bool[] SolidSurfaces(int count)
        {
            var solid = new bool[count];
            for (int i = 0; i < count; i++)
            {
                Material material = _materials.Count > 0 ? _materials[Mathf.Min(i, _materials.Count - 1)] : null;
                solid[i] = material != null && material.renderQueue <= 2500;
            }
            return solid;
        }

        private void Clear()
        {
            foreach (Part part in _parts) if (part.baked != null) Destroy(part.baked);
            _parts.Clear();
            _target = null;
        }
    }
}
