using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0569 (his "along with risk factors such as monsters, soldiers, or traps"): what every trap of the house and the garden
    /// shares: who it is a danger to, what it costs, how it throws them, what the player says the first time. The rules they all
    /// keep: a trap shows itself before it strikes, it is never at a checkpoint, and it lets a player at a mini game be. Only this
    /// PC's own player is hurt here (a network copy of somebody else has its Respawn off). Numbers and words are on each trap's
    /// prefab in Prefabs/Dangers.
    /// </summary>
    public abstract class Danger : MonoBehaviour
    {
        public enum Who { Toy, LifeSize, Both }

        [Header("Who it is a danger to, and what it does")]
        [SerializeField] private Who hurts = Who.Toy;
        [SerializeField, Min(0f), Tooltip("Health it takes; a player has 100. 0 = it only throws them.")] private float damage = 10f;
        [SerializeField, Min(0f), Tooltip("How hard it throws them, in their own units a second (a toy walks 8).")] private float push = 10f;
        [SerializeField, Min(0f), Tooltip("And how high (10 is a jump).")] private float lift = 6f;
        [SerializeField, Min(0f), Tooltip("Seconds before the same trap gets them again.")] private float again = 1f;
        [SerializeField, TextArea, Tooltip("Said by the player the first time, once a save slot. PLACEHOLDER, his to rewrite.")] private string words = "";
        [SerializeField, Tooltip("One of these as it gets them.")] private AudioClip[] hit = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float loud = 0.8f;

        private AudioSource _sound;
        private float _next;
        private static float _spared;

        protected bool Ready => Time.time >= _next;

        /// <summary>The player behind a collider, when this is a danger to them right now; else null.</summary>
        protected Shifter Victim(Collider other)
        {
            Shifter s = PlayerTouch.Find(other, out _);
            return s != null && Fits(s) ? s : null;
        }

        /// <summary>This PC's own player, the right size, not mid-shift and not at a mini game.</summary>
        protected bool Fits(Shifter s) => s != null && !s.Shifting && MiniGameSession.Sitting == null
            && (hurts == Who.Both || s.Size == (hurts == Who.Toy ? ShiftSize.Toy : ShiftSize.Kid))
            && s.TryGetComponent(out Respawn own) && own.enabled;

        /// <summary>It gets them: thrown along <paramref name="way"/> and up, some health, the sound, the words once.</summary>
        protected bool Strike(Shifter s, Vector3 way)
        {
            if (s == null || !Ready || Time.time < _spared) return false;
            _spared = Time.time + 0.6f;   // one at a time: thrown out of one trap, not straight into the next
            _next = Time.time + again; way.y = 0f;
            float size = Mathf.Max(0.001f, s.Scale); Vector3 chest = s.transform.position + Vector3.up * (0.9f * size);
            if (way.sqrMagnitude < 0.0001f) way = s.transform.position - transform.position;
            way.y = 0f; Vector3 throwIt = way.normalized * (push * size) + Vector3.up * (lift * size);
            if (throwIt.sqrMagnitude > 0f) Knockback.Apply(s.gameObject, throwIt, chest);
            if (damage > 0f && s.TryGetComponent(out PlayerHurt hurt) && hurt.Health != null) hurt.Health.Hit(new DamageInfo(damage, Vector3.zero, chest, transform));
            Sound(hit); Say(); PlayLog.Tell("danger: " + name + " got the player");
            return true;
        }

        /// <summary>The first time's words, once a save slot.</summary>
        protected void Say()
        {
            if (string.IsNullOrEmpty(words)) return; string key = "danger:" + name;
            if (SaveGame.Seen(SaveGame.Slot, key)) return;
            SaveGame.MarkSeen(SaveGame.Slot, key); Toasts.Say(words, SayStyle.Default);
        }

        /// <summary>How far off a toy hears it (D-0578). At life size the ear is higher up: twice as far, if it is a danger to that size at all.</summary>
        protected virtual float Carries => 90f;

        protected void Sound(AudioClip[] any, float share = 1f, float pitch = 1f)
        {
            if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c == null) return;
            if (_sound == null)
            {
                _sound = gameObject.AddComponent<AudioSource>(); _sound.playOnAwake = false; _sound.spatialBlend = 0.85f; _sound.dopplerLevel = 0f;
                _sound.rolloffMode = AudioRolloffMode.Linear; _sound.minDistance = 12f;
            }
            Shifter own = Own; _sound.maxDistance = Carries * (hurts != Who.Toy && own != null && own.Size == ShiftSize.Kid ? 2f : 1f);
            Earshot.Fit(_sound);   // D-0578: a paint can under the garage's ceiling whooshed in the toy box right above it
            _sound.pitch = pitch * Random.Range(0.94f, 1.06f); _sound.PlayOneShot(c, loud * share);
        }

        // ---- this PC's player, looked up now and then

        private static Shifter _own; private static float _look; private static Transform _eye;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() { _own = null; _look = 0f; _eye = null; _spared = 0f; }

        /// <summary>This PC's own player (the one named Player), or null.</summary>
        protected static Shifter Own
        {
            get
            {
                if (_own == null && Time.unscaledTime >= _look) { _look = Time.unscaledTime + 1f; GameObject p = GameObject.Find("Player"); if (p != null) p.TryGetComponent(out _own); }
                return _own;
            }
        }

        /// <summary>Where the player's feet are, in first person too.</summary>
        protected static Vector3 FeetOf(Shifter s) => s.TryGetComponent(out FirstPersonMode fp) && fp.Body != null && fp.Body.isActiveAndEnabled ? fp.Body.transform.position : s.transform.position;

        /// <summary>Nobody is near enough to see it move: it may rest.</summary>
        protected bool Unseen(float far = 420f)
        {
            if (_eye == null) { Camera c = Camera.main; if (c == null) return false; _eye = c.transform; }
            return (_eye.position - transform.position).sqrMagnitude > far * far;
        }
    }
}
