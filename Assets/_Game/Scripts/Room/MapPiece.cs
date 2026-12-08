using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// How the dollhouse map (D-0394) draws this object and everything under it, when its own rule guesses wrong.
    /// The map's rule: a wall, a window or a door (thin, wide, well over the room's Cut Height) is cut at that height;
    /// a thing hanging from the ceiling is left off; everything else is drawn whole. A staircase's tall thin steps look
    /// like walls to that rule: Whole on them keeps them. Hide takes a thing off the map.
    /// </summary>
    public sealed class MapPiece : MonoBehaviour
    {
        public enum Showing { Whole, Cut, Hide }

        [SerializeField, Tooltip("Whole: drawn at its full height. Cut: sliced at the room's Cut Height, like a wall. Hide: not on the map.")]
        private Showing show = Showing.Whole;

        public Showing Show { get => show; set => show = value; }
    }
}
