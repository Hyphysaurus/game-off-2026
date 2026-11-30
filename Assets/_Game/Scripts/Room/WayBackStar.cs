using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The hallway's way-back star (D-0308, his "no reason or indicator that a player should complete the mid section of
    /// the flatzone hallway" and "no post living room star in the flatzone hallway"). After the living room the Stairway
    /// Run brings the toy back up to the hallway's tall end; this gold star waits at the far (west) end of the hallway's
    /// middle, so the middle is worth walking again. It is out only once this save slot has been in the living room
    /// (its chart zone, Unlock Zone) and until the star is held: then it spins and bobs in its own warm light, and a line
    /// of small lights on the floor from the tall end pulses toward it, one after another, like runway lights. Touching
    /// it (either size; this PC's own player) earns the star through the objectives (its id is on ObjectiveSet > Gold
    /// stars), which plays the star's own moment; the star shrinks away and the lights go out.
    /// Online and in a batch run the objectives give no stars, so it stays hidden there.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class WayBackStar : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField, Tooltip("The star's id on ObjectiveSet > Gold stars.")] private string starId = "hall-wayback";
        [SerializeField, Tooltip("The chart zone this save slot must have been in first (ObjectiveSet > Zones id): the living room.")] private string unlockZone = "downstairs";
        [SerializeField, Tooltip("What shows while it is out: the star's model, its glow and its light.")] private GameObject shown;
        [SerializeField, Tooltip("The part that spins and bobs.")] private Transform model;
        [SerializeField, Tooltip("The floor lights leading to it, nearest the tall end first.")] private Renderer[] trail = new Renderer[0];
        [SerializeField] private Color trailColour = new Color(1f, 0.85f, 0.35f);
        [SerializeField, Min(0f), Tooltip("Degrees a second it turns.")] private float spin = 90f;
        [SerializeField, Min(0f), Tooltip("How far it bobs, as a share of its size.")] private float bob = 0.12f;
        [SerializeField, Min(0.1f), Tooltip("Seconds for the pulse to run the length of the floor lights.")] private float chaseSeconds = 2.2f;
        [SerializeField, Min(0.05f), Tooltip("Seconds the star takes to shrink away when taken.")] private float popSeconds = 0.35f;

        private Collider _touch;
        private Vector3 _rest;
        private float _next, _takenAt = -1f;
        private bool _out;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _touch = GetComponent<Collider>();
            _touch.isTrigger = true;
            if (model != null) _rest = model.localPosition;
            _block = new MaterialPropertyBlock();
            Show(false);
        }

        /// <summary>True while this slot has been in the unlock zone and does not hold the star yet.</summary>
        private bool ShouldBeOut()
        {
            if (!Objectives.Live || Objectives.HasStar(starId)) return false;
            for (int i = 0; i < Objectives.ZoneCount; i++)
            {
                ChartZone z = Objectives.ZoneAt(i);
                if (z != null && string.Equals(z.id, unlockZone, System.StringComparison.OrdinalIgnoreCase)) return Objectives.ZoneVisited(i);
            }
            return false;
        }

        private void Update()
        {
            if (_takenAt >= 0f)
            {
                // Taken: the star shrinks away, then everything is put out.
                float t = (Time.time - _takenAt) / popSeconds;
                if (model != null) model.localScale = Vector3.one * Mathf.Max(0f, 1f - t * t);
                if (t >= 1f) { _takenAt = -1f; if (model != null) model.localScale = Vector3.one; Show(false); }
                return;
            }
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 0.5f;
                bool want = ShouldBeOut();
                if (want != _out) Show(want);
            }
            if (!_out) return;
            if (model != null)
            {
                model.Rotate(Vector3.up, spin * Time.deltaTime, Space.World);
                model.localPosition = _rest + Vector3.up * (bob * Mathf.Sin(Time.time * 2.4f));
            }
            // The runway: a bright spot runs from the first light to the last, then starts again.
            int n = trail.Length;
            if (n == 0) return;
            float head = Mathf.Repeat(Time.time / chaseSeconds, 1f) * (n + 3);
            for (int i = 0; i < n; i++)
            {
                if (trail[i] == null) continue;
                float near = Mathf.Clamp01(1f - Mathf.Abs(head - i) / 3f);
                float k = 0.18f + 0.82f * near * near;
                trail[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, trailColour * k);
                trail[i].SetPropertyBlock(_block);
            }
        }

        private void Show(bool on)
        {
            _out = on;
            if (shown != null) shown.SetActive(on);
            if (_touch != null) _touch.enabled = on;
            foreach (Renderer r in trail) if (r != null) r.gameObject.SetActive(on);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_out || _takenAt >= 0f) return;
            Shifter who = PlayerTouch.Find(other, out _);   // on foot, or the first-person body
            if (who == null) return;
            // Another player's copy on this PC never takes it (and online there are no stars).
            if (who.TryGetComponent(out NetPlayer net) && net.IsSpawned && !net.IsOwner) return;
            if (!Objectives.AwardStar(starId)) return;
            _takenAt = Time.time;
            if (_touch != null) _touch.enabled = false;
            foreach (Renderer r in trail) if (r != null) r.gameObject.SetActive(false);
        }
    }
}
