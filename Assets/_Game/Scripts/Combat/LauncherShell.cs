using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The grenade launcher's round (D-0344): flies like any shot (a slow speed and a heavy drop make its arc), and where it
    /// lands it bursts: the game's own grenade is put there and goes off at once (Grenade.BurstAt), sized to whoever fired
    /// it, with its flash, smoke, shockwave, damage and shove. A shell that runs out of time in the air goes off where it is.
    /// </summary>
    public sealed class LauncherShell : Projectile
    {
        [SerializeField, Tooltip("The grenade that goes off where the shell lands (Prefabs/Combat/Grenade).")] private Grenade grenade;
        [SerializeField, Min(0f), Tooltip("How far back off the surface it bursts, units at scale 1 (so the blast is not inside the wall).")] private float standOff = 0.3f;

        protected override void OnLanded(in RaycastHit hit, Vector3 point)
        {
            Burst(point + hit.normal * standOff * ShotScale);
        }

        protected override void OnRecycled()
        {
            // given up in the air: it still goes off (a lob that fell off the world does nothing)
            if (transform.position.y > -1000f && _armed) Burst(transform.position);
            _armed = false;
        }

        private bool _armed;
        protected override void OnLaunched() { _armed = true; }

        private void Burst(Vector3 at)
        {
            _armed = false;
            if (grenade == null) return;
            Grenade g = Instantiate(grenade, at, Quaternion.identity);
            g.BurstAt(Owner, ShotScale);
        }
    }
}
