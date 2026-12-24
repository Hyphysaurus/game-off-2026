using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569: bees round their hive, bats round a beam. Whoever stays near them too long is chased and stung, at either
    /// size; they are a little slower than a walk, soon tired, and they never go far from home.</summary>
    public sealed class Swarm : Danger
    {
        [Header("The swarm")]
        [SerializeField, Tooltip("Its middle: this moves.")] private Transform cloud;
        [SerializeField, Tooltip("The ones that circle in it. None: the cloud is particles.")] private Transform[] each = new Transform[0];
        [SerializeField] private float ring = 4f, circle = 1.4f;
        [Header("When it comes (units)")]
        [SerializeField, Tooltip("A toy this near its home, for longer than Patience.")] private float toyNear = 22f;
        [SerializeField] private float lifeSizeNear = 46f, patience = 1.1f;
        [SerializeField, Tooltip("How fast it comes, in the player's own units a second (they walk 8).")] private float pace = 6.4f;
        [SerializeField] private float tires = 6f, leash = 80f, rest = 5f;
        [SerializeField] private AudioClip[] angry = new AudioClip[0];

        private Vector3 _home; private float _long, _till, _restTill, _wide = 1f; private bool _comes;

        private void Awake() { if (cloud != null) _home = cloud.position; }

        private void Update()
        {
            if (cloud == null || Unseen()) return; float dt = Time.deltaTime; Shifter s = Own; bool here = s != null && Fits(s); float size = here ? s.Scale : 1f; Vector3 chest = here ? FeetOf(s) + Vector3.up * (1f * size) : _home;
            if (!_comes)
            {
                cloud.position = Vector3.MoveTowards(cloud.position, _home + new Vector3(Mathf.Sin(Time.time * 0.7f), Mathf.Sin(Time.time * 1.1f) * 0.6f, Mathf.Cos(Time.time * 0.9f)) * (ring * 0.4f), 26f * dt);
                Vector3 d = chest - _home; d.y *= 0.4f; _long = here && Time.time > _restTill && d.magnitude < (size > 5f ? lifeSizeNear : toyNear) ? _long + dt : Mathf.Max(0f, _long - dt);
                if (_long > patience) { _comes = true; _long = 0f; _till = Time.time + tires; Sound(angry); Say(); }
            }
            else
            {
                cloud.position = Vector3.MoveTowards(cloud.position, chest, pace * size * dt); float gap = (chest - cloud.position).magnitude;
                if (here && gap < 1.2f * size + 1f) Strike(s, chest - cloud.position);
                if (!here || Time.time > _till || (cloud.position - _home).magnitude > leash * Mathf.Max(1f, size * 0.12f)) { _comes = false; _restTill = Time.time + rest; }
            }
            _wide = Mathf.MoveTowards(_wide, _comes && size > 5f ? 2.6f : _comes ? 0.6f : 1f, dt * 2f);
            for (int i = 0; i < each.Length; i++)
            {
                if (each[i] == null) continue; float a = Time.time / circle * Mathf.PI * 2f * (i % 2 == 0 ? 1f : -0.8f) + i * 2.4f, r = ring * _wide * (0.55f + 0.45f * Mathf.Sin(i * 1.7f + Time.time));
                Vector3 p = cloud.position + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 0.7f + i) * ring * 0.35f * _wide, Mathf.Sin(a) * r), way = p - each[i].position; each[i].position = p; if (way.sqrMagnitude > 1e-6f) each[i].rotation = Quaternion.LookRotation(way);
            }
        }
    }
}
