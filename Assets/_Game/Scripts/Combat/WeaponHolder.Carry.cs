using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    // Carrying: taking, stowing, boxing, dropping, holstering and choosing weapons, and which one shows. The class and its summary are in WeaponHolder.cs.
    public sealed partial class WeaponHolder
    {
        /// <summary>Takes a weapon: a prefab is copied, a loose one in the world is picked up. A full holder drops the
        /// weapon in hand to make room. Returns the weapon now in hand.</summary>
        public Weapon Equip(Weapon source)
        {
            if (source == null || !source.AvailableInGame) return null;
            bool boxed = _box != null && _box.Live && _inventory != null;
            ToyBox.Thing same = boxed && !_givingBack ? _box.Same(source) : null;
            if (same != null) return _box.OnlyDarts(source, same);   // one of each kind (D-0576)
            Weapon weapon = source.gameObject.scene.IsValid() ? source : Instantiate(source);
            if (weapon.Holder != null && weapon.Holder != this) return null;
            if (_weapons.Contains(weapon)) { Select(_weapons.IndexOf(weapon)); return weapon; }
            if (boxed && !_givingBack)
            {
                ToyBox.Place place = _box.Welcome(weapon);
                if (place == ToyBox.Place.Refused) { if (weapon != source) Destroy(weapon.gameObject); return null; }
                if (place == ToyBox.Place.InTheBox) return weapon;
            }
            else if (!_givingBack)
            {
                if (Full && Current == null && _inventory != null) { _inventory.RoomForTool(); return null; }   // every slot holds a tool: nothing to swap
                if (Full && Current != null) Drop(Current);
            }
            PlayerHands.On(gameObject).MakeRoomFor(weapon);   // a tool that cannot be held with it goes back in its slot (D-0144)
            if (_takes != null) { _takes.Forget(Current); _takes.Forget(weapon); }
            if (Current != null) { Current.Cancel(); Current.gameObject.SetActive(false); }

            var looks = weapon.GetComponent<WeaponLooks>();
            if (looks == null) looks = weapon.gameObject.AddComponent<WeaponLooks>();
            looks.SetLoose(false);
            weapon.transform.SetParent(transform, false);
            weapon.transform.localScale = looks.BaseScale;   // under the player: toy size at scale 1, grows with a shift
            weapon.SetHolder(this);
            // The player's own look for this type of gun (D-0167): its skin and charm go on as it comes to hand, before
            // the shadow pass below so a charm is covered by it. Only a holder with keys (a player's own): another
            // player's copy is shown as it comes (ShowPuppet never passes here). Nothing saved = the gun is not touched.
            if (input != null) WeaponBuild.PutSavedLookOn(weapon);
            if (input != null) WeaponTier.Apply(weapon);   // D-0352: the tier carried (its model drawn as the gun is, below)
            SetViewModel(weapon, FirstPerson);
            _weapons.Add(weapon);
            _current = _weapons.Count - 1;
            Drawn = true;   // a weapon just taken is in the hand
            if (_inventory != null) _inventory.Added(weapon);   // after: it holsters one this size cannot use
            if (boxed && !_givingBack) _box.Taken();
            ShowCurrent();
            Pose();
            GameEvents.RaiseAmmoChanged(this);
            return weapon;
        }

        /// <summary>Back from a knock-out (D-0112): every blaster carried gets a full magazine and at least its starting
        /// reserve, a reload under way stops, grenades come back up to the start.</summary>
        public void Restock()
        {
            CancelReload();
            foreach (Weapon w in _weapons) if (w is BlasterWeapon b) b.Magazine.Restock();
            if (_box != null && _box.Live) _box.Restock();
            if (TryGetComponent(out GrenadeThrower grenades)) grenades.Restock();
            GameEvents.RaiseAmmoChanged(this);
        }

        /// <summary>Takes every weapon out of the hands without dropping it: switched off, unparented, nobody's, its rounds
        /// kept. A door between the house's rooms carries them (HouseCarry, D-0091) and hands them back with Equip.
        /// <paramref name="inHand"/> is the place of the one that was out.</summary>
        public List<Weapon> Stow(out int inHand)
        {
            inHand = _current;
            var taken = new List<Weapon>(_weapons);
            if (_takes != null) _takes.Stop();
            StandDown();
            EndReload();
            foreach (Weapon w in taken)
            {
                if (w == null) continue;
                w.Cancel();
                w.SetHolder(null);
                SetViewModel(w, false);
                w.transform.SetParent(null, false);
                w.gameObject.SetActive(false);
            }
            _weapons.Clear();
            _current = -1;
            if (_inventory != null) foreach (Weapon w in taken) _inventory.Removed(w);
            GameEvents.RaiseAmmoChanged(this);
            return taken;
        }

        /// <summary>This weapon, or another of its kind, is the player's already (D-0576).</summary>
        public bool Has(Weapon kind) => _box != null && _box.Live && _box.Same(kind) != null;

        /// <summary>The words over a weapon that lies about or stands on a stand; null = nothing to take.</summary>
        public string TakeWords(Weapon weapon)
        {
            return _box == null || !_box.Live ? (Full ? "Swap for " : "Take ") + weapon.DisplayName : _box.TakeWords(weapon);
        }

        /// <summary>Hands back a weapon that was the player's already (out of the box, through a door): onto the bar whatever
        /// its limit, and into the hand.</summary>
        internal Weapon TakeBack(Weapon weapon)
        {
            _givingBack = true;
            try { return Equip(weapon); } finally { _givingBack = false; }
        }

        /// <summary>Out of the hand and off the bar, switched off, under <paramref name="inside"/> (the toy box). Its rounds stay in it.</summary>
        internal void PutInBox(Weapon weapon, Transform inside)
        {
            int index = _weapons.IndexOf(weapon);
            if (_takes != null) _takes.Forget(weapon);
            if (index >= 0)
            {
                weapon.Cancel();
                if (weapon == Current) { StandDown(); EndReload(); }
                _weapons.RemoveAt(index);
                if (_current >= _weapons.Count) _current = _weapons.Count - 1;
                else if (index < _current) _current--;
                weapon.SetHolder(null);
                if (_inventory != null) _inventory.Removed(weapon);
                SetViewModel(weapon, false);
            }
            else
            {
                var looks = weapon.GetComponent<WeaponLooks>();
                if (looks == null) looks = weapon.gameObject.AddComponent<WeaponLooks>();
                looks.SetLoose(false);
            }
            weapon.transform.SetParent(inside, false);
            weapon.gameObject.SetActive(false);
            ShowCurrent();
            GameEvents.RaiseAmmoChanged(this);
        }

        /// <summary>Lets go of a weapon: it falls out of the hand as a loose prop that E takes again.</summary>
        public void Drop(Weapon weapon)
        {
            if (_weapons.IndexOf(weapon) >= 0) LeaveHere(weapon);
        }

        /// <summary>As <see cref="Drop"/>, also for one that lies in the toy box and not on the bar (D-0576).</summary>
        internal void LeaveHere(Weapon weapon)
        {
            int index = _weapons.IndexOf(weapon);
            if (index < 0)
            {
                if (_box == null || _box.Of(weapon) == null) return;
                weapon.transform.SetParent(transform, false);   // out of the box, to the player's side
                weapon.transform.localScale = weapon.GetComponent<WeaponLooks>().BaseScale;
                weapon.transform.position = transform.position + Vector3.up * (chestHeight * Scale) + transform.forward * (0.5f * Scale);
                _box.Lost(weapon);
                Loose(weapon);
                return;
            }
            weapon.Cancel();
            if (_takes != null) _takes.Forget(weapon);
            if (weapon == Current) StandDown();
            _weapons.RemoveAt(index);
            if (_current >= _weapons.Count) _current = _weapons.Count - 1;
            else if (index < _current) _current--;
            weapon.SetHolder(null);
            if (_inventory != null) _inventory.Removed(weapon);
            if (_box != null) _box.Lost(weapon);
            SetViewModel(weapon, false);
            if (_fpView != null) weapon.transform.position = _fpView.position + _fpView.forward * (0.6f * Scale);
            Loose(weapon);
        }

        private void Loose(Weapon weapon)
        {
            weapon.gameObject.SetActive(true);
            weapon.transform.SetParent(null, true);
            var looks = weapon.GetComponent<WeaponLooks>();
            if (looks != null) looks.SetLoose(true);
            if (weapon.TryGetComponent(out Rigidbody rb))
                rb.linearVelocity = Vector3.ProjectOnPlane(AimForward, Vector3.up).normalized * (dropToss * Scale) + Vector3.up * (dropToss * 0.5f * Scale);
            ShowCurrent();
            GameEvents.RaiseAmmoChanged(this);
        }

        private void OnDropWeapon() { if (KeysAct() && !HandsFull && Current != null && !Current.Busy) Drop(Current); }

        /// <summary>A key belongs to us (swap, drop, holster): the game is running, the player is in control and nothing
        /// is being typed. Unlike a click it does not need the mouse captured: a pad has no mouse, and in the editor the
        /// capture can be missing while the game still plays.</summary>
        private bool KeysAct() => isActiveAndEnabled && Time.timeScale > 0f && !Locked && GameMode.Current != GameMode.Mode.Build && !DebugConsole.IsOpen;

        /// <summary>True when a key may use the hands for something else (a grenade): the keys are ours, no move is
        /// under way, and the hands hold no prop (a weapon out is fine: the free hand does it).</summary>
        public bool FreeToAct => KeysAct() && !HandsFull && !(_fpHands != null && _fpHands.Held != null);

        /// <summary>X with empty hands: put the weapon away, or take it out again. The same key puts down what is carried;
        /// a press that did that (the hands were full this frame or the last) does not also holster.</summary>
        private void OnHolster()
        {
            if (HandsFull || _handsFullFrame >= Time.frameCount - 1) return;
            if (Current == null || Current.Busy || !KeysAct()) return;   // a key, not a click
            SetDrawn(!Drawn);
        }

        /// <summary>Holsters (false) or draws (true) the weapon in hand.</summary>
        public void SetDrawn(bool drawn)
        {
            if (drawn == Drawn) return;
            Drawn = drawn;
            StandDown();
            if (!drawn && Current != null) Current.Cancel();
            if (_takes != null && Current != null && isActiveAndEnabled && !HandsFull) _takes.Weapons(drawn ? null : Current, drawn ? Current : null);   // D-0590
            ShowCurrent();
            GameEvents.RaiseAmmoChanged(this);
        }
        private void OnPrevious() { if (_inventory == null) Cycle(-1); }   // with slots, the Inventory chooses
        private void OnNext() { if (_inventory == null) Cycle(1); }

        /// <summary>Takes <paramref name="weapon"/> out (one we carry), as a slot key does.</summary>
        public void Select(Weapon weapon) { int i = _weapons.IndexOf(weapon); if (i >= 0) Select(i); }

        private void Cycle(int step)
        {
            if (_weapons.Count < 2 || !KeysAct() || HandsFull || (Current != null && Current.Busy)) return;   // 1 / 2 are keys, not clicks
            Select((_current + step + _weapons.Count) % _weapons.Count);
        }

        private void Select(int index)
        {
            if (index == _current) return;
            Weapon before = Current != null && Current.gameObject.activeSelf ? Current : null;
            if (Current != null) Current.Cancel();
            StandDown();
            _current = index;
            Drawn = true;   // picking a weapon takes it out
            if (_takes != null && isActiveAndEnabled && !HandsFull) _takes.Weapons(before, Current);   // the hand takes the one back and brings the other (D-0590)
            ShowCurrent();
            GameEvents.RaiseAmmoChanged(this);
        }


        private void ShowCurrent()
        {
            for (int i = 0; i < _weapons.Count; i++)
                if (_weapons[i] != null) _weapons[i].gameObject.SetActive((i == _current && isActiveAndEnabled && !HandsFull && Drawn) || (isActiveAndEnabled && _takes != null && _takes.Leaves(_weapons[i])));
        }

        // A left-hand tool (the flashlight) leaves the right hand free for the gun (D-0144).
        // Holding a heavy thing (a turntable, D-0164) fills both hands too. On a rope both hands are on it (D-0170).
        private bool HandsFull => (carrier != null && carrier.Held != null && !carrier.InLeftHand) || (_grab != null && _grab.Holding) || Grabbable.Holds(gameObject) || RopeRider.Holds(gameObject) || Grapple.Holds(gameObject);
    }
}
