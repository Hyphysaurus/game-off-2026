using UnityEngine;

namespace ShiftJam
{
    // Ammo and the reload. The class and its summary are in WeaponHolder.cs.
    public sealed partial class WeaponHolder
    {
        // ---------- ammo and the reload ----------

        /// <summary>R (pad: Y). The pad's button is also Use: with something to use in reach, or the hands busy with a
        /// prop, that press was a use and nothing is reloaded.</summary>
        private void OnReload(bool sharedWithUse)
        {
            if (!KeysAct()) return;
            if (sharedWithUse && ((_interactor != null && _interactor.Target != null) || (_grab != null && (_grab.BusyThisFrame || !string.IsNullOrEmpty(_grab.Hint))) || (_fpHands != null && _fpHands.BusyThisFrame))) return;
            StartReload();
        }

        /// <summary>Starts reloading the gun in hand, as R does. False when it cannot: no blaster out, its magazine is
        /// full, nothing in reserve, a move is under way, or a reload is running already.</summary>
        public bool StartReload()
        {
            if (!Armed || Locked || Reloading || !(Current is BlasterWeapon gun) || !gun.gameObject.activeSelf) return false;
            if (_fpHands != null && _fpHands.Held != null) return false;   // first person with a prop in the hands: R turns the prop
            if (!_reload.Begin(gun, _ammo)) return false;
            StandDown();   // no shot waits through a reload, and the arm does not stay up for one
            PlayClip(_ammo.reloadStartClip, 1f);
            GameEvents.RaiseReloadStarted(this, gun);
            GameEvents.RaiseAmmoChanged(this);
            return true;
        }

        /// <summary>Stops the reload under way (of <paramref name="gun"/>, or whichever when null). The magazine goes
        /// back in the gun; rounds count only if the new one had already seated.</summary>
        public void CancelReload(Weapon gun = null)
        {
            if (_reload.Active && (gun == null || _reload.Weapon == gun)) EndReload();
        }

        private void EndReload()
        {
            if (!_reload.Active) return;
            BlasterWeapon gun = _reload.Weapon;
            bool loaded = _reload.Seated;
            _reload.Stop();
            _reloadPose = 0f;
            if (gun != null) gun.MagazinePart.Seat();
            if (_puppet) return;   // another player's copy: only the moves were shown here, nothing else follows them
            GameEvents.RaiseReloadEnded(this, gun, loaded);
            GameEvents.RaiseAmmoChanged(this);
        }

        /// <summary>One frame of the reload: stopped when the gun is no longer out or a move takes the hands (a roll, a
        /// block, a hit); otherwise the magazine drops out and comes back, and the rounds count in when it seats.</summary>
        private void RunReload(Weapon inHand, bool visible)
        {
            if (!_reload.Active) return;
            if (!visible || Locked || _reload.Weapon != inHand) { EndReload(); return; }
            bool over = _reload.Tick(Time.deltaTime, _ammo, out bool seated);
            if (seated)
            {
                PlayClip(_ammo.reloadSeatClip, 1f);
                if (!_puppet)   // another player's copy: their PC counts their rounds in
                {
                    _reload.Weapon.Magazine.Load();
                    GameEvents.RaiseAmmoChanged(this);
                }
            }
            if (over) { EndReload(); return; }
            _reloadPose = _reload.Pose(_ammo);
            _reload.Weapon.MagazinePart.Set(_ammo.magazineDrop * _reload.MagazineOut(_ammo), _reload.MagazineHidden(_ammo));
        }

        /// <summary>How far <paramref name="w"/> is in its reload position: 0 unless it is the gun being reloaded.</summary>
        private float ReloadPose(Weapon w) => _reload.Active && _reload.Weapon == w ? _reloadPose : 0f;

        /// <summary>A blaster's trigger was pulled with nothing in the gun. A fresh pull clicks; then the reload starts
        /// by itself if there is anything to load (the test room's rule). Returns the seconds before the trigger
        /// answers again.</summary>
        public float Empty(BlasterWeapon gun, bool pressed)
        {
            if (pressed) { PlayClip(_ammo.dryClip, 1f); GameEvents.RaiseDryFired(this, gun); }
            if (_ammo.reloadWhenEmpty) StartReload();
            return _ammo.dryWait;
        }

        /// <summary>A gun we carry spent or gained rounds: whoever shows them is told.</summary>
        public void AmmoChanged() => GameEvents.RaiseAmmoChanged(this);

        /// <summary>An ammo box: every blaster carried gets this many magazines' worth of rounds into its reserve, up to
        /// the most it holds (0 = each reserve filled to the top). Returns the rounds gained in all: 0 means nothing
        /// was needed, and the box stays.</summary>
        public int AddAmmo(int magazines)
        {
            if (_puppet) return 0;   // another player's copy: their own PC takes the ammo (its guns are look-only copies)
            int gained = 0;
            foreach (Weapon w in _weapons) if (w is BlasterWeapon gun) gained += gun.Magazine.Add(magazines);
            if (gained > 0) { GameEvents.RaiseAmmoTaken(this, gained); GameEvents.RaiseAmmoChanged(this); }
            return gained;
        }

        /// <summary>True when an ammo box would give something: a blaster carried whose reserve is not full. Online the
        /// host is asked for a box only then (D-0131).</summary>
        public bool WantsAmmo()
        {
            if (_puppet) return false;
            foreach (Weapon w in _weapons)
                if (w is BlasterWeapon gun && !gun.Magazine.Endless && gun.Magazine.Reserve < gun.Magazine.reserveMax) return true;
            return false;
        }
    }
}
