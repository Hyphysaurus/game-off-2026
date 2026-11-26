using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0254, his "whenever we shine a light on something to interact with it, such as the enemies or the sky lamp, i want
    /// visual, haptic, and tactile, and all kinds of feel and juice, it needs to be clear that its reacting in some way".
    /// Every LightTarget gets one by itself as it wakes (LightTarget.Awake calls AddTo; nothing to place or wire), and it
    /// reads only that target's state and events, so the target's own wired reactions (wake a core, blind a soldier, the
    /// star lamp's sweep) are untouched.
    /// - While a beam is on it: warm sparkles where the beam lands (Polygon Arsenal's SparkleYellow, on the lit thing's near
    ///   side toward the beam), growing as it fills; its look wobbles (squash and stretch), faster and harder as it fills;
    ///   a hum (the Playroom pack's Star_Light_Glow_Loop) rising in pitch with the fill; its LightGlow, if it has one,
    ///   pulses faster as it fills; the pad buzzes, more as it fills. The moment the beam lands, a quick flinch.
    /// - Full (its On Filled): the pop. A burst of light and sparks (Polygon Arsenal's MiniExploHoly), a quick flash of
    ///   real light, a squash punch, a chime (Star_Light_Activate); for this PC's player, a kick on the pad and on its own
    ///   view (ShoulderCamera's kick and shake on that player's rig only).
    /// - The cave monsters stun by their own beam check (DarkMonster.Beamed, LightQuery.Shines on their middle), not by a
    ///   LightTarget, and DarkMonster is not changed here: as a scene loads, each roaming monster is given a LightTarget on
    ///   the same middle (filling over its own Dizzy After, emptying over Beam Forget), which drives the build-up; the pop
    ///   is played on the monster's real stun (GameEvents.MonsterDizzy: a beam or the star lamp's sweep), not on that
    ///   target's fill, so it never pops without a stun. The squash goes on its model's root bone, as its hits' do (D-0248).
    /// What moves is only ever the look: a child that carries renderers and nothing that collides or is moved by physics
    /// (or the monster's root bone), never the object that holds the LightTarget when that collides. With none, it does
    /// not squash, and the rest still plays.
    /// The one-shots (the flinch, the pop's squash, burst, flash and chime) are Feel players built here from code, as
    /// GlideJuice builds its own; the parts that follow the fill every frame (the wobble, hum, sparkles' size, glow pulse,
    /// rumble) are ours, as no Feel feedback follows a changing value. Its sparkles, hum, flash and players live under a
    /// LightReactionFX child of the lit thing.
    /// Cost: nothing runs while it is unlit (switched off until a beam lands, off again once everything has faded); while
    /// lit, a look for whose beam it is ten times a second. No allocation per frame.
    /// Online: nothing is networked; each PC shows its own (LightTargets are each PC's own already, D-0149).
    /// OFF SWITCH: LightReactionSettings > React On (Resources/LightReaction); Monsters On for the monsters alone.
    /// </summary>
    public sealed class LightReaction : MonoBehaviour
    {
        private const float LookEvery = 0.1f;     // seconds between looks for whose beam is on it (rays: not every frame)
        private const float SparklePack = 1.5f;   // SparkleYellow's glow is this wide at scale 1
        private const float PopPack = 2f;         // MiniExploHoly's glow is this wide at scale 1
        private const float FadeIn = 0.08f;       // seconds the while-lit reaction takes to come in
        private const float FadeOut = 0.25f;      // and to ease out once the light has left
        private const float Tau = Mathf.PI * 2f;

        [SerializeField, Tooltip("Optional: what squashes and wobbles. Empty = found by itself (a child with renderers and nothing that collides, or a monster's root bone).")]
        private Transform visual;

        private LightTarget _target;
        private DarkMonster _monster;
        private LightReactionSettings _s;
        private bool _bound, _built;

        // The look.
        private Transform _visual;
        private int _axis = 1;                    // the visual's own axis that stands most upright
        private Vector3 _base, _written;          // its own scale, and the scale we last gave it
        private bool _scaled;
        private float _size = 1f;                 // the lit thing's biggest side, world units

        private Transform _fx, _sparkleT;
        private ParticleSystem _sparkle;
        private float _sparkleScale;
        private AudioSource _hum;
        private LightGlow[] _glows;
        private bool _glowPulsed;

        private MMF_Player _flinchFeel, _popFeel;
        private MMF_SquashAndStretch _flinchSquash, _popSquash;
        private MMF_Light _flash;
        private Light _flashLight;

        // While lit.
        private float _env, _humLevel, _wobblePhase, _glowPhase, _nextLook;
        private bool _mine;
        private Vector3 _toward;

        private static ShiftCharge _local;
        private static float _findLocalAt;
        private static bool _adding;   // AddTo is adding one: its Awake must not take the first LightTarget it finds (an object may hold two)

        private bool On => _s != null && _s.reactOn && (_monster == null || _s.monstersOn);

        /// <summary>Is it awake to the light now (its LightTarget switched on; a monster awake and its own).</summary>
        private bool Reacts => _target != null && _target.isActiveAndEnabled
            && (_monster == null || (!_monster.Down && !_monster.Frozen && !_monster.Borrowed && _monster.isActiveAndEnabled));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { _local = null; _findLocalAt = 0f; }

        // ------------------------------------------------------------------------------------------------ joining

        /// <summary>Gives <paramref name="target"/> its reaction (LightTarget.Awake): a LightReaction already on it that
        /// belongs to no other target takes it, else one is added. Nothing with React On off.</summary>
        public static void AddTo(LightTarget target)
        {
            if (target == null || !LightReactionSettings.Load().reactOn) return;
            foreach (LightReaction r in target.GetComponents<LightReaction>())
                if (r._target == target || r._target == null) { r.Bind(target); return; }
            _adding = true;
            LightReaction made;
            try { made = target.gameObject.AddComponent<LightReaction>(); }
            finally { _adding = false; }
            made.Bind(target);
        }

        private void Awake()
        {
            // Placed by hand: it takes the LightTarget beside it (AddTo would too, whichever wakes first).
            if (!_bound && !_adding && TryGetComponent(out LightTarget target)) Bind(target);
        }

        private void Bind(LightTarget target)
        {
            if (_bound) return;
            _bound = true;
            _target = target;
            _s = LightReactionSettings.Load();
            _monster = target.GetComponent<DarkMonster>();
            target.OnLit.AddListener(Lit);
            target.OnFilled.AddListener(Filled);
            target.OnFill.AddListener(Filling);
            if (_monster != null) GameEvents.MonsterDizzy += Dizzy;
            enabled = false;   // nothing runs until a beam lands
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            Stop();
            if (_target != null)
            {
                _target.OnLit.RemoveListener(Lit);
                _target.OnFilled.RemoveListener(Filled);
                _target.OnFill.RemoveListener(Filling);
            }
            if (_monster != null) GameEvents.MonsterDizzy -= Dizzy;
            if (_fx != null) Destroy(_fx.gameObject);
        }

        // ------------------------------------------------------------------------------------------------ the target's events

        /// <summary>A beam has just landed: run, and flinch.</summary>
        private void Lit()
        {
            if (!On || !Reacts) return;
            Ready();
            enabled = true;
            _nextLook = 0f;
            if (_flinchFeel != null && _s.litSquash > 0f && !Playing(_popFeel))
            {
                Shape(_flinchSquash, _s.litSquash, _s.litSquashSeconds);
                _flinchFeel.PlayFeedbacks();
            }
        }

        /// <summary>Filling while this rests: a beam that was already on it when its target was switched back on (no new On
        /// Lit then) wakes it all the same.</summary>
        private void Filling(float fill)
        {
            if (!enabled && _target != null && _target.IsLit) Lit();
        }

        /// <summary>Full: the pop (not for a monster: its pop is its real stun, Dizzy). Not asked whether the target is still
        /// switched on: a listener before this one may already have switched it off (the star lamp does, as its sweep starts).</summary>
        private void Filled()
        {
            if (_monster != null || !On) return;
            Pop();
        }

        /// <summary>A monster went dizzy (a beam or the star lamp's sweep): if it is this one, the pop, and its fill starts
        /// again from empty, as its own beam count does.</summary>
        private void Dizzy(DarkMonster monster)
        {
            if (monster != _monster || !On) return;
            Pop();
            if (_target != null) _target.Clear();
        }

        // ------------------------------------------------------------------------------------------------ every frame (only while lit)

        private void LateUpdate()
        {
            if (_target == null || !On) { enabled = false; return; }
            float dt = Time.deltaTime;
            bool lit = Reacts && _target.IsLit;
            float fill = _target.Fill;
            bool full = _target.Full || fill >= 1f;
            bool building = lit && !full && !(_monster != null && _monster.Dizzy);   // dizzy, the stun itself is the reaction

            if (dt > 0f) _env = Mathf.MoveTowards(_env, lit ? 1f : 0f, dt / (lit ? FadeIn : FadeOut));
            if (!lit && _env <= 0f && _humLevel <= 0f) { enabled = false; return; }   // all faded: stop running (OnDisable settles)

            if (lit && Time.time >= _nextLook) { _nextLook = Time.time + LookEvery; Look(); }
            Sparkles(lit, fill);
            Hum(building, fill);
            Wobble(fill, full, dt);
            Glow(lit, full, fill, dt);
            if (building && _mine && _s.rumbleOn && dt > 0f)
            {
                float buzz = Mathf.Lerp(_s.rumbleFrom, _s.rumbleTo, fill);
                LightRumble.Want(buzz * _s.rumbleHeavy * fill, buzz);
            }
        }

        /// <summary>Whose beam is on it, and from which side: the nearest lit beam that has it in its cone and reach gives
        /// the side (no ray: only where the sparkles sit); it is this PC's player's when that player holds a beam on it, or
        /// a beam nobody holds is on it and that player is near (rays, as LightQuery asks).</summary>
        private void Look()
        {
            Vector3 p = _target.Point.position;
            Transform me = LocalPlayer();
            _mine = false;
            float best = float.MaxValue;
            Vector3 toward = Vector3.zero;
            for (int i = 0; i < Flashlight.Lit.Count; i++)
            {
                Flashlight torch = Flashlight.Lit[i];
                Light beam = torch != null ? torch.Beam : null;
                if (beam == null || !beam.isActiveAndEnabled) continue;
                Vector3 to = beam.transform.position - p;
                float d = to.sqrMagnitude;
                if (d > beam.range * beam.range) continue;
                if (beam.type == LightType.Spot && Vector3.Angle(beam.transform.forward, -to) > beam.spotAngle * 0.5f) continue;
                if (d < best) { best = d; toward = to; }
                if (_mine || me == null) continue;
                bool held = Holds(me, torch);
                bool loose = !held && !(torch.TryGetComponent(out Carryable c) && c.IsCarried);
                if ((held || (loose && Near(me, p))) && LightQuery.Shines(torch, p, _target.transform)) _mine = true;
            }
            _toward = best < float.MaxValue && best > 1e-8f ? toward / Mathf.Sqrt(best) : Vector3.zero;
        }

        private void Sparkles(bool lit, float fill)
        {
            if (_sparkle == null) return;
            if (lit)
            {
                _sparkleT.position = SparkPoint();
                _sparkleT.localScale = Vector3.one * (_sparkleScale * Mathf.Lerp(0.6f, 1f, fill));
                if (!_sparkle.isEmitting) _sparkle.Play(true);
            }
            else if (_sparkle.isEmitting) _sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // what is out fades by itself
        }

        /// <summary>The hum while it fills: louder and higher as it fills; it fades on a menu or when the fill stops.</summary>
        private void Hum(bool building, float fill)
        {
            if (_hum == null) return;
            float want = building && !PauseMenu.IsOpen ? _s.humVolume * Mathf.Lerp(0.5f, 1f, fill) : 0f;
            _humLevel = Mathf.MoveTowards(_humLevel, want, Time.unscaledDeltaTime * Mathf.Max(0.01f, _s.humVolume) / _s.humFade);
            if (_humLevel > 0f)
            {
                _hum.volume = _humLevel;
                _hum.pitch = Mathf.Lerp(_s.humPitchFrom, _s.humPitchTo, fill);
                if (!_hum.isPlaying) _hum.Play();
            }
            else if (_hum.isPlaying) _hum.Stop();
        }

        /// <summary>Squash and stretch about its upright axis, keeping its volume: faster and bigger as it fills, small once
        /// full, easing out when the light leaves. Applied after everything else this frame (the Animator, Feel's squashes) on
        /// top of whatever they set, so it never fights them and never creeps.</summary>
        private void Wobble(float fill, bool full, float dt)
        {
            if (_visual == null || _s.wobble <= 0f) { Unscale(); return; }
            _wobblePhase = Mathf.Repeat(_wobblePhase + Mathf.Lerp(_s.wobbleFrom, _s.wobbleTo, fill) * dt, 1f);
            float amount = _s.wobble * _env * (full ? 0.35f : Mathf.Lerp(0.33f, 1f, fill));
            if (amount <= 1e-4f) { Unscale(); return; }
            float along = 1f + amount * Mathf.Sin(_wobblePhase * Tau);
            float across = 1f / Mathf.Sqrt(along);
            Vector3 now = _visual.localScale;
            if (!_scaled || now != _written) _base = now;   // someone set it since (the Animator, a squash): that is its own scale now
            Vector3 k = new Vector3(across, across, across);
            k[_axis] = along;
            _written = Vector3.Scale(_base, k);
            _visual.localScale = _written;
            _scaled = true;
        }

        /// <summary>Its own scale back, unless something else has set it since.</summary>
        private void Unscale()
        {
            if (!_scaled) return;
            _scaled = false;
            if (_visual != null && _visual.localScale == _written) _visual.localScale = _base;
        }

        /// <summary>Its LightGlow pulses while it fills, faster as it fills (the fill is still its brightest); steady once full
        /// or unlit (the plain fill given back once).</summary>
        private void Glow(bool lit, bool full, float fill, float dt)
        {
            if (_glows == null || _glows.Length == 0) return;
            if (lit && !full && _s.glowPulseDepth > 0f)
            {
                _glowPhase = Mathf.Repeat(_glowPhase + Mathf.Lerp(_s.glowPulseFrom, _s.glowPulseTo, fill) * dt, 1f);
                float dip = _s.glowPulseDepth * 0.5f * (1f + Mathf.Sin(_glowPhase * Tau));
                SetGlow(fill * (1f - dip));
                _glowPulsed = true;
            }
            else if (_glowPulsed) { SetGlow(fill); _glowPulsed = false; }
        }

        private void SetGlow(float amount)
        {
            for (int i = 0; i < _glows.Length; i++) if (_glows[i] != null) _glows[i].GlowOn(amount);
        }

        /// <summary>Everything of the while-lit reaction stopped at once (switched off, disabled, gone): the motors are left
        /// alone by not asking, the hum stops, its own scale and glow come back, the sparkles stop emitting.</summary>
        private void Stop()
        {
            _env = 0f; _humLevel = 0f;
            if (_hum != null && _hum.isPlaying) _hum.Stop();
            if (_sparkle != null && _sparkle.isEmitting) _sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Unscale();
            if (_glowPulsed) { _glowPulsed = false; if (_target != null) SetGlow(_target.Fill); }
        }

        // ------------------------------------------------------------------------------------------------ the pop

        private void Pop()
        {
            Ready();
            Vector3 at = SparkPoint();
            if (_popFeel != null)
            {
                Settle(_flinchFeel);   // a flinch still springing gives the true size back first
                if (_popSquash != null)
                {
                    float amount = _monster != null ? _s.monsterFlinch : _s.popSquash;
                    _popSquash.Active = amount > 0f;
                    Shape(_popSquash, amount, _s.popSquashSeconds);
                }
                if (_flash != null)
                {
                    _flash.Active = _s.flashBrightness > 0f;
                    _flashLight.transform.position = at;
                    _flashLight.color = _s.flashColour;
                    _flashLight.range = _size * _s.flashReach;
                    _flash.Duration = _s.flashSeconds;
                    _flash.RemapIntensityOne = _s.flashBrightness * _size * _size;   // light falls off with the square of the distance
                }
                _popFeel.PlayFeedbacks(at, 1f);
            }
            if (!Mine(at)) return;
            if (_s.rumbleOn) LightRumble.Kick(_s.popRumble, _s.popRumbleSeconds);
            ShoulderCamera view = View();
            if (view != null)
            {
                if (_s.popKick > 0f) view.PunchFov(_s.popKick, _s.popKickSeconds);
                if (_s.popShake > 0f) view.Shake(_s.popShake, _s.popShakeSeconds);
            }
        }

        /// <summary>Is the pop this PC's player's: its beam on it (fresh look), or no beam (the star lamp's sweep) and it near.</summary>
        private bool Mine(Vector3 at)
        {
            if (_target.IsLit) { Look(); return _mine; }
            Transform me = LocalPlayer();
            return me != null && Near(me, at);
        }

        // ------------------------------------------------------------------------------------------------ building (once)

        /// <summary>Finds what moves and how big it is, and makes the sparkles, the hum and the Feel players, the first time
        /// a beam lands or it is stunned.</summary>
        private void Ready()
        {
            if (_built) return;
            _built = true;
            _visual = visual != null ? visual : FindVisual();
            if (_visual != null) _axis = Upright(_visual);
            _size = Measure();

            _fx = new GameObject("LightReactionFX").transform;
            _fx.SetParent(_target.transform, false);
            float parent = Mathf.Max(1e-4f, _fx.lossyScale.y);

            if (_s.sparkle != null)
            {
                GameObject go = Instantiate(_s.sparkle, _fx, false);
                go.name = "LightSparkle";
                _sparkle = Quiet(go);
                _sparkleT = go.transform;
                _sparkleScale = _size * _s.sparkleSize / SparklePack / parent;
                if (_sparkle == null) Destroy(go);
            }

            if (_s.hum != null)
            {
                var go = new GameObject("LightHum");
                go.transform.SetParent(_fx, false);
                _hum = go.AddComponent<AudioSource>();
                _hum.clip = _s.hum;
                _hum.loop = true;
                _hum.playOnAwake = false;
                _hum.volume = 0f;
                Spatial(_hum);
            }

            var glows = new List<LightGlow>();
            UnityEvent<float> onFill = _target.OnFill;
            for (int i = 0; i < onFill.GetPersistentEventCount(); i++)
                if (onFill.GetPersistentTarget(i) is LightGlow g && !glows.Contains(g)) glows.Add(g);
            foreach (LightGlow g in _target.GetComponents<LightGlow>()) if (!glows.Contains(g)) glows.Add(g);
            _glows = glows.ToArray();

            BuildFeel(parent);
        }

        /// <summary>The two Feel players under LightReactionFX: Light Flinch (the small squash as the beam lands) and Light
        /// Pop (the squash punch, the burst, the flash, the chime). Built from code with Feel's own feedbacks.</summary>
        private void BuildFeel(float parent)
        {
            MMF_SquashAndStretch.PossibleAxis axis = _axis == 0 ? MMF_SquashAndStretch.PossibleAxis.XtoYZ
                : _axis == 2 ? MMF_SquashAndStretch.PossibleAxis.ZtoXY : MMF_SquashAndStretch.PossibleAxis.YtoXZ;

            _flinchFeel = NewPlayer("Light Flinch");
            if (_visual != null) _flinchSquash = NewSquash(_flinchFeel, "Flinch", _visual, axis);
            _flinchFeel.Initialization();
            if (_flinchSquash == null) _flinchFeel = null;   // nothing to flinch

            _popFeel = NewPlayer("Light Pop");
            if (_visual != null) _popSquash = NewSquash(_popFeel, "Squash Punch", _visual, axis);

            if (_s.pop != null)
            {
                GameObject go = Instantiate(_s.pop, _fx, false);
                go.name = "LightPopBurst";
                ParticleSystem burst = Quiet(go);
                if (burst == null) Destroy(go);
                else
                {
                    go.transform.localScale = Vector3.one * (_size * _s.popSize / PopPack / parent);
                    foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        ParticleSystem.MainModule main = ps.main;
                        main.simulationSpace = ParticleSystemSimulationSpace.World;   // a burst stays where it popped
                    }
                    var play = (MMF_Particles)_popFeel.AddFeedback(typeof(MMF_Particles));
                    play.Label = "Burst";
                    play.Mode = MMF_Particles.Modes.Play;
                    play.MoveToPosition = true;   // to where the beam lands, at the play's position
                    play.ActivateOnPlay = false;
                    play.StopSystemOnInit = true;
                    play.StopSystemOnReset = true;   // a second pop restarts it
                    play.StopSystemOnStopFeedback = false;
                    play.RandomParticleSystems = new List<ParticleSystem>();   // Feel reads the list on play; built from code it would be null
                    play.BoundParticleSystem = burst;
                }
            }

            var lightGo = new GameObject("LightFlash");
            lightGo.transform.SetParent(_fx, false);
            _flashLight = lightGo.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.shadows = LightShadows.None;
            _flashLight.intensity = 0f;
            _flashLight.enabled = false;
            _flash = (MMF_Light)_popFeel.AddFeedback(typeof(MMF_Light));
            _flash.Label = "Flash";
            _flash.BoundLight = _flashLight;
            _flash.Mode = MMF_Light.Modes.OverTime;
            _flash.StartsOff = true;
            _flash.DisableOnStop = true;   // off again once it has faded
            _flash.RelativeValues = false;
            _flash.ModifyColor = false;    // the colour, reach and brightness are set at each pop, from the settings
            _flash.ModifyRange = false;
            _flash.ModifyShadowStrength = false;
            _flash.ModifyIntensity = true;
            _flash.IntensityCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f));
            _flash.RemapIntensityZero = 0f;
            _flash.Duration = _s.flashSeconds;

            if (_s.popSound != null)
            {
                var sound = (MMF_Sound)_popFeel.AddFeedback(typeof(MMF_Sound));
                sound.Label = "Chime";
                sound.Sfx = _s.popSound;
                sound.PlayMethod = MMF_Sound.PlayMethods.Cached;   // one source under the player: no allocation per play
                sound.StopSoundOnFeedbackStop = false;
                sound.MinVolume = _s.popVolume; sound.MaxVolume = _s.popVolume;
                sound.MinPitch = 0.95f; sound.MaxPitch = 1.05f;
                sound.SpatialBlend = _s.soundFromIt;
                sound.DopplerLevel = 0f;
                sound.Spread = 0;
                sound.RolloffMode = AudioRolloffMode.Linear;
                sound.MinDistance = _size * _s.soundNear;
                sound.MaxDistance = Mathf.Max(sound.MinDistance + 0.1f, _size * _s.soundFar);
            }
            _popFeel.Initialization();
        }

        private MMF_Player NewPlayer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_fx, false);
            var p = go.AddComponent<MMF_Player>();
            p.InitializationMode = MMF_Player.InitializationModes.Script;   // initialised here, once its targets are set
            p.RestoreInitialValuesOnDisable = true;   // parked mid-squash (a scene change): the true size back
            return p;
        }

        private static MMF_SquashAndStretch NewSquash(MMF_Player p, string label, Transform target, MMF_SquashAndStretch.PossibleAxis axis)
        {
            var squash = (MMF_SquashAndStretch)p.AddFeedback(typeof(MMF_SquashAndStretch));
            squash.Label = label;
            squash.SquashAndStretchTarget = target;
            squash.Mode = MMF_SquashAndStretch.Modes.Absolute;
            squash.Axis = axis;
            squash.RemapCurveZero = 1f;
            squash.Offset = 0f;
            squash.AnimateCurve = Spring();
            squash.AllowAdditivePlays = false;   // a second play mid-squash is skipped: it would start from the squashed size and creep
            squash.DetermineScaleOnPlay = false;
            return squash;
        }

        /// <summary>The live numbers onto a squash: <paramref name="amount"/> of its height at the deepest point.</summary>
        private static void Shape(MMF_SquashAndStretch squash, float amount, float seconds)
        {
            if (squash == null) return;
            squash.RemapCurveOne = 1f - Mathf.Clamp(amount, 0f, 0.9f);   // the curve's 1 = squashed by the amount
            squash.AnimateScaleDuration = Mathf.Max(0.05f, seconds);
        }

        private static bool Playing(MMF_Player p) => p != null && p.IsPlaying;

        /// <summary>A player still running is stopped and its target given back, before another squashes the same look.</summary>
        private static void Settle(MMF_Player p)
        {
            if (p == null || !p.IsPlaying) return;
            p.StopFeedbacks();
            p.RestoreInitialValues();
        }

        /// <summary>A pack effect's systems stopped and cleared, never playing by themselves; its root system (or its first).</summary>
        private static ParticleSystem Quiet(GameObject go)
        {
            ParticleSystem[] all = go.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem ps in all)
            {
                ParticleSystem.MainModule main = ps.main;
                main.playOnAwake = false;
            }
            if (all.Length == 0) return null;
            ParticleSystem root = go.TryGetComponent(out ParticleSystem own) ? own : all[0];
            root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return root;
        }

        private void Spatial(AudioSource source)
        {
            source.spatialBlend = _s.soundFromIt;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = _size * _s.soundNear;
            source.maxDistance = Mathf.Max(source.minDistance + 0.1f, _size * _s.soundFar);
        }

        /// <summary>What may squash and wobble. A monster: its model's root bone (as Land Monster Feel picks it). Anything
        /// else: of the highest parts that hold renderers and have nothing in them that collides or is moved by physics,
        /// the one with the biggest renderer (the LightTarget's own object when nothing on it collides). None: null.</summary>
        private Transform FindVisual()
        {
            if (_monster != null)
            {
                foreach (SkinnedMeshRenderer r in _monster.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.rootBone != null && r.GetComponentInParent<MonsterJuice>(true) == null) return r.rootBone;
                return null;
            }
            Transform root = _target.transform;
            Transform best = null;
            float biggest = -1f;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                Transform pick = null;
                for (Transform t = r.transform; t != null; t = t.parent)
                {
                    if (!Loose(t)) break;   // its parents hold all it holds: none of them is loose either
                    pick = t;
                    if (t == root) break;
                }
                if (pick == null) continue;
                float big = r.bounds.size.sqrMagnitude;
                if (big > biggest) { biggest = big; best = pick; }
            }
            return best;
        }

        /// <summary>Nothing under <paramref name="t"/> collides or is moved by physics or a character controller.</summary>
        private static bool Loose(Transform t)
        {
            return t.GetComponentInChildren<Collider>(true) == null && t.GetComponentInChildren<Rigidbody>(true) == null;
        }

        /// <summary>Which of the transform's own axes stands most upright in the world (0 x, 1 y, 2 z).</summary>
        private static int Upright(Transform t)
        {
            float x = Mathf.Abs(t.right.y), y = Mathf.Abs(t.up.y), z = Mathf.Abs(t.forward.y);
            if (x >= y && x >= z) return 0;
            return y >= z ? 1 : 2;
        }

        /// <summary>The lit thing's biggest side in the world: a monster's body height, else its renderers' box.</summary>
        private float Measure()
        {
            if (_monster != null) return Mathf.Max(0.05f, _monster.BodyTall);
            Transform under = _visual != null ? _visual : _target.transform;
            bool any = false;
            var box = new Bounds();
            foreach (Renderer r in under.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            if (!any) return Mathf.Max(0.05f, _target.transform.lossyScale.y);
            Vector3 s = box.size;
            return Mathf.Max(0.05f, Mathf.Max(s.x, Mathf.Max(s.y, s.z)));
        }

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>Where the sparkles and the flash sit: the light point, moved toward the beam to the lit thing's near side.</summary>
        private Vector3 SparkPoint() => _target.Point.position + _toward * (_size * 0.5f * _s.sparkleToBeam);

        private bool Near(Transform me, Vector3 at) => (me.position - at).sqrMagnitude <= _s.nearPlayer * _s.nearPlayer;

        /// <summary>The player holds this light (in hand, or in its first-person body's hand).</summary>
        private static bool Holds(Transform me, Flashlight torch)
        {
            Transform t = torch.transform;
            if (t.IsChildOf(me)) return true;
            FirstPersonMode fp = FirstPersonMode.Active;
            return fp != null && fp.Body != null && t.IsChildOf(fp.Body.transform);
        }

        /// <summary>The player played on this PC (its shift charge has a HUD), looked for at most once a second while unknown.</summary>
        private static Transform LocalPlayer()
        {
            if (_local != null && _local.HasHud) return _local.transform;
            _local = null;
            if (Time.unscaledTime < _findLocalAt) return null;
            _findLocalAt = Time.unscaledTime + 1f;
            foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
                if (c != null && c.HasHud) { _local = c; return c.transform; }
            return null;
        }

        /// <summary>This PC's player's own camera rig (a party has one per player), or null (first person: the rig is parked).</summary>
        private static ShoulderCamera View()
        {
            Transform me = LocalPlayer();
            if (me == null) return null;
            IReadOnlyList<ShoulderCamera> all = ShoulderCamera.All;
            for (int i = 0; i < all.Count; i++)
            {
                ShoulderCamera rig = all[i];
                if (rig != null && rig.isActiveAndEnabled && rig.Target == me) return rig;
            }
            return null;
        }

        /// <summary>Squashed at once, then springing back, ringing a little (D-0248's Spring, as GlideJuice's).</summary>
        private static AnimationCurve Spring()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.15f, -0.354f, 0f, 0f), new Keyframe(0.3f, 0.125f, 0f, 0f),
                new Keyframe(0.45f, -0.044f, 0f, 0f), new Keyframe(0.6f, 0.016f, 0f, 0f), new Keyframe(1f, 0f, 0f, 0f));
        }

        // ------------------------------------------------------------------------------------------------ the cave monsters

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        /// <summary>As a scene loads, each roaming cave monster in it without a LightTarget gets one on its middle (where its
        /// own beam check looks: its controller's centre), filling over its Dizzy After with any beam and emptying over its
        /// Beam Forget, checked as often as it checks: the build-up of its stun. Once per scene load; never the claw
        /// machine's prizes (Stay Put: the light never stuns them).</summary>
        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            LightReactionSettings s = LightReactionSettings.Load();
            if (!s.reactOn || !s.monstersOn) return;
            MonsterSettings ms = null;
            foreach (DarkMonster m in FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (m == null || m.gameObject.scene != scene || m.Role != DarkMonster.Mode.Roam) continue;
                if (m.GetComponent<LightTarget>() != null || !m.TryGetComponent(out CharacterController cc)) continue;
                if (ms == null) ms = MonsterSettings.Load();
                var point = new GameObject("LightPoint").transform;
                point.SetParent(m.transform, false);
                point.localPosition = cc.center;
                LightTarget target = m.gameObject.AddComponent<LightTarget>();
                target.Setup(ms.dizzyAfter, LightTarget.FocusRule.Any, ms.beamForget, true, point, ms.lightEvery);
            }
        }
    }
}
