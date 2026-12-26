using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The roof of something that drives (D-0600: the ice-cream van): whoever stands on it goes along, turns included, as on
    /// <see cref="RidingPlatform"/> and <see cref="TurtleFerry"/>. It moves nothing itself and runs after what does.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class RoofRide : MonoBehaviour
    {
        [SerializeField, Tooltip("What is stood on: its flat top.")] private BoxCollider roof;

        private static readonly Collider[] Hits = new Collider[16];
        private Vector3 _was; private Quaternion _turn;

        /// <summary>Somebody rides on it right now.</summary>
        public bool Ridden { get; private set; }

        private void OnEnable() { _was = transform.position; _turn = transform.rotation; }

        private void Update()
        {
            Vector3 was = _was, to = transform.position; Quaternion turn = _turn, next = transform.rotation; _was = to; _turn = next;
            if (roof == null || Time.deltaTime <= 0f || (to - was).sqrMagnitude > 25f) { Ridden = false; return; }   // too far for one frame: it was put somewhere else
            Quaternion by = next * Quaternion.Inverse(turn);
            // the roof as it lay a moment ago: that is where they stand
            Vector3 size = Vector3.Scale(roof.size, roof.transform.lossyScale) * 0.5f, now = roof.transform.TransformPoint(roof.center + Vector3.up * roof.size.y * 0.5f), top = was + Quaternion.Inverse(by) * (now - to);
            int n = Physics.OverlapBoxNonAlloc(top + Vector3.up * 0.2f, new Vector3(size.x + 0.4f, 0.6f, size.z + 0.4f), Hits, Quaternion.Inverse(by) * roof.transform.rotation, ~0, QueryTriggerInteraction.Ignore), on = 0;
            for (int i = 0; i < n; i++)
                if (Hits[i] is CharacterController cc && cc.enabled && cc.bounds.min.y > top.y - 1f && cc.TryGetComponent(out PlayerMotor m) && m.Grounded) Hits[on++] = Hits[i];
            Ridden = on > 0; if (on == 0 || ((to - was).sqrMagnitude < 1e-9f && next == turn)) return;
            Physics.SyncTransforms(); float yaw = Mathf.DeltaAngle(turn.eulerAngles.y, next.eulerAngles.y);
            for (int i = 0; i < on; i++)
            {
                var cc = (CharacterController)Hits[i]; Vector3 p = cc.transform.position;
                cc.Move(to + by * (p - was) - p); cc.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * cc.transform.rotation;
            }
        }
    }
}
