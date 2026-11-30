using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// One patch of low ground fog (D-0309): its particle system's big soft puffs, laid out by the World Pass lander over
    /// the patch's floor plan, take their look from Resources/GroundFogSettings as the game starts (colour, opacity, how
    /// many, their size, life and drift, the soft edge and the camera fade), so the look can be tuned without landing the
    /// patches again. The settings' On unticked switches every patch off. The puffs live in the patch's own space and
    /// start already spread out (prewarmed), so a room never shows its fog rolling in.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class GroundFog : MonoBehaviour
    {
        private static readonly int SoftParams = Shader.PropertyToID("_SoftParticleFadeParams");
        private static readonly int CameraParams = Shader.PropertyToID("_CameraFadeParams");

        [SerializeField, Tooltip("The floor plan the puffs are spread over (x, z), world units.")] private Vector2 area = new Vector2(40f, 40f);
        [SerializeField, Min(0.1f), Tooltip("How high the fog reaches over its floor, world units.")] private float height = 2.5f;
        [SerializeField, Min(0f), Tooltip("Thicker or thinner than the settings' amount (1 = as it is).")] private float density = 1f;

        /// <summary>The lander's: the patch's floor plan, height and thickness.</summary>
        public void Setup(Vector2 floorPlan, float fogHeight, float thickness)
        {
            area = floorPlan;
            height = Mathf.Max(0.1f, fogHeight);
            density = Mathf.Max(0f, thickness);
            Apply(GroundFogSettings.Load());
        }

        private void Awake()
        {
            GroundFogSettings s = GroundFogSettings.Load();
            if (!s.on) { gameObject.SetActive(false); return; }
            Apply(s);
            GetComponent<ParticleSystem>().Play(true);
        }

        /// <summary>Writes the look onto the particle system and its renderer.</summary>
        private void Apply(GroundFogSettings s)
        {
            var ps = GetComponent<ParticleSystem>();
            // Its duration and prewarm can only change while it is stopped.
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float width = height * s.puffWidth;
            int count = Mathf.Clamp(Mathf.RoundToInt(area.x * area.y / 1000f * s.puffsPer1000 * density), 1, Mathf.Max(1, s.mostPuffs));

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.duration = s.puffSeconds;
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.puffSeconds * 0.75f, s.puffSeconds * 1.25f);
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(width * 0.7f, width * 1.2f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(width * s.puffFlatness * 0.7f, width * s.puffFlatness * 1.2f);
            main.startSizeZ = 1f;
            main.startRotation = 0f;
            main.startColor = new Color(s.colour.r, s.colour.g, s.colour.b, s.opacity);
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = count / Mathf.Max(1f, s.puffSeconds);

            // Spread over the floor plan, low: the puffs' middles stay in the bottom third of the fog's height, so
            // their soft bottoms sink into the floor and their tops reach about the height.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, height * 0.25f, 0f);
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(Mathf.Max(0.1f, area.x - width * 0.5f), height * 0.3f, Mathf.Max(0.1f, area.y - width * 0.5f));

            // A slow drift in any level direction, and a fade in and out over each puff's life.
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = s.drift > 0f;
            float d = s.drift * height;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-d, d);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(-d, d);

            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            // The soft edge and the camera fade go on this patch's renderer only (they scale with its height).
            var r = GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.sortMode = ParticleSystemSortMode.Distance;
                r.minParticleSize = 0f;
                r.maxParticleSize = 1.5f;   // a share of the screen's size: a puff the camera comes close to never grows past that
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                float soft = Mathf.Max(0.01f, s.softEdge * height);
                block.SetVector(SoftParams, new Vector4(0f, 1f / soft, 0f, 0f));
                float near = s.cameraFade * height, far = Mathf.Max(near + 0.01f, near * 2f);
                block.SetVector(CameraParams, new Vector4(near, 1f / (far - near), 0f, 0f));
                r.SetPropertyBlock(block);
            }
        }
    }
}
