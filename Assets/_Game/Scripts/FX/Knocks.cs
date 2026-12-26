using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace ShiftJam
{
    /// <summary>
    /// D-0597: loose things are heard. Everything in the house and the yard that can be picked up, thrown, kicked or run into fell without a
    /// sound; now each says what it is when it knocks into something (Knock, put on them when a scene has loaded), from a few speakers kept
    /// here and put where the knock was. One thing that keeps rattling gets tired and falls silent. What has its own sounds (cars, pins,
    /// dragons, soldiers) keeps them. Resources/Knocks.
    /// </summary>
    public sealed class Knocks : MonoBehaviour
    {
        private static Knocks _one;
        private KnockSettings _s; private AudioSource[] _speakers; private float[] _until; private float _from;
        /// <summary>Knocks heard since the scene began, how many things can knock, and the last one (for checks).</summary>
        public static int Count { get; private set; }
        public static int Things { get; private set; }
        public static string Last { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() { _one = null; Count = Things = 0; Last = ""; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            KnockSettings s = KnockSettings.Load(); if (_one != null || s == null) return;
            var go = new GameObject("Knocks (D-0597)"); DontDestroyOnLoad(go); _one = go.AddComponent<Knocks>(); _one._s = s; _one.Speakers(); _one.PutOn();
        }

        private void OnEnable() => SceneManager.sceneLoaded += Loaded;
        private void OnDisable() => SceneManager.sceneLoaded -= Loaded;
        private void Loaded(Scene scene, LoadSceneMode mode) { if (_s != null) PutOn(); }

        private void Speakers()
        {
            _speakers = new AudioSource[Mathf.Max(1, _s.atOnce)]; _until = new float[_speakers.Length];
            for (int i = 0; i < _speakers.Length; i++) { var a = new GameObject("Speaker " + (i + 1)).AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; a.priority = 190; _speakers[i] = a; }
        }

        private void PutOn()
        {
            _from = Time.time + _s.quietStart; Count = Things = 0;
            foreach (Rigidbody b in FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b.GetComponent<Knock>() != null) { Things++; continue; }
                if ((b.isKinematic && b.GetComponent<Grabbable>() == null && b.GetComponent<Carryable>() == null) || Speaks(b)) continue;
                Collider c = b.GetComponentInChildren<Collider>(true); if (c == null) continue; Things++;
                Renderer r = b.GetComponentInChildren<Renderer>(true); b.gameObject.AddComponent<Knock>().Be(Of(b.name + " " + (r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "")));
            }
        }

        /// <summary>It has sounds of its own, or is no loose thing.</summary>
        private static bool Speaks(Rigidbody b) => b.GetComponent<Danger>() != null || b.GetComponent<ToySoldier>() != null || b.GetComponent<ArcadeCar>() != null || b.GetComponent<DragonRide>() != null || b.GetComponent<HouseSkittlesPinContact>() != null || b.GetComponent<Projectile>() != null || b.GetComponent<CharacterController>() != null || b.GetComponentInParent<PlayerMotor>(true) != null || b.GetComponent<Animator>() != null || b.GetComponent<Joint>() != null;

        private int Of(string name)
        {
            for (int i = 0; i < _s.kinds.Length; i++) foreach (string w in _s.kinds[i].words) if (w.Length > 0 && name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return i;
            return _s.kinds.Length - 1;
        }

        internal static void Heard(Knock what, int kind, Vector3 at, float speed, float size, float share)
        {
            if (_one == null || Time.time < _one._from) return; KnockSettings s = _one._s; if (speed < s.soft || kind < 0 || kind >= s.kinds.Length) return;
            KnockSettings.Kind k = s.kinds[kind]; if (k.bits.Length == 0) return; int free = -1; for (int i = 0; i < _one._speakers.Length; i++) if (Time.time >= _one._until[i]) { free = i; break; }
            if (free < 0) return; float hard = Mathf.InverseLerp(s.soft, s.hard, speed), big = Mathf.InverseLerp(0f, 3.4f, Mathf.Log(Mathf.Max(1f, size))); KnockSettings.Bit bit = k.bits[Random.Range(0, k.bits.Length)]; if (bit.clip == null) return;
            AudioSource a = _one._speakers[free]; a.transform.position = at; a.pitch = k.pitch * Mathf.Lerp(s.smallPitch, s.bigPitch, big) * Random.Range(0.93f, 1.07f); a.minDistance = Mathf.Lerp(3f, 30f, big); a.maxDistance = Mathf.Lerp(s.reachSmall, s.reachBig, big);
            a.clip = bit.clip; a.volume = s.volume * k.volume * Mathf.Lerp(0.25f, 1f, Mathf.Sqrt(hard)) * share; a.time = Mathf.Clamp(bit.from, 0f, Mathf.Max(0f, bit.clip.length - 0.05f)); Earshot.Fit(a); a.Play();
            float lasts = (bit.seconds > 0f ? Mathf.Min(bit.seconds, bit.clip.length - a.time) : bit.clip.length - a.time) / Mathf.Max(0.1f, a.pitch); if (bit.seconds > 0f) a.SetScheduledEndTime(AudioSettings.dspTime + lasts); _one._until[free] = Time.time + Mathf.Min(0.6f, lasts);
            Count++; Last = $"{what.name}: {k.name} at {speed:F0}";
        }

        internal static float Wait => _one != null ? _one._s.wait : 0.1f;
    }
}
