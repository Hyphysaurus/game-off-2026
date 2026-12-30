using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0660: something that waits for a ground pound. Crossed packing tape on it means: pound here. A pound counts when the toy comes down on one of
    /// its colliders, or within <see cref="reach"/> of it at about its height. What then happens is up to the kind (PoundLid, PoundNail, PoundSeesaw).</summary>
    public abstract class PoundTarget : MonoBehaviour
    {
        [SerializeField, Tooltip("Coming down on one of these counts.")] private Collider[] ground = new Collider[0];
        [SerializeField, Min(0f), Tooltip("Or this near to it, sideways (own units). 0: only on the colliders.")] private float reach;
        [SerializeField, Min(1)] private int needs = 1;
        [SerializeField, Tooltip("The crossed tape. Gone when it is done.")] private GameObject sign;
        [SerializeField] private AudioClip[] hits = new AudioClip[0]; [SerializeField, Range(0f, 1f)] private float hitsLoud = 0.8f;
        [SerializeField, Tooltip("When it gives way.")] private AudioClip[] gives = new AudioClip[0]; [SerializeField, Range(0f, 1f)] private float givesLoud = 0.8f;
        [SerializeField] private ParticleSystem burst; [SerializeField] private float burstSize = 2f;

        public int Taken { get; private set; }
        public int Needs => needs;
        public bool Done => Taken >= needs;

        protected virtual void OnEnable() => GroundPound.Struck += OnStruck;
        protected virtual void OnDisable() => GroundPound.Struck -= OnStruck;

        private void OnStruck(GroundPound who, Vector3 at, float drop)
        {
            if (Done || !who.TryGetComponent(out PlayerMotor motor) || who.TryGetComponent(out Shifter size) && size.Size != ShiftSize.Toy || !Here(who.transform, at, motor.Scale)) return;
            Taken++; Say(hits, hitsLoud, 0.92f + 0.12f * Taken, at); Playtest.PlayLog.Tell($"pound target {name}: {Taken} of {needs}");
            if (Done) { if (sign != null) sign.SetActive(false); Say(gives, givesLoud, 1f, at); if (burst != null) MiniGameBursts.Play(burst, transform.position, burstSize); }
            Struck(motor, at);
        }

        private bool Here(Transform who, Vector3 at, float s)
        {
            Vector3 off = at - transform.position; float up = Mathf.Abs(off.y); off.y = 0f; if (reach > 0f && off.magnitude <= reach * s && up < 1.6f * s) return true;
            float near = float.MaxValue; Collider under = null;
            foreach (RaycastHit h in Physics.RaycastAll(at + Vector3.up * (0.5f * s), Vector3.down, 1.1f * s, ~0, QueryTriggerInteraction.Ignore)) if (h.distance < near && !h.transform.IsChildOf(who)) { near = h.distance; under = h.collider; }
            return under != null && System.Array.IndexOf(ground, under) >= 0;
        }

        /// <summary>One pound taken (Taken counts it already).</summary>
        protected abstract void Struck(PlayerMotor who, Vector3 at);

        /// <summary>It can be pounded anew.</summary>
        protected void Again() { Taken = 0; if (sign != null) sign.SetActive(true); }

        protected static void Say(AudioClip[] any, float loud, float pitch, Vector3 at)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            var go = new GameObject("Pound sound"); go.transform.position = at; var ear = go.AddComponent<AudioSource>(); ear.clip = c; ear.volume = loud; ear.pitch = pitch; ear.spatialBlend = 1f; ear.minDistance = 8f; ear.maxDistance = 70f; ear.rolloffMode = AudioRolloffMode.Linear;
            ear.Play(); Destroy(go, c.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        /// <summary>From 0 to 1 with a swing past it.</summary>
        protected static float Swing(float t, float past = 1.4f) { t = Mathf.Clamp01(t) - 1f; return t * t * ((past + 1f) * t + past) + 1f; }
    }
}
