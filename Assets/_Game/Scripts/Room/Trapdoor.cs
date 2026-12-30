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
    /// D-0655: before this save has been in the garden the letters do not open it: the drop led past the rest of act one. The boards
    /// say so once, and the doors stand open as soon as the garden has been seen.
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
        [Header("The hint (D-0365)")]
        [SerializeField, Tooltip("While shut: warm sparks rise through the doors' seam and a soft light pulses under them.")] private bool glow = true;
        [SerializeField] private Color glowColour = new Color(1f, 0.82f, 0.45f);
        [SerializeField, TextArea, Tooltip("Said once per save slot the first time the toy stands on the shut doors. PLACEHOLDER words, his to rewrite.")]
        private string standLine = "Huh... these boards are hollow. I wonder what's down there? Might need something to glide...";
        [Header("Not before (D-0655)")]
        [SerializeField, Tooltip("The room on the house map this save must have been in before the letters open the doors. Empty: at once.")] private string notBefore = "garden";
        [SerializeField, TextArea, Tooltip("Said when the last letter is found and the doors stay shut. PLACEHOLDER words, his to rewrite.")]
        private string stuckLine = "Something clicked under these boards... but they hold. For now.";
        private const string SaidKey = "trapdoor:said";
        private Light _glowLight;
        private ParticleSystem _sparks;
        private Bounds _doorBox;
        private float _nudgeAt;

        private Quaternion[] _shut;
        private bool _open, _relook;
        private float _openedAt = float.NegativeInfinity;
        private AudioSource _voice;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;   // the drop under the doors: who passes it lands softly
            _shut = new Quaternion[doors.Length];
            for (int i = 0; i < doors.Length; i++) if (doors[i] != null) _shut[i] = doors[i].localRotation;
            MeasureDoors();
            if (glow) MakeGlow();
        }

        private void MeasureDoors()
        {
            bool any = false;
            foreach (Transform d in doors)
                if (d != null) foreach (Renderer r in d.GetComponentsInChildren<Renderer>(true)) { if (!any) { _doorBox = r.bounds; any = true; } else _doorBox.Encapsulate(r.bounds); }
            if (!any) _doorBox = new Bounds(transform.TransformPoint(GetComponent<BoxCollider>().center), Vector3.one);
        }

        /// <summary>D-0365, his "maybe add a super bright inviting glow under the trap door": a soft warm light just over the
        /// boards and sparks drifting up out of their seam (seen side-on in the flat run), only while shut.</summary>
        private void MakeGlow()
        {
            Vector3 seam = new Vector3(_doorBox.center.x, _doorBox.max.y, _doorBox.center.z);
            var lightGo = new GameObject("Trapdoor glow");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.position = seam + Vector3.up * 0.6f;
            _glowLight = lightGo.AddComponent<Light>();
            _glowLight.type = LightType.Point; _glowLight.range = 9f; _glowLight.intensity = 2.2f; _glowLight.color = glowColour; _glowLight.shadows = LightShadows.None;

            var sparkGo = new GameObject("Trapdoor sparks");
            sparkGo.transform.SetParent(transform, false);
            sparkGo.transform.position = seam;
            _sparks = sparkGo.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparks.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(glowColour, new Color(1f, 0.95f, 0.7f));
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = _sparks.emission; emission.rateOverTime = 22f;
            var shape = _sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.3f, _doorBox.size.x * 0.25f), 0.05f, Mathf.Max(1f, _doorBox.size.z * 0.9f));
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = _sparks.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = sparkGo.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null) r.sharedMaterial = new Material(sh) { name = "Trapdoor sparks" };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void ShowGlow(bool on)
        {
            if (_glowLight != null && _glowLight.enabled != on) _glowLight.enabled = on;
            if (_glowLight != null && on) _glowLight.intensity = 2.2f * (0.8f + 0.2f * Mathf.Sin(Time.time * 2.4f));
            if (_sparks != null) { if (on && !_sparks.isPlaying) _sparks.Play(); else if (!on && _sparks.isPlaying) _sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        }

        /// <summary>The toy stands on the shut doors: its line, once per slot.</summary>
        private void Nudge()
        {
            if (_open || !May || string.IsNullOrWhiteSpace(standLine) || SaveGame.Seen(SaveGame.Slot, SaidKey)) return;
            GameObject player = GameObject.Find("Player");
            if (player == null) return;
            Vector3 p = player.transform.position;
            if (p.x < _doorBox.min.x - 0.5f || p.x > _doorBox.max.x + 0.5f || p.z < _doorBox.min.z || p.z > _doorBox.max.z) return;
            if (p.y < _doorBox.max.y - 0.5f || p.y > _doorBox.max.y + 2.5f) return;
            SaveGame.MarkSeen(SaveGame.Slot, SaidKey);
            Toasts.Say(standLine, SayStyle.Default);
            Playtest.PlayLog.Tell("trapdoor: the toy wonders what is under the boards");
        }

        private void OnEnable() { SaveGame.Changed += Relook; Set(Earned(), true); }
        private void OnDisable() => SaveGame.Changed -= Relook;
        // looked at a frame later: the reward is kept a moment before On All Found opens the doors, which must be heard
        private void Relook() => _relook = true;

        private bool Earned() => May && zone != null && SaveGame.Seen(SaveGame.Slot, FlatLetter.RewardKeyOf(zone.Id));
        private bool May => LockCode.Says ?? (string.IsNullOrEmpty(notBefore) || NetSession.InParty || MapRoom.Been(notBefore));

        /// <summary>The letters are all found: the doors drop open (On All Found calls this).</summary>
        public void Open()
        {
            if (_open) return;
            if (!May) { if (!string.IsNullOrWhiteSpace(stuckLine)) Toasts.Say(stuckLine, SayStyle.Default); Playtest.PlayLog.Tell("trapdoor: the letters are found, the doors wait for the garden"); return; }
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
            ShowGlow(glow && !_open && May);
            if (!_open && Time.time >= _nudgeAt) { _nudgeAt = Time.time + 0.25f; Nudge(); }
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
