using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// D-0258, his "proceed with the combat polish": how a punch, a kick or a melee weapon FEELS, never what it does
    /// (PlayerMoves, PlayerStrike and MeleeWeapon do that, and tell this one). Added to a player the first time it swings;
    /// numbers on Resources/MeleeFeel (MeleeFeelSettings, master Feel On).
    /// - A swing: a whoosh by its weight (light: pitched up; heavy: the double whoosh, pitched down), and a trail from the
    ///   weapon's tip, or from both hands (a punch) or both feet (a kick): TrailRenderers with Polygon Arsenal's soft
    ///   gradient, as the glider's wing trails (D-0252).
    /// - A hit: a burst of bits by what hit (stars for a fist, sparks for the knife, confetti for the foam finger, feathers
    ///   for the pillow, wood chips for the bat), an extra burst for a heavy hit, a finisher, a dazed monster or a
    ///   knockout; the impact sound by what hit, with a low layer under heavy hits; this player's own view jolted along the
    ///   hit (ShoulderCamera.Push; first person: the view's own punch), a finisher and a home run also kick it wider and
    ///   shake it; the pad kicks (LightRumble's one runner: the strongest ask wins, so lights and melee never fight).
    /// - The hit-stop's length by the hit's class (jab 0.04 s, heavy 0.09, finisher 0.12, home run 0.18): handed back to
    ///   the move, which holds still for it (only the attacker: online that is safe). A knockout then slows the whole game
    ///   for a moment (Feel's time scale, offline only, never in a party, never over a menu or another slow-down).
    /// - A heavy swing's release stretches the body (Feel's squash and stretch).
    /// - D-0304: the hit-stop grows a little with each extra thing hit and with a knockout (Most Stop caps it).
    /// The Feel players are built here from code (as GlideJuice and LightReaction do): nothing to place in a scene. Feel's
    /// camera feedbacks are not used, on purpose (D-0252): FeelCameraShake hears every Feel shake, so in a party one
    /// player's hit would shake every view. The monsters' own D-0248 juice (their blink, squash, goo, hit-stop) still plays
    /// on them: this is the attacker's side of the same hit.
    /// The camera and the pad are only ever this PC's own player's (a player with a camera rig of its own, or in first
    /// person); another player's copy on this PC never runs this.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MeleeJuice : MonoBehaviour
    {
        private const float SlowWait = 0.25f;   // real seconds a knockout's slow-down may wait for time to run at 1 again

        private MeleeFeelSettings _s;
        private PlayerMotor _motor;
        private WeaponHolder _holder;
        private PlayerBody _body;

        private Transform _feelRoot;
        private MMF_Player _whooshFeel, _hitFeel, _layerFeel, _chimeFeel, _stretchFeel, _slowFeel;
        private MMF_Sound _whoosh, _hit, _layer, _chime;
        private MMF_SquashAndStretch _stretch;
        private MMF_TimescaleModifier _slow;
        private readonly Dictionary<ParticleSystem, MMF_Player> _bursts = new Dictionary<ParticleSystem, MMF_Player>();
        private readonly Dictionary<Transform, TrailRenderer> _trails = new Dictionary<Transform, TrailRenderer>();
        private readonly List<Transform> _gone = new List<Transform>();
        private float _slowAt = -1f;

        private bool On => _s != null && _s.feelOn;
        private float Size => _motor != null ? Mathf.Max(1e-4f, _motor.Scale) : _holder != null ? _holder.Scale : Mathf.Max(1e-4f, transform.lossyScale.y);

        /// <summary>The juice of the player <paramref name="part"/> belongs to (added the first time), or null when it has no
        /// player (a bot's or a stand's weapon).</summary>
        public static MeleeJuice Of(Component part)
        {
            if (part == null) return null;
            PlayerMotor motor = part.GetComponentInParent<PlayerMotor>();
            GameObject owner = motor != null ? motor.gameObject : null;
            if (owner == null)
            {
                WeaponHolder holder = part.GetComponentInParent<WeaponHolder>();
                if (holder == null || holder.IsPuppet) return null;
                owner = holder.gameObject;
            }
            return owner.TryGetComponent(out MeleeJuice juice) ? juice : owner.AddComponent<MeleeJuice>();
        }

        private void Awake()
        {
            _s = MeleeFeelSettings.Load();
            _motor = GetComponent<PlayerMotor>();
            _holder = GetComponent<WeaponHolder>();
            _body = GetComponent<PlayerBody>();
        }

        private void OnDisable()
        {
            foreach (TrailRenderer t in _trails.Values) if (t != null) t.emitting = false;
            _slowAt = -1f;
        }

        // ------------------------------------------------------------------------------------------------ the swing

        /// <summary>A swing (a punch, a kick, a weapon) starts: its whoosh by <paramref name="weight"/>.</summary>
        public void Whoosh(MeleeWeight weight)
        {
            if (!On || !Mine) return;
            bool heavy = weight == MeleeWeight.Heavy;
            Sound(ref _whooshFeel, ref _whoosh, "Whoosh", heavy ? _s.whooshHeavy : _s.whooshLight, _s.soundVolume, heavy ? _s.whooshHeavyPitch : _s.whooshLightPitch);
        }

        /// <summary>Plays one clip once (the bat's charge), at the settings' volume.</summary>
        public void Cue(AudioClip clip, float pitch = 1f)
        {
            if (!On || clip == null || !Mine) return;
            Sound(ref _chimeFeel, ref _chime, "Cue", new[] { clip }, _s.soundVolume, new Vector2(pitch, pitch));
        }

        /// <summary>A trail from <paramref name="anchor"/> (a weapon's tip, a hand, a foot) on or off. Heavy: wider; home run:
        /// its own colour.</summary>
        public void Trail(Transform anchor, bool on, bool heavy = false, bool homeRun = false)
        {
            if (anchor == null) return;
            TrailRenderer t;
            if (!_trails.TryGetValue(anchor, out t) || t == null)
            {
                if (!on) return;
                if (!On || !_s.trailsOn || _s.trailMaterial == null) return;
                t = NewTrail(anchor);
                _trails[anchor] = t;
            }
            bool draw = on && On && _s.trailsOn && _s.trailMaterial != null;
            if (!draw) { t.emitting = false; return; }
            if (t.sharedMaterial != _s.trailMaterial) t.sharedMaterial = _s.trailMaterial;   // live: he may pick another
            float width = (heavy || homeRun ? _s.heavyTrailWidth : _s.trailWidth) * Size;   // a TrailRenderer's width is in world units
            Color head = homeRun ? _s.homeRunTrailColour : _s.trailColour;
            t.widthMultiplier = width;
            t.minVertexDistance = Mathf.Max(1e-4f, width * 0.25f);
            t.time = Mathf.Max(0.02f, _s.trailSeconds);
            t.startColor = head;
            t.endColor = new Color(head.r, head.g, head.b, 0f);
            if (!t.emitting) t.Clear();   // no line joined on from where the last swing ended
            t.emitting = true;
        }

        /// <summary>The trails from both hands (a punch) or both feet (a kick), on or off. Only a humanoid body has them.</summary>
        public void LimbTrails(bool kick, bool on, bool heavy)
        {
            Animator a = _body != null ? _body.Animator : null;
            if (a == null || !a.isHuman) return;
            Trail(a.GetBoneTransform(kick ? HumanBodyBones.RightFoot : HumanBodyBones.RightHand), on, heavy);
            Trail(a.GetBoneTransform(kick ? HumanBodyBones.LeftFoot : HumanBodyBones.LeftHand), on, heavy);
        }

        /// <summary>A heavy swing is released: the body stretches and springs back (bigger for a home run).</summary>
        public void Stretch(bool homeRun)
        {
            if (!On) return;
            float amount = homeRun ? _s.homeRunStretch : _s.swingStretch;
            Transform model = _body != null && _body.Animator != null && _body.Animator.transform != transform ? _body.Animator.transform : null;
            if (amount <= 0f || model == null) return;
            EnsureStretch();
            if (_stretch.SquashAndStretchTarget != model)
            {
                if (_stretchFeel.IsPlaying) { _stretchFeel.StopFeedbacks(); _stretchFeel.RestoreInitialValues(); }
                _stretch.SquashAndStretchTarget = model;
                _stretchFeel.Initialization();
            }
            else if (_stretchFeel.IsPlaying) return;   // still springing: a second play would start from the stretched size
            _stretch.RemapCurveOne = 1f + Mathf.Clamp(amount, 0f, 0.5f);   // the curve's 1 = stretched by the amount
            _stretch.AnimateScaleDuration = Mathf.Max(0.05f, _s.stretchSeconds);
            _stretchFeel.PlayFeedbacks();
        }

        /// <summary>The bat charging: the pad hums with <paramref name="share"/> 0..1 of the charge (call every frame).</summary>
        public void ChargeHum(float share)
        {
            if (!On || !_s.rumbleOn || _s.chargeRumble <= 0f || !Mine) return;
            float level = _s.chargeRumble * Mathf.Clamp01(share);
            LightRumble.Want(level, level);
        }

        // ------------------------------------------------------------------------------------------------ the hit

        /// <summary>
        /// A swing has landed (<paramref name="hits"/> has at least one hit): everything above for a hit of class
        /// <paramref name="kind"/> made of <paramref name="stuff"/>. A hit on a dazed monster plays at least as a finisher.
        /// Returns the hit-stop in real seconds for the swing to hold still (0 with the juice off).
        /// </summary>
        public float Landed(MeleeHits hits, MeleeClass kind, MeleeStuff stuff)
        {
            if (!On || hits == null || hits.Count <= 0) return 0f;
            if (hits.Dazed && kind < MeleeClass.Finisher) kind = MeleeClass.Finisher;
            float size = Size;
            Vector3 way = Vector3.ProjectOnPlane(hits.Way, Vector3.up);
            way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

            // The bits: what hit, then the extras.
            Burst(BurstFor(stuff), hits.Point, size);
            if (kind != MeleeClass.Jab) Burst(_s.heavy, hits.Point, size);
            if (hits.Dazed) Burst(_s.dazed, hits.Point, size);
            if (hits.Knockout) Burst(_s.knockout, hits.Point, size);

            // This player's sounds (flat, heard by them), view and pad only.
            bool mine = Mine;
            if (mine)
            {
                Sound(ref _hitFeel, ref _hit, "Hit", HitClips(stuff), _s.soundVolume, _s.hitPitch);
                if (kind == MeleeClass.HomeRun && _s.homeRun != null && _s.homeRun.Length > 0)
                    Sound(ref _layerFeel, ref _layer, "Layer", _s.homeRun, _s.soundVolume, new Vector2(0.95f, 1.05f));
                else if (kind != MeleeClass.Jab) Sound(ref _layerFeel, ref _layer, "Layer", _s.heavyLayer, _s.soundVolume * _s.heavyLayerVolume, new Vector2(0.85f, 0.95f));
                if (hits.Dazed) Sound(ref _chimeFeel, ref _chime, "Cue", _s.dazedChime, _s.soundVolume, new Vector2(1f, 1.1f));

                Jolt(kind, way);
                if (_s.rumbleOn)
                {
                    if (kind == MeleeClass.HomeRun) LightRumble.Kick(_s.homeRunRumble, _s.homeRunRumbleSeconds);
                    else if (kind == MeleeClass.Jab) LightRumble.Kick(_s.jabRumble, _s.jabRumbleSeconds);
                    else LightRumble.Kick(_s.heavyRumble, _s.heavyRumbleSeconds);
                }
            }

            float stop = kind == MeleeClass.HomeRun ? _s.homeRunStop : kind == MeleeClass.Finisher ? _s.finisherStop : kind == MeleeClass.Heavy ? _s.heavyStop : _s.jabStop;
            // D-0304: more things hit and a knockout hold it a little longer (never past Most Stop).
            stop += Mathf.Max(0, hits.Count - 1) * _s.stopPerExtraHit + (hits.Knockout ? _s.knockoutStop : 0f);
            if (_s.mostStop > 0f) stop = Mathf.Min(stop, _s.mostStop);
            if (hits.Knockout && _s.knockoutSlowOn && _s.knockoutSlowSeconds > 0f && _s.knockoutSlowScale < 1f && mine) _slowAt = Time.unscaledTime + stop;
            return stop;
        }

        private void Jolt(MeleeClass kind, Vector3 way)
        {
            bool heavy = kind != MeleeClass.Jab;
            if (_holder != null && _holder.FirstPerson)
            {
                Vector2 punch = heavy ? _s.viewPunchHeavy * (kind == MeleeClass.HomeRun ? 2f : 1f) : _s.viewPunchJab;
                _holder.Punch(punch);
                return;
            }
            ShoulderCamera view = View();
            if (view == null) return;
            float more = kind == MeleeClass.HomeRun ? 1.5f : 1f;
            view.Push(way, (heavy ? _s.pushHeavy : _s.pushJab) * more, (heavy ? _s.tiltHeavy : _s.tiltJab) * more, _s.pushSeconds);
            if (kind == MeleeClass.Finisher)
            {
                if (_s.finisherFov > 0f) view.PunchFov(_s.finisherFov, _s.kickSeconds);
                if (_s.finisherShake > 0f) view.Shake(_s.finisherShake, _s.kickSeconds);
            }
            else if (kind == MeleeClass.HomeRun)
            {
                if (_s.homeRunFov > 0f) view.PunchFov(_s.homeRunFov, _s.kickSeconds);
                if (_s.homeRunShake > 0f) view.Shake(_s.homeRunShake, _s.kickSeconds);
            }
        }

        private MeleeFeelSettings.Burst BurstFor(MeleeStuff stuff)
        {
            switch (stuff)
            {
                case MeleeStuff.Plastic: return _s.plastic;
                case MeleeStuff.Foam: return _s.foam;
                case MeleeStuff.Feather: return _s.feather;
                case MeleeStuff.Wood: return _s.wood;
                default: return _s.fist;
            }
        }

        private AudioClip[] HitClips(MeleeStuff stuff)
        {
            switch (stuff)
            {
                case MeleeStuff.Plastic: return _s.hitPlastic;
                case MeleeStuff.Foam: return _s.hitFoam;
                case MeleeStuff.Feather: return _s.hitFeather;
                case MeleeStuff.Wood: return _s.hitWood;
                default: return _s.hitFist;
            }
        }

        // ------------------------------------------------------------------------------------------------ the knockout's slow-down

        private void Update()
        {
            if (_slowAt < 0f || Time.unscaledTime < _slowAt) return;
            if (Time.unscaledTime > _slowAt + SlowWait || !On) { _slowAt = -1f; return; }   // time never came back to 1 in time: dropped
            if (!MaySlow()) return;   // another hit-stop still holding time: wait a little
            _slowAt = -1f;
            EnsureSlow();
            _slow.TimeScale = Mathf.Clamp(_s.knockoutSlowScale, 0.05f, 1f);
            _slow.TimeScaleDuration = _s.knockoutSlowSeconds;
            _slowFeel.PlayFeedbacks();
        }

        /// <summary>May the whole game slow now? Never online or in a party (time is everyone's there), never while a menu or
        /// the console is up, only while time runs at 1 (MonsterJuice's rule for its hit-stops).</summary>
        private static bool MaySlow()
        {
            if (NetSession.Online || NetSession.InParty) return false;
            if (!Mathf.Approximately(Time.timeScale, 1f)) return false;
            return !(PauseMenu.IsOpen || TitleMenu.IsOpen || DebugConsole.IsOpen || KeyHelp.IsOpen);
        }

        // ------------------------------------------------------------------------------------------------ building

        /// <summary>True for this PC's own player: it has a camera rig of its own, or it is in first person.</summary>
        private bool Mine => (_holder != null && _holder.FirstPerson && !_holder.IsPuppet) || View() != null;

        /// <summary>This player's own camera rig (a party has one per player), or null.</summary>
        private ShoulderCamera View()
        {
            IReadOnlyList<ShoulderCamera> all = ShoulderCamera.All;
            for (int i = 0; i < all.Count; i++)
            {
                ShoulderCamera rig = all[i];
                if (rig != null && rig.isActiveAndEnabled && rig.Target == transform) return rig;
            }
            return null;
        }

        private Transform FeelRoot
        {
            get
            {
                if (_feelRoot != null) return _feelRoot;
                _feelRoot = new GameObject("MeleeFeel").transform;
                _feelRoot.SetParent(transform, false);
                return _feelRoot;
            }
        }

        private MMF_Player NewPlayer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(FeelRoot, false);
            var p = go.AddComponent<MMF_Player>();
            p.InitializationMode = MMF_Player.InitializationModes.Script;   // initialised here, once its feedbacks are set
            p.RestoreInitialValuesOnDisable = true;
            return p;
        }

        /// <summary>One of <paramref name="clips"/> at random, on its own player (made the first time: a few voices, so a
        /// quick chain does not cut its own sounds short). Heard by this player only, flat (not placed in the world).</summary>
        private void Sound(ref MMF_Player player, ref MMF_Sound sound, string name, AudioClip[] clips, float volume, Vector2 pitch)
        {
            if (clips == null || clips.Length == 0 || volume <= 0f) return;
            if (player == null)
            {
                player = NewPlayer("Melee " + name);
                sound = (MMF_Sound)player.AddFeedback(typeof(MMF_Sound));
                sound.Label = name;
                sound.PlayMethod = MMF_Sound.PlayMethods.Pool;
                sound.PoolSize = 4;
                sound.StopSoundOnFeedbackStop = false;
                sound.SpatialBlend = 0f;
                sound.DopplerLevel = 0f;
                player.Initialization();
            }
            sound.Sfx = null;
            sound.RandomSfx = clips;
            sound.MinVolume = volume; sound.MaxVolume = volume;
            sound.MinPitch = Mathf.Min(pitch.x, pitch.y); sound.MaxPitch = Mathf.Max(pitch.x, pitch.y);
            player.PlayFeedbacks();
        }

        /// <summary>A burst at <paramref name="at"/>, <paramref name="b"/>'s size times the player's: Feel's particle
        /// instantiation from a small pool per prefab (each made the first time it is needed). The pool sits under the player
        /// (it goes where the player goes); the bursts' systems simulate in the world, so a burst never slides along after
        /// the player (Land Melee Polish makes our copies that way).</summary>
        private void Burst(MeleeFeelSettings.Burst b, Vector3 at, float size)
        {
            if (b == null || b.prefab == null || b.size <= 0f) return;
            if (!_bursts.TryGetValue(b.prefab, out MMF_Player player) || player == null)
            {
                player = NewPlayer("Melee Burst " + b.prefab.name);
                var spawn = (MMF_ParticlesInstantiation)player.AddFeedback(typeof(MMF_ParticlesInstantiation));
                spawn.Label = b.prefab.name;
                spawn.ParticlesPrefab = b.prefab;
                spawn.Mode = MMF_ParticlesInstantiation.Modes.Pool;
                spawn.ObjectPoolSize = 4;
                spawn.MutualizePools = false;
                spawn.NestParticles = true;           // under the player: the pool goes through doors with it
                spawn.PositionMode = MMF_ParticlesInstantiation.PositionModes.Script;   // where the hit landed
                spawn.Offset = Vector3.zero;
                spawn.ForceStopAction = true;
                spawn.StopAction = ParticleSystemStopAction.Disable;   // back into the pool when done
                spawn.ApplyRotation = false;
                spawn.ApplyScale = false;             // sized below, against the pool's own parent
                spawn.StopOnReset = false;
                spawn.RandomParticlePrefabs = new List<ParticleSystem>();   // Feel reads the list; built from code it would be null
                player.Initialization();
                _bursts[b.prefab] = player;
            }
            player.PlayFeedbacks(at, 1f);
            var feedback = player.FeedbacksList.Count > 0 ? player.FeedbacksList[0] as MMF_ParticlesInstantiation : null;
            ParticleSystem ps = feedback != null ? feedback.InstantiatedParticleSystem : null;
            if (ps == null) return;
            Transform t = ps.transform;
            Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
            float want = b.size * size;
            t.localScale = new Vector3(want / Mathf.Max(1e-5f, parent.x), want / Mathf.Max(1e-5f, parent.y), want / Mathf.Max(1e-5f, parent.z));
        }

        private void EnsureStretch()
        {
            if (_stretchFeel != null) return;
            _stretchFeel = NewPlayer("Melee Stretch");
            _stretch = (MMF_SquashAndStretch)_stretchFeel.AddFeedback(typeof(MMF_SquashAndStretch));
            _stretch.Label = "Body Stretch";
            _stretch.Mode = MMF_SquashAndStretch.Modes.Absolute;
            _stretch.Axis = MMF_SquashAndStretch.PossibleAxis.YtoXZ;
            _stretch.RemapCurveZero = 1f;
            _stretch.Offset = 0f;
            // Stretched at once, then springing back to its own shape, ringing a little (GlideJuice's spring, upside down).
            _stretch.AnimateCurve = new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.15f, -0.354f), new Keyframe(0.3f, 0.125f),
                new Keyframe(0.45f, -0.044f), new Keyframe(0.6f, 0.016f), new Keyframe(1f, 0f));
            _stretch.AllowAdditivePlays = false;
            _stretch.DetermineScaleOnPlay = false;
            // Initialised when the body is bound (Stretch): the squash takes its target's true size then.
        }

        private void EnsureSlow()
        {
            if (_slowFeel != null) return;
            _slowFeel = NewPlayer("Melee Knockout Slow");
            _slowFeel.RestoreInitialValuesOnDisable = false;   // a restore resets the time scale: never on a door or a pause
            _slow = (MMF_TimescaleModifier)_slowFeel.AddFeedback(typeof(MMF_TimescaleModifier));
            _slow.Label = "Knockout Slow";
            _slow.Mode = MMF_TimescaleModifier.Modes.Shake;   // for a while, then back (Feel's time manager gives time back at 1)
            _slow.TimeScaleLerp = false;
            _slowFeel.Initialization();
        }

        private TrailRenderer NewTrail(Transform anchor)
        {
            var go = new GameObject("MeleeTrail (D-0258)");
            go.transform.SetParent(anchor, false);
            var t = go.AddComponent<TrailRenderer>();
            t.emitting = false;
            t.sharedMaterial = _s.trailMaterial;
            t.time = Mathf.Max(0.02f, _s.trailSeconds);
            t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));   // tapers to nothing
            t.alignment = LineAlignment.View;
            t.textureMode = LineTextureMode.Stretch;   // the gradient's soft edges run along the width
            t.numCapVertices = 2;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.generateLightingData = false;
            t.autodestruct = false;
            return t;
        }

        private void LateUpdate()
        {
            // A weapon dropped or destroyed takes its trail with it: forget it.
            if (_trails.Count == 0) return;
            _gone.Clear();
            foreach (KeyValuePair<Transform, TrailRenderer> kv in _trails) if (kv.Key == null || kv.Value == null) _gone.Add(kv.Key);
            for (int i = 0; i < _gone.Count; i++) _trails.Remove(_gone[i]);
        }
    }
}
