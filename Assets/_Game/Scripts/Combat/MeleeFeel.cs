using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0258: how heavy a melee weapon swings (the whoosh, the trail's width, the hit-stop of a plain hit).</summary>
    public enum MeleeWeight { Light, Heavy }

    /// <summary>D-0258: what a hit is made of: picks the burst of bits and the impact sound (MeleeFeelSettings).</summary>
    public enum MeleeStuff { Fist, Plastic, Foam, Feather, Wood }

    /// <summary>D-0258: how big a hit plays: the hit-stop, the camera, the rumble and the extra burst.</summary>
    public enum MeleeClass { Jab, Heavy, Finisher, HomeRun }

    /// <summary>
    /// D-0258: what one punch, kick or swing did, gathered while it lands, for the juice (MeleeJuice) and the hit-stop:
    /// how many things it hit, where the first landed and which way it shoved, whether it knocked something out, and
    /// whether a monster dizzy in a light took it (the light-first bonus).
    /// </summary>
    public sealed class MeleeHits
    {
        public int Count;
        public Vector3 Point;
        public Vector3 Way;
        public bool Knockout;
        public bool Dazed;

        public void Clear() { Count = 0; Point = Vector3.zero; Way = Vector3.zero; Knockout = false; Dazed = false; }

        public void Add(Vector3 point, Vector3 way, bool knockout, bool dazed)
        {
            if (Count == 0) { Point = point; Way = way; }
            Count++;
            Knockout |= knockout;
            Dazed |= dazed;
        }
    }

    /// <summary>
    /// D-0258: the shared moment a punch, kick or melee swing lands on one thing (PlayerStrike for the fists and feet,
    /// MeleeWeapon for the weapons), so both play by the same rules:
    /// - a monster dizzy in a light takes MeleeFeelSettings > Dazed Damage times the damage (light first);
    /// - a knockout is told back (it was standing before the hit and is down after it);
    /// - a monster knocked out by a hit that launches flies off along it, tumbling (MeleeLaunch);
    /// - a loose thing that was shoved also spins (Tumble), so the hit reads;
    /// - D-0304: a soldier or target it hits squashes (Victim Squash) when it has no squash of its own.
    /// With Feel On off it is the plain hit and shove the moves always dealt.
    /// </summary>
    public static class MeleeStrike
    {
        /// <summary>A hit on something with health. <paramref name="launch"/>: the velocity a monster knocked out by it flies
        /// off with (world units a second, already scaled by the attacker's size; zero = none). True when it counted.</summary>
        public static bool Hit(Damageable health, float damage, Vector3 shove, Vector3 point, Transform source, Vector3 launch, float tumble, MeleeHits hits)
        {
            MeleeFeelSettings s = MeleeFeelSettings.Load();
            bool feel = s != null && s.feelOn;
            DarkMonster monster = feel ? health.GetComponentInParent<DarkMonster>() : null;
            bool dazed = monster != null && monster.Dizzy;   // read before the hit: the hit knocks a dizzy monster down
            if (dazed) damage *= Mathf.Max(1f, s.dazedDamage);
            bool standing = !health.Dead;
            if (!health.Hit(new DamageInfo(damage, shove, point, source))) return false;
            bool knockout = standing && health.Dead;
            if (feel)
            {
                if (knockout && monster != null && monster.Down && s.launchOn && launch.sqrMagnitude > 1e-6f) MeleeLaunch.Fly(monster, launch, source);
                else Spin(health.GetComponentInParent<Rigidbody>(), shove, tumble);
                // D-0304: what it hits squashes (a soldier, a target), unless it squashes on its own or is a monster (its
                // own Feel squash) or was knocked out (the knock-down's bigger squash and the pop take over).
                if (!knockout && monster == null && s.victimSquash > 0f && !health.Squashes && health.GetComponentInParent<DarkMonster>() == null)
                    Squash.Hit(health.SquashPart, s.victimSquash, s.victimSquashSeconds);
            }
            if (hits != null) hits.Add(point, shove, knockout, dazed);
            return true;
        }

        /// <summary>A shove on a loose thing with no health. True when it took it.</summary>
        public static bool Shove(Collider col, Vector3 shove, Vector3 point, float tumble, MeleeHits hits)
        {
            if (!Knockback.Apply(col.gameObject, shove, point)) return false;
            if (MeleeFeelSettings.On) Spin(col.attachedRigidbody, shove, tumble);
            if (hits != null) hits.Add(point, shove, false, false);
            return true;
        }

        /// <summary>Spins a loose body about the line across the shove (top over the way it was hit), <paramref name="tumble"/>
        /// times the setting's turns a second. Nothing for a kinematic or missing body.</summary>
        private static void Spin(Rigidbody body, Vector3 shove, float tumble)
        {
            MeleeFeelSettings s = MeleeFeelSettings.Load();
            if (body == null || body.isKinematic || s == null || s.tumble <= 0f || tumble <= 0f) return;
            Vector3 flat = Vector3.ProjectOnPlane(shove, Vector3.up);
            if (flat.sqrMagnitude < 1e-6f) return;
            Vector3 axis = Vector3.Cross(Vector3.up, flat.normalized);
            body.AddTorque(axis * (s.tumble * tumble * 2f * Mathf.PI), ForceMode.VelocityChange);
        }
    }

    /// <summary>
    /// D-0258: the aim pull. As a swing starts, the nearest monster in front (within Assist Reach body heights of the chest
    /// and Assist Angle of straight ahead; not one lying down) turns the swing toward it by at most Assist Turn degrees, so
    /// a near miss lands. Only cave monsters pull: a practice target or another player never does.
    /// </summary>
    public static class MeleeAssist
    {
        /// <summary>The way to swing: <paramref name="forward"/> turned toward the nearest monster in front, or as it was.
        /// <paramref name="chest"/> is where the swing starts; <paramref name="bodyHeight"/> the swinger's height, world units.</summary>
        public static Vector3 Pull(Vector3 chest, Vector3 forward, float bodyHeight)
        {
            MeleeFeelSettings s = MeleeFeelSettings.Load();
            if (s == null || !s.feelOn || !s.assistOn || s.assistTurn <= 0f) return forward;
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (flat.sqrMagnitude < 1e-6f) return forward;
            flat.Normalize();
            float reach = s.assistReach * bodyHeight;
            DarkMonster best = null; float bestDistance = float.MaxValue; Vector3 bestWay = flat;
            for (int i = 0; i < DarkMonster.RoamCount; i++)
            {
                DarkMonster m = DarkMonster.RoamAt(i);
                if (m == null || !m.isActiveAndEnabled || m.Down || m.Borrowed) continue;
                Vector3 to = Vector3.ProjectOnPlane(m.BodyMiddle - chest, Vector3.up);
                float distance = to.magnitude;
                if (distance < 1e-4f || distance > reach + m.BodyTall * 0.5f) continue;
                if (Vector3.Angle(flat, to) > s.assistAngle) continue;
                if (distance < bestDistance) { bestDistance = distance; best = m; bestWay = to / distance; }
            }
            if (best == null) return forward;
            Vector3 turned = Vector3.RotateTowards(flat, bestWay, s.assistTurn * Mathf.Deg2Rad, 0f);
            // Keep the swing's own tilt up or down (first person looks up and down; third person swings level).
            return (turned * new Vector2(forward.x, forward.z).magnitude + Vector3.up * forward.y).normalized;
        }
    }
}
