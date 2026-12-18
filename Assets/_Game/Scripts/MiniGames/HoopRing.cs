using UnityEngine;

namespace ShiftJam
{
    /// <summary>The inside of the hoop's ring (D-0423): tells the game when the toy or the ball comes down through it. The ball
    /// and the net let each other pass for a moment, or the ball would hang in it.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class HoopRing : MonoBehaviour
    {
        [SerializeField] private HoopGame game;
        [SerializeField, Tooltip("The hoop's own collider.")] private Collider hoop;

        private float _readyAt, _solidAt = -1f;
        private Collider[] _ball;

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < _readyAt) return;
            if (other.attachedRigidbody != null && other.attachedRigidbody == game.Ball)
            {
                if (game.Busy || game.Ball.isKinematic || game.Ball.linearVelocity.y > 0.5f) return;
                _ball = game.Ball.GetComponentsInChildren<Collider>();
                Pass(true); _solidAt = Time.time + 2f;
                Done(null);
                return;
            }
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null || who.Shifting || who.Size != ShiftSize.Toy) return;
            // from above only: a toy that climbs in from below has not dunked
            if (other.bounds.center.y < transform.position.y) return;
            Done(who);
        }

        private void Done(Shifter who) { _readyAt = Time.time + 2f; game.CameThrough(who); }

        private void Pass(bool on) { foreach (Collider c in _ball) if (c != null) Physics.IgnoreCollision(c, hoop, on); }

        private void Update() { if (_solidAt > 0f && Time.time > _solidAt) { _solidAt = -1f; Pass(false); } }
    }
}
