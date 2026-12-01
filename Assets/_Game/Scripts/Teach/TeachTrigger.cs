using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0368: what every teaching moment shares: its beat, the wait (Beat > Delay) once its moment has come, and finding
    /// this PC's own player (the one with the HUD). A moment that comes while the beat may not show (a menu, a cutscene,
    /// the wrong size) waits for it to be able to, up to Patience seconds, so a tip is never lost to a bad moment and never
    /// lands in the middle of one. Each kind of moment is its own small component (TeachAfterOpening, TeachAfterMoving,
    /// TeachNearby, TeachOnEvent).
    /// </summary>
    public abstract class TeachTrigger : MonoBehaviour
    {
        [SerializeField] protected TeachBeat beat;
        [SerializeField, Min(1f), Tooltip("Once its moment has come: how long it may wait for a clear screen before it gives up for this play.")]
        private float patience = 30f;

        private float _dueAt = -1f, _giveUpAt;
        private Transform _player;
        private float _lookAt;

        public TeachBeat Beat => beat;

        /// <summary>Its moment has come: it shows after Beat > Delay, as soon as it can.</summary>
        protected void Due()
        {
            if (beat == null || beat.Done || _dueAt >= 0f) return;
            _dueAt = Time.time + beat.delay;
            _giveUpAt = _dueAt + patience;
        }

        /// <summary>This PC's own player (its ShiftCharge has the HUD), looked up now and then.</summary>
        protected Transform Player
        {
            get
            {
                if (_player != null && _player.gameObject.activeInHierarchy) return _player;
                if (Time.unscaledTime < _lookAt) return null;
                _lookAt = Time.unscaledTime + 0.5f;
                foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
                    if (c.HasHud) { _player = c.transform; break; }
                return _player;
            }
        }

        protected virtual void Update()
        {
            if (_dueAt < 0f || Time.time < _dueAt) return;
            Transform p = Player;
            if (p != null && beat.Show(p)) { _dueAt = -1f; enabled = WantsUpdateAfter; return; }
            if (beat.Done || Time.time > _giveUpAt) _dueAt = -1f;
        }

        /// <summary>Whether it keeps running after its beat has shown (a trigger that watches nothing more says no).</summary>
        protected virtual bool WantsUpdateAfter => false;

#if UNITY_EDITOR
        public void SetBeat(TeachBeat b) => beat = b;
#endif
    }
}
