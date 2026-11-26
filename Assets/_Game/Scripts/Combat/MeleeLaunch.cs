using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0258: a cave monster knocked out by a hit that launches (the pillow, a finisher, the bat's home run) flies off
    /// along the hit instead of dropping where it stood: an arc under gravity, tumbling end over end about its middle, until
    /// it meets the floor or a wall (it stops against it, never through), or Launch Seconds run out (then it is set down
    /// on the floor below). Another standing monster it flies into is knocked too, once (bowling: Bowl Damage and Bowl
    /// Shove, credited to the player who launched it). It lands upright on its own heading, lying in its die clip as any
    /// knocked-down monster does, and gets up at its spot as before (DarkMonster). Only while the monster is down: if it
    /// is got up, reset or switched off meanwhile, the flight just ends. Numbers on MeleeFeelSettings > Knockback that
    /// reads. Added to the monster the first time it is launched; nothing to place.
    /// WHY its own mover: the monster's CharacterController is off while it is down (it stops nothing lying there), and
    /// Feel's position feedbacks move a transform straight through walls (D-0248's reason for the wall-safe slide).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeLaunch : MonoBehaviour
    {
        private const float Skin = 0.05f;   // share of the body's radius kept clear of a wall it stops against

        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Collider[] Near = new Collider[16];

        private DarkMonster _monster;
        private MeleeFeelSettings _s;
        private Transform _by;
        private Vector3 _velocity, _middle, _offset, _axis;
        private Quaternion _upright;
        private float _radius, _scale, _left, _spun;
        private readonly HashSet<DarkMonster> _bowled = new HashSet<DarkMonster>();

        /// <summary>True while it is flying.</summary>
        public bool Flying => enabled;

        /// <summary>Sends <paramref name="monster"/> (just knocked down) flying at <paramref name="velocity"/> (world units a
        /// second), credited to <paramref name="by"/>.</summary>
        public static void Fly(DarkMonster monster, Vector3 velocity, Transform by)
        {
            if (monster == null || !monster.Down) return;
            if (!monster.TryGetComponent(out MeleeLaunch launch)) launch = monster.gameObject.AddComponent<MeleeLaunch>();
            launch.Begin(monster, velocity, by);
        }

        private void Awake() => enabled = false;

        private void Begin(DarkMonster monster, Vector3 velocity, Transform by)
        {
            _monster = monster;
            _s = MeleeFeelSettings.Load();
            _by = by;
            _velocity = velocity;
            // Gravity and the bowl's shove at the launcher's size, as its launch speed is (a kid's hit flies at a kid's scale).
            PlayerMotor launcher = by != null ? by.GetComponentInParent<PlayerMotor>() : null;
            _scale = launcher != null ? Mathf.Max(0.001f, launcher.Scale) : 1f;
            _radius = Mathf.Max(0.05f, monster.BodyTall * 0.3f);
            Vector3 flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            _axis = flat.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, flat.normalized) : transform.right;
            Vector3 face = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            _upright = face.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(face.normalized, Vector3.up) : Quaternion.identity;
            transform.rotation = _upright;
            _middle = monster.BodyMiddle;
            _offset = Quaternion.Inverse(_upright) * (_middle - transform.position);   // the root from the middle, upright
            _left = Mathf.Max(0.1f, _s.launchSeconds);
            _spun = 0f;
            _bowled.Clear();
            _bowled.Add(monster);
            enabled = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // a hit-stop or a pause holds it in the air
            if (_monster == null || !_monster.isActiveAndEnabled || !_monster.Down) { enabled = false; return; }   // got up, reset or switched off
            _left -= dt;
            _velocity += Vector3.down * (_s.launchGravity * _scale * dt);
            Vector3 step = _velocity * dt;
            float length = step.magnitude;
            bool stop = _left <= 0f;
            if (length > 1e-5f)
            {
                Vector3 way = step / length;
                if (Blocked(way, length, out float free)) { _middle += way * free; stop = true; }
                else _middle += step;
                if (_s.bowlingOn) Bowl(way);
            }
            _spun += _s.launchSpin * dt;
            if (!stop && _velocity.y < 0f && Floor(out Vector3 ground) && _middle.y - _offset.y <= ground.y) stop = true;
            Pose(Quaternion.AngleAxis(_spun, _axis) * _upright);
            if (stop) Land();
        }

        /// <summary>Puts the body at the flight's middle, turned by <paramref name="turn"/> about it.</summary>
        private void Pose(Quaternion turn)
        {
            transform.rotation = turn;
            transform.position = _middle - turn * _offset;
        }

        /// <summary>Upright on its own heading, feet on the floor below (as found), lying there in its die clip.</summary>
        private void Land()
        {
            if (Floor(out Vector3 ground)) _middle.y = ground.y + _offset.y;
            Pose(_upright);
            enabled = false;
        }

        /// <summary>The floor below the middle, ignoring this monster and the players.</summary>
        private bool Floor(out Vector3 point)
        {
            point = Vector3.zero;
            float reach = _offset.y + _radius * 4f;
            int n = Physics.RaycastNonAlloc(_middle, Vector3.down, Hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (Ignore(Hits[i].collider) || Hits[i].distance >= nearest) continue;
                nearest = Hits[i].distance; point = Hits[i].point;
            }
            return nearest < float.MaxValue;
        }

        /// <summary>True when something solid (not a monster, not a player) stands in the way within <paramref name="length"/>;
        /// <paramref name="free"/> is how far it may still go.</summary>
        private bool Blocked(Vector3 way, float length, out float free)
        {
            free = length;
            int n = Physics.SphereCastNonAlloc(_middle, _radius, way, Hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool hit = false;
            for (int i = 0; i < n; i++)
            {
                Collider c = Hits[i].collider;
                if (Ignore(c) || c.GetComponentInParent<DarkMonster>() != null) continue;
                if (Hits[i].distance <= 0f && Hits[i].point == Vector3.zero) continue;   // started inside it: let it fly out
                float d = Mathf.Max(0f, Hits[i].distance - _radius * Skin);
                if (d < free) { free = d; hit = true; }
            }
            return hit;
        }

        /// <summary>Knocks each standing monster the flight touches, once.</summary>
        private void Bowl(Vector3 way)
        {
            int n = Physics.OverlapSphereNonAlloc(_middle, _radius * 1.5f, Near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                DarkMonster other = Near[i].GetComponentInParent<DarkMonster>();
                if (other == null || other.Down || !_bowled.Add(other)) continue;
                Damageable health = Damageable.Find(Near[i]);
                if (health == null) continue;
                Vector3 flat = Vector3.ProjectOnPlane(way, Vector3.up);
                if (flat.sqrMagnitude < 1e-6f) flat = Vector3.ProjectOnPlane(other.BodyMiddle - _middle, Vector3.up);
                flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : transform.forward;
                Vector3 shove = (flat + Vector3.up * 0.3f) * (_s.bowlShove * _scale);
                health.Hit(new DamageInfo(_s.bowlDamage, shove, Near[i].ClosestPointOnBounds(_middle), _by));
            }
        }

        /// <summary>This monster's own colliders and any player's are never in the way.</summary>
        private bool Ignore(Collider c)
        {
            if (c == null || c.transform.IsChildOf(transform)) return true;
            return c.GetComponentInParent<PlayerMotor>() != null || c.GetComponentInParent<FirstPersonBody>() != null;
        }

        private void OnDisable()
        {
            // Switched off mid-flight (a scene closing, the monster parked): it is left upright where it is.
            if (_monster != null && _spun != 0f) { transform.rotation = _upright; _spun = 0f; }
        }
    }
}
