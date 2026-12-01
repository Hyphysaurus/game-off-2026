using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0344: a RoomReveal played by stepping near, not by coming into a zone: the first time this PC's player (either
    /// size) walks into this trigger, its reveal plays (once per save slot, as every reveal: its own Id). The grenade
    /// launcher's introduction at the Colour Corner.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RevealTrigger : MonoBehaviour
    {
        [SerializeField, Tooltip("The camera move to play.")] private RoomReveal reveal;

#if UNITY_EDITOR
        public void Setup(RoomReveal r) => reveal = r;
#endif

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (reveal == null || NetSession.InParty) return;
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null) return;
            ShiftCharge charge = who.GetComponent<ShiftCharge>();
            if (charge == null || !charge.HasHud) return;
            reveal.Play();
        }
    }
}
