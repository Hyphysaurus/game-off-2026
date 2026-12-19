using UnityEngine;

namespace ShiftJam
{
    /// <summary>A fort of loose blocks with soldiers on it (D-0453). It stands fixed until a game wakes it.</summary>
    public sealed class SiegeFort : MonoBehaviour
    {
        [SerializeField, Tooltip("The soldiers first, then the blocks.")] private Rigidbody[] bodies = new Rigidbody[0];
        [SerializeField] private int soldiers;
        private Vector3[] _at;
        private Quaternion[] _turn;

        public int Soldiers => soldiers;
        public Vector3 SoldierAt(int i) => bodies[i].worldCenterOfMass;

        private void Remember()
        {
            if (_at != null) return;
            _at = new Vector3[bodies.Length]; _turn = new Quaternion[bodies.Length];
            for (int i = 0; i < bodies.Length; i++) { _at[i] = bodies[i].transform.localPosition; _turn[i] = bodies[i].transform.localRotation; }
        }

        /// <summary>Builds it up again; <paramref name="loose"/>: the blocks can fall.</summary>
        public void Build(bool loose)
        {
            Remember();
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody b = bodies[i]; if (b == null) continue;
                if (!b.isKinematic) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; }
                b.isKinematic = true; b.transform.localPosition = _at[i]; b.transform.localRotation = _turn[i]; b.position = b.transform.position; b.rotation = b.transform.rotation;
                if (loose) b.isKinematic = false;
            }
        }

        public bool Down(int soldier, SiegeSettings s)
        {
            Remember(); Transform t = bodies[soldier].transform;
            return Vector3.Angle(t.up, Vector3.up) > s.tipped || t.localPosition.y < _at[soldier].y - s.lower;
        }
        public int Standing(SiegeSettings s) { int n = 0; for (int i = 0; i < soldiers; i++) if (!Down(i, s)) n++; return n; }

        public bool Still()
        {
            foreach (Rigidbody b in bodies) if (!b.IsSleeping() && (b.linearVelocity.sqrMagnitude > 0.04f || b.angularVelocity.sqrMagnitude > 0.04f)) return false;
            return true;
        }
    }
}
