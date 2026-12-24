using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569: a monster that keeps still and looks like the thing it sits among (a chest among chests) until a toy is
    /// near, or something hits it. Then it is a monster like the others (DarkMonster).</summary>
    [DefaultExecutionOrder(-300)]
    public sealed class PlaysDead : MonoBehaviour
    {
        [SerializeField] private DarkMonster monster;
        [SerializeField] private Animator animator;
        [SerializeField, Min(0.5f), Tooltip("A toy this near wakes it.")] private float wakes = 7f;
        [SerializeField] private AudioClip[] creak = new AudioClip[0];
        private Transform _player; private Shifter _size; private float _look; private Damageable _hit;

        private void Awake() { if (monster != null) monster.enabled = false; if (animator != null) animator.speed = 0f; if (TryGetComponent(out _hit)) _hit.Damaged += Wake; }
        private void OnDestroy() { if (_hit != null) _hit.Damaged -= Wake; }
        private void Wake(DamageInfo by) => Wake();

        private void Update()
        {
            if (Time.time < _look) return; _look = Time.time + 0.12f;
            if (_player == null) { GameObject p = GameObject.Find("Player"); if (p == null || !p.TryGetComponent(out _size)) { _look = Time.time + 1f; return; } _player = p.transform; }
            if (_size.Size == ShiftSize.Toy && MiniGameSession.Sitting == null && (_player.position - transform.position).sqrMagnitude < wakes * wakes) Wake();
        }

        private void Wake()
        {
            if (!enabled) return; enabled = false; if (_hit != null) _hit.Damaged -= Wake; if (animator != null) animator.speed = 1f; if (monster != null) monster.enabled = true;
            if (creak.Length > 0 && creak[0] != null) { AudioSource a = gameObject.AddComponent<AudioSource>(); a.spatialBlend = 0.85f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 12f; a.maxDistance = 120f; a.PlayOneShot(creak[Random.Range(0, creak.Length)], 0.9f); }
        }
    }
}
