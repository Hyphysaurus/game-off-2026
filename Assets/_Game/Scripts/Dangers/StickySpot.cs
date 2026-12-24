using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569: a cobweb, spilled oil, jam: whoever is in it gets on slowly. It takes no health of its own; it is what lives
    /// beside it that makes it a danger.</summary>
    public sealed class StickySpot : Danger
    {
        [Header("How it holds")]
        [SerializeField, Range(0.05f, 1f), Tooltip("Share of their speed left in it.")] private float left = 0.3f;
        [SerializeField, Tooltip("This part shakes while somebody is in it.")] private Transform shakes;
        [SerializeField, Tooltip("As they struggle in it.")] private AudioClip[] rustle = new AudioClip[0];
        private float _seen, _sound; private Quaternion _rest;

        private void Awake() { if (shakes != null) _rest = shakes.localRotation; }

        private void OnTriggerStay(Collider other)
        {
            Shifter s = Victim(other); if (s == null || !s.TryGetComponent(out PlayerMotor m)) return;
            m.Slow(left); _seen = Time.time; Say(); if (Time.time >= _sound && m.Velocity.sqrMagnitude > 0.5f) { _sound = Time.time + 0.7f; Sound(rustle, 0.5f); }
        }

        private void Update() { if (shakes != null) shakes.localRotation = Time.time - _seen < 0.2f ? _rest * Quaternion.Euler(Mathf.Sin(Time.time * 31f) * 2.5f, 0f, Mathf.Sin(Time.time * 27f) * 2.5f) : _rest; }
    }
}
