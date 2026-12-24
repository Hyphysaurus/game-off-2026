using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569: toy bricks on the floor: a toy walks round them, a life-size foot that treads on them hops. Or something hot (a fire).</summary>
    public sealed class Underfoot : Danger
    {
        [SerializeField, Tooltip("On: something hot, it hurts whoever stands in it too. Off: only a step on it does.")] private bool hot;
        private Vector3 _was; private float _seen;

        private void OnTriggerStay(Collider other)
        {
            if (!Ready) return; Shifter s = Victim(other); if (s == null) return; Vector3 at = FeetOf(s);
            bool treads = Time.time - _seen > 0.3f || (at - _was).sqrMagnitude > 9f; _seen = Time.time;   // in, or a step on: not while standing still
            if (!treads && !hot) return; _was = at; Vector3 way = s.TryGetComponent(out PlayerMotor m) && m.Velocity.sqrMagnitude > 1f ? -m.Velocity : at - transform.position; Strike(s, way);
        }
    }
}
