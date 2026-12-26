using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// The paper-plane glider's juice: how flying it feels, never how it flies (the Glider and the motor do that). The
    /// Glider adds it and tells it when the plane is made, opens and folds. All of it is tuned in GlideSettings > Juice;
    /// Juice On is the master switch (off: the glider looks and sounds as it did before).
    /// - Opening: the plane snaps open (Feel's squash and stretch), and this player's own view kicks wider for a moment
    ///   and shakes a touch (ShoulderCamera.PunchFov and Shake). The Glider plays the whoosh with its other sounds.
    /// - Speed: the view widens with speed, most in a dive (ShoulderCamera reads Glider.ViewWiden); faint trails leave
    ///   the wing tips (TrailRenderers with Polygon Arsenal's soft gradient); the paper flutters, a quick small roll that
    ///   grows with speed (the Glider adds Flutter to the plane's bank, never to the rider's).
    /// - Landing out of a glide: the rider squashes (Feel) and a dust ring puffs where the feet touched (Polygon Arsenal's
    ///   SmokeCircleBright, played by Feel).
    /// The Feel players are built here from code, as the Glider builds its plane: nothing to place in a scene, so it works
    /// in every scene the glider reaches. Feel's camera feedbacks are not used, on purpose: FeelCameraShake is only on
    /// Greybox's camera and hears every Feel shake (in a party one player's kick would shake every view), and Feel's
    /// field-of-view shaker would fight ShoulderCamera, which sets the field of view itself every frame.
    /// Time: all of it runs on game time, as the glider's own bank does, so a pause or a hit-stop holds it; the camera's
    /// kick and shake run on the camera's own (unscaled) time, as every other kick and shake does.
    /// </summary>
    [DefaultExecutionOrder(10)]   // after the motor (0) has moved this frame: the speed read here is this frame's
    [DisallowMultipleComponent]
    public sealed class GlideJuice : MonoBehaviour
    {
        private const float ShakeSeconds = 0.2f;    // the open's shake is a short rattle; its strength is the setting
        private const float TrailFromShare = 0.05f; // below this share of the top speed no trail is drawn (a stall)
        private const float TipInset = 0.1f;        // the trails start this share of the plane's length ahead of its tail

        private GlideSettings _s;
        private PlayerMotor _motor;
        private Glider _glider;

        private Transform _rig;
        private readonly List<TrailRenderer> _trails = new List<TrailRenderer>(2);
        private Vector3 _tipLeft, _tipRight;   // the wing tips, in the rig's space (set when the plane is made)
        private bool _tipsKnown;

        private MMF_Player _openFeel, _landFeel;
        private MMF_SquashAndStretch _openSquash, _landSquash;
        private MMF_Particles _puffPlay;
        private ParticleSystem _puff;

        /// <summary>Degrees the view is widened by now (eased; 0 when not gliding or the juice is off).</summary>
        public float ViewWiden { get; private set; }
        /// <summary>The paper's flutter now, degrees of roll for the plane (0 when not gliding or the juice is off).</summary>
        public float Flutter { get; private set; }

        private bool On => _s != null && _s.juiceOn;

        private void Awake()
        {
            _s = GlideSettings.Load();
            _motor = GetComponent<PlayerMotor>();
            _glider = GetComponent<Glider>();
        }

        private void OnDisable()
        {
            ViewWiden = 0f; Flutter = 0f;
            foreach (TrailRenderer t in _trails) if (t != null) t.emitting = false;
        }

        private void OnDestroy()
        {
            if (_puff != null) Destroy(_puff.gameObject);
        }

        // ------------------------------------------------------------------------------------------------ told by the Glider

        /// <summary>The plane has just been made under <paramref name="rig"/>; <paramref name="plane"/> is its meshes' box
        /// in the rig's space, as placed. The wing tips are its widest points, near its tail, at its top.</summary>
        public void Rigged(Transform rig, Bounds plane)
        {
            _rig = rig;
            float z = plane.min.z + plane.size.z * TipInset;
            _tipLeft = new Vector3(plane.min.x, plane.max.y, z);
            _tipRight = new Vector3(plane.max.x, plane.max.y, z);
            _tipsKnown = plane.size.x > 1e-4f;
        }

        /// <summary>The plane has opened: no old trail is joined on, the plane snaps open, the view kicks.</summary>
        public void Opened()
        {
            if (!On) return;
            EnsureTrails();
            foreach (TrailRenderer t in _trails) if (t != null) t.Clear();
            EnsureFeel();
            if (_s.openSquash > 0f && Bind(_openFeel, _openSquash, _rig))   // the rig: its up is the world's, so the snap flattens and widens
            {
                Shape(_openSquash, _s.openSquash, _s.openSquashSeconds);
                _openFeel.PlayFeedbacks();
            }
            ShoulderCamera view = View();
            if (view != null)
            {
                if (_s.openKick > 0f) view.PunchFov(_s.openKick, Mathf.Max(0.05f, _s.openKickSeconds));
                if (_s.openShake > 0f) view.Shake(_s.openShake, ShakeSeconds);
            }
        }

        /// <summary>The parachute has opened (D-0571): the jerk of it in this player's own view.</summary>
        public void ChuteOpened(GlideSettings chute)
        {
            ShoulderCamera view = chute != null && chute.juiceOn ? View() : null;
            if (view == null) return;
            if (chute.openKick != 0f) view.PunchFov(chute.openKick, Mathf.Max(0.05f, chute.openKickSeconds));
            if (chute.openShake > 0f) view.Shake(chute.openShake, ShakeSeconds);
        }

        /// <summary>The plane has folded. <paramref name="landedRider"/>: the rider's model when it folded by landing (it
        /// squashes and the dust puffs at the feet); null for any other fold (Jump, grew, stopped).</summary>
        public void Folded(Transform landedRider)
        {
            foreach (TrailRenderer t in _trails) if (t != null) t.emitting = false;
            if (!On || landedRider == null) return;
            Down(landedRider, _s.landSquash, _s.landPuffSize);
        }

        /// <summary>Any other landing (D-0596): the same squash and the same dust ring, as much of both as it was hard. A glide's own
        /// landing, still ringing, comes first.</summary>
        public void Plop(Transform rider, float squash, float ring)
        {
            if (!On || rider == null || (_landFeel != null && _landFeel.IsPlaying)) return;
            Down(rider, squash, ring);
        }

        private void Down(Transform landedRider, float squash, float ring)
        {
            EnsureFeel();
            bool any = false;
            if (squash > 0f && Bind(_landFeel, _landSquash, landedRider))
            {
                Shape(_landSquash, squash, _s.landSquashSeconds);
                _landSquash.Active = true;
                any = true;
            }
            else if (_landSquash != null) _landSquash.Active = false;
            ParticleSystem puff = ring > 0f ? EnsurePuff() : null;
            if (_puffPlay != null) _puffPlay.Active = puff != null;
            if (puff != null)
            {
                puff.transform.localScale = Vector3.one * ring;   // live: the player's own size comes from its root
                any = true;
            }
            float lift = 0.02f * Mathf.Max(1e-4f, _motor.Scale);   // just off the floor, so the ring never cuts into it
            if (any) _landFeel.PlayFeedbacks(transform.position + Vector3.up * lift, 1f);
        }

        // ------------------------------------------------------------------------------------------------ every frame

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // paused or a hit-stop: everything holds as it is
            bool on = On && _glider != null && _glider.Gliding && !_glider.Chuting && _motor != null;
            float share = 0f, scale = _motor != null ? Mathf.Max(1e-4f, _motor.Scale) : 1f;
            if (on)
            {
                // Speed against the dive's top speed (the fastest the plane flies by itself): 1 in a full dive.
                Vector3 v = _motor.Velocity / scale;
                float top = Mathf.Max(0.01f, _s.glideSpeed * Mathf.Max(1f, _s.diveSpeed));
                share = Mathf.Clamp01(new Vector2(v.x, v.z).magnitude / top);
            }
            // The square keeps a plain glide's view nearly as it was and saves the widening for a dive.
            float wantWiden = on ? Mathf.Max(0f, _s.speedFov) * share * share : 0f;
            float response = _s != null ? Mathf.Max(0.01f, _s.speedFovResponse) : 2.5f;
            ViewWiden = Mathf.Lerp(ViewWiden, wantWiden, 1f - Mathf.Exp(-response * dt));
            if (!on && ViewWiden < 0.01f) ViewWiden = 0f;
            // Perlin noise, not a sine: paper shivers unevenly. Centred on 0, mostly within six tenths of the full size.
            Flutter = on ? _s.flutterDegrees * share * (Mathf.PerlinNoise(Time.time * Mathf.Max(0f, _s.flutterFrequency), 0.37f) * 2f - 1f) : 0f;
            UpdateTrails(on, share, scale);
        }

        private void UpdateTrails(bool on, float share, float scale)
        {
            if (_trails.Count == 0) return;
            bool draw = on && _s.trailAlpha > 0f && share > TrailFromShare && _s.trailMaterial != null;
            Color head = new Color(1f, 1f, 1f, draw ? _s.trailAlpha * share : 0f);
            Color tail = new Color(1f, 1f, 1f, 0f);
            float width = Mathf.Max(0f, _s.trailWidth) * scale;   // a TrailRenderer's width is in world units
            foreach (TrailRenderer t in _trails)
            {
                if (t == null) continue;
                t.emitting = draw;
                if (!draw) continue;
                if (t.sharedMaterial != _s.trailMaterial) t.sharedMaterial = _s.trailMaterial;   // live: he may pick another
                t.time = Mathf.Max(0.02f, _s.trailSeconds);
                t.widthMultiplier = width;
                t.minVertexDistance = width * 0.5f;
                t.startColor = head;
                t.endColor = tail;
            }
        }

        // ------------------------------------------------------------------------------------------------ building

        /// <summary>The two wing-tip trails, made once the plane and a trail look exist.</summary>
        private void EnsureTrails()
        {
            if (_trails.Count > 0 || _rig == null || !_tipsKnown || _s.trailMaterial == null) return;
            _trails.Add(Trail("WingTrailLeft", _tipLeft));
            _trails.Add(Trail("WingTrailRight", _tipRight));
        }

        private TrailRenderer Trail(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_rig, false);
            go.transform.localPosition = at;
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
            t.startColor = new Color(1f, 1f, 1f, 0f);
            t.endColor = new Color(1f, 1f, 1f, 0f);
            return t;
        }

        /// <summary>The two Feel players, made once under the player (GlideFeel): Glide Open (the plane's snap) and Glide
        /// Land (the rider's squash, the dust puff). Built from code with Feel's own feedbacks, as Feel's runtime API allows.</summary>
        private void EnsureFeel()
        {
            if (_openFeel != null) return;
            var root = new GameObject("GlideFeel").transform;
            root.SetParent(transform, false);

            _openFeel = NewPlayer(root, "Glide Open");
            _openSquash = NewSquash(_openFeel, "Plane Snap");

            _landFeel = NewPlayer(root, "Glide Land");
            _landSquash = NewSquash(_landFeel, "Rider Squash");
            _puffPlay = (MMF_Particles)_landFeel.AddFeedback(typeof(MMF_Particles));
            _puffPlay.Label = "Dust Puff";
            _puffPlay.Mode = MMF_Particles.Modes.Play;
            _puffPlay.MoveToPosition = true;          // to the feet, at the play's position
            _puffPlay.ActivateOnPlay = false;
            _puffPlay.StopSystemOnInit = true;
            _puffPlay.StopSystemOnReset = true;       // a second landing restarts it
            _puffPlay.StopSystemOnStopFeedback = false;
            _puffPlay.RandomParticleSystems = new List<ParticleSystem>();   // Feel reads the list on play; built from code it would be null
            // Both are initialised when their target is bound (Bind): a squash takes its target's true size then.
        }

        private static MMF_Player NewPlayer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<MMF_Player>();
            p.InitializationMode = MMF_Player.InitializationModes.Script;   // initialised here, once its targets are set
            p.RestoreInitialValuesOnDisable = false;  // until Bind: with no target yet, Feel's restore throws
            return p;
        }

        private static MMF_SquashAndStretch NewSquash(MMF_Player p, string label)
        {
            var squash = (MMF_SquashAndStretch)p.AddFeedback(typeof(MMF_SquashAndStretch));
            squash.Label = label;
            squash.Mode = MMF_SquashAndStretch.Modes.Absolute;
            squash.Axis = MMF_SquashAndStretch.PossibleAxis.YtoXZ;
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
            squash.RemapCurveOne = 1f - Mathf.Clamp(amount, 0f, 0.9f);   // the curve's 1 = squashed by the amount
            squash.AnimateScaleDuration = Mathf.Max(0.05f, seconds);
        }

        /// <summary>Points a squash at <paramref name="target"/> (the first time, or a new one), and initialises its player then,
        /// with the target at its true size. False with nothing to squash.</summary>
        private static bool Bind(MMF_Player feel, MMF_SquashAndStretch squash, Transform target)
        {
            if (squash == null || target == null) return false;
            if (squash.SquashAndStretchTarget == target) return true;
            if (feel.IsPlaying) { feel.StopFeedbacks(); if (squash.SquashAndStretchTarget != null) feel.RestoreInitialValues(); }
            squash.SquashAndStretchTarget = target;
            squash.Active = true;   // an inactive one does not read its target's size
            feel.Initialization();
            feel.RestoreInitialValuesOnDisable = true;   // parked mid-squash (a scene change, first person): the true size back
            return true;
        }

        /// <summary>The dust ring, made once under the player: its systems set to simulate in the world (the pack's
        /// simulate with their transform, and a ring left behind must not follow the player), and stopped until a landing.
        /// Under the player its size follows the player's (Hierarchy scaling) and it goes where the player goes (doors).</summary>
        private ParticleSystem EnsurePuff()
        {
            if (_puff != null) return _puff;
            if (_s.landPuff == null || _puffPlay == null) return null;
            GameObject go = Instantiate(_s.landPuff, transform, false);
            go.name = "GlideDustPuff";
            if (!go.TryGetComponent(out ParticleSystem system)) { Destroy(go); return null; }
            go.transform.rotation = _s.landPuff.transform.rotation;   // the pack's ring lies flat; the player's turn leaves it flat
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = false;
                if (ps.name == "Smokecenter") { ParticleSystem.EmissionModule soot = ps.emission; soot.enabled = false; }   // D-0596: black crumbs in the middle of the white ring
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            _puff = system;
            _puffPlay.BoundParticleSystem = system;
            return _puff;
        }

        /// <summary>This player's own camera rig (a party has one per player), or null (first person: the rig is parked).</summary>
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

        /// <summary>Squashed at once, then springing back to its own shape, ringing a little (the shape of the monsters'
        /// squash, D-0248's Spring). 1 = squashed by the feedback's amount; below 0 = stretched.</summary>
        private static AnimationCurve Spring()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.15f, -0.354f, 0f, 0f), new Keyframe(0.3f, 0.125f, 0f, 0f),
                new Keyframe(0.45f, -0.044f, 0f, 0f), new Keyframe(0.6f, 0.016f, 0f, 0f), new Keyframe(1f, 0f, 0f, 0f));
        }
    }
}
