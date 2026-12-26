using UnityEngine;

namespace ShiftJam
{
    // Taking damage, knocked down, popping. The class and its summary are in DarkMonster.cs.
    public sealed partial class DarkMonster
    {
        // ------------------------------------------------------------------------------------------------ hits

        private void OnDamaged(DamageInfo hit)
        {
            if (_state == State.Down || _state == State.Frozen || _state == State.Borrowed || _health.Dead || mode == Mode.StayPut) return;
            // D-0248: a hit that does not knock it down (the knock-down's is OnDied's): its Hit player (blink, squash, goo,
            // squish), the slide back, and a blink of hit-stop when this PC's player dealt it.
            if (_juice != null) _juice.Hit(hit, PlayerRoot);
            if (_state == State.Dizzy) return;   // a hit while dizzy knocks it down (Died follows)
            if (animator != null) animator.speed = 1f;
            _held = false;
            _state = State.Hurt; _stateAt = Time.time;
            SetClip(Clip.Hit, 0.05f, true);
        }

        private void OnDied(DamageInfo hit)
        {
            if (mode == Mode.StayPut) { _health.ResetState(); return; }   // a prize is never knocked down
            _state = State.Down; _downAt = Time.time;
            _health.DamageScale = 1f;
            if (_cc != null) _cc.enabled = false;   // lying down it stops nothing
            ShowGlints(false);
            SetMood(Mood.None);
            if (_mark != null) _mark.Hide();
            if (animator != null) { if (!animator.enabled) { animator.enabled = true; _shown = Clip.None; } animator.speed = 1f; }
            _held = false;
            SetClip(Clip.Die, 0.08f, true);
            KnockDown.Show(transform, hit, null, true);   // the soldiers' burst of bits and thud
            // D-0248: its Knock Down player (blink, bigger squash, more goo, the splat; for this PC's player's own hit the
            // camera's shake and the longer hit-stop; its dizzy stars go at once); without it, the D-0228 squeak.
            if (_juice == null || !_juice.KnockedDown(hit, PlayerRoot)) PlayCue(_s.downSqueak, _s.downPitch);
            // D-0303: it squashes and pops (a launched one where it lands); OnPopped decides whether it stays gone.
            _gone = _rebuild = false;
            if (PopsOn)
            {
                if (_break == null) _break = ToyBreak.Of(this);
                _break.Begin(hit, BodyTall, Flying, OnPopped);
            }
            GameEvents.RaiseMonsterDown(this);
            int roam = Roamers.Count;
            if (!_allDownTold && roam > 0 && DownCount >= roam && MonsterNest.Claiming(this) == null)   // D-0373: an awake nest's brood is never "all down"
            {
                _allDownTold = true;
                GameEvents.RaiseMonstersAllDown(roam);
            }
        }

        /// <summary>Lies there (Stay Down: for the rest of the visit; else Down Seconds, then gets up at its spot). D-0303,
        /// popped: gone for good, or (a rule still needs it, or Stay Gone is off) built back at its spot after Down Seconds.</summary>
        private void TickDown()
        {
            bool popped = _break != null && (_break.Breaking || _break.Popped);
            if (_gone || (_break != null && _break.Breaking)) return;
            // D-0373: its nest fell asleep while it waited to come back: it stays gone
            if (_nestBack != null && !_nestBack.Awake_) { _nestBack = null; _rebuild = false; _gone = true; return; }
            if (_nestBack != null && popped && _rebuild)
            {
                if (Time.time - _downAt < _nestBack.RespawnSeconds) return;
                MonsterNest nest = _nestBack; _nestBack = null;
                StandAtHome();
                bool wasOn = _cc != null && _cc.enabled;
                if (_cc != null) _cc.enabled = false;
                transform.position = nest.SpawnPoint();
                if (_cc != null) _cc.enabled = wasOn;
                ToIdle(Time.time);
                _break.Restore(true, _juice == null);
                _rebuild = false;
                if (_juice != null) _juice.Play(MonsterJuice.Moment.GetsUp);
                nest.CameBack();
                Playtest.PlayLog.Tell("monster nest: " + name + " comes back out");
                return;
            }
            if (popped ? !_rebuild : _s.stayDown) return;
            if (Time.time - _downAt < _s.downSeconds) return;
            StandAtHome();
            ToIdle(Time.time);
            if (popped) _break.Restore(true, _juice == null);   // D-0303: it grows back in where it stands (its Gets Up puff below)
            _rebuild = false;
            if (_juice != null) _juice.Play(MonsterJuice.Moment.GetsUp);   // D-0248: its Gets Up player (a puff where it stands, a pop, its sound)
        }

