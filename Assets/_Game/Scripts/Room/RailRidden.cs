using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0646: somebody rode this rail from its start past <see cref="share"/> of it: this save remembers that under <see cref="key"/>, and the
    /// window it leads to opens before his eyes. Whoever hops on near the far end has not ridden it.</summary>
    [RequireComponent(typeof(GrindRail))]
    public sealed class RailRidden : MonoBehaviour
    {
        [SerializeField, Tooltip("What the save keeps (SaveGame.Seen).")] private string key = "";
        [SerializeField, Range(0.1f, 1f), Tooltip("So much of it must be behind him.")] private float share = 0.7f;
        [SerializeField] private WindowOpening opens;

        private GrindRail _rail; private bool _began, _done;

        private void Awake() => _rail = GetComponent<GrindRail>();

        private void Update()
        {
            if (_done) return;
            for (int i = 0; i < RailGrinder.All.Count; i++)
            {
                RailGrinder who = RailGrinder.All[i]; if (who.Current != _rail) continue;
                float at = who.At / Mathf.Max(0.01f, _rail.Length); if (at < 0.3f) _began = true;
                if (!_began || at < share) continue;
                _done = true; if (key.Length > 0) SaveGame.MarkSeen(SaveGame.Slot, key); if (opens != null) opens.Open(); return;
            }
        }
    }
}
