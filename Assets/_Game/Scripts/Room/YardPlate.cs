using UnityEngine;

namespace ShiftJam
{
    /// <summary>A heavy plate (D-0550): only life size presses it, and the hollow log's shutter stays open from then on.</summary>
    public sealed class YardPlate : MonoBehaviour
    {
        [SerializeField] private GameObject shutter;
        [SerializeField] private Transform top;
        [SerializeField] private string key = "yard:log-open";
        private bool _open;

        private void Start() => Look();
        private void OnEnable() => SaveGame.Changed += Look;
        private void OnDisable() => SaveGame.Changed -= Look;

        /// <summary>As the save has it. New Game over an old slot starts in the scene that is already open (D-0654).</summary>
        private void Look() { if (SaveGame.Seen(SaveGame.Slot, key) != _open) Set(!_open); }

        private void OnTriggerEnter(Collider other)
        {
            if (_open) return;
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null || who.Size != ShiftSize.Kid) return;
            SaveGame.MarkSeen(SaveGame.Slot, key);
            Toasts.Say("Something clicked over by the hollow log...", SayStyle.Default);
            if (!_open) Set(true);   // the save tells it already
        }

        private void Set(bool open)
        {
            _open = open;
            if (shutter != null) shutter.SetActive(!open);
            if (top != null) top.localPosition += Vector3.down * (open ? 0.6f : -0.6f);
        }
    }
}
