using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Says when a neighbour stands on its feet, for <see cref="FootPlant"/> (D-0614): always, but for when it is knocked over. Put on by the
    /// HouseCharacter. Off switch: Resources/Feet > Neighbours.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterFeet : MonoBehaviour, IFooted
    {
        private HouseCharacter _house; private Vector3 _was; private float _pace;

        public static void On(HouseCharacter house)
        {
            FeetSettings s = FeetSettings.Load(); if (s == null || !s.neighbours || house.GetComponent<CharacterFeet>() != null) return;
            var feet = house.gameObject.AddComponent<CharacterFeet>(); feet._house = house; feet._was = house.transform.position;
            FootPlant.On(house.GetComponentInChildren<Animator>(), feet);
        }

        private void LateUpdate()
        {
            Vector3 now = transform.position, went = now - _was; _was = now; went.y = 0f;
            if (Time.deltaTime > 0f) _pace = went.magnitude / Time.deltaTime / Size;
        }

        public bool OnItsFeet => isActiveAndEnabled && _house != null && _house.enabled;   // off while it is on the floor (CharacterFlop)
        public float Pace => _pace;
        public float Size => Mathf.Max(1e-4f, Mathf.Abs(transform.lossyScale.y));
        public Transform Root => transform;
    }
}
