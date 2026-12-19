using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The lost mascots (D-0493): the stadium's mascots stand in quiet corners all over the house. Walk up to one, at either size, and it
    /// is found, once a save slot; all of them win the star. A New Game puts them back. Words, sounds: Resources/MascotSettings. Lander:
    /// Shift Jam > Mini Games > Land Lost Mascots (D-0493).
    /// </summary>
    public sealed class LostMascots : MonoBehaviour
    {
        [SerializeField, Tooltip("Each has its trigger and its looks; its name is said when it is found.")] private Transform[] mascots = new Transform[0];
        private MascotSettings _s;
        private MiniGameVoice _voice;
        private float[] _ground;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);
        private static string Key(Transform t) => "mascot:" + t.name;
        private static bool Found(Transform t) => SaveGame.Seen(SaveGame.Slot, Key(t));

        private void Awake()
        {
            _s = MascotSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _ground = new float[mascots.Length];
            for (int i = 0; i < mascots.Length; i++) { _ground[i] = mascots[i].GetChild(0).localPosition.y; mascots[i].gameObject.AddComponent<MascotTouch>().Owner = this; }
        }
        private void OnEnable() { SaveGame.Changed += Refresh; Refresh(); }
        private void OnDisable() { SaveGame.Changed -= Refresh; }
        private void Refresh() { bool on = Playable; foreach (Transform t in mascots) { bool here = on && !Found(t); if (t.gameObject.activeSelf != here) t.gameObject.SetActive(here); } }

        private void Update()
        {
            float turn = _s.turn * Time.deltaTime; for (int i = 0; i < mascots.Length; i++) { if (!mascots[i].gameObject.activeSelf) continue; Transform look = mascots[i].GetChild(0); look.Rotate(0f, turn, 0f, Space.World); Vector3 p = look.localPosition; p.y = _ground[i] + Mathf.Abs(Mathf.Sin(Time.time * 2.4f + i)) * _s.bob; look.localPosition = p; }
        }

        public void Touched(Transform mascot, Collider by)
        {
            if (!Playable || Found(mascot)) return; Shifter who = PlayerTouch.Find(by, out _); if (who == null) return;
            SaveGame.MarkSeen(SaveGame.Slot, Key(mascot)); int n = 0; foreach (Transform t in mascots) if (Found(t)) n++; Refresh(); bool all = n == mascots.Length; _voice.Play(all ? _s.last : _s.one);
            Toasts.ShowFor(who, all ? string.Format(_s.all, n) : string.Format(_s.found, mascot.name, n, mascots.Length), ToastKind.Got); PlayLog.Tell("mascot found: " + mascot.name + ", " + n + " of " + mascots.Length); if (all) Objectives.AwardStar(_s.star);
        }
    }

    /// <summary>Put on each mascot by <see cref="LostMascots"/>: tells it who walked in.</summary>
    internal sealed class MascotTouch : MonoBehaviour
    {
        public LostMascots Owner;
        private void OnTriggerEnter(Collider other) { if (Owner != null) Owner.Touched(transform, other); }
    }
}
