using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0373, his "make a separate challenge under the bed: the player can shoot all the monsters down but they'll keep
    /// respawning from somewhere (they need an origin object or point) until the player uses the flashlight to light up mini
    /// cores or other lights that vaporize all the monsters instantly". The nest: a pool of dark goo under the bed. While it
    /// is AWAKE, a monster of its brood that is knocked out builds itself back here after Respawn Seconds (DarkMonster asks
    /// <see cref="Claiming"/>) instead of staying gone, so darts alone never clear the cave. When every one of its night-lights
    /// (NestLight, lit by the flashlight) is lit, it SLEEPS: the goo shrinks away with a burst, every monster of the brood is
    /// vaporized at once (knocked out, popped, gone for good), and the bedroom gate opens (BedroomGate.OpenByNest: the step
    /// and the star follow as before). Remembered per save slot (Key): Continue finds it asleep; New Game wakes it.
    /// Placed by Shift Jam > House > Land Monster Nest (D-0373). Untick: no nest (the monsters behave as before).
    /// </summary>
    public sealed class MonsterNest : MonoBehaviour
    {
        private static readonly List<MonsterNest> Live = new List<MonsterNest>();

        [SerializeField, Tooltip("The monsters it sends out (BedMonsters).")] private DarkMonster[] brood = new DarkMonster[0];
        [SerializeField, Tooltip("Its night-lights: all lit puts it to sleep.")] private NestLight[] lights = new NestLight[0];
        [SerializeField, Tooltip("The goo's look (shrinks away as it sleeps).")] private Transform look;
        [SerializeField, Tooltip("The bedroom gate it opens as it sleeps.")] private BedroomGate gate;
        [SerializeField, Min(0.5f)] private float respawnSeconds = 4f;
        [SerializeField] private string key = "bedroom:nest-asleep";
        [SerializeField, TextArea, Tooltip("Said the first time a monster comes back out of it. PLACEHOLDER words.")]
        private string backLine = "They keep coming back! There has to be a way to stop them... those little lights?";
        [SerializeField, TextArea, Tooltip("Said as it falls asleep. PLACEHOLDER words.")]
        private string sleepLine = "The light got them all!";
        [SerializeField] private AudioClip sleepClip;

        private bool _asleep, _toldBack;
        private float _shrinkAt = -1f;
        private Vector3 _lookScale = Vector3.one;

        public bool Awake_ => isActiveAndEnabled && !_asleep;
        public float RespawnSeconds => respawnSeconds;
        public int LightsLit { get { int n = 0; foreach (NestLight l in lights) if (l != null && l.Lit) n++; return n; } }
        public int LightsAll => lights.Length;
        /// <summary>D-0552: how many of its night-lights are lit, 0 to 1.</summary>
        public float LitShare => lights.Length == 0 ? 0f : LightsLit / (float)lights.Length;

        /// <summary>The awake nest that sends <paramref name="monster"/> out, or null.</summary>
        public static MonsterNest Claiming(DarkMonster monster)
        {
            if (monster == null) return null;
            foreach (MonsterNest n in Live) if (n != null && n.Awake_ && System.Array.IndexOf(n.brood, monster) >= 0) return n;
            return null;
        }

        /// <summary>Where a monster comes back out: on the goo, a little to one side.</summary>
        public Vector3 SpawnPoint()
        {
            Vector2 r = Random.insideUnitCircle * 2f;
            return transform.position + new Vector3(r.x, 0.2f, r.y);
        }

        private void Awake() { if (look != null) _lookScale = look.localScale; }
        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); SaveGame.Changed += Read; Read(); }
        private void OnDisable() { Live.Remove(this); SaveGame.Changed -= Read; }

        private bool _read, _readSaved;
        private int _readSlot;

        /// <summary>Its save mark read again. D-0385, his "the night lamps need to stay lit once lit up": SaveGame.Changed
        /// is raised by every save mark (a coin, a star, a tip), and each one put the lit night-lights out again (his log:
        /// light 1 lit, "1 of 3"; light 3 lit, still "1 of 3"), and a light fills only once. Now nothing is reset unless the
        /// nest's own state is new: the first read, another save slot, or asleep / awake changed.</summary>
        private void Read()
        {
            bool saved = !string.IsNullOrEmpty(key) && SaveGame.Seen(SaveGame.Slot, key);
            int slot = (int)SaveGame.Slot;
            if (_read && slot == _readSlot && saved == _readSaved) return;
            _read = true; _readSlot = slot; _readSaved = saved;
            _asleep = saved;
            _shrinkAt = -1f;
            if (look != null) { look.gameObject.SetActive(!saved); look.localScale = _lookScale; }
            foreach (NestLight l in lights) if (l != null) l.Show(saved);
            if (!saved) _toldBack = false;
        }

        /// <summary>A monster came back out (DarkMonster tells it): the toy's line the first time.</summary>
        public void CameBack()
        {
            if (_toldBack || string.IsNullOrWhiteSpace(backLine)) return;
            _toldBack = true;
            Toasts.Say(backLine, SayStyle.Default);
        }

        /// <summary>A night-light was lit (NestLight tells it): all lit puts it to sleep.</summary>
        public void LightLit()
        {
            if (_asleep) return;
            if (LightsLit < lights.Length) { Playtest.PlayLog.Tell($"monster nest: night-light {LightsLit} of {lights.Length}"); return; }
            Sleep();
        }

        private void Sleep()
        {
            _asleep = true;
            if (!string.IsNullOrEmpty(key)) SaveGame.MarkSeen(SaveGame.Slot, key);
            if (gate != null) gate.OpenByNest();
            foreach (DarkMonster m in brood) if (m != null) m.Vaporize();
            PaintSplats splats = PaintSplats.InScene();
            if (splats != null)
            {
                splats.Puff(transform.position + Vector3.up * 0.5f, Vector3.up, new Color(0.55f, 0.3f, 0.95f), 40, 9f, 0.25f, 4f, 0.9f);
                if (sleepClip != null) splats.Play(sleepClip, transform.position, 1f);
            }
            if (!string.IsNullOrWhiteSpace(sleepLine)) Toasts.Say(sleepLine, SayStyle.Default);
            _shrinkAt = Time.time;
            Playtest.PlayLog.Tell("monster nest: asleep, the brood vaporized");
        }

        private void Update()
        {
            if (look == null || _shrinkAt < 0f) return;
            float k = Mathf.Clamp01((Time.time - _shrinkAt) / 0.8f);
            look.localScale = _lookScale * (1f - k * k);
            if (k >= 1f) { look.gameObject.SetActive(false); _shrinkAt = -1f; }
        }

#if UNITY_EDITOR
        public void Setup(DarkMonster[] b, NestLight[] l, Transform goo, BedroomGate g, AudioClip c) { brood = b; lights = l; look = goo; gate = g; sleepClip = c; }
#endif
    }
}
