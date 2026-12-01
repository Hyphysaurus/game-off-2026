using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// D-0347, his "a cinematic might show a core ESCAPING or being VACUUMED OUT by enemies or monsters at which point ALL
    /// COLOR of that area is removed! then player is prompted to recolor". The Colour Corner under the blanket fort starts
    /// in full colour, its colour core (a big glowing gem) floating over the rug and the mischief soldiers idle. The first
    /// time this PC's player comes near the fort's mouth on a save slot, a camera move plays (its RoomReveal, id
    /// "heist:colourcorner") and, on the move's own clock:
    /// - three slime thieves hop in through the mouth and ring the core (an angry call);
    /// - they pull on it: the core shakes and stretches toward the lead thief, colour streams out of every toy into it
    ///   (a rising charge), and the colour drains from the nearest toys outward while the fort's grey look comes up;
    /// - the core is gulped by the lead thief (a pop) and the thieves hop off out of the mouth and vanish (a whoosh);
    /// - the last shot frames the two gun stands, then the card "PAINT IT BACK" (ObjectiveSet > Arrivals, colour-heist).
    /// From then on the corner is the grey colouring test it always was (the soldiers wake, the clock waits for paint).
    /// Everything follows the camera move's clock, so a skip lands straight on the end. A save slot that has seen it, a
    /// reset after it, or an online party: grey as before, no core, no thieves. Offline only (as the corner's zone).
    /// Made by Shift Jam > Arsenal > Land Colour Heist (D-0347).
    /// </summary>
    public sealed class ColourHeist : MonoBehaviour, IResettable
    {
        public const string SeenId = "heist:colourcorner";
        private const string ArsenalRevealId = "reveal:arsenal";   // the heist's last shot frames the guns: that move is not needed

        [SerializeField] private ColourCorner corner;
        [SerializeField, Tooltip("The fort's grey look (the corner zone's local Volume): off before the heist, up as the colour drains.")] private Volume grade;
        [SerializeField, Tooltip("The camera move; its id must be heist:colourcorner. Its clock drives the whole heist.")] private RoomReveal shot;
        [SerializeField] private Transform core;
        [SerializeField] private Light coreLight;
        [SerializeField, Tooltip("The thieves (looks only), hidden but before and after.")] private Transform[] thieves = new Transform[0];
        [SerializeField, Tooltip("Where the thieves come in from and run off to (just outside the fort's mouth).")] private Transform mouth;
        [SerializeField, Tooltip("Where the player must come within Radius of.")] private Transform near;
        [SerializeField, Min(1f)] private float radius = 30f;
        [SerializeField] private string arrivalId = "colour-heist";

        [Header("Timing, seconds on the camera move's clock")]
        [SerializeField] private Vector2 enter = new Vector2(0.4f, 1.8f);
        [SerializeField] private Vector2 pull = new Vector2(1.8f, 4.2f);
        [SerializeField] private Vector2 drain = new Vector2(2.0f, 5.0f);
        [SerializeField] private Vector2 gulp = new Vector2(4.2f, 4.6f);
        [SerializeField] private Vector2 flee = new Vector2(4.8f, 6.6f);

        [Header("Look")]
        [SerializeField, Min(0f)] private float ringRadius = 7f;
        [SerializeField, Min(0f)] private float hopHeight = 2.2f;
        [SerializeField, Min(0.1f)] private float hopsPerSecond = 2.6f;
        [SerializeField, Min(0f)] private float streamEvery = 0.18f;
        [SerializeField] private Color[] streamColours = { new Color(1f, 0.35f, 0.4f), new Color(1f, 0.8f, 0.25f), new Color(0.35f, 0.8f, 1f), new Color(0.5f, 1f, 0.5f), new Color(0.8f, 0.5f, 1f) };

        [Header("Sound")]
        [SerializeField] private AudioClip arriveClip;
        [SerializeField] private AudioClip pullClip;
        [SerializeField] private AudioClip gulpClip;
        [SerializeField] private AudioClip fleeClip;

        private enum Phase { Before, Running, After }
        private Phase _phase = Phase.After;
        private bool _look;
        private Transform _player;
        private float _lookAt, _streamAt, _last;
        private Vector3 _coreHome, _coreScale;
        private Vector3[] _thiefScale = new Vector3[0];
        private float[] _drainDelay = new float[0];
        private float _coreLightBase;
        private bool _arrived, _pulled, _gulped, _fled;
        private ColourCornerZone _zone;
        private bool _settled;   // the first settle is always told (the play log)
        private AudioSource _voice;   // the heist's own sound: flat (2D), so a camera far across the fort hears it whole

        private void Awake()
        {
            if (core != null) { _coreHome = core.position; _coreScale = core.localScale; }
            if (coreLight != null) _coreLightBase = coreLight.intensity;
            _thiefScale = new Vector3[thieves.Length];
            for (int i = 0; i < thieves.Length; i++) if (thieves[i] != null) _thiefScale[i] = thieves[i].localScale;
        }

        private void OnEnable() { SaveGame.Changed += Relook; _look = true; }
        private void OnDisable() { SaveGame.Changed -= Relook; }
        private void Relook() => _look = true;

        /// <summary>F9, a New Game, the corner's Enter: looked at again next frame (after every other reset has run).</summary>
        public void ResetState() => _look = true;

        private void LateUpdate()
        {
            if (_look && _phase != Phase.Running) { _look = false; Settle(); }
            switch (_phase)
            {
                case Phase.Before: Idle(); Watch(); break;
                case Phase.Running: Run(); break;
            }
        }

        /// <summary>Before the heist on this slot (and offline): the corner in full colour, held; else as it always was.</summary>
        private void Settle()
        {
            bool before = !NetSession.InParty && !SaveGame.Seen(SaveGame.Slot, SeenId) && corner != null;
            if (before)
            {
                if (_phase != Phase.Before) Playtest.PlayLog.Tell("colour heist: waiting (the fort in full colour, the core over the rug)");
                _phase = Phase.Before;
                SaveGame.MarkSeen(SaveGame.Slot, ArsenalRevealId);   // the heist shows the guns itself
                corner.Hold(true);
                foreach (Colourable thing in corner.Things) if (thing != null) thing.SetColour(1f);
                if (grade != null) grade.weight = 0f;
                ShowCore(true, 1f);
                ShowThieves(false);
            }
            else
            {
                if (_phase != Phase.After || !_settled) Playtest.PlayLog.Tell("colour heist: not this time (" + (NetSession.InParty ? "a party" : corner == null ? "no corner" : "this slot has seen it") + ")");
                if (_phase == Phase.Before && corner != null) foreach (Colourable thing in corner.Things) if (thing != null) thing.SetColour(0f);
                _phase = Phase.After;
                if (corner != null) corner.Hold(false);
                if (grade != null) grade.weight = 1f;
                ShowCore(false, 0f);
                ShowThieves(false);
            }
            _settled = true;
        }

        /// <summary>The core turns, bobs and glows while it waits.</summary>
        private void Idle()
        {
            if (core == null) return;
            core.position = _coreHome + Vector3.up * (Mathf.Sin(Time.time * 1.3f) * 0.6f * _coreScale.y);
            core.Rotate(Vector3.up, 40f * Time.deltaTime, Space.World);
            if (coreLight != null)
            {
                coreLight.intensity = _coreLightBase * (0.85f + 0.15f * Mathf.Sin(Time.time * 2.1f));
                coreLight.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.08f, 1f), 0.45f, 1f);
            }
        }

        /// <summary>Starts the heist when this PC's player comes near (on foot or as anything), the way being clear.</summary>
        private void Watch()
        {
            if (shot == null || shot.Running || GameMode.Current == GameMode.Mode.Build || Time.timeScale <= 0f) return;
            if (_player == null)
            {
                if (Time.unscaledTime < _lookAt) return;
                _lookAt = Time.unscaledTime + 0.5f;
                GameObject found = GameObject.Find("Player");
                if (found == null) return;
                _player = found.transform;
            }
            if (!_player.gameObject.activeInHierarchy) return;
            // D-0354: near the mouth, OR inside the fort (any way in: its sides are open too), OR near the core. The
            // first build asked for the mouth only, and a toy walking in along a side never set it off.
            Vector3 at = near != null ? near.position : transform.position;
            bool byMouth = (_player.position - at).sqrMagnitude <= radius * radius;
            if (_zone == null && corner != null) _zone = corner.GetComponentInChildren<ColourCornerZone>(true);
            bool inside = _zone != null && _zone.PlayerInside;
            Vector3 flat = _player.position - _coreHome; flat.y = 0f;
            bool byCore = flat.sqrMagnitude <= radius * radius;
            if (!byMouth && !inside && !byCore) return;
            Playtest.PlayLog.Tell("colour heist: starts (" + (byMouth ? "by the mouth" : inside ? "inside the fort" : "by the core") + ")");
            Begin();
        }

        private void Begin()
        {
            _phase = Phase.Running;
            _arrived = _pulled = _gulped = _fled = false;
            _last = 0f; _streamAt = 0f;
            // the drain runs nearest first: each toy's start, as a share of the drain window
            var things = corner.Things;
            _drainDelay = new float[things.Count];
            float far = 1e-3f;
            for (int i = 0; i < things.Count; i++) if (things[i] != null) far = Mathf.Max(far, Vector3.Distance(things[i].transform.position, _coreHome));
            for (int i = 0; i < things.Count; i++) _drainDelay[i] = things[i] != null ? 0.6f * Vector3.Distance(things[i].transform.position, _coreHome) / far : 0f;
            ShowThieves(true);
            shot.Play(true);
            SaveGame.MarkSeen(SaveGame.Slot, SeenId);
            Run();
        }

        private void Run()
        {
            if (shot == null) { End(); return; }
            float t = shot.Running ? shot.Clock : float.MaxValue;   // the move over (or switched off): straight to the end
            PaintSplats splats = PaintSplats.InScene();
            Vector3 home = _coreHome;
            Vector3 lead = thieves.Length > 0 && thieves[0] != null ? thieves[0].position : home;

            // the thieves: in through the mouth to a ring round the core, then off out again
            for (int i = 0; i < thieves.Length; i++)
            {
                Transform th = thieves[i];
                if (th == null) continue;
                Vector3 ring = Ring(i);
                Vector3 outside = mouth != null ? mouth.position + mouth.right * ((i - (thieves.Length - 1) * 0.5f) * ringRadius * 0.6f) : home;
                float stagger = i * 0.15f;
                float kIn = Smooth((t - enter.x - stagger) / Mathf.Max(0.01f, enter.y - enter.x));
                float kOut = Smooth((t - flee.x - stagger) / Mathf.Max(0.01f, flee.y - flee.x));
                Vector3 pos = kOut > 0f ? Vector3.Lerp(ring, outside, kOut) : Vector3.Lerp(outside, ring, kIn);
                bool hopping = (kIn > 0f && kIn < 1f) || (kOut > 0f && kOut < 1f);
                if (hopping) pos.y += Mathf.Abs(Mathf.Sin(t * hopsPerSecond * Mathf.PI)) * hopHeight * _thiefScale[i].y;
                else if (t >= pull.x && t < gulp.y) pos.y += Mathf.Abs(Mathf.Sin(t * 9f + i)) * 0.25f * _thiefScale[i].y;   // tugging
                th.position = pos;
                Vector3 face = (kOut > 0f ? outside - ring : home - pos); face.y = 0f;
                if (face.sqrMagnitude > 1e-4f) th.rotation = Quaternion.Slerp(th.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-10f * Time.deltaTime));
                // appear at the start, vanish at the very end of the flight
                float grow = Smooth((t - enter.x - stagger) / 0.25f) * (1f - Smooth((t - flee.y - stagger + 0.25f) / 0.25f));
                th.localScale = _thiefScale[i] * Mathf.Max(0.001f, grow);
                th.gameObject.SetActive(grow > 0.002f);
            }

            // the core: shaken and stretched toward the lead thief, then gulped
            if (core != null)
            {
                float k = Smooth((t - pull.x) / Mathf.Max(0.01f, pull.y - pull.x));
                float g = Smooth((t - gulp.x) / Mathf.Max(0.01f, gulp.y - gulp.x));
                Vector3 toward = (lead + Vector3.up * _thiefScale[0].y) - home;
                Vector3 shake = k > 0f && g < 1f ? Random.insideUnitSphere * 0.25f * k * _coreScale.y : Vector3.zero;
                core.position = Vector3.Lerp(home + toward * (0.25f * k), lead + Vector3.up * _thiefScale[0].y, g) + shake;
                float stretch = 1f + 0.6f * k;
                if (toward.sqrMagnitude > 1e-4f) core.rotation = Quaternion.Slerp(core.rotation, Quaternion.FromToRotation(Vector3.up, toward.normalized), k);
                core.localScale = Vector3.Scale(_coreScale, new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f / Mathf.Sqrt(stretch))) * Mathf.Max(0.001f, 1f - g);
                core.gameObject.SetActive(g < 0.999f);
                if (coreLight != null) coreLight.intensity = _coreLightBase * (1f + 1.5f * k) * (1f - g);
            }

            // colour streams out of the toys into the core while they pull
            if (splats != null && t >= pull.x && t < gulp.x && Time.time >= _streamAt && streamColours.Length > 0)
            {
                _streamAt = Time.time + streamEvery;
                foreach (Colourable thing in corner.Things)
                {
                    if (thing == null || thing.Colour <= 0.05f) continue;
                    Vector3 from = thing.transform.position + Vector3.up * (thing.Height * 0.6f);
                    Vector3 way = core != null ? core.position - from : Vector3.up;
                    float seconds = 0.55f;
                    splats.Puff(from, way.normalized, streamColours[Random.Range(0, streamColours.Length)], 4, way.magnitude / seconds, 0.18f * Mathf.Max(1f, thing.Radius * 0.15f), 0f, seconds);
                }
            }

            // the colour drains, nearest first, and the fort's grey look comes up with it
            var things = corner.Things;
            for (int i = 0; i < things.Count && i < _drainDelay.Length; i++)
            {
                if (things[i] == null) continue;
                float span = (drain.y - drain.x) * 0.4f;
                float start = drain.x + (drain.y - drain.x - span) * _drainDelay[i] / 0.6f;
                float c = 1f - Smooth((t - start) / Mathf.Max(0.01f, span));
                if (Mathf.Abs(things[i].Colour - c) > 0.001f) things[i].SetColour(c);
            }
            if (grade != null) grade.weight = Smooth((t - drain.x) / Mathf.Max(0.01f, drain.y - drain.x));

            // the sounds, once each as the clock passes them
            if (splats != null)
            {
                if (!_arrived && t >= enter.x) { _arrived = true; Say(arriveClip); }
                if (!_pulled && t >= pull.x && t < gulp.x) { _pulled = true; Say(pullClip); }
                if (!_gulped && t >= gulp.y && t < flee.y) { _gulped = true; Say(gulpClip); splats.Puff(lead + Vector3.up * _thiefScale[0].y, Vector3.up, Color.white, 18, 6f * _coreScale.y, 0.25f, 4f, 0.6f); }
                if (!_fled && t >= flee.x && t < flee.y) { _fled = true; Say(fleeClip); }
            }
            _last = t;
            if (!shot.Running) End();
        }

        private void End()
        {
            Playtest.PlayLog.Tell("colour heist: over, PAINT IT BACK");
            _phase = Phase.After;
            foreach (Colourable thing in corner.Things) if (thing != null) thing.SetColour(0f);
            if (grade != null) grade.weight = 1f;
            ShowCore(false, 0f);
            ShowThieves(false);
            corner.Hold(false);
            if (_player != null) ObjectiveHelpers.Arrive(arrivalId, _player);
        }

        /// <summary>One of the heist's sounds, flat and whole (it is the cutscene's, not a place's).</summary>
        private void Say(AudioClip clip)
        {
            if (clip == null) return;
            if (_voice == null)
            {
                _voice = gameObject.AddComponent<AudioSource>();
                _voice.playOnAwake = false;
                _voice.spatialBlend = 0f;
            }
            _voice.PlayOneShot(clip, 1f);
        }

        private Vector3 Ring(int i)
        {
            // a half ring on the mouth's side of the core, on the floor under it
            Vector3 toMouth = mouth != null ? mouth.position - _coreHome : Vector3.back;
            toMouth.y = 0f;
            if (toMouth.sqrMagnitude < 1e-4f) toMouth = Vector3.back;
            float a = thieves.Length > 1 ? Mathf.Lerp(-60f, 60f, i / (float)(thieves.Length - 1)) : 0f;
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * toMouth.normalized;
            Vector3 p = _coreHome + dir * ringRadius;
            p.y = mouth != null ? mouth.position.y : _coreHome.y;
            return p;
        }

        private void ShowCore(bool on, float scale)
        {
            if (core == null) return;
            core.gameObject.SetActive(on);
            core.position = _coreHome;
            core.rotation = Quaternion.identity;
            core.localScale = _coreScale * Mathf.Max(0.001f, scale);
            if (coreLight != null) coreLight.intensity = on ? _coreLightBase : 0f;
        }

        private void ShowThieves(bool on)
        {
            for (int i = 0; i < thieves.Length; i++) if (thieves[i] != null)
            {
                thieves[i].gameObject.SetActive(on);
                thieves[i].localScale = on ? _thiefScale[i] * 0.001f : _thiefScale[i];
            }
        }

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

#if UNITY_EDITOR
        /// <summary>The lander's.</summary>
        public void Setup(ColourCorner c, Volume g, RoomReveal s, Transform coreT, Light l, Transform[] th, Transform mouthT, Transform nearT, AudioClip a, AudioClip p, AudioClip gu, AudioClip f)
        {
            corner = c; grade = g; shot = s; core = coreT; coreLight = l; thieves = th; mouth = mouthT; near = nearT;
            arriveClip = a; pullClip = p; gulpClip = gu; fleeClip = f;
        }
#endif
    }
}
