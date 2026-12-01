using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0359, his "a trapdoor could be cool!" for "the rope swing from flatzone hallway isnt triggering the fall on
    /// collecting the last T". The hallway's sprint gap is shut by two floorboard doors (they look like the floor and are
    /// walked on). When the last of the hallway's letters is found (its zone's On All Found, the reward the slot keeps),
    /// they drop open on their hinges with a creak, and a toy on a rope over them lets go: it falls out of the hallway into
    /// the living room, toward the couch dive. The drop is the way on, not a fall: a toy that goes down through the opened
    /// doors lands safely however far it falls (Respawn.SoftLandingOnce), so a glide is a choice, not a must.
    /// A slot that has the letters' reward finds the doors open (a way down kept); a New Game shuts them again.
    /// Made by Shift Jam > Build Up > Land Hallway Trapdoor (D-0359).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Trapdoor : MonoBehaviour
    {
        [SerializeField, Tooltip("The flat zone whose letters open it (its reward key).")] private FlatZone zone;
        [SerializeField, Tooltip("The doors: each turns on its own hinge (its pivot).")] private Transform[] doors = new Transform[0];
        [SerializeField, Tooltip("Each door's turn when open, degrees about the hinge's Z.")] private float[] openAngles = new float[0];
        [SerializeField, Min(0.05f)] private float openSeconds = 0.45f;
        [SerializeField] private AudioClip creak;
        [SerializeField, Range(0f, 1f)] private float creakVolume = 0.9f;
        [SerializeField, Tooltip("A toy on a rope this near the opening (flat, world units) lets go as the doors drop.")] private float letGoReach = 6f;

        private Quaternion[] _shut;
        private bool _open, _relook;
        private float _openedAt = float.NegativeInfinity;
        private AudioSource _voice;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;   // the drop under the doors: who passes it lands softly
            _shut = new Quaternion[doors.Length];
            for (int i = 0; i < doors.Length; i++) if (doors[i] != null) _shut[i] = doors[i].localRotation;
        }

        private void OnEnable() { SaveGame.Changed += Relook; Set(Earned(), true); }
        private void OnDisable() => SaveGame.Changed -= Relook;
        // looked at a frame later: the reward is kept a moment before On All Found opens the doors, which must be heard
        private void Relook() => _relook = true;

        private bool Earned() => zone != null && SaveGame.Seen(SaveGame.Slot, FlatLetter.RewardKeyOf(zone.Id));

        /// <summary>The letters are all found: the doors drop open (On All Found calls this).</summary>
        public void Open()
        {
            if (_open) return;
            Set(true, false);
            if (creak != null)
            {
                if (_voice == null) { _voice = gameObject.AddComponent<AudioSource>(); _voice.playOnAwake = false; _voice.spatialBlend = 0f; }
                _voice.PlayOneShot(creak, creakVolume);
            }
            // a toy hanging over the doors from a rope drops through them
            GameObject player = GameObject.Find("Player");
            if (player != null && player.TryGetComponent(out RopeRider rider) && rider.Riding)
            {
                Vector3 d = player.transform.position - transform.TransformPoint(GetComponent<BoxCollider>().center); d.y = 0f;
                if (d.magnitude <= letGoReach) rider.LetGo();
            }
            Playtest.PlayLog.Tell("trapdoor: the hallway's doors drop open");
        }

        private void Set(bool open, bool now)
        {
            _open = open;
            _openedAt = now ? float.NegativeInfinity : Time.time;
            foreach (Transform d in doors)
                if (d != null) foreach (Collider c in d.GetComponentsInChildren<Collider>(true)) c.enabled = !open;
            if (now) Pose(open ? 1f : 0f);
        }

        private void Pose(float k)
        {
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != null)
                {
                    float a = i < openAngles.Length ? openAngles[i] : 100f;
                    doors[i].localRotation = _shut[i] * Quaternion.Euler(0f, 0f, a * k);
                }
        }

        private void LateUpdate()
        {
            if (_relook) { _relook = false; bool e = Earned(); if (e != _open) Set(e, true); }
            float t = Time.time - _openedAt;
            if (_open && t >= 0f && t <= openSeconds + 0.1f)
            {
                float k = Mathf.Clamp01(t / openSeconds);
                k = 1f - (1f - k) * (1f - k);                 // quick, then slowing
                float bounce = Mathf.Sin(Mathf.Clamp01((t - openSeconds) / 0.1f) * Mathf.PI) * 0.06f;   // a small knock at the stop
                Pose(Mathf.Min(1f, k) - bounce);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_open || other.isTrigger) return;
            Respawn respawn = other.GetComponentInParent<Respawn>();
            if (respawn == null) return;
            respawn.SoftLandingOnce();
            Playtest.PlayLog.Tell("trapdoor: the toy drops through the hallway's floor (a soft landing below)");
        }

#if UNITY_EDITOR
        public void Setup(FlatZone z, Transform[] d, float[] angles, AudioClip c) { zone = z; doors = d; openAngles = angles; creak = c; }
#endif
    }
}
