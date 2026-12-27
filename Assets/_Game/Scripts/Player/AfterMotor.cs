using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A call each frame just after PlayerMotor and PlayerAnimation have written the Animator's numbers, and before the Animator uses them.
    /// A move that hands the motor a pull has to run before the motor; what it wants the legs to do has to be said after it.
    /// </summary>
    [DefaultExecutionOrder(5)]
    [DisallowMultipleComponent]
    public sealed class AfterMotor : MonoBehaviour
    {
        public event Action Ticked;
        private void Update() => Ticked?.Invoke();

        /// <summary>The one on <paramref name="who"/>, added if missing.</summary>
        public static AfterMotor On(GameObject who) => who.TryGetComponent(out AfterMotor a) ? a : who.AddComponent<AfterMotor>();
    }
}
