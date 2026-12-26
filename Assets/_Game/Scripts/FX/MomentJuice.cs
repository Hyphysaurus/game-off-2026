using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Juice on two moments (D-0296), all tuned on Resources/MomentJuiceSettings:
    /// - A pad's throw (LaunchPad.Launched; not a pillow's side hop): a dust ring at the feet (the glider's landing
    ///   puff), the thrown player's view kicks wider (the kid's throws only, by default), and a sound at a pad that has
    ///   none of its own (the garden's trampoline). The pad's own squash is the pad's.
    /// - The window swinging open (WindowLatch.Opened, the end): a burst and a sound at the window, and the view of
    ///   every player near it kicks wider and shakes a touch. The curtain's gust is the cloth's own (ClothDresser).
    /// The rider's model is left alone on purpose: a squash here could meet the glider's landing squash on the same model
    /// (a glide onto the trampoline) and leave it the wrong size.
    /// Made by itself once the first scene has loaded (nothing to place); lives across scenes. Each PC juices only what
    /// it sees: the kick goes to the camera that follows the thrown player, so another player's throw kicks nobody's view.
    /// </summary>
    public sealed class MomentJuice : MonoBehaviour
    {
        private const float BurstLife = 4f;   // seconds a window burst is kept before it is removed

        private ParticleSystem _puff;
        private AudioSource _ear;   // the cues play at the ear (as the glider's and the race's do): heard at either size

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<MomentJuice>() != null) return;
            var go = new GameObject("MomentJuice (D-0296)");
            DontDestroyOnLoad(go);
            go.AddComponent<MomentJuice>();
        }

        private void OnEnable()
        {
            LaunchPad.Launched += OnLaunched;
            WindowLatch.Opened += OnWindowOpened;
        }

        private void OnDisable()
        {
            LaunchPad.Launched -= OnLaunched;
            WindowLatch.Opened -= OnWindowOpened;
        }

        // ------------------------------------------------------------------------------------------------ a pad's throw

        private void OnLaunched(LaunchPad pad, Shifter who, bool firstPerson)
        {
            MomentJuiceSettings s = MomentJuiceSettings.Load();
            if (!s.on || !s.bounceOn || pad == null || who == null || pad.Side) return;
            float scale = Mathf.Max(1e-4f, who.Scale);
            Vector3 feet = who.transform.position;
            if (s.bounceCue != null && !pad.HasOwnCue) Cue(s.bounceCue, s.bounceCueVolume);
            if (s.puffSize > 0f) Puff(feet + Vector3.up * 0.02f * scale, s.puffSize * scale);
            if (firstPerson || s.kickDegrees <= 0f) return;
            if (s.kickKidOnly && who.Size != ShiftSize.Kid) return;
            ShoulderCamera view = ViewOf(who.transform);
            if (view != null) view.PunchFov(s.kickDegrees, s.kickSeconds);
        }

        /// <summary>The dust ring (the glider's landing puff), made once and played again at each throw. Its systems run in
        /// the world, so a ring left behind stays where the feet were.</summary>
        private void Puff(Vector3 at, float size)
        {
            if (_puff == null)
            {
                GlideSettings glide = GlideSettings.Load();
                if (glide == null || glide.landPuff == null) return;
                GameObject go = Instantiate(glide.landPuff, transform, false);
                go.name = "BouncePuff";
                if (!go.TryGetComponent(out _puff)) { Destroy(go); return; }
                foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.playOnAwake = false;
                    if (ps.name == "Smokecenter") { ParticleSystem.EmissionModule soot = ps.emission; soot.enabled = false; }   // D-0596: black crumbs in the middle of the white ring
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
            Transform t = _puff.transform;
            t.position = at;
            t.localScale = Vector3.one * size;
            _puff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _puff.Play(true);
        }

        // ------------------------------------------------------------------------------------------------ the window

        private void OnWindowOpened(WindowLatch latch)
        {
            MomentJuiceSettings s = MomentJuiceSettings.Load();
            if (!s.on || !s.windowOn || latch == null) return;
            Vector3 at = Middle(latch.Window != null ? latch.Window : latch.transform);
            if (s.windowCue != null) Cue(s.windowCue, s.windowCueVolume);
            if (s.windowBurst != null && s.windowBurstSize > 0f)
            {
                GameObject burst = Instantiate(s.windowBurst, at, Quaternion.identity);
                burst.name = "WindowBurst";
                burst.transform.localScale = Vector3.one * s.windowBurstSize;
                foreach (ParticleSystem ps in burst.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;   // its systems grow with it
                }
                Destroy(burst, BurstLife);
            }
            IReadOnlyList<ShoulderCamera> all = ShoulderCamera.All;
            float reach = s.windowReach * s.windowReach;
            for (int i = 0; i < all.Count; i++)
            {
                ShoulderCamera rig = all[i];
                if (rig == null || !rig.isActiveAndEnabled || rig.Target == null) continue;
                if ((rig.Target.position - at).sqrMagnitude > reach) continue;
                if (s.windowKickDegrees > 0f) rig.PunchFov(s.windowKickDegrees, s.windowKickSeconds);
                if (s.windowShake > 0f) rig.Shake(s.windowShake, s.windowShakeSeconds);
            }
        }

        private void Cue(AudioClip clip, float volume)
        {
            if (clip == null || volume <= 0f) return;
            if (_ear == null)
            {
                _ear = gameObject.AddComponent<AudioSource>();
                _ear.playOnAwake = false;
                _ear.spatialBlend = 0f;
            }
            _ear.PlayOneShot(clip, volume);
        }

        /// <summary>The middle of what is drawn under <paramref name="t"/> (its renderers' box), or its own place.</summary>
        private static Vector3 Middle(Transform t)
        {
            Renderer[] parts = t.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return t.position;
            Bounds b = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++) b.Encapsulate(parts[i].bounds);
            return b.center;
        }

        /// <summary>The camera rig that follows <paramref name="player"/> on this PC, or null (first person: it is parked;
        /// another PC's player: none here).</summary>
        private static ShoulderCamera ViewOf(Transform player)
        {
            IReadOnlyList<ShoulderCamera> all = ShoulderCamera.All;
            for (int i = 0; i < all.Count; i++)
            {
                ShoulderCamera rig = all[i];
                if (rig != null && rig.isActiveAndEnabled && rig.Target != null &&
                    (rig.Target == player || rig.Target.IsChildOf(player))) return rig;
            }
            return null;
        }
    }
}
