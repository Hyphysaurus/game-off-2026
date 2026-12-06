using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0263, his "collecting stars should create a visual pop ... the Mario 64 or Bananza ... you got a star!": the gold
    /// star celebration for this PC's player only. Objectives.AwardStar starts it (<see cref="Celebrate"/>);
    /// numbers, sounds and colours on Resources/StarGot (StarGotSettings, master Celebrate On).
    /// - The game slows to Slow Scale for Slow Seconds: Feel's time manager when the scene has one (Greybox does, as for the
    ///   knockout slow-down, D-0258), else the time scale itself; offline only, never in a party, never over a menu or
    ///   another slow-down. A pause in the middle is waited out, and time is only put back if it is still the slow-down's.
    /// - The player's keys are taken (the bench's way: PlayerInput switched off and back on), the camera swings round in
    ///   front of the player and pushes in. That is drawn over this player's own rig after it has placed itself each frame,
    ///   never by changing it, so when the blend back ends the rig is exactly where it would have been.
    /// - The body plays the Cheer state (both arms up) through its own Animator (PlayerAnimation.Play, then Resume), on
    ///   foot with empty hands; no state on the controller (Land Star Get not run): the body is left alone.
    /// - HIS star (Art/Star/NitroStar.fbx, D-0068) in his colour for the zone rises from the chest to over the head,
    ///   spinning, flares, and bursts in gold sparkles (tinted toward the zone's rim colour) and confetti.
    /// - The big pixel card (StarGotCard) with ObjectiveSet's own words (SHINY!, the star's title, the count) replaces the
    ///   SHINY! toast while it shows; without the card (Card On off, or no pixel kit) the toast shows as before.
    /// - The fanfare, the chime, the kid's cheer by body; the music dips under it (CourseAudio.Duck).
    /// - A fresh confirm press after Skip After jumps to the way back.
    /// Stars are never awarded in a party (Objectives.Live), so online nothing plays; the party checks here are kept so
    /// time is never slowed for others should that change. A second star while one plays shows its toast.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // after the camera rig and the body have placed themselves this frame
    public sealed class StarGot : MonoBehaviour
    {
        private static readonly int Cheer = Animator.StringToHash(StarGotSettings.CheerState);
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Vector3[] ShotTurns = { Vector3.zero, new Vector3(0f, 35f, 0f), new Vector3(0f, -35f, 0f), new Vector3(0f, 70f, 0f), new Vector3(0f, -70f, 0f) };
        private const float StarFrom = 0.55f;   // where the star starts: the chest, in the player's heights from the feet

        private enum Slow { None, Feel, Own }

        private static StarGot _now;

        private StarGotSettings _s;
        private StarGotSettings.Palette _palette;
        private Transform _player;
        private ShoulderCamera _rig;
        private PlayerInput _input;
        private PlayerAnimation _anim;
        private bool _tookInput, _cheering, _shot;
        private float _tall = 1.8f, _scale = 1f, _t, _outAt = -1f, _spin;
        private Vector3 _shotWay = Vector3.forward;
        private float _shotRoom = float.MaxValue;
        private Vector3 _shotFeet;                       // the feet when it starts: the shot never chases the cheering body
        private bool _shotPosed;                         // the rig's pose at the start is taken (first LateUpdate)
        private Vector3 _shotStartPos;
        private Quaternion _shotStartRot = Quaternion.identity;
        private bool _ride;   // D-0331: play goes on (Keep Playing)
        private Slow _slow;
        private float _slowSet = 1f, _fixedWas = 0.02f;

        private Transform _star;
        private Renderer[] _starRenderers;
        private MaterialPropertyBlock _block;
        private Color _emission = Color.black;
        private Light _light;
        private float _baseScale = 1f;   // the star's full size: its width fitted to Star Size
        private StarGotCard _card;
        private AudioSource _audio;
        private AudioClip _voice;
        private bool _carded, _flared, _done;
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _now = null;

        /// <summary>True while a celebration plays.</summary>
        public static bool Playing => _now != null;

        /// <summary>D-0407: the celebration has the screen: the D-0263 moment (keys taken, camera, big card), not the
        /// ride-along of Keep Playing (D-0331), where play and the toasts go on.</summary>
        public static bool TakesScreen => _now != null && !_now._ride;

        /// <summary>
        /// A gold star was just earned: plays the celebration for this PC's player. True when its card shows (then the
        /// caller shows no toast); false when it is off, already playing, there is no player, or there is no card to show
        /// (the rest may still play then, and the toast shows the words).
        /// </summary>
        public static bool Celebrate(string title, int count, int total, string toastWords, bool withTitle, string countFormat)
        {
            StarGotSettings s = StarGotSettings.Load();
            if (s == null || !s.celebrateOn || !Application.isPlaying || _now != null) return false;
            ShoulderCamera rig = LocalRig();
            Transform player = rig != null ? rig.Target : null;
            if (player == null) { GameObject found = GameObject.Find("Player"); player = found != null ? found.transform : null; }
            if (player == null) return false;

            var go = new GameObject("Star Got (D-0263)");
            SceneManager.MoveGameObjectToScene(go, player.gameObject.scene);   // goes with the player's scene, and puts time back if that closes
            _now = go.AddComponent<StarGot>();
            return _now.Begin(s, player, rig, title, count, total, toastWords, withTitle, countFormat);
        }

        /// <summary>This PC's camera rig on foot: awake, switched on, following a player. Offline there is one.</summary>
        private static ShoulderCamera LocalRig()
        {
            IReadOnlyList<ShoulderCamera> all = ShoulderCamera.All;
            for (int i = 0; i < all.Count; i++)
            {
                ShoulderCamera rig = all[i];
                if (rig != null && rig.isActiveAndEnabled && rig.Target != null && rig.Target.GetComponent<PlayerMotor>() != null) return rig;
            }
            return null;
        }

        private bool Begin(StarGotSettings s, Transform player, ShoulderCamera rig, string title, int count, int total, string toastWords, bool withTitle, string countFormat)
        {
            _s = s; _player = player; _rig = rig;
            ChartZone zone = Objectives.ZoneAt(Objectives.CurrentZone);
            s.LookFor(zone != null ? zone.id : null, out _palette, out Material starLook);

            var motor = player.GetComponent<PlayerMotor>();
            _scale = motor != null ? Mathf.Max(1e-4f, motor.Scale) : Mathf.Max(1e-4f, player.lossyScale.y);
            var capsule = player.GetComponent<CharacterController>();
            _tall = (capsule != null ? capsule.height : 1.8f) * _scale;

            FirstPersonMode fp = FirstPersonMode.Active;
            bool firstPerson = fp != null && fp.gameObject == player.gameObject;
            bool onFoot = motor != null && motor.isActiveAndEnabled && !firstPerson && rig != null && rig.isActiveAndEnabled
                          && rig.Rail == null && !rig.LeavingRail && !rig.Chasing && !rig.MenuHeld;

            _ride = s.keepPlaying;   // D-0331: play goes on, the star rides along over the head
            _input = player.GetComponent<PlayerInput>();
            _tookInput = !_ride && _input != null && _input.enabled;
            if (_tookInput) _input.enabled = false;

            if (!_ride) StartSlow();
            CourseAudio.Duck(s.musicDuck, _ride ? 1.2f : s.holdSeconds + s.outSeconds);   // D-0331: a short dip under the joy voice

            // The cheer: on foot, empty hands (a weapon or a carried thing has the arms on their own layers).
            _anim = player.GetComponent<PlayerAnimation>();
            var holder = player.GetComponent<WeaponHolder>();
            var carrier = player.GetComponent<Carrier>();
            bool handsFree = !(holder != null && holder.Armed) && !(carrier != null && (carrier.Held != null || carrier.ToolUp));
            if (!_ride && s.cheerOn && onFoot && handsFree && _anim != null && _anim.Has(Cheer))
            {
                float speed = Mathf.Max(0.05f, s.cheerSpeed);
                _anim.Play(Cheer, speed, s.cheerFrom / speed);   // the offset is in played seconds (PlayerAnimation.Play)
                _cheering = true;
            }

            _shot = !_ride && s.cameraOn && onFoot;
            if (_shot) FindShot();

            MakeStar(s, starLook);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.dopplerLevel = 0f;
            var body = player.GetComponent<PlayerBody>();
            int bodyIndex = body != null ? body.Index : 0;
            if (s.voices != null && s.voices.Length > 0) _voice = s.voices[Mathf.Clamp(bodyIndex, 0, s.voices.Length - 1)];

            if (!_ride && s.cardOn)
            {
                Words(toastWords, count, total, countFormat, out string word, out string countLine);
                _card = StarGotCard.Make(transform, _palette, word, title, countLine, s.wordSize, s.cardRise, s.cardPop);
                if (_card != null) _card.Tick(-1f);
            }
            return _card != null;
        }

        /// <summary>Name the reward explicitly, even when the short toast only says SHINY.</summary>
        private static void Words(string toast, int count, int total, string countFormat, out string word, out string countLine)
        {
            word = "STAR COLLECTED!";
            countLine = total > 0 ? $"{count} / {total} STARS" : $"{count} STARS";
        }

        // ------------------------------------------------------------------------------------------------ the timeline

        private void Update()
        {
            if (_done) return;
            if (_player == null) { Finish(); return; }
            bool paused = PauseMenu.IsOpen || Time.timeScale <= 0f;
            float dt = paused ? 0f : Time.unscaledDeltaTime;
#if UNITY_EDITOR
            // Offline frame capture advances game time at its chosen rate, but Unity's
            // unscaled clock still follows rendering cost. Keep the reward readable in footage.
            if (!paused && Time.captureFramerate > 0) dt = 1f / Time.captureFramerate;
#endif
            _t += dt;

            if (_slow != Slow.None && _t >= _s.slowSeconds) EndSlow();
            if (_outAt < 0f && (_t >= _s.holdSeconds || (!_ride && !paused && _t >= _s.skipAfter && AnyPress()))) _outAt = _t;

            if (!_carded && _t >= _s.cardAt)
            {
                _carded = true;
                // D-0331: riding along, the toast plays the star sound (Objectives), so no fanfare over it
                if (!_ride) { if (_s.fanfare != null) Play(_s.fanfare, _s.fanfareVolume); else UiAudio.Play(UiAudio.Kind.Win); }
                Play(_voice, _s.voiceVolume);
            }
            if (_card != null)
            {
                if (_outAt < 0f) _card.Tick(_t - _s.cardAt);
                else _card.Out((_t - _outAt) / Mathf.Max(0.05f, _s.outSeconds * 0.6f));
            }
            if (!_flared && _t >= _s.flareAt)
            {
                _flared = true;
                Play(_s.chime, _s.chimeVolume);
                Vector3 at = _star != null ? _star.position : _player.position + Vector3.up * _tall * _s.starHeight;
                Burst(_s.sparkle, at, _s.sparkleSize, _s.sparkleTint);
                Burst(_s.confetti, at, _s.confettiSize, 0f);
            }
            _spin += 360f * _s.starSpin * (1f + 3f * Mathf.Exp(-_t * 3f)) * dt;   // fast as it appears, settling

            if (_outAt >= 0f && _t >= _outAt + _s.outSeconds) Finish();
        }

        private void LateUpdate()
        {
            if (_done || _player == null) return;
            float o = _outAt < 0f ? 0f : Ease((_t - _outAt) / Mathf.Max(0.05f, _s.outSeconds));
            Star(o);
            if (_shot) Shot(o);
        }

        /// <summary>Only a fresh confirm press; movement, clicking and shoulder buttons never dismiss the reward.</summary>
        private static bool AnyPress()
        {
            Keyboard k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
            foreach (Gamepad g in Gamepad.all)
                if (g.buttonSouth.wasPressedThisFrame)
                    return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the slow-down

        private void StartSlow()
        {
            if (!_s.slowOn || _s.slowSeconds <= 0f || _s.slowScale >= 1f) return;
            if (NetSession.Online || NetSession.InParty) return;   // time is everyone's there
            if (!Mathf.Approximately(Time.timeScale, 1f)) return;  // another slow-down or a pause has it
            if (PauseMenu.IsOpen || TitleMenu.IsOpen || DebugConsole.IsOpen || KeyHelp.IsOpen) return;
            _slowSet = Mathf.Clamp(_s.slowScale, 0.05f, 1f);
            _fixedWas = Time.fixedDeltaTime;
            if (MMTimeManager.HasInstance)
            {
                // Held until this one lets go (not for a fixed time), so a pause in the middle does not use it up.
                MMTimeScaleEvent.Trigger(MMTimeScaleMethods.For, _slowSet, 0f, false, 0f, true);
                _slow = Slow.Feel;
            }
            else
            {
                Time.timeScale = _slowSet;
                Time.fixedDeltaTime = _fixedWas * _slowSet;   // physics keeps its steps per second of play
                _slow = Slow.Own;
            }
        }

        private void EndSlow()
        {
            if (_slow == Slow.None) return;
            Slow was = _slow;
            _slow = Slow.None;
            if (was == Slow.Feel && MMTimeManager.HasInstance) { MMTimeScaleEvent.Unfreeze(); return; }
            // Our own, or Feel's manager went with its scene: time goes back only if it is still ours (a menu that
            // has set its own time keeps it).
            if (Mathf.Approximately(Time.timeScale, _slowSet)) Time.timeScale = 1f;
            Time.fixedDeltaTime = _fixedWas;
        }

        // ------------------------------------------------------------------------------------------------ the camera

        /// <summary>Picks the way round the player the shot looks from: straight in front if there is room, else turned
        /// a little either way, else the way with the most room. Once, at the start: the player stands still meanwhile.</summary>
        private void FindShot()
        {
            Vector3 face = Vector3.ProjectOnPlane(_player.forward, Vector3.up);
            if (face.sqrMagnitude < 1e-6f) face = Vector3.forward;
            face.Normalize();
            float want = _s.shotFrom * _tall;
            _shotFeet = _player.position;
            _shotPosed = false;
            Vector3 from = _player.position + Vector3.up * _tall * _s.shotHeight;
            float best = -1f;
            foreach (Vector3 turn in ShotTurns)
            {
                Vector3 way = Quaternion.Euler(turn) * face;
                float room = Room(from, way, want);
                if (room > best) { best = room; _shotWay = way; }
                if (room >= want * 0.8f) { _shotWay = way; best = room; break; }
            }
            _shotRoom = Mathf.Max(_tall * 0.5f, best);
        }

        /// <summary>How far from <paramref name="from"/> along <paramref name="way"/> a small ball goes (up to
        /// <paramref name="want"/>) before something solid that is not the player.</summary>
        private float Room(Vector3 from, Vector3 way, float want)
        {
            float radius = 0.08f * _tall;
            int n = Physics.SphereCastNonAlloc(from, radius, way, _hits, want, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float free = want;
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(_player)) continue;
                if (_hits[i].distance <= 0f) continue;   // started touching it: the player's own surroundings, not a wall ahead
                free = Mathf.Min(free, _hits[i].distance - radius * 0.5f);
            }
            return Mathf.Max(0f, free);
        }

        /// <summary>The shot over the rig's own pose (D-0268). Steady Shot: the place it looks from and at is fixed once,
        /// at the start (the feet then, the way FindShot chose, the heights), so the cheer moving the body does not shake
        /// it; only the scripted push-in moves. It swings in from the rig's pose at the start (held still, not the rig
        /// still following in slowed time), holds, then eases back out to the live rig. All timing is real seconds.</summary>
        private void Shot(float o)
        {
            if (_rig == null || !_rig.isActiveAndEnabled) return;
            Transform cam = _rig.transform;
            if (!_shotPosed) { _shotPosed = true; _shotStartPos = cam.position; _shotStartRot = cam.rotation; }
            float inW = Ease(_t / Mathf.Max(0.05f, _s.cameraInSeconds));
            float w = inW * (1f - o);
            if (w <= 0f && (!_s.steadyShot || o >= 1f)) return;
            float push = Ease(_t / Mathf.Max(0.1f, _s.holdSeconds));
            float distance = Mathf.Min(Mathf.Lerp(_s.shotFrom, _s.shotTo, push) * _tall, _shotRoom);
            Vector3 feet = _s.steadyShot ? _shotFeet : _player.position;
            Vector3 position = feet + Vector3.up * _tall * _s.shotHeight + _shotWay * distance;
            Vector3 look = feet + Vector3.up * _tall * _s.lookHeight - position;
            if (look.sqrMagnitude < 1e-8f) return;
            Quaternion rotation = Quaternion.LookRotation(look, Vector3.up);
            if (!_s.steadyShot)
            {
                cam.SetPositionAndRotation(Vector3.Lerp(cam.position, position, w), Quaternion.Slerp(cam.rotation, rotation, w));
                return;
            }
            // Swinging in (or holding): from the still start pose to the shot. The way back: from there to wherever the
            // rig has put itself this frame, so a skip before the swing has finished does not jump.
            Vector3 inPos = Vector3.Lerp(_shotStartPos, position, inW);
            Quaternion inRot = Quaternion.Slerp(_shotStartRot, rotation, inW);
            float back = 1f - o;
            cam.SetPositionAndRotation(Vector3.Lerp(cam.position, inPos, back), Quaternion.Slerp(cam.rotation, inRot, back));
        }

        // ------------------------------------------------------------------------------------------------ his star

        private void MakeStar(StarGotSettings s, Material look)
        {
            if (s.starModel == null) return;
            _star = new GameObject("His Star").transform;
            _star.SetParent(transform, false);
            GameObject model = Instantiate(s.starModel, _star);
            model.name = s.starModel.name;
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity; model.transform.localScale = Vector3.one;
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
            _starRenderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds b = default; bool any = false;
            foreach (Renderer r in _starRenderers)
            {
                if (look != null)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = look;   // his colour for the zone, his material itself (never changed)
                    r.sharedMaterials = mats;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // a light in the air: no dark star under it
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            if (any)
            {
                model.transform.localPosition = -b.center;   // the star turns about its own middle
                float across = Mathf.Max(b.size.x, b.size.y, b.size.z);
                _star.localScale = Vector3.one * (s.starSize * _tall / Mathf.Max(1e-4f, across));
            }
            _baseScale = _star.localScale.x;
            Material m = look != null ? look : _starRenderers.Length > 0 ? _starRenderers[0].sharedMaterial : null;
            if (m != null && m.HasProperty(EmissionId)) _emission = m.GetColor(EmissionId);
            _block = new MaterialPropertyBlock();
            if (s.lightIntensity > 0f)
            {
                _light = new GameObject("Glow").AddComponent<Light>();
                _light.transform.SetParent(_star, false);
                _light.type = LightType.Point;
                _light.color = _palette.rim;
                _light.shadows = LightShadows.None;
            }
            Star(0f);
        }

        /// <summary>The star this frame: up from the chest to over the head, popping in, spinning, the flare, and going.</summary>
        private void Star(float o)
        {
            if (_star == null) return;
            float rise = Ease(_t / Mathf.Max(0.05f, _s.starRise));
            float height = Mathf.Lerp(StarFrom, _s.starHeight, rise) + 0.03f * Mathf.Sin(_t * 4f) * rise;
            Vector3 root = _player.position + Vector3.up * _tall * height;
            float appear = Pop(_t / 0.25f);
            float flare = _t < _s.flareAt ? 0f : Mathf.Exp(-(_t - _s.flareAt) * 5f);
            float size = appear * (1f + 0.35f * flare) * (1f - o);
            _star.SetPositionAndRotation(root, Quaternion.Euler(0f, _spin, 0f));
            _star.localScale = Vector3.one * (_baseScale * Mathf.Max(0f, size));
            if (_light != null)
            {
                _light.range = _tall * 1.6f;
                _light.intensity = _s.lightIntensity * (1f + _s.flareGlow * flare) * appear * (1f - o);
            }
            if (_starRenderers != null && _block != null && _emission.maxColorComponent > 0f)
            {
                Color glow = Color.Lerp(_emission, _palette.rim * _emission.maxColorComponent, 0.35f) * (1f + _s.flareGlow * flare);
                foreach (Renderer r in _starRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_block);
                    _block.SetColor(EmissionId, glow);   // on this copy only: his material is never touched
                    r.SetPropertyBlock(_block);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ bursts and sounds

        /// <summary>A burst at <paramref name="at"/> in the world (the D-0258 copies simulate in the world), its size times
        /// the player's, its colours pulled <paramref name="tint"/> of the way to the palette's rim. Gone once it is done.</summary>
        private void Burst(ParticleSystem prefab, Vector3 at, float size, float tint)
        {
            if (prefab == null || size <= 0f) return;
            ParticleSystem ps = Instantiate(prefab, at, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(ps.gameObject, gameObject.scene);
            ps.transform.localScale = Vector3.one * (size * _scale);
            float longest = 0f;
            foreach (ParticleSystem part in ps.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = part.main;
                main.stopAction = ParticleSystemStopAction.None;
                if (tint > 0f)
                {
                    ParticleSystem.MinMaxGradient c = main.startColor;
                    c.color = Color.Lerp(c.color, _palette.rim, tint);
                    c.colorMin = Color.Lerp(c.colorMin, _palette.rim, tint);
                    c.colorMax = Color.Lerp(c.colorMax, _palette.rim, tint);
                    main.startColor = c;
                }
                longest = Mathf.Max(longest, main.duration + main.startLifetime.constantMax + main.startDelay.constantMax);
            }
            ps.Play(true);
            Destroy(ps.gameObject, Mathf.Clamp(longest, 0.5f, 10f) + 0.5f);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null && volume > 0f && _audio != null) _audio.PlayOneShot(clip, volume);
        }

        // ------------------------------------------------------------------------------------------------ the end

        private void Finish()
        {
            if (_done) return;
            _done = true;
            GiveBack();
            Destroy(gameObject);
        }

        /// <summary>Time, the keys, the body and the music back as they were. Safe to call twice.</summary>
        private void GiveBack()
        {
            EndSlow();
            if (_tookInput && _input != null && !_input.enabled && !DebugConsole.IsOpen) _input.enabled = true;
            _tookInput = false;
            if (_cheering && _anim != null && _anim.isActiveAndEnabled) _anim.Resume();
            _cheering = false;
            CourseAudio.Duck(1f, 0f);
        }

        private void OnDestroy()
        {
            GiveBack();
            if (_now == this) _now = null;
        }

        private static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// <summary>0 to 1 with a bounce past 1 on the way (the star popping in).</summary>
        private static float Pop(float k)
        {
            k = Mathf.Clamp01(k);
            return k < 0.6f ? Mathf.Lerp(0f, 1.25f, Ease(k / 0.6f)) : Mathf.Lerp(1.25f, 1f, Ease((k - 0.6f) / 0.4f));
        }
    }
}
