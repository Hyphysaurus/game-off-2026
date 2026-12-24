using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0578 (his "whats the strange wooshing noise?" in the toy box: two paint cans under the garage's ceiling, right below it; then
    /// "lets make sure w have no other regional audio issues like that"). What every sound with a place of its own keeps to, whoever made it:
    /// 1. Not through a floor. The storeys are the house's MapRooms; what is on another one than the ear is mute.
    /// 2. Silent where its reach (Max Distance) ends. Many sources are partly flat (Spatial Blend under 1) to sound full from near by;
    ///    that part had no end and was heard in the whole house. Over the far half of its reach it turns into a sound with a place.
    /// Flat sounds (music, the interface, what the player does) are left alone: make a sound flat to have it heard everywhere.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class Earshot : MonoBehaviour
    {
        private const float Look = 0.15f, Gather = 1f;     // seconds
        private const float UnderFloor = 6f, Edge = 8f;    // a storey begins this far under its floor, a room ends this far outside its walls

        private sealed class Heard { public AudioSource Source; public float Blend, Written; public bool Muted; }

        private static Earshot one;
        private readonly Dictionary<AudioSource, Heard> _known = new Dictionary<AudioSource, Heard>();
        private readonly List<Heard> _all = new List<Heard>();
        private readonly List<AudioSource> _gone = new List<AudioSource>();
        private AudioListener _ear;
        private Transform _player;
        private Vector3 _at;
        private float? _storey;
        private float _look, _gather;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => one = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (one != null) return;
            var go = new GameObject("Earshot (D-0578)");
            DontDestroyOnLoad(go);
            one = go.AddComponent<Earshot>();
        }

        /// <summary>For a source made in code that is about to play: right from its first note on (any other is found within a second).</summary>
        public static void Fit(AudioSource source)
        {
            if (one == null || source == null || !one.Place()) return;
            one.Set(one.Know(source));
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now >= _gather) { _gather = now + Gather; Collect(); }
            if (now < _look) return;
            _look = now + Look;
            if (!Place()) return;
            for (int i = 0; i < _all.Count; i++) if (_all[i].Source != null) Set(_all[i]);
        }

        private void Collect()
        {
            _all.Clear();
            foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) _all.Add(Know(a));
            if (_player == null) { GameObject p = GameObject.Find("Player"); if (p != null) _player = p.transform; }
            if (_known.Count < _all.Count * 2 + 64) return;
            foreach (AudioSource a in _known.Keys) if (a == null) _gone.Add(a);
            foreach (AudioSource a in _gone) _known.Remove(a);
            _gone.Clear();
        }

        private Heard Know(AudioSource a)
        {
            if (!_known.TryGetValue(a, out Heard h)) _known[a] = h = new Heard { Source = a, Blend = a.spatialBlend, Written = a.spatialBlend };
            return h;
        }

        /// <summary>Where the ear is, and on which storey: the camera's, or the player's when the camera looks in from outside the rooms.</summary>
        private bool Place()
        {
            if (_ear == null || !_ear.isActiveAndEnabled)
            {
                _ear = null;
                foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (l.isActiveAndEnabled) { _ear = l; break; }
                if (_ear == null) return false;
            }
            _at = _ear.transform.position;
            _storey = Storey(_at);
            if (!_storey.HasValue && _player != null) _storey = Storey(_player.position);
            return true;
        }

        private void Set(Heard h)
        {
            AudioSource a = h.Source;
            float blend = a.spatialBlend;
            if (!Mathf.Approximately(blend, h.Written)) h.Blend = blend;   // its owner has set it anew
            h.Written = blend;
            bool flat = h.Blend < 0.02f, other = false;
            if (!flat)
            {
                Vector3 at = a.transform.position;
                if (h.Blend < 0.99f)
                {
                    float want = Mathf.Lerp(h.Blend, 1f, Mathf.InverseLerp(0.5f, 1f, Vector3.Distance(at, _at) / Mathf.Max(0.01f, a.maxDistance)));
                    if (!Mathf.Approximately(want, blend)) { a.spatialBlend = want; h.Written = a.spatialBlend; }
                }
                if (_storey.HasValue) { float? s = Storey(at); other = s.HasValue && Mathf.Abs(s.Value - _storey.Value) > 1f; }
            }
            if (other != h.Muted) { a.mute = other; h.Muted = other; }
        }

        /// <summary>The height of the floor a place is over, in the house or the yard. Null outside every room.</summary>
        private static float? Storey(Vector3 p)
        {
            float? best = null;
            IReadOnlyList<MapRoom> rooms = MapRoom.All;
            for (int i = 0; i < rooms.Count; i++)
            {
                MapRoom r = rooms[i];
                if (r == null) continue;
                Vector3 d = p - r.transform.position;
                if (d.y < -UnderFloor || Mathf.Abs(d.x) > r.Size.x * 0.5f + Edge || Mathf.Abs(d.z) > r.Size.z * 0.5f + Edge) continue;
                if (!best.HasValue || r.FloorY > best.Value) best = r.FloorY;
            }
            return best;
        }
    }
}
