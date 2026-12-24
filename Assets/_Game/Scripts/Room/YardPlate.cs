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

        private void Start() { if (SaveGame.Seen(SaveGame.Slot, key)) Open(); }

        private void OnTriggerEnter(Collider other)
        {
            if (_open) return;
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null || who.Size != ShiftSize.Kid) return;
            SaveGame.MarkSeen(SaveGame.Slot, key);
            Toasts.Say("Something clicked over by the hollow log...", SayStyle.Default);
            Open();
        }

        private void Open()
        {
            _open = true;
            if (shutter != null) shutter.SetActive(false);
            if (top != null) top.localPosition += Vector3.down * 0.6f;
        }
    }
}
