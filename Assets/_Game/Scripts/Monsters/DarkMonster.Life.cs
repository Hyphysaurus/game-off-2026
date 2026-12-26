using UnityEngine;

namespace ShiftJam
{
    // Who is gone or held back, coming back, and being borrowed by a scene moment. The class and its summary are in DarkMonster.cs.
    public sealed partial class DarkMonster
    {
        /// <summary>Every cave monster whole and back at its spot, deciding afresh on the next frame (a New Game, the
        /// console's "bedroom reset"). Returns how many were put back.</summary>
        public static int ReviveAll()
        {
            int n = 0;
            for (int i = 0; i < Roamers.Count; i++)
                if (Roamers[i] != null)
                {
                    SaveGame.Forget(SaveGame.Slot, Roamers[i].GoneKey);   // D-0303: "bedroom reset" brings a popped one back for good
                    Roamers[i].ResetState();
                    n++;
                }
            _allDownTold = false;
            return n;
        }

        // ------------------------------------------------------------------------------------------------ D-0241

        /// <summary>The cave monster in play at <paramref name="index"/> (0 to RoamCount - 1), or null (the star lamp's
        /// sweep and the gun snatch walk them with it: no list is made).</summary>
        public static DarkMonster RoamAt(int index) => index >= 0 && index < Roamers.Count ? Roamers[index] : null;

        /// <summary>D-0303: popped and gone for good (it lies Down, unseen, until a New Game or "bedroom reset").</summary>
        public bool Gone => _gone;
        /// <summary>D-0305: held back unseen until the gun snatch has played.</summary>
        public bool HeldBack => _heldBack;

        /// <summary>D-0303: the save slot's name for this monster gone for good: its scene and its place in the scene.</summary>
        public string GoneKey => _goneKey ?? (_goneKey = "gone:" + gameObject.scene.name + "/" + PathOf(transform));

        /// <summary>D-0303: true when the active save slot says <paramref name="monster"/> was popped for good (ToyPop >
        /// Remember Per Save). The bedroom gate counts such a monster as knocked out.</summary>
        public static bool SavedGone(DarkMonster monster)
        {
            if (monster == null || monster.mode != Mode.Roam || NetSession.InParty) return false;
            ToyPopSettings p = ToyPopSettings.Load();
            return p.on && p.monsters && p.monstersStayGone && p.rememberPerSave && SaveGame.Seen(SaveGame.Slot, monster.GoneKey);
        }

        private static string PathOf(Transform t)
        {
            var b = new System.Text.StringBuilder(t.name);
            for (Transform p = t.parent; p != null; p = p.parent) b.Insert(0, p.name + "/");
            return b.ToString();
        }

        /// <summary>True while a scene moment runs it (the gun snatch).</summary>
        public bool Borrowed => _state == State.Borrowed;

        /// <summary>D-0241: stunned by a light (the star lamp's sweep): DIZZY now, as Dizzy After seconds of a beam make it.
        /// False when it is not awake to be stunned (down, frozen, borrowed, a prize, not started) or already dizzy.</summary>
        public bool Stun()
        {
            if (mode != Mode.Roam || !isActiveAndEnabled || _s == null) return false;
            if (_state == State.None || _state == State.Frozen || _state == State.Down || _state == State.Borrowed || _state == State.Dizzy) return false;
            if (_heldBack) return false;   // D-0305: not out yet
            if (animator != null) animator.speed = 1f;
            _held = false;
            StartDizzy(Time.time);
            return true;
        }

        /// <summary>D-0241: a scene moment takes it (the gun snatch): its own brain stops, nothing hurts it, its collider is
        /// off (the moment moves it out from under the bed and back) and it shows <see cref="BorrowedAct"/>'s clips with its
        /// hunting eyes. False when it cannot be taken (down, frozen, a prize, switched off, already taken).</summary>
        public bool Borrow()
        {
            if (mode != Mode.Roam || !isActiveAndEnabled || _s == null) return false;
            if (_state == State.Down || _state == State.Frozen || _state == State.Borrowed) return false;
            if (_heldBack) Release(false);   // D-0305: the snatcher is the first one seen
            if (animator != null) { if (!animator.enabled) { animator.enabled = true; _shown = Clip.None; } animator.speed = 1f; }
            _held = false;
            EndTip();
            if (_mark != null) _mark.Hide();
            if (_juice != null) _juice.Clear();   // D-0248: no Feel player, slide or stars carried into the moment
            _health.DamageScale = 0f;
            if (_cc != null) _cc.enabled = false;
            _beam = _seesToy = _kidNear = false;
            _beamFor = 0f; _toy = null;
            _state = State.Borrowed; _stateAt = Time.time;
            SetMood(Mood.Hunt);
            SetClip(Clip.Alert, 0.1f, true);
            return true;
        }

        /// <summary>D-0241: what a borrowed monster shows now. Nothing when it is not borrowed.</summary>
        public void BorrowedAct(Act act)
        {
            if (_state != State.Borrowed) return;
            switch (act)
            {
                case Act.Run: SetClip(Clip.Run); break;
                case Act.Grab: SetClip(Clip.Attack, 0.1f, true); Say(MonsterJuice.Moment.Spotted, _s.spotSqueak, _s.spotPitch); break;
                case Act.Drag: SetClip(Clip.Back); break;
                default: SetClip(Clip.Alert); break;
            }
        }

