using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>A game disc lying in the house (D-0424): walk into it, at either size, and its game is on the computer. Once a
    /// save slot; a New Game puts it back.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class DiscPickup : MonoBehaviour
    {
        [SerializeField, Tooltip("The game's id: bricks, worm or bugs.")] private string game = "bricks";
        [SerializeField] private string title = "Brick Bounce";
        [SerializeField] private Transform look;
        [SerializeField] private float turn = 70f, bob = 0.5f;

        private ArcadeSettings _s;
        private MiniGameVoice _voice;
        private Vector3 _rest;
        private bool _here = true;

        private void Awake() { _s = ArcadeSettings.Load(); _voice = new MiniGameVoice(gameObject); _rest = look.localPosition; }
        private void OnEnable() { SaveGame.Changed += Refresh; Refresh(); }
        private void OnDisable() { SaveGame.Changed -= Refresh; }

        private void Refresh()
        {
            _here = _s.Available && !ArcadeSettings.HasDisc(game);
            if (look.gameObject.activeSelf != _here) look.gameObject.SetActive(_here);
        }

        private void Update()
        {
            if (!_here) return;
            look.Rotate(0f, turn * Time.deltaTime, 0f, Space.World);
            look.localPosition = _rest + Vector3.up * (Mathf.Sin(Time.time * 2f) * bob);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_here) return;
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null) return;
            SaveGame.MarkSeen(SaveGame.Slot, ArcadeSettings.DiscKey(game));
            Refresh();
            _voice.Play(_s.disc);
            Toasts.ShowFor(who, string.Format(_s.discFound, title), ToastKind.Got);
            PlayLog.Tell("arcade: found the disc " + game);
        }
    }
}
