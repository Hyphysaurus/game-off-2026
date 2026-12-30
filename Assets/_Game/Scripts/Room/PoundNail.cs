using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0660: a nail that stands up out of the end of a loose board. Each pound drives it in further, and the board, lying over a pencil, tips up at its other end
    /// until it is a ramp.</summary>
    public sealed class PoundNail : PoundTarget
    {
        [SerializeField, Tooltip("Turns about its own z, over what it lies on.")] private Transform board; [SerializeField] private float from, to;
        [SerializeField, Tooltip("In the board; goes this deep into it by the last pound.")] private Transform nail; [SerializeField] private float deep = 1.2f;
        [SerializeField] private GameObject[] shows = new GameObject[0]; [SerializeField, Min(0.05f)] private float seconds = 0.35f;
        private Vector3 _high; private float _at = -1f, _was, _shown;

        private void Awake() { _high = nail.localPosition; foreach (GameObject g in shows) if (g != null) g.SetActive(false); }

        protected override void Struck(PlayerMotor who, Vector3 at) { _was = _shown; _at = Time.time; if (Done) foreach (GameObject g in shows) if (g != null) g.SetActive(true); }

        private void FixedUpdate()
        {
            if (_at < 0f) return; float t = (Time.time - _at) / seconds, goal = Taken / (float)Needs; _shown = t >= 1f ? goal : Mathf.LerpUnclamped(_was, goal, Swing(t, 1.1f));
            board.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(from, to, _shown)); nail.localPosition = _high + Vector3.down * (deep * Mathf.Min(1f, _shown)); if (t >= 1f) _at = -1f;
        }
    }
}
