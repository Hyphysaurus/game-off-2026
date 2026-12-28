using UnityEngine;

namespace ShiftJam
{
    /// <summary>The sums of the rolling ball and the spin (D-0631), own units, nothing of Unity's scene in them.</summary>
    public static class BallMotion
    {
        /// <summary>The ball's speed one step on. <paramref name="down"/>: the sine of the slope along its way, above 0 going down.</summary>
        public static float Speed(float speed, float down, float gravity, float pull, float most, float mostDown, float wears, float dt)
        {
            if (Mathf.Abs(down) > 0.03f) speed = Mathf.Max(0f, speed + gravity * pull * down * dt);
            if (down <= 0.03f && speed > most) speed = Mathf.Max(most, speed - wears * dt);
            return Mathf.Min(speed, Mathf.Max(most, mostDown));
        }

        /// <summary>The next roll of a chain.</summary>
        public static float Next(float speed, float gains, float most) => speed >= most ? speed : Mathf.Min(most, speed + gains);

        /// <summary>The speed up after a spin: a fall is stopped and turned into a rise of <paramref name="rises"/>; a rise goes that much higher.</summary>
        public static float Lifts(float up, float gravity, float rises) => Mathf.Sqrt(Mathf.Max(0f, up) * Mathf.Max(0f, up) + 2f * gravity * rises);
    }
}
