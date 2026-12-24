using UnityEngine;

namespace ShiftJam
{
    /// <summary>The lost kitten (D-0551): come close and it follows; lead it to its basket for a star. Run too far ahead and
    /// it sits down to wait.</summary>
    public sealed class YardKitten : MonoBehaviour
    {
        [SerializeField] private Transform basket;
        [SerializeField] private string star = "yard-kitten";
        [SerializeField] private float speed = 9f;
        private Shifter _to;
        private bool _home;
        private float _lookAt;

        private void Start() { if (Objectives.HasStar(star)) Settle(); }

        private void Settle() { _home = true; _to = null; transform.position = basket.position; }

        private void Update()
        {
            if (_home) return;
            if (_to == null)
            {
                if (Time.time < _lookAt) return;   // twice a second is enough: the search goes through the whole house (2 ms of every frame, D-0570)
                _lookAt = Time.time + 0.5f;
                foreach (Shifter s in FindObjectsByType<Shifter>(FindObjectsSortMode.None))
                    if (Flat(s.transform.position - transform.position).magnitude < 7f) { _to = s; Toasts.Say("Mew! (It wants to follow you.)", SayStyle.Default); break; }
                return;
            }
            Vector3 way = Flat(_to.transform.position - transform.position);
            if (way.magnitude > 120f) { _to = null; return; }
            float near = _to.Size == ShiftSize.Kid ? 25f : 3f;
            if (way.magnitude > near)
            {
                Vector3 next = transform.position + way.normalized * Mathf.Min(speed + way.magnitude, way.magnitude * 3f) * Time.deltaTime;
                foreach (RaycastHit h in Physics.RaycastAll(next + Vector3.up * 8f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider is TerrainCollider) next.y = h.point.y + Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.3f;
                transform.SetPositionAndRotation(next, Quaternion.LookRotation(way));
            }
            if (Flat(basket.position - transform.position).magnitude < 14f) { Settle(); Objectives.AwardStar(star); }
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
