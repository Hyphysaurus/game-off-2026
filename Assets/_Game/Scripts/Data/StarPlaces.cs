using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where each star is in the house, for the compass. Made by Shift Jam > Stars > Gather Star Places; a row
    /// marked By Hand is kept as written.</summary>
    public sealed class StarPlaces : ScriptableObject
    {
        public const string ResourceName = "StarPlaces";

        [Serializable]
        public struct Place
        {
            public string id;
            public Vector3 position;
            [Tooltip("What it was read from.")] public string source;
            [Tooltip("Set by hand: the gathering leaves it alone.")] public bool byHand;
        }

        public Place[] places = new Place[0];

        public static StarPlaces Load() => Resources.Load<StarPlaces>(ResourceName);
    }
}
