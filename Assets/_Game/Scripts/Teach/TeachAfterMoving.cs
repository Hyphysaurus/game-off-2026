using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0368: its beat once the player has moved about for Moving Seconds (summed, on foot): the next thing to
    /// learn once the first has sunk in (jump, run).</summary>
    public sealed class TeachAfterMoving : TeachTrigger
    {
        [SerializeField, Min(0f)] private float movingSeconds = 4f;
        [SerializeField, Min(0f), Tooltip("Own units a second: slower is standing.")] private float atLeast = 0.5f;
        private float _moved;
        private PlayerMotor _motor;

        protected override void Update()
        {
            if (beat != null && !beat.Done && _moved < movingSeconds)
            {
                Transform p = Player;
                if (p != null && (_motor != null || p.TryGetComponent(out _motor)))
                {
                    Vector3 v = _motor.Velocity; v.y = 0f;
                    if (!TitleMenu.IsOpen && !Opening.Playing && v.magnitude / Mathf.Max(1e-3f, _motor.Scale) >= atLeast) _moved += Time.deltaTime;
                    if (_moved >= movingSeconds) Due();
                }
            }
            base.Update();
        }
    }
}
