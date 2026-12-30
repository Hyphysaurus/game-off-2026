using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0660: a taped cardboard lid. One pound and the tape gives: the flaps fall in and so does the toy; a door in the side falls open as the way out.</summary>
    public sealed class PoundLid : PoundTarget
    {
        [System.Serializable] public struct Flap { [Tooltip("Turns about its own x.")] public Transform hinge; public float opens, waits; }
        [SerializeField] private Flap[] flaps = new Flap[0]; [SerializeField, Min(0.05f)] private float seconds = 0.45f;
        [SerializeField, Tooltip("Comes on or out with it.")] private GameObject[] shows = new GameObject[0];
        private Quaternion[] _shut; private float _at = -1f;

        private void Awake() { _shut = new Quaternion[flaps.Length]; for (int i = 0; i < flaps.Length; i++) _shut[i] = flaps[i].hinge.localRotation; foreach (GameObject g in shows) if (g != null) g.SetActive(false); }

        protected override void Struck(PlayerMotor who, Vector3 at)
        {
            if (!Done) return; _at = Time.time; if (who.TryGetComponent(out Respawn soft)) soft.SoftLandingOnce();
            foreach (Flap f in flaps) foreach (Collider c in f.hinge.GetComponentsInChildren<Collider>()) c.enabled = false; foreach (GameObject g in shows) if (g != null) g.SetActive(true);
        }

        private void Update()
        {
            if (_at < 0f) return; bool all = true;
            for (int i = 0; i < flaps.Length; i++) { float t = (Time.time - _at - flaps[i].waits) / seconds; if (t < 1f) all = false; flaps[i].hinge.localRotation = _shut[i] * Quaternion.Euler(flaps[i].opens * Swing(Mathf.Max(0f, t)), 0f, 0f); }
            if (all) _at = -1f;
        }
    }
}
