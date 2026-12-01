using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Stairway Run against the clock (D-0319, his "build up what exists"). A car of this PC's player crossing the
    /// start line (this object's Start box) starts a one-lap race (RaceState: the driving HUD shows the time, then FINISH
    /// and the total); crossing the finish line (Finish box) ends it. Under Target Seconds: the gold star Star Id
    /// (awarded in code, as the bedside books' is) and a toast with the time; over it: a toast with the time and the
    /// target. Leaving the car, or another race starting, drops the run. Placed by Shift Jam > Build Up > Land (D-0317..).
    /// D-0336: while the Stairway Run has its rivals (StairwayRivals.TakesOver: placed and switched on), this stands down
    /// and the race with rivals runs the run and awards the same star (one star for the run). With the rivals off
    /// (StairwayRivalSettings > On) this is the time trial again.
    /// </summary>
    public sealed class StairwayTimer : MonoBehaviour
    {
        [SerializeField] private BoxCollider start;
        [SerializeField] private BoxCollider finish;
        [SerializeField, Min(1f)] private float targetSeconds = 36f;
        [SerializeField] private string starId = "stairway-sprint";
        [SerializeField] private string doneWords = "Stairway Run {0:0.0} s";
        [SerializeField] private string starWords = "Stairway Run {0:0.0} s: a gold star!";
        [SerializeField] private string missWords = "Stairway Run {0:0.0} s (a star under {1:0} s)";

        private bool _mine;   // this timer started the race that is running

#if UNITY_EDITOR
        public void Setup(BoxCollider startBox, BoxCollider finishBox, float target, string star)
        {
            start = startBox; finish = finishBox; targetSeconds = target; starId = star;
        }
#endif

        private void Update()
        {
            if (start == null || finish == null || NetSession.InParty) return;
            if (StairwayRivals.TakesOver)
            {
                if (_mine) { _mine = false; if (RaceState.Running && RaceField.Now == RaceField.Stage.None) RaceState.Stop(); }   // switched over mid-run
                return;
            }
            Transform car = Driving.Vehicle;
            if (_mine)
            {
                if (!RaceState.Running) { _mine = false; return; }   // someone else's race took over, or it was stopped
                if (car == null) { RaceState.Stop(); _mine = false; return; }   // left the car: the run is dropped
                RaceState.Tick(Time.deltaTime);
                if (Inside(finish, car.position)) Finish();
                return;
            }
            if (car != null && !RaceState.Running && Inside(start, car.position))
            {
                RaceState.Begin(1, 0);
                _mine = true;
            }
        }

        private void Finish()
        {
            float t = RaceState.TotalTime;
            RaceState.CompleteLap();
            _mine = false;
            if (RaceState.Running) RaceState.Stop();
            bool star = t <= targetSeconds && !string.IsNullOrEmpty(starId) && Objectives.AwardStar(starId);
            string words = star ? string.Format(starWords, t) : t <= targetSeconds ? string.Format(doneWords, t) : string.Format(missWords, t, targetSeconds);
            Toasts.Show(words, star ? ToastKind.Got : ToastKind.Tip);
            Debug.Log($"StairwayTimer: {t:0.00} s (target {targetSeconds} s){(star ? ", star " + starId : "")}");
        }

        private static bool Inside(BoxCollider box, Vector3 p)
        {
            Vector3 local = box.transform.InverseTransformPoint(p) - box.center;
            Vector3 half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }
    }
}
