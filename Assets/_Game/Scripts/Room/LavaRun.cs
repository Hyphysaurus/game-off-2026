using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0584: "The floor is lava", the game every living room knows. Every cushion of the seats has to be trodden on once, in any order, without a foot
    /// on the floor. It begins on the first cushion. Who treads on the floor then is back on the table, and the cushions are cold again. Before the
    /// first cushion the floor is only a floor, so nobody is kept here.
    /// </summary>
    public sealed class LavaRun : MonoBehaviour
    {
        [SerializeField, Tooltip("A trigger over each seat; the feet come into it.")] private BoxCollider[] seats = new BoxCollider[0];
        [SerializeField, Tooltip("Shown over a seat that still has to be trodden on, while the game runs.")] private GameObject[] marks = new GameObject[0];
        [SerializeField, Tooltip("Where the game is played: outside of it the game is over, without a word.")] private BoxCollider room;
        [SerializeField, Tooltip("Feet lower than this (world) are on the floor.")] private float floor = -158f;
        [SerializeField, Tooltip("Back to here after a step on the floor.")] private Transform back;
        [SerializeField, Tooltip("The star that appears when all of them were trodden on.")] private GameObject prize;
        [SerializeField, Tooltip("0: how many are done, 1: of how many.")] private string count = "{0} of {1}. The floor is lava!";
        [SerializeField] private string burnt = "Hot, hot, hot! Back to the table.", done = "Not one toe on the floor!";
        [SerializeField] private AudioClip step, hiss, fanfare;
        [SerializeField, Range(0f, 1f)] private float loud = 0.6f;

        private bool[] _on; private int _n; private bool _won; private PlayerMotor _who; private Shifter _size; private Respawn _life; private float _next;

        private void Awake() { _on = new bool[seats.Length]; Show(); if (prize != null) prize.SetActive(false); }

        private void Show() { for (int i = 0; i < marks.Length; i++) if (marks[i] != null) marks[i].SetActive(!_won && _n > 0 && !_on[i]); }
        private void Say(AudioClip c) { if (c != null) AudioSource.PlayClipAtPoint(c, _who != null ? _who.transform.position : transform.position, loud); }
        private void Cold() { for (int i = 0; i < _on.Length; i++) _on[i] = false; _n = 0; Show(); }

        private void Update()
        {
            if (_won) return;
            if (_who == null) { if (Time.time < _next) return; _next = Time.time + 1f; _who = FindFirstObjectByType<PlayerMotor>(); if (_who != null) { _who.TryGetComponent(out _size); _who.TryGetComponent(out _life); } return; }
            Vector3 feet = _who.transform.position; bool toy = _size == null || _size.Size == ShiftSize.Toy;
            if (!toy || room != null && !room.bounds.Contains(feet)) { if (_n > 0) Cold(); return; }
            if (_n > 0 && feet.y < floor && _who.Grounded)
            {
                // from up there it mostly was a fall that brings the toy back by itself (Respawn)
                Cold(); Say(hiss); Toasts.Show(burnt); if (back != null && (_life == null || !_life.Busy)) _who.Warp(back.position, back.rotation); return;
            }
            for (int i = 0; i < seats.Length; i++)
            {
                if (_on[i] || seats[i] == null || !seats[i].bounds.Contains(feet + Vector3.up * 0.1f)) continue;
                _on[i] = true; _n++; Say(step); Show();
                if (_n < seats.Length) { Toasts.ShowLatest("lava", string.Format(count, _n, seats.Length)); continue; }
                _won = true; Show(); Say(fanfare); Toasts.Show(done); if (prize != null) prize.SetActive(true);
                Playtest.PlayLog.Tell("the floor is lava: done");
            }
        }
    }
}
