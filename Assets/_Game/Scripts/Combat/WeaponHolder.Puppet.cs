using UnityEngine;

namespace ShiftJam
{
    // Another player's copy on this PC (online). The class and its summary are in WeaponHolder.cs.
    public sealed partial class WeaponHolder
    {
        // ---------------------------------------------------------------- another player's copy (D-0128)

        /// <summary>True on another player's copy on this PC (online): it shows their weapon and takes no keys.</summary>
        public bool IsPuppet => _puppet;

        /// <summary>
        /// Online (D-0128): this holder is another player's copy on this PC. From now on it only shows that player's
        /// weapon the way they hold it (NetCombat feeds it the weapon, the aim, their reloads and their swings), with this
        /// same posing: the grip in the fist, both hands on a long gun, the arm up on their aim, their reload, a melee
        /// weapon in the fist and its swing, a worn one over the hand. It reads no keys, fires nothing, hits nothing, keeps
        /// no ammo and puts nothing on the screen.
        /// The keys are let go first; with no input, OnEnable takes none and Start makes no ammo screen.
        /// </summary>
        public void UsePuppet()
        {
            if (_puppet) return;
            enabled = false;   // OnDisable lets go of the keys while input is still set
            input = null;
            _puppet = true;
            enabled = true;
            if (_audio != null) _audio.spatialBlend = 1f;   // their reload is heard from where they stand, as their shots are (D-0129)
        }

        /// <summary>Another player's copy: a look-only copy of <paramref name="prefab"/> in the hand (null: empty hands),
        /// seated as Equip seats a weapon taken (under the player, so it grows with their shift). Nothing in it runs.</summary>
        public void ShowPuppet(Weapon prefab)
        {
            if (!_puppet) return;
            EndReload();   // a reload of the copy going away stops with it
            foreach (var old in _weapons) if (old != null) Destroy(old.gameObject);
            _weapons.Clear();
            _current = -1;
            _raise = _hands = _grip = _aimTime = 0f;
            FoldHand(false);
            if (prefab == null || !prefab.AvailableInGame) return;
            Weapon copy = Instantiate(prefab);
            copy.name = prefab.name + " (shown)";
            foreach (var b in copy.GetComponentsInChildren<Behaviour>(true)) b.enabled = false;   // a look: no shots, no ammo, no sound
            foreach (var c in copy.GetComponentsInChildren<Collider>(true)) c.enabled = false;    // not shot, bumped or picked up
            foreach (var rb in copy.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
            var looks = copy.GetComponent<WeaponLooks>();
            if (looks == null) looks = copy.gameObject.AddComponent<WeaponLooks>();
            looks.SetLoose(false);
            looks.enabled = false;
            copy.transform.SetParent(transform, false);
            copy.transform.localScale = looks.BaseScale;
            copy.SetHolder(this);
            SetViewModel(copy, false);
            _weapons.Add(copy);
            _current = 0;
            Drawn = true;
        }

        /// <summary>Another player's copy: whether their aim is held, and how many degrees above level it points.</summary>
        public void PuppetAim(bool held, float pitchDegrees) { _puppetAim = held; _puppetPitch = pitchDegrees; }

        /// <summary>Another player's copy: one of their shots just left. The arm comes up for a moment, as their own does
        /// after a shot (in first person too, where their view hides it from them).</summary>
        public void PuppetShot() { if (_puppet && !Reloading) _aimTime = _hold.lowerDelay; }

        /// <summary>
        /// Another player's copy (D-0129): their reload began, <paramref name="seconds"/> long as their PC timed it, or
        /// (0) it stopped early: a swap, a roll, a hit. The same reload as their own, on the copy in the hand: the arm
        /// comes down, the gun tips in front of the chest, the free hand takes the magazine out and back, and its two
        /// sounds play where they stand. Nothing is loaded here.
        /// </summary>
        public void PuppetReload(float seconds)
        {
            if (!_puppet) return;
            EndReload();
            if (seconds <= 0f || !(Current is BlasterWeapon gun) || !_reload.Mirror(gun, seconds)) return;
            StandDown();   // as their own: no arm left up for a shot through a reload
            PlayClip(_ammo.reloadStartClip, 1f);
        }

        /// <summary>Another player's copy (D-0130): they swung the melee weapon in their hand. The copy swings the same
        /// way (the arm turns at the shoulder and the wrist and carries it round, as their own does), with its swing
        /// sound; it hits nothing, their PC does the hitting.</summary>
        public void PuppetSwing()
        {
            if (_puppet && Current is MeleeWeapon melee && melee.gameObject.activeSelf) melee.SwingLook();
        }

        /// <summary>The owner's Update without the keys and the shots: what shows, their reload (timed here from the
        /// moment it was heard of), a melee swing (stepped here: a copy's own Update does not run), how far the arm is up
        /// (their aim held, or a shot just now; down through a reload), both hands on a long gun, the fingers round the
        /// grip, and a melee weapon's arm held out through the Arms layer. Always third person: other players see the
        /// body, not the view.</summary>
        private void PuppetUpdate()
        {
            var w = Current;
            bool visible = w != null && Drawn;
            if (w != null && w.gameObject.activeSelf != visible) w.gameObject.SetActive(visible);
            RunReload(w, visible);
            if (w is MeleeWeapon melee) melee.StepLook(Time.deltaTime);
            bool byArm = visible && ByArm(w);
            if (!byArm || Reloading) StandDown();
            bool aiming = byArm && !Reloading && (_puppetAim || _aimTime > 0f);
            _aimTime = Mathf.Max(0f, _aimTime - Time.deltaTime);
            float seconds = aiming ? _hold.raiseTime : _hold.lowerTime;
            _raise = !byArm ? 0f : seconds > 0f ? Mathf.MoveTowards(_raise, aiming ? 1f : 0f, Time.deltaTime / seconds) : aiming ? 1f : 0f;
            bool both = byArm && InBothHands(w);
            _hands = !both ? 0f : _hold.holdTime > 0f ? Mathf.MoveTowards(_hands, 1f, Time.deltaTime / _hold.holdTime) : 1f;
            _grip = !byArm && !(visible && InFist(w)) ? 0f : _hold.gripTime > 0f ? Mathf.MoveTowards(_grip, 1f, Time.deltaTime / _hold.gripTime) : 1f;
            if (animator != null && _layer >= 0)
            {
                _arm = Mathf.MoveTowards(_arm, visible && !byArm ? 1f : 0f, Time.deltaTime / 0.15f);
                if (_arm > 0f) animator.SetLayerWeight(_layer, Mathf.Max(animator.GetLayerWeight(_layer), _arm));
            }
        }

        /// <summary>Another player's copy: which way their aim points, as far as this PC can tell: the way the body faces
        /// (it turns to the aim while the arm is up), tipped up or down by their aim's pitch.</summary>
        private Vector3 PuppetForward => Quaternion.AngleAxis(-_puppetPitch, transform.right) * transform.forward;

        /// <summary>Another player's copy: a point far along their aim from the chest, for the arm to point the gun at.</summary>
        private Vector3 PuppetTarget()
        {
            float s = Scale;
            return transform.position + Vector3.up * (chestHeight * s) + PuppetForward * (100f * s);
        }
    }
}
