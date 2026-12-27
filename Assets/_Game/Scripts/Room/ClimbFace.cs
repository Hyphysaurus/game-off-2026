using UnityEngine;

namespace ShiftJam
{
    /// <summary>Says how this thing (and what is under it) is climbed, whatever it is made of. Without one the name of its material decides (ClimbSettings).</summary>
    public sealed class ClimbFace : MonoBehaviour
    {
        public enum Kind { Holds, Slick, Not }
        [SerializeField, Tooltip("Holds: can be climbed. Slick: hands slip off. Not: no try is made at all.")] private Kind kind = Kind.Holds;
        public Kind Is => kind;
        internal void Set(Kind to) => kind = to;
    }
}
