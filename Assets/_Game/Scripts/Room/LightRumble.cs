using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>
    /// D-0254: the pad's rumble for lit things (LightReaction). Several things can be lit at once, so none of them sets the
    /// motors itself: each asks for a level every frame it wants one (Want) or a kick (Kick), and this one runner sends the
    /// strongest of them to the pad. Only while a pad is the device in hand (DrivingHud.UsingPad: touched more lately than
    /// the keyboard), so a pad lying on the desk does not buzz. The motors go back to zero as soon as nobody asks, on pause
    /// (a menu up or time stopped), when the game loses focus and when it quits; with nothing to do the runner switches
    /// itself off (no Update while nothing is lit). Made by itself the first time something asks; never placed in a scene.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after the LightReactions (0) have asked this frame
    public sealed class LightRumble : MonoBehaviour
    {
        private const float Step = 0.02f;    // a change smaller than this is not worth sending to the pad
        private const float Resend = 0.2f;   // seconds after which the level is sent again anyway (another script may have zeroed the motors)

        private static LightRumble _runner;
        private static int _wantFrame = -10;
        private static float _wantLow, _wantHigh;
        private static float _kick, _kickLeft, _kickSeconds;

        private Gamepad _pad;   // the pad whose motors we set last
        private bool _running;
        private float _low, _high, _sentAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            _runner = null; _wantFrame = -10; _wantLow = _wantHigh = 0f; _kick = _kickLeft = _kickSeconds = 0f;
        }

        /// <summary>This frame, at least this much on the heavy (<paramref name="low"/>) and light (<paramref name="high"/>)
        /// motors, 0 to 1. Ask again every frame it is wanted: a frame with no ask lets the motors rest.</summary>
        public static void Want(float low, float high)
        {
            int frame = Time.frameCount;
            if (_wantFrame != frame) { _wantFrame = frame; _wantLow = 0f; _wantHigh = 0f; }
            _wantLow = Mathf.Max(_wantLow, Mathf.Clamp01(low));
            _wantHigh = Mathf.Max(_wantHigh, Mathf.Clamp01(high));
            Wake();
        }

        /// <summary>A kick of <paramref name="strength"/> 0..1 on both motors that dies away over <paramref name="seconds"/>.
        /// A weaker kick never cuts a stronger one short.</summary>
        public static void Kick(float strength, float seconds)
        {
            strength = Mathf.Clamp01(strength);
            if (strength <= 0f || strength <= KickNow) return;
            _kick = strength;
            _kickSeconds = Mathf.Max(0.02f, seconds);
            _kickLeft = _kickSeconds;
            Wake();
        }

        private static float KickNow => _kickLeft > 0f ? _kick * _kickLeft / _kickSeconds : 0f;

        private static void Wake()
        {
            if (_runner == null)
            {
                var go = new GameObject("LightRumble") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);   // a door between scenes mid-rumble: the runner (and its rest) goes along
                _runner = go.AddComponent<LightRumble>();
            }
            if (!_runner.enabled) _runner.enabled = true;
        }

        private void LateUpdate()
        {
            bool paused = Time.timeScale <= 0f || PauseMenu.IsOpen || TitleMenu.IsOpen;
            if (_kickLeft > 0f && !paused) _kickLeft = Mathf.Max(0f, _kickLeft - Time.unscaledDeltaTime);
            bool asked = _wantFrame >= Time.frameCount - 1;   // this frame's ask, or last frame's when the order fell the other way
            float kick = KickNow;
            if (!asked && kick <= 0f) { Rest(); enabled = false; return; }   // nothing lit: rest and stop running

            var pad = Gamepad.current;
            if (paused || pad == null || !DrivingHud.UsingPad()) { Rest(); return; }
            float low = Mathf.Clamp01(Mathf.Max(asked ? _wantLow : 0f, kick));
            float high = Mathf.Clamp01(Mathf.Max(asked ? _wantHigh : 0f, kick));
            if (pad != _pad) { Rest(); _pad = pad; }   // a different pad took over: rest the old one
            float now = Time.unscaledTime;
            if (_running && Mathf.Abs(low - _low) < Step && Mathf.Abs(high - _high) < Step && now - _sentAt < Resend) return;
            pad.SetMotorSpeeds(low, high);
            _low = low; _high = high; _sentAt = now; _running = true;
        }

        /// <summary>Zeroes the motors of the pad we last set, if they are running.</summary>
        private void Rest()
        {
            if (!_running) return;
            _running = false; _low = 0f; _high = 0f;
            if (_pad != null && _pad.added) _pad.SetMotorSpeeds(0f, 0f);
        }

        private void OnDisable() => Rest();
        private void OnDestroy() { Rest(); if (_runner == this) _runner = null; }
        private void OnApplicationQuit() => Rest();
        private void OnApplicationFocus(bool focused) { if (!focused) { _kickLeft = 0f; Rest(); } }
    }
}
