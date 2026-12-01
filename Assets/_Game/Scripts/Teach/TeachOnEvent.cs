using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0368: its beat on one of the game's own moments (chosen here, no code per beat): the first objective step
    /// done, the first gold star, the Nth weapon taken, the first glide, the first rope, the first monster spotted.</summary>
    public sealed class TeachOnEvent : TeachTrigger
    {
        public enum Moment { StepDone, StarAwarded, WeaponTaken, GlideOpened, RopeTaken, MonsterSpotted, ShiftRefused }

        [SerializeField] private Moment moment = Moment.StarAwarded;
        [SerializeField, Min(1), Tooltip("Weapon Taken: which weapon (2 = the second gun carried at once).")] private int count = 1;

        private void OnEnable()
        {
            Objectives.Changed += OnStep;
            Objectives.StarAwarded += OnStar;
            GameEvents.WeaponTaken += OnWeapon;
            GameEvents.GlideChanged += OnGlide;
            GameEvents.RopeChanged += OnRope;
            GameEvents.MonsterSpotted += OnMonster;
            GameEvents.ShiftRefused += OnRefused;
        }

        private void OnDisable()
        {
            Objectives.Changed -= OnStep;
            Objectives.StarAwarded -= OnStar;
            GameEvents.WeaponTaken -= OnWeapon;
            GameEvents.GlideChanged -= OnGlide;
            GameEvents.RopeChanged -= OnRope;
            GameEvents.MonsterSpotted -= OnMonster;
            GameEvents.ShiftRefused -= OnRefused;
        }

        private int _steps = -1;
        private void OnStep()
        {
            if (moment != Moment.StepDone) return;
            int now = Objectives.CurrentStepIndex;
            if (_steps >= 0 && now > _steps) Due();
            _steps = now;
        }
        private void OnStar(string id, string title) { if (moment == Moment.StarAwarded) Due(); }
        private void OnWeapon(WeaponHolder holder, Weapon w)
        {
            if (moment != Moment.WeaponTaken || holder == null || holder.transform != Player && !holder.transform.IsChildOf(Player)) return;
            if (holder.GetComponentsInChildren<Weapon>(true).Length >= count) Due();
        }
        private void OnGlide(Glider g, bool open) { if (moment == Moment.GlideOpened && open) Due(); }
        private void OnRope(RopeRider r, bool on) { if (moment == Moment.RopeTaken && on) Due(); }
        private void OnMonster(DarkMonster m) { if (moment == Moment.MonsterSpotted) Due(); }
        private void OnRefused(Shifter s, string why) { if (moment == Moment.ShiftRefused) Due(); }
    }
}
