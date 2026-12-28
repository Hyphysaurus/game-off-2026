using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// The kid's stomp (D-0291, borrowed from DK Bananza: being big should feel powerful). A kid that lands from a real
    /// drop (StompSettings > Least Drop, measured from the highest point of the jump or fall) hits everything with health
    /// round its feet (the breakable toys break, the toy soldiers and monsters are knocked), tosses the light loose things,
    /// shakes the camera and thuds. A plain jump on the flat, the toy's landings and a glide's landing never stomp.
    /// Put on every player body with a motor and a Shifter when a scene loads (no prefab change); offline only (online the
    /// host owns the props: one PC's stomp would break them on its own screen only).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KidStomp : MonoBehaviour
    {
        private static readonly Collider[] Near = new Collider[96];
        private static readonly HashSet<Object> Done = new HashSet<Object>();

        private PlayerMotor _motor;
        private Shifter _shifter;
        private StompSettings _s;
        private float _highest = float.NegativeInfinity, _nextAt;
        private bool _wasGrounded = true;

        /// <summary>Stomps since the scene began (for checks).</summary>
        public int Stomps { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) PutOn(SceneManager.GetSceneAt(i));
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PutOn(scene);

        private static void PutOn(Scene scene)
        {
            if (!scene.isLoaded) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (PlayerMotor motor in root.GetComponentsInChildren<PlayerMotor>(true))
                    if (motor.GetComponent<Shifter>() != null && motor.GetComponent<KidStomp>() == null) motor.gameObject.AddComponent<KidStomp>();
        }

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _shifter = GetComponent<Shifter>();
            _s = StompSettings.Load();
        }

        private void OnEnable() { if (_motor != null) _motor.Landed += OnLanded; }
        private void OnDisable() { if (_motor != null) _motor.Landed -= OnLanded; }

        private void Update()
        {
            if (_motor == null) return;
            // The highest point since leaving the ground: the drop is measured from it.
            bool grounded = _motor.Grounded;
            if (_wasGrounded && !grounded) _highest = transform.position.y;
            else if (!grounded) _highest = Mathf.Max(_highest, transform.position.y);
            _wasGrounded = grounded;
        }

        private void OnLanded(float speed)
        {
            float from = _highest;
            _highest = float.NegativeInfinity;
            if (!_s.on || NetSession.InParty || Time.time < _nextAt || float.IsNegativeInfinity(from)) return;
            if (_s.kidOnly && (_shifter == null || _shifter.Size != ShiftSize.Kid)) return;
            if (_motor.Glide != null) return;   // set down on the paper plane: a landing, not a stomp
            float scale = Mathf.Max(0.01f, transform.lossyScale.y);
            float drop = (from - transform.position.y) / scale;
            if (drop < _s.leastDrop) return;
            _nextAt = Time.time + _s.rest;
            Stomp(scale);
        }

        private void Stomp(float scale)
        {
            Vector3 feet = transform.position; float radius = _s.radius * scale;
            int hit = Ring(transform, feet, radius, scale, _s.damage, _s.edgeShare, _s.knock, _s.toss, _s.heaviest, out int tossed);
            ShoulderCamera rig = FindFirstObjectByType<ShoulderCamera>();
            if (rig != null && rig.isActiveAndEnabled && _s.shake > 0f) rig.Shake(_s.shake, _s.shakeSeconds);
            if (_s.thud != null) AudioSource.PlayClipAtPoint(_s.thud, feet, _s.thudVolume);
            Stomps++;
            Debug.Log($"KidStomp: {hit} hit, {tossed} tossed (radius {radius:F0})");
        }

        /// <summary>Hits what has health round the feet and tosses what is loose; the ground pound's too (D-0630). Never a player, a car or a switch.</summary>
        /// <param name="knock">With <paramref name="toss"/>: own units a second, times <paramref name="scale"/>.</param> <returns>How many took the hit.</returns>
        internal static int Ring(Transform self, Vector3 feet, float radius, float scale, float damage, float edgeShare, float knock, float toss, float heaviest, out int tossed)
        {
            int count = Physics.OverlapSphereNonAlloc(feet, radius, Near, ~0, QueryTriggerInteraction.Ignore);
            Done.Clear();
            int hit = 0; tossed = 0;
            for (int i = 0; i < count; i++)
            {
                Collider c = Near[i];
                if (c == null || c.transform.IsChildOf(self)) continue;
                if (c.GetComponentInParent<PlayerMotor>() != null) continue;   // players (and their bodies) are never stomped
                Vector3 at = ColliderPoint.Nearest(c, feet);
                float share = Mathf.Lerp(1f, edgeShare, Mathf.Clamp01(Vector3.Distance(feet, at) / radius));
                Vector3 away = at - feet; away.y = 0f;
                away = (away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.forward) + Vector3.up;
                Damageable health = Damageable.Find(c);
                if (health != null)
                {
                    if (health.transform == self || health.transform.IsChildOf(self) || !Done.Add(health)) continue;   // never the stomper itself (its first-person body hands hits to it)
                    if (health.GetComponentInParent<ArcadeCar>() != null || health.GetComponentInParent<Switch>() != null) continue;   // the cars (150 health: two stomps wreck one) and the switches (a stomp must not open a door out of turn)
                    if (health.Hit(new DamageInfo(damage * share, away.normalized * knock * scale * share, at, self))) hit++;
                    continue;
                }
                Rigidbody body = c.attachedRigidbody;
                if (body == null || body.isKinematic || body.mass > heaviest || !Done.Add(body)) continue;
                body.AddForce(away.normalized * toss * scale * share, ForceMode.VelocityChange);
                tossed++;
            }
            return hit;
        }
    }
}
