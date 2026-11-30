using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Art = Artifice;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>One short, disposable visual stand-in for a seated prize. Never owns or moves the real toy.</summary>
    internal sealed class ClawPrizeShelfReveal
    {
        private const int VertexBudget = 16000;
        private const int IndexBudget = 48000;
        private const int PieceBudget = 96;
        private const float MinHeight = 0.01f;
        private const float MaxRevealSeconds = 0.45f;
        private const float StaggerMultiplier = 0.20f;
        private const float FlightMultiplier = 0.36f;
        private const float DistanceMultiplier = 0.10f;
        private const float SpinMultiplier = 0.04f;

        private readonly List<Renderer> _originals = new List<Renderer>();
        private readonly List<Mesh> _snapshots = new List<Mesh>();
        private BuildFxSettings _settings;
        private GameObject _proxy;
        private Art.Artificer _art;
        private Art.BuildData _cut;
        private float _endBy;
        private bool _hidden;

        // Like BuildBack, use queue completion rather than IsBuilt, which can miss simultaneous landings.
        public bool Finished => !_settings.rebuildOn || _art == null || _cut == null || Time.time >= _endBy ||
            (_art.buildLevel >= _cut.meshes.Count && _art.GetBuildQueue().Count == 0);

        /// <summary>Returns null for disabled or unsupported looks, without changing the prize's visibility.</summary>
        public static ClawPrizeShelfReveal TryStart(Transform prize, float height)
        {
            BuildFxSettings settings = BuildFxSettings.Load();
            if (!settings.rebuildOn || height <= MinHeight || !Application.isPlaying) return null;

            var reveal = new ClawPrizeShelfReveal { _settings = settings };
            bool started = false;
            try
            {
                started = reveal.Start(prize, height);
                return started ? reveal : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Claw prize reveal skipped: {exception.Message}", prize);
                return null;
            }
            finally
            {
                if (!started) reveal.Stop();
            }
        }

        private bool Start(Transform prize, float height)
        {
            // A flat hierarchy of render-only proxies. Artificer must never target the live toy: its own
            // ShowTarget/HideTarget logic toggles components. The empty root renderer is required by its splitter.
            _proxy = new GameObject("Claw Prize Placement Reveal");
            if (_proxy.scene != prize.gameObject.scene) SceneManager.MoveGameObjectToScene(_proxy, prize.gameObject.scene);
            _proxy.transform.SetPositionAndRotation(prize.position, prize.rotation);
            _proxy.AddComponent<MeshRenderer>();
            var propertyBlocks = new Dictionary<Renderer, MaterialPropertyBlock[]>();
            int vertices = 0;
            long indices = 0;
            foreach (Renderer original in prize.GetComponentsInChildren<Renderer>())
            {
                if (!original.enabled || original.forceRenderingOff || original.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                if (original is ParticleSystemRenderer || original is TrailRenderer) continue;

                var skin = original as SkinnedMeshRenderer;
                Mesh mesh;
                if (skin != null) mesh = skin.sharedMesh;
                else if (original is MeshRenderer && original.TryGetComponent(out MeshFilter filter)) mesh = filter.sharedMesh;
                else return false;
                if (mesh == null || mesh.vertexCount == 0 || original.isPartOfStaticBatch ||
                    (skin == null && !mesh.isReadable) || original.GetComponentInParent<LODGroup>() != null) return false;

                var materials = original.sharedMaterials;
                if (mesh.subMeshCount == 0 || mesh.subMeshCount != materials.Length) return false;
                for (int index = 0; index < materials.Length; index++)
                {
                    if (materials[index] == null || mesh.GetTopology(index) != MeshTopology.Triangles) return false;
                    indices += mesh.GetIndexCount(index);
                }
                vertices += mesh.vertexCount;
                if (vertices > VertexBudget || indices > IndexBudget) return false;

                if (skin != null)
                {
                    // Bake the current pose into an in-memory mesh, not a new asset or a copy of any gameplay component.
                    mesh = new Mesh { name = "Claw Prize Pose Snapshot" };
                    _snapshots.Add(mesh);
                    skin.BakeMesh(mesh, false);
                }
                var part = new GameObject(original.name) { layer = original.gameObject.layer };
                part.transform.SetParent(_proxy.transform, false);
                part.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
                part.transform.localScale = original.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer copy = part.AddComponent<MeshRenderer>();
                copy.sharedMaterials = materials;
                copy.shadowCastingMode = original.shadowCastingMode;
                copy.receiveShadows = original.receiveShadows;
                copy.renderingLayerMask = original.renderingLayerMask;
                copy.lightProbeUsage = original.lightProbeUsage;
                copy.reflectionProbeUsage = original.reflectionProbeUsage;
                if (original.HasPropertyBlock()) propertyBlocks.Add(copy, CopyPropertyBlocks(original, copy, materials.Length));
                _originals.Add(original);
            }
            if (_originals.Count == 0) return false;

            _art = _proxy.AddComponent<Art.Artificer>();
            Configure(height);
            // Split first without creating draw meshes: dense cuts should fall back rather than allocate a mesh per facet.
            try { _art.RebuildData(); }
            finally { _cut = _art.buildData; }
            var pieces = _cut?.meshes;
            if (pieces == null || pieces.Count < 2 || pieces.Count > PieceBudget) return false;
            _art.buildMode = Art.BuildMode.Finished;
            _art.Init();
            foreach (Art.MeshElement piece in pieces)
            {
                if (piece.mesh == null || piece.rp == null || piece.draw == null) return false;
                if (!propertyBlocks.TryGetValue(piece.renderer, out var blocks)) continue;
                for (int draw = 0; draw < piece.rp.Length; draw++) piece.rp[draw].matProps = blocks[piece.draw[draw]];
            }
            _art.SetDismantled();
            _art.StartBuild();
            _endBy = Time.time + MaxRevealSeconds;
            _hidden = true;
            foreach (Renderer original in _originals) original.forceRenderingOff = true;
            return true;
        }

        private void Configure(float height)
        {
            BuildFxSettings settings = _settings;
            Art.Artificer art = _art;
            art.target = _proxy;
            RebuildOnReset.CutBy(art, settings.rebuildPieces, height);
            art.useUnscaledTime = false;
            art.handleParticles = art.handleLights = art.handleLines = art.handleAudio = false;
            art.boundsMode = Art.BoundsMode.Calc;
            art.buildOnAwake = false;
            art.startMode = Art.StartMode.AsIs;
            art.buildMode = Art.BuildMode.None;
            art.buildStyle = Art.BuildStyle.Radial;
            art.buildTime = Mathf.Clamp(settings.gatherSeconds * StaggerMultiplier, 0.04f, 0.14f);
            art.buildTo = 0f;
            art.placeMode = Art.PlaceMode.Time;
            art.placeTimeRange = TitleBuildIn.Range(Vector2.Min(settings.gatherPieceSeconds * FlightMultiplier, Vector2.one * 0.24f), 0.06f);
            art.origin = settings.gatherFrom * height;
            art.projection = settings.gatherSpread;
            art.buildDistRange = TitleBuildIn.Range(Vector2.Min(settings.gatherDistance * DistanceMultiplier, Vector2.one * 0.16f) * height, 0f);
            art.rotateRange = TitleBuildIn.Spin(Vector3.ClampMagnitude(settings.gatherSpin * SpinMultiplier, 24f));
            art.rotateMode = Art.RotateMode.Normal;
            art.usePlaceCurve = art.useRotCurve = settings.gatherLanding != null && settings.gatherLanding.length >= 2;
            art.placeCurve = art.placeRotCurve = settings.gatherLanding;
            art.useScaleCurve = true;
            art.perAxisScale = false;
            art.maxScale = 1f;
            art.placeScaleCurve = AnimationCurve.Linear(0f, Mathf.Lerp(Mathf.Clamp01(settings.gatherStartScale), 1f, 0.6f), 1f, 1f);
            art.buildFromMode = Art.BuildFromMode.None;
            art.useSortSpline = false;
            art.sortMode = settings.gatherOrder == BuildFxSettings.ToyOrder.Random ? Art.SortMode.Random : Art.SortMode.Position;
            art.sortOrigin = settings.gatherOrder == BuildFxSettings.ToyOrder.HeadDown ? Vector3.up * height : Vector3.zero;
            art.sortDistanceMode = Art.SortDistanceMode.Closest;
        }

        private static MaterialPropertyBlock[] CopyPropertyBlocks(Renderer source, Renderer copy, int slots)
        {
            var rendererBlock = new MaterialPropertyBlock();
            source.GetPropertyBlock(rendererBlock);
            var blocks = new MaterialPropertyBlock[slots];
            for (int slot = 0; slot < slots; slot++)
            {
                var slotBlock = new MaterialPropertyBlock();
                source.GetPropertyBlock(slotBlock, slot);
                blocks[slot] = slotBlock.isEmpty ? rendererBlock : slotBlock;
                copy.SetPropertyBlock(blocks[slot], slot);
            }
            return blocks;
        }

        /// <summary>Stops the proxy and immediately restores the original renderers, even on an early pickup.</summary>
        public void Stop()
        {
            if (_proxy != null) _proxy.SetActive(false);
            if (_hidden)
            {
                foreach (Renderer original in _originals)
                    if (original != null) original.forceRenderingOff = false;
                _hidden = false;
            }
            if (_art != null) _art.buildData = null;
            if (_cut != null)
            {
                if (_cut.meshes != null)
                    foreach (Art.MeshElement piece in _cut.meshes)
                        if (piece.mesh != null) Object.Destroy(piece.mesh);
                Object.Destroy(_cut);
                _cut = null;
            }
            foreach (Mesh snapshot in _snapshots) Object.Destroy(snapshot);
            _snapshots.Clear();
            if (_proxy != null) Object.Destroy(_proxy);
            _proxy = null;
            _art = null;
        }
    }
}
