using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0576, the toy box: every weapon the player has taken lies in it, on a board of 10 by 5 squares ("Ocarina of Time or
    /// maybe Resident Evil style ... or something in between"; drawing approved 24 Dec). The inventory's bar (1 to 4) is what
    /// is at hand; the box is all there is. So taking a weapon with full hands no longer drops one: the one in hand goes
    /// into the box, as long as there is room.
    /// - The left half (5 columns) is the toy's. What lies in the right half, or reaches into it, only a kid can get at.
    /// - One of each kind: a second gun of a kind only brings its darts.
    /// - A new thing lies down in the first gap; when there is none the box is laid out again, big things first. The
    ///   player can move things on the box's screen (a toy only in its own half).
    /// - The box is kept in the save slot, in the house (Greybox). Doors to the other rooms carry it (HouseCarry).
    /// Only offline and alone, on a player with keys. Added by the WeaponHolder. No settings asset: no box, all as before.
    /// </summary>
    public sealed class ToyBox : MonoBehaviour
    {
        /// <summary>One weapon and the square its top left corner lies on.</summary>
        public sealed class Thing
        {
            public Weapon Weapon; public ToyBoxSettings.Arm Arm; public int X, Y;
            public int Wide => Arm.wide;
            public int High => Arm.high;
            /// <summary>In the life-size half, or reaching into it.</summary>
            public bool Big => X + Wide > ToyBoxSettings.ToyWide;
        }

        private struct Packed { public Weapon Weapon; public int X, Y; }

        private const string House = "Greybox";
        private static readonly List<Packed> OnTheWay = new List<Packed>();   // through a door between two scenes

        private readonly List<Thing> _things = new List<Thing>();
        private ToyBoxSettings _s;
        private WeaponHolder _holder;
        private Inventory _bar;
        private Shifter _shifter;
        private Transform _inside;      // what is not on the bar hangs here, switched off
        private bool _filling;          // being filled from the save or from a door: nothing is written, nothing is said
        private readonly Dictionary<string, ToyBoxSettings.Arm> _plain = new Dictionary<string, ToyBoxSettings.Arm>();

        /// <summary>Raised when what lies in the box, or where, has changed.</summary>
        public event Action Changed;

        public IReadOnlyList<Thing> Things { get { _things.RemoveAll(t => t.Weapon == null); return _things; } }
        public ToyBoxSettings Settings => _s;
        /// <summary>The box is in play: there is one, it is on, and the player is alone.</summary>
        public bool Live => _s != null && _s.on && isActiveAndEnabled && !NetSession.InParty && PartyJoin.Current == null;
        public bool IsToy => _shifter == null || _shifter.Size == ShiftSize.Toy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => OnTheWay.Clear();

        private void Awake()
        {
            _s = ToyBoxSettings.Get();
            _holder = GetComponent<WeaponHolder>();
            _shifter = GetComponent<Shifter>();
        }

        private Inventory Bar => _bar != null ? _bar : _bar = GetComponent<Inventory>();

        /// <summary>The entry of <paramref name="weapon"/>, or null.</summary>
        public Thing Of(Weapon weapon) => weapon == null ? null : _things.Find(t => t.Weapon == weapon);

        /// <summary>The one of the same kind that is in the box already, or null.</summary>
        public Thing Same(Weapon weapon)
        {
            if (weapon == null) return null;
            foreach (Thing t in Things) if (t.Weapon != weapon && t.Weapon.DisplayName == weapon.DisplayName) return t;
            return null;
        }

        /// <summary>A toy cannot get at it: it lies in the life-size half.</summary>
        public bool OutOfReach(Weapon weapon) { if (!Live || !IsToy) return false; Thing t = Of(weapon); return t != null && t.Big; }

        private ToyBoxSettings.Arm ArmOf(Weapon weapon)
        {
            ToyBoxSettings.Arm arm = _s.For(weapon);
            if (arm != null) return arm;
            if (!_plain.TryGetValue(weapon.DisplayName, out arm)) _plain[weapon.DisplayName] = arm = new ToyBoxSettings.Arm { id = "", prefab = null, wide = 3, high = 1 };   // a weapon the asset does not know
            return arm;
        }

        // ------------------------------------------------------------------ where things lie

        private bool Free(int x, int y, int wide, int high, Thing but, List<Thing> among)
        {
            if (x < 0 || y < 0 || x + wide > ToyBoxSettings.Wide || y + high > ToyBoxSettings.High) return false;
            foreach (Thing t in among)
                if (t != but && x < t.X + t.Wide && t.X < x + wide && y < t.Y + t.High && t.Y < y + high) return false;
            return true;
        }

        private bool Gap(Thing thing, int from, int to, List<Thing> among, out int x, out int y)
        {
            for (y = 0; y + thing.High <= ToyBoxSettings.High; y++)
                for (x = from; x + thing.Wide <= to; x++)
                    if (Free(x, y, thing.Wide, thing.High, thing, among)) return true;
            x = y = 0;
            return false;
        }

        /// <summary>A place for <paramref name="thing"/> among <paramref name="among"/>. A toy's things go in the toy's half
        /// first; a kid's big ones (they would fill it) in the other.</summary>
        private bool Lay(Thing thing, List<Thing> among, bool toyFirst)
        {
            const int half = ToyBoxSettings.ToyWide, all = ToyBoxSettings.Wide;
            if (toyFirst ? Gap(thing, 0, half, among, out int x, out int y) || Gap(thing, half, all, among, out x, out y)
                         : Gap(thing, half, all, among, out x, out y) || Gap(thing, 0, half, among, out x, out y)) { thing.X = x; thing.Y = y; return true; }
            if (!Gap(thing, 0, all, among, out x, out y)) return false;
            thing.X = x; thing.Y = y;
            return true;
        }

        /// <summary>Room in the box for <paramref name="weapon"/> (not in it yet), after laying it out again if it must be.
        /// <paramref name="without"/> would be left behind for it.</summary>
        private bool MakeRoom(Weapon weapon, Weapon without = null)
        {
            var arm = ArmOf(weapon);
            var next = new Thing { Weapon = weapon, Arm = arm };
            var among = new List<Thing>(Things);
            if (without != null) among.RemoveAll(t => t.Weapon == without);
            bool toy = IsToy, wide = arm.wide * arm.high >= 8; int x = 0, y = 0;
            if (toy ? Gap(next, 0, ToyBoxSettings.ToyWide, among, out x, out y) : Lay(next, among, !wide))
            {
                if (toy) { next.X = x; next.Y = y; }
                _things.Clear(); _things.AddRange(among); _things.Add(next);
                return true;
            }
            // Laid out again: the new one and what is on the bar first (they are wanted), then the big ones.
            var order = new List<Thing>(among) { next };
            order.Sort((a, b) => Wanted(b).CompareTo(Wanted(a)));
            int Wanted(Thing t) => (t == next ? 1000 : Bar != null && Bar.SlotOf(t.Weapon) >= 0 ? 500 : 0) + t.Wide * t.High;
            var laid = new List<Thing>();
            foreach (Thing t in order)
            {
                var copy = new Thing { Weapon = t.Weapon, Arm = t.Arm };
                bool near = toy || t.Wide * t.High < 8;
                if (!Lay(copy, laid, near)) return toy && Lay(next, among, true) && Take(among, next);
                laid.Add(copy);
            }
            _things.Clear(); _things.AddRange(laid);
            return true;
        }

        private bool Take(List<Thing> among, Thing next) { _things.Clear(); _things.AddRange(among); _things.Add(next); return true; }

        /// <summary><paramref name="thing"/> could lie with its corner on this square. A toy moves things in its half only.</summary>
        public bool Fits(Thing thing, int x, int y) => thing != null && Free(x, y, thing.Wide, thing.High, thing, _things) && (!IsToy || (!thing.Big && x + thing.Wide <= ToyBoxSettings.ToyWide));

        public bool Move(Thing thing, int x, int y)
        {
            if (!Fits(thing, x, y)) return false;
            thing.X = x; thing.Y = y;
            Tell();
            return true;
        }

        // ------------------------------------------------------------------ what comes and goes

        /// <summary>The slot on the part of the bar in use whose weapon gives way to another: the one in hand, else the last; -1
        /// when there are only tools.</summary>
        private int GivesWay()
        {
            int slot = Bar.SlotOf(_holder.Current);
            if (slot >= 0 && slot < Bar.Usable) return slot;
            for (slot = Mathf.Min(Bar.Usable, Bar.Items.Count) - 1; slot >= 0; slot--) if (Bar.Items[slot].Weapon != null) return slot;
            return -1;
        }

        internal enum Place { Refused, OnTheBar, InTheBox }

        /// <summary>Before the holder takes <paramref name="weapon"/>: finds it a place in the box and, with a full bar, puts the
        /// weapon that gives way into the box. InTheBox: only tools at hand, so it goes in there itself.</summary>
        internal Place Welcome(Weapon weapon)
        {
            Bar.NextSlot = -1;
            int slot = Bar.Full ? GivesWay() : -1;
            Weapon there = slot >= 0 ? Bar.Items[slot].Weapon : null;
            if (Of(weapon) == null && !MakeRoom(weapon))
            {
                if (there == null || !MakeRoom(weapon, there)) { Say(_s.full, ToastKind.Refused); return Place.Refused; }
                _holder.Drop(there);   // no room for both: that one is left behind, as it always was
                Say(string.Format(CultureInfo.InvariantCulture, _s.leftBehind, there.DisplayName), ToastKind.Tip);
                Bar.NextSlot = slot;
                return Place.OnTheBar;
            }
            if (!Bar.Full) return Place.OnTheBar;
            if (there == null) { Shut(weapon); Say(string.Format(CultureInfo.InvariantCulture, _s.wentInBox, weapon.DisplayName), ToastKind.Got); return Place.InTheBox; }
            Shut(there);
            Bar.NextSlot = slot;
            return Place.OnTheBar;
        }

        /// <summary>Off the bar and out of the hand, into the box.</summary>
        internal void Shut(Weapon weapon)
        {
            if (weapon == null) return;
            _holder.PutInBox(weapon, Inside);
            Tell();
        }

        private Transform Inside
        {
            get
            {
                if (_inside == null) { _inside = new GameObject("Toy Box").transform; _inside.SetParent(transform, false); _inside.gameObject.SetActive(false); }
                return _inside;
            }
        }

        /// <summary>Dropped, or gone for good.</summary>
        internal void Lost(Weapon weapon) { if (_things.RemoveAll(t => t.Weapon == weapon || t.Weapon == null) > 0) Tell(); }

        /// <summary>The holder has it: written down; the first time in a slot the player is told how the box opens.</summary>
        internal void Taken()
        {
            Tell();
            if (!_filling) HowTo();
        }

        private bool _told;
        private void HowTo()
        {
            if (_told || string.IsNullOrEmpty(_s.howToOpen) || !Live) return;
            _told = true;
            Toasts.OnceFor(this, "howto:toybox", string.Format(CultureInfo.InvariantCulture, _s.howToOpen, DrivingHud.UsingPad() ? "View" : "I"), ToastKind.Tip);
        }

        // Gear counts too: a hook, a plane or the map found (each is marked in the slot).
        private void OnEnable() => SaveGame.Changed += OnFound;
        private void OnDisable() => SaveGame.Changed -= OnFound;
        private void OnFound()
        {
            if (_told || _filling || _s == null || !HouseMapState.ActiveGameplay) return;
            if (HouseMapState.Owned || (TryGetComponent(out Grapple hook) && hook.Owned) || (TryGetComponent(out Glider plane) && plane.Owned)) HowTo();
        }

        /// <summary><paramref name="weapon"/> comes out of the box into the hand, on the bar's slot <paramref name="slot"/> (-1: a free
        /// one, or the one in hand, which goes into the box). False when the size cannot get at it.</summary>
        public bool PutInHand(Weapon weapon, int slot = -1)
        {
            if (!Live || Bar == null || Of(weapon) == null || OutOfReach(weapon) || slot >= Bar.Usable) return false;
            int has = Bar.SlotOf(weapon);
            if (has < 0 && !Bar.Full && (slot < 0 || slot >= Bar.Items.Count)) { _holder.TakeBack(weapon); Tell(); return true; }
            if (slot < 0 || slot >= Bar.Items.Count) slot = has >= 0 && has < Bar.Usable ? has : GivesWay();
            if (slot < 0) return false;                                        // only tools at hand
            if (has < 0)
            {
                Weapon there = Bar.Items[slot].Weapon;
                if (there == null) return false;                              // a tool's slot: X sets a tool down, not this
                Shut(there);
                Bar.NextSlot = slot;
                _holder.TakeBack(weapon);
            }
            else if (has != slot) Bar.Swap(has, slot);
            if (!Bar.CanUse(slot)) return false;
            Bar.TakeOut(slot);
            Tell();
            return true;
        }

        /// <summary>A second one of a kind: only its darts. A stand is asked for the weapon itself, so there the player's own one
        /// comes to hand as well. Null when it has nothing to give (melee): it is left lying.</summary>
        internal Weapon OnlyDarts(Weapon source, Thing same)
        {
            bool fetched = OnAStand(source) && !InHand(same.Weapon) && Fetch(same);
            if (!(same.Weapon is BlasterWeapon gun) || gun.Magazine.Endless)
            {
                if (fetched) return same.Weapon;
                Say(string.Format(CultureInfo.InvariantCulture, _s.wentInBox, same.Weapon.DisplayName), ToastKind.Refused); return null;
            }
            gun.Magazine.Add(_s.spareMagazines);
            _holder.AmmoChanged();
            Say(string.Format(CultureInfo.InvariantCulture, _s.gotDarts, gun.DisplayName), ToastKind.Got);
            if (source.gameObject.scene.IsValid()) Destroy(source.gameObject);   // one that lay about; a stand hands out its prefab
            return same.Weapon;
        }

        private static bool OnAStand(Weapon source) => !source.gameObject.scene.IsValid();   // it hands out copies of its prefab
        private bool InHand(Weapon weapon) => Bar != null && Bar.IsInHand(Bar.SlotOf(weapon));

        // Out of the box into the hand; for a toy out of the life-size half first, if its own has room.
        private bool Fetch(Thing thing)
        {
            if (IsToy && thing.Big && Gap(thing, 0, ToyBoxSettings.ToyWide, _things, out int x, out int y)) { thing.X = x; thing.Y = y; }
            return PutInHand(thing.Weapon);
        }

        /// <summary>The words over a weapon to be taken; null = nothing to take.</summary>
        internal string TakeWords(Weapon weapon)
        {
            Thing same = Same(weapon);
            if (same == null || (OnAStand(weapon) && !InHand(same.Weapon))) return "Take " + weapon.DisplayName;
            return same.Weapon is BlasterWeapon gun && !gun.Magazine.Endless ? string.Format(CultureInfo.InvariantCulture, _s.takeDarts, weapon.DisplayName) : null;
        }

        /// <summary>Back from a knock-out: the guns in the box are loaded too.</summary>
        internal void Restock() { foreach (Thing t in Things) if (t.Weapon is BlasterWeapon gun) gun.Magazine.Restock(); Tell(); }

        private void Say(string words, ToastKind kind) { if (!_filling && !string.IsNullOrEmpty(words)) Toasts.ShowFor(this, words, kind); }

        private void OnApplicationQuit() => Write();   // the darts as they are now

        private void Tell()
        {
            if (_filling) return;
            Write();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ doors

        /// <summary>A door to another scene: where everything lies, and what is not on the bar, goes along.</summary>
        internal void PackUp()
        {
            OnTheWay.Clear();
            if (!Live) return;
            foreach (Thing t in Things)
            {
                OnTheWay.Add(new Packed { Weapon = t.Weapon, X = t.X, Y = t.Y });
                if (Bar == null || Bar.SlotOf(t.Weapon) < 0) { t.Weapon.transform.SetParent(null, false); DontDestroyOnLoad(t.Weapon.gameObject); }
            }
        }

        /// <summary>At the other end, after the bar has its things back.</summary>
        internal void Unpack()
        {
            if (_s == null) { OnTheWay.Clear(); return; }
            _filling = true;
            var laid = new List<Thing>();
            foreach (Packed p in OnTheWay)
            {
                if (p.Weapon == null) continue;
                if (Bar == null || Bar.SlotOf(p.Weapon) < 0) { SceneManager.MoveGameObjectToScene(p.Weapon.gameObject, SceneManager.GetActiveScene()); p.Weapon.transform.SetParent(Inside, false); p.Weapon.gameObject.SetActive(false); }
                laid.Add(new Thing { Weapon = p.Weapon, Arm = ArmOf(p.Weapon), X = p.X, Y = p.Y });
            }
            OnTheWay.Clear();
            _things.Clear(); _things.AddRange(laid);
            _filling = false;
            Tell();
        }

        // ------------------------------------------------------------------ the save slot

        private bool Keeps => Live && _s.keepInSave && Application.isPlaying && SceneManager.GetActiveScene().name == House && !HouseCarry.Arriving && !TitleMenu.IsOpen;

        /// <summary>id,x,y,place on the bar (-1 none),rounds,spare rounds;...</summary>
        private void Write()
        {
            if (!Keeps) return;
            var b = new StringBuilder();
            foreach (Thing t in Things)
            {
                if (string.IsNullOrEmpty(t.Arm.id)) continue;
                if (b.Length > 0) b.Append(';');
                Magazine m = (t.Weapon as BlasterWeapon)?.Magazine;
                b.Append(t.Arm.id).Append(',').Append(t.X).Append(',').Append(t.Y).Append(',').Append(Bar != null ? Bar.SlotOf(t.Weapon) : -1).Append(',').Append(m != null ? m.Rounds : 0).Append(',').Append(m != null ? m.Reserve : 0);
            }
            SaveGame.SetBox(SaveGame.Slot, b.ToString());
        }

        /// <summary>The box as slot <paramref name="slot"/> left it (Continue).</summary>
        internal void ReadSlot(int slot)
        {
            Empty();
            if (_s == null || !_s.on || !_s.keepInSave || SceneManager.GetActiveScene().name != House) return;
            string kept = SaveGame.Box(slot);
            if (string.IsNullOrEmpty(kept)) return;
            _filling = true;
            var onBar = new List<(int slot, Weapon weapon)>();
            foreach (string entry in kept.Split(';'))
            {
                string[] p = entry.Split(',');
                ToyBoxSettings.Arm arm = p.Length >= 4 ? _s.ById(p[0]) : null;
                if (arm == null || arm.prefab == null || !arm.prefab.AvailableInGame) continue;
                int Number(int i) => i < p.Length && int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;
                Weapon weapon = Instantiate(arm.prefab, Inside);
                weapon.name = arm.prefab.name;
                weapon.gameObject.SetActive(false);
                if (weapon is BlasterWeapon gun && p.Length >= 6) gun.Magazine.Set(Number(4), Number(5));
                var thing = new Thing { Weapon = weapon, Arm = arm, X = Number(1), Y = Number(2) };
                if (!Free(thing.X, thing.Y, thing.Wide, thing.High, null, _things) && !Lay(thing, _things, true)) { Destroy(weapon.gameObject); continue; }
                _things.Add(thing);
                if (Number(3) >= 0) onBar.Add((Number(3), weapon));
            }
            onBar.Sort((a, b) => a.slot.CompareTo(b.slot));
            foreach ((int _, Weapon weapon) in onBar) if (Bar != null && Bar.Items.Count < Bar.MostSlots) _holder.TakeBack(weapon);
            _holder.SetDrawn(false);
            _filling = false;
            Changed?.Invoke();
        }

        /// <summary>New Game: nothing in it, nothing in the hands.</summary>
        internal void Empty()
        {
            _filling = true; _told = false;
            foreach (Weapon weapon in _holder.Stow(out _)) if (weapon != null) Destroy(weapon.gameObject);
            foreach (Thing t in _things) if (t.Weapon != null) Destroy(t.Weapon.gameObject);
            _things.Clear();
            _filling = false;
            Changed?.Invoke();
        }
    }
}