        /// <summary>D-0303: this monster pops when knocked out (ToyPop > On and > Monsters, offline, a cave monster).</summary>
        private bool PopsOn
        {
            get
            {
                if (mode != Mode.Roam || NetSession.InParty || NetSession.Online) return false;
                ToyPopSettings p = ToyPopSettings.Load();
                return p.on && p.monsters;
            }
        }

        /// <summary>D-0303: a launched monster pops where it lands (MeleeLaunch).</summary>
        private bool Flying() => TryGetComponent(out MeleeLaunch launch) && launch.Flying;

        /// <summary>D-0303: it has popped. Gone for good unless a rule still needs it (the bedroom gate counts only a dart's
        /// knockout) or Stay Gone is off; gone for good is written to the save slot (Remember Per Save).</summary>
        private void OnPopped()
        {
            if (_state != State.Down) return;   // reset or got up meanwhile
            ToyPopSettings p = ToyPopSettings.Load();
            bool needed = BedroomGate.Wants(this);
            _gone = p.monstersStayGone && !needed;
            _rebuild = !_gone && (needed || !_s.stayDown);
            // D-0373: an awake nest sends it back out, whatever the rest says
            MonsterNest nest = MonsterNest.Claiming(this);
            if (nest != null) { _gone = false; _rebuild = true; _nestBack = nest; Playtest.PlayLog.Tell("toy pop: " + name + " pops, its nest sends it back out"); return; }
            if (_gone && p.rememberPerSave && !NetSession.InParty) SaveGame.MarkSeen(SaveGame.Slot, GoneKey);
            Playtest.PlayLog.Tell("toy pop: " + name + (_gone ? " pops, gone for good" : _rebuild ? " pops, builds itself back in " + Mathf.Max(0f, _s.downSeconds - (Time.time - _downAt)).ToString("0.0") + " s" + (needed ? " (the bedroom gate still needs a dart's knockout)" : "") : " pops, gone for this visit"));
        }

        /// <summary>D-0373: its nest fell asleep: knocked out at once and popped, gone for good (or, already down, it stays
        /// gone; held back unseen, it is simply gone).</summary>
        public void Vaporize()
        {
            if (_gone) return;
            if (_state == State.Down) { _nestBack = null; _rebuild = false; _gone = true; RememberGone(); if (_break != null && !_break.Breaking && !_break.Popped) _break.HideNow(); return; }
            if (_heldBack) { _gone = true; RememberGone(); gameObject.SetActive(false); return; }
            if (_health != null) _health.Hit(new DamageInfo(_health.MaxHealth * 10f + 1000f, Vector3.up * 2f, Middle, null));
        }

        /// <summary>D-0386: gone for good is written to the save here too (a monster already down, or held back, when its nest
        /// fell asleep was gone for this play only, and came back on the next load of the slot).</summary>
        private void RememberGone()
        {
            ToyPopSettings p = ToyPopSettings.Load();
            if (p != null && p.monstersStayGone && p.rememberPerSave && !NetSession.InParty) SaveGame.MarkSeen(SaveGame.Slot, GoneKey);
        }
    }
}
