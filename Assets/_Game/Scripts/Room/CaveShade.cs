using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// The room under the bed, seen from the room (D-0251, his 26 Nov: "from OUTSIDE the bed, its pretty clear whats going
    /// on under the bed ... make it pitch black except the glows of the monsters, the gun, a faint glow of the
    /// pre-activated sky lamp, and the ammo"). A URP decal box under the bed turns the colour of every surface in it black;
    /// what glows (emission: the monsters' eyes and halos, the gun's glint, the lamp's dome, the ammo's glint) is not
    /// colour, so it still shows. The scene's ambient light reaches everywhere, so a lamp-dimming zone alone (UnderBedDark,
    /// which works only while the camera is inside it) could not darken it from outside.
    /// It fades out as the camera goes under the bed (its cave's DarkZone reads the camera inside), where the cave's own
    /// dark takes over and a flashlight and the stars still light the floor, and back as the camera leaves.
    /// Only renderers carrying the Shade Layer bit are shaded: as the scene starts it gives that bit to everything in its
    /// box and to every monster, never to a player (anything under a Shifter), so the toy stays seen as it walks in.
    /// Things made later (a dart stuck under the bed) are not shaded. Needs Decal Layers on in the URP renderers (the
    /// maker, Land Under Bed Dark, turns it on). OFF SWITCH: BedroomGateSettings > Shade On (the maker removes it), or
    /// untick this component.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DecalProjector))]
    public sealed class CaveShade : MonoBehaviour
    {
        [SerializeField, Tooltip("The cave's dark zone: while the camera is inside it, the shade fades out.")] private DarkZone cave;
        [SerializeField, Range(0f, 1f), Tooltip("How black it goes with the camera outside (1 = only glows show).")] private float strength = 1f;
        [SerializeField, Min(0.01f), Tooltip("Seconds to fade out as the camera goes in, and back as it leaves.")] private float fade = 0.35f;
        [SerializeField, Range(1, 31), Tooltip("The rendering layer bit the shade works on (the maker names it 'Cave Shade').")] private int shadeLayer = 1;

        [SerializeField, Tooltip("D-0552: the nest whose night-lights thin the shade as they are lit. Empty: the nearest one.")] private MonsterNest nest;
        [SerializeField, Range(0f, 1f), Tooltip("D-0552: how black it still is with every night-light lit, so their light shows from the room.")] private float litStrength = 0.08f;

        private DecalProjector _projector;
        private float _shade = -1f;

        /// <summary>Sets it up (the maker).</summary>
        public void Setup(DarkZone zone, float howBlack, float seconds, int layer)
        {
            cave = zone;
            strength = howBlack;
            fade = seconds;
            shadeLayer = layer;
        }

        private void Start()
        {
            _projector = GetComponent<DecalProjector>();
            _projector.renderingLayerMask = 1u << shadeLayer;
            Mark();
            if (nest == null) nest = Nearest();
            _shade = Wanted();
            Show();
        }

        private void LateUpdate()
        {
            float want = Wanted();
            if (_shade == want) return;
            _shade = Mathf.MoveTowards(_shade, want, Time.unscaledDeltaTime / fade);
            Show();
        }

        private float Wanted()
        {
            float lit = nest != null ? nest.LitShare : 0f;
            if (cave != null) cave.ThinVeil(1f - lit);
            return cave != null && cave.Inside ? 0f : Mathf.Lerp(strength, Mathf.Min(strength, litStrength), lit);
        }

        /// <summary>The nest under this bed (the yard's woods have one too).</summary>
        private MonsterNest Nearest()
        {
            MonsterNest best = null; float near = 100f * 100f;
            foreach (MonsterNest n in FindObjectsByType<MonsterNest>(FindObjectsSortMode.None)) { float d = (n.transform.position - transform.position).sqrMagnitude; if (d < near) { near = d; best = n; } }
            return best;
        }

        private void Show()
        {
            _projector.fadeFactor = _shade;
            bool on = _shade > 0.001f;
            if (_projector.enabled != on) _projector.enabled = on;
        }

        /// <summary>Gives the shade's bit to every renderer in the box and every monster's, never a player's. Once, at the
        /// start: a list of the scene's renderers, not every frame.</summary>
        private void Mark()
        {
            Bounds box = Box();
            uint bit = 1u << shadeLayer;
            Renderer[] all = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int marked = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;   // see-through: a decal never draws on those
                if (r.GetComponentInParent<Shifter>() != null) continue;   // a player (and what it holds)
                if (!r.bounds.Intersects(box) && r.GetComponentInParent<DarkMonster>() == null) continue;
                if ((r.renderingLayerMask & bit) != 0) continue;
                r.renderingLayerMask |= bit;
                marked++;
            }
            Debug.Log($"[Cave Shade D-0251] {marked} renderers under the bed (and the monsters) take the shade.", this);
        }

        /// <summary>The decal's box in the world (its size is x across, y along, z down from it: it points down).</summary>
        private Bounds Box()
        {
            var p = GetComponent<DecalProjector>();
            Vector3 half = p.size * 0.5f;
            Vector3 centre = p.pivot;
            var box = new Bounds(transform.TransformPoint(centre), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
                box.Encapsulate(transform.TransformPoint(centre + corner));
            }
            return box;
        }
    }
}
