using System;
using DG.Tweening;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One soldier of the shooting gallery (D-0427): lies flat until told to stand, falls at any hit. It is hit like
    /// everything else in the game, through its Damageable.</summary>
    [RequireComponent(typeof(Damageable))]
    public sealed class GalleryTarget : MonoBehaviour
    {
        [SerializeField, Tooltip("Turns at the soldier's feet.")] private Transform pivot;
        [SerializeField] private Collider body;

        private Damageable _health;
        private float _downAt;
        public bool Up { get; private set; }
        public event Action<GalleryTarget> Fell;

        private void Awake() { _health = GetComponent<Damageable>(); _health.Died += OnDied; Lie(true); }
        private void OnDestroy() { if (_health != null) _health.Died -= OnDied; }

        public void Stand(float seconds)
        {
            _health.ResetState();
            Up = true; _downAt = Time.time + seconds;
            body.enabled = true;
            pivot.DOKill();
            pivot.DOLocalRotate(Vector3.zero, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        public void Lie(bool atOnce)
        {
            Up = false;
            if (body != null) body.enabled = false;
            if (pivot == null) return;
            pivot.DOKill();
            var flat = new Vector3(-88f, 0f, 0f);
            if (atOnce) pivot.localEulerAngles = flat; else pivot.DOLocalRotate(flat, 0.18f).SetEase(Ease.InQuad).SetLink(gameObject);
        }

        private void OnDied(DamageInfo hit) { if (!Up) return; Lie(false); Fell?.Invoke(this); }
        private void Update() { if (Up && Time.time >= _downAt) Lie(false); }
    }
}
