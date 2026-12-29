using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0643: the console's codes for everything that is shut: "unlock" (all of it stands open), "relock" (all of it shut, also
    /// what this save has opened), "locks" (back to what the save has earned). They hold until the game is started again and are
    /// never written to the save. Whatever can be locked asks here first: star gates, house doors, toy doors, the bedroom gate,
    /// road gates and hatches, the car at the top of the Stairway Run, and the car lift through its star gate. A NEW LOCK does the
    /// same: read <see cref="Says"/> (null = its own rule counts), and listen to <see cref="Changed"/> if it does not look each frame.
    /// </summary>
    public static class LockCode
    {
        public enum Mode { Earned, Open, Shut }

        public static Mode Now { get; private set; }
        /// <summary>True: stand open. False: stay shut. Null: no code is on, the lock's own rule counts.</summary>
        public static bool? Says => Now == Mode.Earned ? (bool?)null : Now == Mode.Open;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { Now = Mode.Earned; Changed = null; }

        public static void Set(Mode mode) { Now = mode; Changed?.Invoke(); }
    }
}
