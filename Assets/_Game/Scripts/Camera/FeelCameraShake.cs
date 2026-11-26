using MoreMountains.Feedbacks;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0248: the camera's end of the monsters' Feel glue. Feel's camera shake feedback (MMF_CameraShake) sends Feel's
    /// shake event (MMCameraShakeEvent); Feel's own taker of it (MMCameraShaker with its MMWiggle) moves its transform
    /// itself, to where it started plus noise, while ShoulderCamera puts this camera in place in world space every
    /// LateUpdate. The two would fight: on the camera, Feel's wiggle would put the camera back where it was when the game
    /// started; on a parent of it, the rig would undo the parent's move every frame. Feel's wiggle also knows nothing of
    /// walls, and under the bed the camera is often right against the bed. So this hears the same event and hands it to
    /// the rig's own ShoulderCamera.Shake: the stronger of two shakes plays, never their sum (HitConfirm's knock-down
    /// shake included), and a shake never puts the view through a wall. Only while this rig runs (third person): in first
    /// person the rig is parked and nothing shakes (HitConfirm's own kick of the view stays).
    /// How Feel's numbers are read (MMF_CameraShake > Camera Shake Properties): Duration = seconds; Amplitude = how hard,
    /// 0 to 1 (1 = the strongest the camera allows: VehicleCameraSettings > Shake Offset and Shake Angle); Amplitude X/Y/Z,
    /// if any is set, the largest of them instead; Frequency is not used (the camera shakes at its own Shake Frequency);
    /// Repeat Until Stopped plays once. Shift Jam > Monsters > Land Monster Feel (D-0248) puts this on Greybox's camera.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ShoulderCamera))]
    public sealed class FeelCameraShake : MonoBehaviour
    {
        [SerializeField, Tooltip("The Feel channel it listens on: the same number as the shake feedbacks' own Channel (MMF_CameraShake > Channel). 0 is Feel's default.")]
        private int channel = 0;

        private ShoulderCamera _rig;
        private MMCameraShakeEvent.Delegate _heard;

        /// <summary>Shakes handed to the rig since the scene began (for checks).</summary>
        public int Shakes { get; private set; }

        private void Awake()
        {
            _rig = GetComponent<ShoulderCamera>();
            _heard = OnShake;   // made once: the same delegate is registered and unregistered
        }

        private void OnEnable() => MMCameraShakeEvent.Register(_heard);

        private void OnDisable() => MMCameraShakeEvent.Unregister(_heard);

        private void OnShake(float duration, float amplitude, float frequency, float amplitudeX, float amplitudeY, float amplitudeZ,
            bool infinite, MMChannelData channelData, bool useUnscaledTime)
        {
            if (!MMChannel.Match(channelData, MMChannelModes.Int, channel, null)) return;
            if (_rig == null || !_rig.isActiveAndEnabled) return;   // first person, a menu, a pause: the rig is parked
            float amount = amplitudeX != 0f || amplitudeY != 0f || amplitudeZ != 0f
                ? Mathf.Max(Mathf.Abs(amplitudeX), Mathf.Max(Mathf.Abs(amplitudeY), Mathf.Abs(amplitudeZ)))
                : amplitude;
            if (amount <= 0f || duration <= 0f) return;
            _rig.Shake(amount, duration);
            Shakes++;
        }
    }
}