        /// <summary>D-0241: the moment is over: it is itself again where the moment left it, and walks home.</summary>
        public void GiveBack()
        {
            if (_state != State.Borrowed) return;
            EndBorrow();
            StartReturn();
        }

        /// <summary>Its collider and its hits back (given back, reset or switched off while borrowed).</summary>
        private void EndBorrow()
        {
            if (_cc != null && !_cc.enabled) _cc.enabled = true;   // on again where the moment left it: the controller takes that spot
            _health.DamageScale = 1f;
            _vertical = 0f;
        }

        /// <summary>A Goal in its own scene was reached: the game has ended (every Goal in the house ends it; GameFlow has
        /// no event of its own). It stands still for good: as frozen as in the wall switch's light.</summary>
        private void OnGoalReached(Goal goal)
        {
            if (goal != null && goal.gameObject.scene == gameObject.scene) _theEnd = true;
        }

        /// <summary>F9 and the like, a New Game, "bedroom reset": whole, standing at its spot, deciding afresh on the next frame.</summary>
        public void ResetState()
        {
            if (_state == State.Borrowed) EndBorrow();   // D-0241: a reset takes it back from a moment (the moment sees it and stops)
            _theEnd = false;
            // D-0303: a monster the save says is gone for good stays gone (F9, the Colour Corner's reset, a Continue); New
            // Game clears the slot and "bedroom reset" forgets the key first, so those bring it back.
            if (mode == Mode.Roam && SavedGone(this)) { GoneFromSave(); return; }
            if (_heldBack) Release(false);   // D-0305: held back again on the next frame if the snatch is still to play
            _gone = _rebuild = false;
            if (_break != null) _break.Restore(false);
            if (animator != null) { if (!animator.enabled) animator.enabled = true; animator.speed = 1f; }
            _shown = Clip.None; _held = false;
            EndTip();
            if (_juice != null) _juice.Clear();   // D-0248: before it is stood at home (its players stopped, its true size back)
            _health.DamageScale = 1f;
            _beamFor = 0f; _lastSpot = -100f;
            if (_mark != null) _mark.Hide();
            StandAtHome();
            SetMood(Mood.None);
            _state = State.None;
        }

        /// <summary>The New Game's opening ended (TitleMenu.NewGame does not reload the scene): whole again.</summary>
        private void OnNewGame(bool skipped)
        {
            if (mode != Mode.Roam) return;
            ResetState();
            _allDownTold = false;
        }

        /// <summary>D-0303: a save that says it is gone for good finds it gone (after every Awake: the slot is read here).</summary>
        private void Start()
        {
            if (mode == Mode.Roam && SavedGone(this)) GoneFromSave();
        }

        /// <summary>D-0303: gone for good from the save: lying Down unseen at its spot, nothing told (it was counted when it
        /// popped).</summary>
        private void GoneFromSave()
        {
            if (_heldBack) Release(false);
            if (_juice != null) _juice.Clear();
            if (_mark != null) _mark.Hide();
            EndTip();
            if (_cc != null && _cc.enabled) { _cc.enabled = false; transform.SetPositionAndRotation(_home, _homeTurn); }
            _state = State.Down; _downAt = Time.time;
            _gone = true; _rebuild = false;
            ShowGlints(false);
            SetMood(Mood.None);
            if (_break == null) _break = ToyBreak.Of(this);
            _break.HideNow();
        }

        /// <summary>D-0305: held back until the gun snatch has played: at its spot, unseen (its eyes and glow too), not
        /// solid, not hit, not thinking.</summary>
        private void HoldBack()
        {
            if (_heldBack) return;
            _heldBack = true; _heldAt = Time.time;
            if (_juice != null) _juice.Clear();
            if (_mark != null) _mark.Hide();
            EndTip();
            StandAtHome();
            if (_cc != null) _cc.enabled = false;
            _health.DamageScale = 0f;
            ShowGlints(false);
            SetMood(Mood.None);
            _beam = _seesToy = _kidNear = false; _beamFor = 0f; _toy = null;
            _state = State.None;   // it wakes afresh once it is let out
            if (_break == null) _break = ToyBreak.Of(this);
            _break.HideNow();
        }

        /// <summary>D-0305: let out (the snatch has played, or the moment takes it). <paramref name="puff"/>: it comes out
        /// with its Gets Up puff and pop (heard under the bed).</summary>
        private void Release(bool puff)
        {
            if (!_heldBack) return;
            _heldBack = false;
            if (_break != null) _break.Restore(false);
            if (_cc != null && !_cc.enabled) _cc.enabled = true;
            _health.DamageScale = 1f;
            if (puff && _juice != null) _juice.Play(MonsterJuice.Moment.GetsUp);
        }
        private void StandAtHome()
        {
            bool wasOn = _cc != null && _cc.enabled;
            if (_cc != null) _cc.enabled = false;
            transform.SetPositionAndRotation(_home, _homeTurn);
            if (_cc != null) _cc.enabled = true;
            if (!wasOn || _health.Dead) _health.ResetState();
            _vertical = 0f; _stuckFor = 0f;
            _toy = null; _seesToy = false;
            SetClip(Clip.Idle, 0.2f, true);
        }
    }
}
