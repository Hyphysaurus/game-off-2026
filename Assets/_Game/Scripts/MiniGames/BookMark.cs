using UnityEngine;

namespace ShiftJam
{
    /// <summary>The beam of light over the mini game chosen in a game book (D-0484). It goes out when the player gets there.</summary>
    public sealed class BookMark : MonoBehaviour
    {
        [SerializeField] private GameObject beam;
        private Interactor _who;
        private BookSettings _s;

        private void Awake() { beam.SetActive(false); enabled = false; }

        public void Put(Component game, Interactor who, BookSettings s) { _who = who; _s = s; transform.position = game.transform.position; beam.SetActive(true); enabled = true; }

        private void Update()
        {
            if (_who != null && _who.Shifter != null) { Vector3 d = _who.transform.position - transform.position; float near = _who.Shifter.Size == ShiftSize.Toy ? _s.nearToy : _s.nearLife; if (Mathf.Abs(d.y) > 40f || new Vector2(d.x, d.z).magnitude > near) return; }
            beam.SetActive(false); enabled = false;
        }
    }
}
