using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    // Where the weapon and the arms are each frame, third person and first. The class and its summary are in WeaponHolder.cs.
    public sealed partial class WeaponHolder
    {
        private void LateUpdate()
        {
            Pose();
            if (carrier != null) carrier.PoseHands();   // the tool's arm after the gun's (D-0144)
        }

        private void Pose()
        {
            var w = Current;
            FoldHand(w != null && w.gameObject.activeSelf && w.Worn && _armAim != null && _armAim.Ready);
            if (w == null || !w.gameObject.activeSelf)
            {
                if (_fpView != null && _viewBody.Shown) StandForTool(Scale);   // first person, only a tool in hand
                return;
            }
            if (_takes != null && _takes.Leaves(w)) return;   // on its way into the backpack, in the hand as it was (D-0590)
            float s = Scale;
            float reload = ReloadPose(w);
            if (_fpView != null)
            {
                Quaternion turn = w.ViewRotation; Vector3 at = w.ViewOffset * s;
                float dip = _takes != null ? _takes.Dip : 0f;
                if (dip != 0f) { AnticsSettings out_ = AnticsSettings.Load(); at += Vector3.down * (out_.viewDrop * dip * s); turn = turn * Quaternion.Euler(out_.viewTip * dip, 0f, -0.35f * out_.viewTip * dip); }   // up from under the view
                if (_sight > 0f)
                {
                    // Aim held: the gun's own sight comes to the middle of the view, in front of the eye by the gun's own
                    // Sight Distance (held further out, the hand on the grip comes up into view). A
                    // sight that stands at a slant on the gun (an offset sight) is used with the gun rolled over
                    // (its Sight Roll), so the sight stands upright.
                    w.SightFit(out Vector3 sight, out bool onMount);
                    Vector3 toSight = sight * w.transform.lossyScale.z + (onMount ? Vector3.up * (_hold.sightRise * s) : Vector3.zero);
                    Quaternion atEye = turn * Quaternion.AngleAxis(w.SightRoll, Vector3.forward);
                    at = Vector3.Lerp(at, Vector3.forward * (w.SightDistance(_hold) * s) - atEye * toSight, _sight);
                    turn = Quaternion.Slerp(turn, atEye, _sight);
                }
                if (reload > 0f)
                {
                    // Reloading: the gun comes to the middle of the view, barrel tipped up, magazine rolled round.
                    Quaternion tipped = Quaternion.AngleAxis(-_hold.reloadUpDegrees, Vector3.right) * Quaternion.AngleAxis(-_hold.reloadRollDegrees, Vector3.forward);
                    turn = Quaternion.Slerp(turn, tipped, reload);
                    at = Vector3.Lerp(at, (_hold.reloadViewPosition + tipped * _hold.gripFromHolder) * s, reload);
                }
                Quaternion rot = _fpView.rotation * turn * w.PoseRotation;
                Vector3 pos = _fpView.position + _fpView.rotation * at + rot * (w.PosePosition * s);
                w.transform.SetPositionAndRotation(pos, rot);
                if (_viewBody.Shown && _hands > 0f) HandsInView(w, pos, rot, reload, s);
                return;
            }
            if (ByArm(w))
            {
                // The gun is fixed in the fist the way the test room seats it: the middle of its grip at the fist's
                // centre, the barrel and the top set against the hand's own knuckles, thumb and palm.
                Quaternion fist = FistTurn(w);
                Vector3 inHand = _armAim.InHand(_hold.fistCentre);
                bool both = InBothHands(w);
                if (both ? _hands > 0f : _raise > 0f || reload > 0f)
                {
                    ArmAim.Hold hold = Grasp(w, fist, inHand, reload, both, s);
                    Vector3 target = _raise > 0f ? (_puppet ? PuppetTarget() : w.AimPoint()) : transform.position + transform.forward * (100f * s);
                    if (both) _armAim.Shoulder2(target, Mathf.SmoothStep(0f, 1f, _raise), Mathf.SmoothStep(0f, 1f, _hands), hold, _hold, s);
                    else _armAim.Aim(target, Mathf.Max(Mathf.SmoothStep(0f, 1f, _raise), reload), hold, _hold, s);   // a reload needs the arm even when the gun hung at the side
                }
                Quaternion held = _hand.rotation * fist;
                w.transform.SetPositionAndRotation(_hand.TransformPoint(inHand) + held * (w.HandOffset * s), held);
                CloseFingers(w, both);
                return;
            }
            if (InFist(w))
            {
                // Melee: the Arms layer holds the arm out. A swing turns that arm at the shoulder and the wrist, and the
                // weapon is seated in the fist after it, so the hand carries the weapon round (it no longer spins about
                // the palm with the hand standing still).
                _armAim.Swing(w.PoseRotation, _hold.swingWrist);
                Quaternion held = _hand.rotation * HoldTurn(w);
                Vector3 gripAt = HandPoint(_armAim.InHand(HoldCentre(w)));
                w.transform.SetPositionAndRotation(gripAt + held * (w.HandOffset * s), held);
                CloseFingers(w, false);
                // D-0268: a two-handed melee weapon (the bat) has the left hand on the handle just below the right,
                // unless that hand carries something.
                bool leftBusy = carrier != null && ((carrier.Held != null && carrier.InLeftHand) || carrier.ToolUp);
                if (w is MeleeWeapon twoHands && twoHands.TwoHandGrip && _armAim.FreeArm && !leftBusy)
                {
                    float closed = Mathf.SmoothStep(0f, 1f, _grip);
                    _armAim.SecondHandOn(gripAt - w.transform.forward * (twoHands.SecondHandBelow * s), closed, _hold);
                    Vector3 curl = w.HandleCurl(_hold);
                    _support.Close(closed, curl.x, curl.y, curl.z);
                }
                return;
            }
            // No humanoid arm.
            Quaternion frame;
            if (w.AimsWithView) frame = Quaternion.LookRotation(AimForward, Vector3.up);   // no humanoid arm: the gun points with the view
            else
            {
                // Melee follows the arm (shoulder to hand) on the body's heading, so the blade reads as held out.
                Vector3 reach = _hand != null && _shoulder != null ? _hand.position - _shoulder.position : transform.forward;
                Vector3 flat = Vector3.ProjectOnPlane(reach, Vector3.up);
                if (flat.sqrMagnitude < 1e-6f) flat = transform.forward;
                frame = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }
            Quaternion r = frame * w.PoseRotation * w.HandRotation;
            Vector3 grip = _hand != null ? _hand.TransformPoint(_wears != null ? _wears.Palm(palm) : palm) : transform.position + Vector3.up * (chestHeight * s) + transform.right * (0.3f * s) + transform.forward * (0.3f * s);
            w.transform.SetPositionAndRotation(grip + r * ((w.HandOffset + w.PosePosition) * s), r);
        }

        /// <summary>How a blaster is turned in the fist (gun rotation = right hand rotation x this).</summary>
        private Quaternion FistTurn(Weapon w) => _armAim.Grip(_hold.barrelInHand, _hold.topInHand) * Quaternion.Euler(_hold.gripEuler) * w.HandRotation;

        /// <summary>How any weapon is turned in the hand: a blaster by its grip (FistTurn); a melee weapon with its
        /// handle running through the fist, blade out past the thumb; a worn one along the hand's own fingers.</summary>
        private Quaternion HoldTurn(Weapon w)
        {
            if (w.AimsWithView) return FistTurn(w);
            Quaternion inHand = w.Worn ? _armAim.Grip(_hold.wornAlong, _hold.wornTop) : _armAim.Grip(_hold.handleInHand, _hold.handleTopInHand);
            return inHand * w.HandRotation;
        }

        /// <summary>Where the weapon's root sits from the wrist, in the hand's own directions (rig metres).</summary>
        private Vector3 HoldCentre(Weapon w) => w.AimsWithView ? _hold.fistCentre : w.Worn ? _hold.wornCentre : _hold.handleCentre;

        /// <summary>The right hand's size in the world as it would be unfolded (a worn weapon shrinks the bone itself).</summary>
        private Vector3 HandScale => !_folded ? _hand.lossyScale : (_hand.parent != null ? Vector3.Scale(_hand.parent.lossyScale, _handScale) : _handScale);

        /// <summary>A point in the right hand's own space (rig metres), in the world.</summary>
        private Vector3 HandPoint(Vector3 local) => _hand.position + _hand.rotation * Vector3.Scale(local, HandScale);

        /// <summary>A worn weapon (the foam finger): the right hand bone is shrunk to nothing, so the fist does not show
        /// through the cuff; put back as it was otherwise. The Animator never writes the bone's scale.</summary>
        private void FoldHand(bool fold)
        {
            if (_hand == null || fold == _folded) return;
            _folded = fold;
            _hand.localScale = fold ? _handScale * 0.02f : _handScale;
        }

        /// <summary>What the arms need to know about the gun they hold: how it sits in the fist, its kick this frame,
        /// where the support hand holds a long gun, and during a reload where the magazine is.</summary>
        private ArmAim.Hold Grasp(Weapon w, Quaternion fist, Vector3 inHand, float reload, bool both, float s)
        {
            var hold = new ArmAim.Hold
            {
                grip = fist,
                seat = Quaternion.Inverse(fist) * Vector3.Scale(inHand, HandScale) + w.HandOffset * s,
                muzzle = w.MuzzleOffset,
                kickTurn = w.PoseRotation,
                kickSlide = w.PosePosition * s,
                frame = _hold.gripFromHolder * s,
                reload = reload,
                palmRoll = w.SupportRoll(_hold),
            };
            // Measured in the weapon's own space; its size in the world is the weapon's scale.
            float size = w.transform.lossyScale.z;
            // A reload: where the free hand takes the magazine, as far out of the gun as it is now.
            if (reload > 0f && w is BlasterWeapon gun)
            {
                hold.magazineOut = _ammo.magazineDrop * _reload.MagazineOut(_ammo) * size;
                hold.magazine = gun.MagazinePart.Bottom * size + Vector3.down * hold.magazineOut;
            }
            if (both)
            {
                w.LongGunFit(_hold.longestSupportReach * s / Mathf.Max(1e-5f, size), out float stock, out Vector3 support);
                hold.stock = stock * size;
                hold.support = support * size;
            }
            return hold;
        }

        /// <summary>First person: the gun is where the view has it (<paramref name="root"/>, <paramref name="gun"/>).
        /// The chest turns and leans with the look, the body is stood under the eye, slid towards the gun if either
        /// arm cannot reach it (the gun hand's, then a long gun's support hand's), and the hands are put on the gun.</summary>
        private void HandsInView(Weapon w, Vector3 root, Quaternion gun, float reload, float s)
        {
            float weight = Mathf.SmoothStep(0f, 1f, _hands);
            bool both = w.TwoHanded && _armAim.BothHands;
            Vector3 look = _fpView.forward;
            float lookUp = Mathf.Max(0f, Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg);
            _armAim.TurnChest((both ? _hold.aimChestTurn : 0f) * weight, lookUp * _hold.chestFollowsView * weight);
            _viewBody.Stand(_fpView.position, transform.forward, -look.y, _hold, s);
            ArmAim.Hold hold = Grasp(w, HoldTurn(w), _armAim.InHand(HoldCentre(w)), reload, both, s);
            _viewBody.Slide(_armAim.OutOfReach(root, gun, hold, _hold));
            // The support hand's arm too (D-0165): the body comes on towards the gun until the left arm reaches its
            // hold, so the hold never slides back along the barrel with a step or a look. Looking steeply up it eases
            // off (Support Reach Look Up): there the body would rise into the view, and the hold slides as it used to.
            float support = weight * (1f - Mathf.InverseLerp(_hold.supportReachLookUp.x, _hold.supportReachLookUp.y, lookUp));
            if (both && support > 0f) _viewBody.Slide(_armAim.SupportOutOfReach(root, gun, hold, _hold, s) * support);
            _armAim.OnGun(root, gun, both, weight, hold, _hold, s);
            CloseFingers(w, both);
        }

        /// <summary>First person with only a tool in hand (D-0144): the body is stood under the eye, the chest leaning
        /// with the look, as for a gun; the Carrier then puts the tool's arm on the aim.</summary>
        private void StandForTool(float s)
        {
            Vector3 look = _fpView.forward;
            float lookUp = Mathf.Max(0f, Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg);
            _armAim.TurnChest(0f, lookUp * _hold.chestFollowsView);
            _viewBody.Stand(_fpView.position, transform.forward, -look.y, _hold, s);
        }

        /// <summary>The fingers: the gun hand closes round the grip, the other curls under a long gun. How far is the
        /// gun's own (a thick grip, a fat fore-end), else the shared numbers.</summary>
        private void CloseFingers(Weapon w, bool both)
        {
            if (w.Worn) return;   // the hand is folded away inside it
            Vector3 curl = w.AimsWithView ? w.GripCurl(_hold) : w.HandleCurl(_hold);
            _fist.Close(Mathf.SmoothStep(0f, 1f, _grip), curl.x, curl.y, curl.z);
            float under = w.SupportCurl(_hold);
            if (both) _support.Close(Mathf.SmoothStep(0f, 1f, Mathf.Min(_grip, _hands)), under, under, 0f);
        }

        private static void SetViewModel(Weapon w, bool on)
        {
            if (w == null) return;
            foreach (var r in w.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = on ? ShadowCastingMode.Off : ShadowCastingMode.On;   // a floating gun casts a stray shadow
        }
    }
}
