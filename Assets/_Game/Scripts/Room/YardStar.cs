using UnityEngine;

namespace ShiftJam
{
    /// <summary>A gold star standing in the backyard (D-0550): walk into it to earn it. Toy Only: life size passes through.</summary>
    public sealed class YardStar : MonoBehaviour
    {
        [SerializeField] private string star = "";
        [SerializeField] private bool toyOnly = true;
        [SerializeField] private Transform look;
        [SerializeField] private float turn = 90f;

        private void Start() { if (look != null) look.gameObject.SetActive(!Objectives.HasStar(star)); }

        private void Update()
        {
            if (look == null) return;
            bool here = !Objectives.HasStar(star);
            if (look.gameObject.activeSelf != here) look.gameObject.SetActive(here);
            if (here) look.Rotate(Vector3.up, turn * Time.deltaTime, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null || (toyOnly && who.Size != ShiftSize.Toy)) return;
            Objectives.AwardStar(star);
        }
    }
}
