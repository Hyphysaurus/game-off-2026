using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What the player carries, in slots (D-0108, his "when picking up the light, it should become an item in my
    /// inventory that i can hot swap in and out"). One bar for everything held in a hand: the weapons (the
    /// WeaponHolder's) and the hand tools (the Carrier's one-handed carryables: the flashlight).
    /// - Size is the bag: a toy has the first two slots, a kid all four (the kid's backpack). Things in a slot the size
    ///   cannot use are kept but greyed: slots 3 and 4 at toy size, and anything kid-only at toy size. A flashlight is not
    ///   kid-only: it takes the hand's size (D-0138).
    /// - 1 to 4 take that slot's thing out (pressed again: empty hands); the mouse wheel and the pad's D-pad left and
    ///   right step through the usable ones. X still holsters a weapon or sets a tool down in the world (it leaves the
    ///   bar); Z drops a weapon.
    /// - Picking something up puts it in the first free slot and in the hand. A full bar refuses a tool; a weapon
    ///   sends the one in hand into the toy box (D-0576, ToyBox), or swaps for it where there is no box, as before.
    /// - A shift stows a tool in its slot instead of dropping it (it used to fall out of the hand, D-0041).
    /// - Two hands (D-0144, PlayerHands): a left-hand tool (the flashlight) and a right-hand weapon are in hand together,
    ///   both slots lit; what goes with what is PlayerHands' call, not this bar's.
    /// Big things (planks, boxes) are not in the bar: they stay in both hands, as carried. The paper plane is not
    /// either: it is always ready (Jump in the air). Added by the WeaponHolder to a player.
    /// </summary>
    [DefaultExecutionOrder(90)]   // before the WeaponHolder (100), after the Carrier
    public sealed class Inventory : MonoBehaviour
    {
        /// <summary>One slot's thing: a weapon or a hand tool.</summary>
        public sealed class Item
        {
            public Weapon Weapon;
            public Carryable Tool;
            public string Name => Weapon != null ? Weapon.DisplayName : Tool != null ? Tool.DisplayName : "";
            public Texture2D Icon => Weapon != null ? Weapon.Icon : Tool != null ? Tool.Icon : null;
            public bool KidOnly => Tool != null && Tool.KidOnly;
            public bool ToyOnly => Weapon != null && Weapon.ToyOnly;
            public bool Gone => Weapon == null && Tool == null;
        }

        [SerializeField, Min(1), Tooltip("Slots a toy can use.")] private int toySlots = 2;
        [SerializeField, Min(1), Tooltip("Slots a kid can use (a backpack).")] private int kidSlots = 4;
        [SerializeField, Tooltip("Said when a tool is picked up with the usable slots full.")] private string fullText = "Hands full: press a slot's key again to free a hand, or X to set a tool down";
        [SerializeField, Tooltip("Said when a slot the size cannot use is pressed.")] private string tooBigText = "Too big for a toy";

        private readonly List<Item> _items = new List<Item>();
        private PlayerInput _input;
        private Shifter _shifter;
        private WeaponHolder _holder;
        private Carrier _carrier;
        private PlayerHands _hands;
        private ToyBox _box;

        /// <summary>D-0576: all the weapons the player has; the bar is what is at hand.</summary>
        private ToyBox Box => _box != null ? _box : _box = GetComponent<ToyBox>();
        /// <summary>The slot the next weapon goes into instead of the end of the bar (the one another just left). -1: the end.</summary>
        internal int NextSlot { get; set; } = -1;
        /// <summary>The slot this weapon is in, or -1.</summary>
        public int SlotOf(Weapon weapon) => weapon == null ? -1 : _items.FindIndex(i => i.Weapon == weapon);
        /// <summary>Two slots change places.</summary>
        internal void Swap(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a >= _items.Count || b >= _items.Count) return;
            (_items[a], _items[b]) = (_items[b], _items[a]);
            Changed?.Invoke();
        }

        /// <summary>Raised whenever what is in the slots, or which is in hand, may have changed.</summary>
        public event Action Changed;

        public IReadOnlyList<Item> Items => _items;
        public int MostSlots => Mathf.Max(toySlots, kidSlots);
        /// <summary>How many slots the player's size can use now.</summary>
        public int Usable => _shifter != null && _shifter.Size == ShiftSize.Toy ? toySlots : kidSlots;
        /// <summary>No free slot the size can use.</summary>
        public bool Full => _items.Count >= Usable;

        /// <summary>The slot of the main thing in hand (the weapon if one is out, else the tool), or -1 with empty hands.
        /// The wheel steps from it.</summary>
        public int InHand
        {
            get
            {
                if (_holder != null && _holder.Armed && _holder.Current != null) return _items.FindIndex(i => i.Weapon == _holder.Current);
                if (_carrier != null && _carrier.Held != null) return _items.FindIndex(i => i.Tool == _carrier.Held);
                return -1;
            }
        }

        /// <summary>True when the slot's thing is in a hand now (two can be: a weapon and a left-hand tool, D-0144).</summary>
        public bool IsInHand(int slot)
        {
            if (slot < 0 || slot >= _items.Count) return false;
            Item item = _items[slot];
            if (item.Tool != null) return _carrier != null && _carrier.Held == item.Tool;
            return item.Weapon != null && _holder != null && _holder.Armed && _holder.Current == item.Weapon;
        }

        /// <summary>True when this tool is in the bar (in hand or stowed).</summary>
        public bool Holds(Carryable tool) => tool != null && _items.FindIndex(i => i.Tool == tool) >= 0;

        /// <summary>Takes this tool out of its slot, as its key does (PlayerHands brings a waiting left-hand tool back).</summary>
        public void TakeOut(Carryable tool)
        {
            int slot = _items.FindIndex(i => i.Tool == tool);
            if (slot >= 0) TakeOut(slot);
        }

        /// <summary>The first flashlight in a slot the size can use, or null (the light key takes it out, D-0144).</summary>
        public Carryable UsableLight()
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Tool != null && _items[i].Tool.TryGetComponent(out Flashlight _) && CanUse(i)) return _items[i].Tool;
            return null;
        }

        /// <summary>True when the slot's thing can be taken out at the player's size.</summary>
        public bool CanUse(int slot)
        {
            if (slot < 0 || slot >= _items.Count) return false;
            if (slot >= Usable) return false;
            if (_items[slot].ToyOnly && _shifter != null && _shifter.Size != ShiftSize.Toy) return false;
            if (_items[slot].Weapon != null && Box != null && Box.OutOfReach(_items[slot].Weapon)) return false;   // it lies in the life-size half (D-0576)
            return !(_items[slot].KidOnly && _shifter != null && _shifter.Size != ShiftSize.Kid);
        }

        private void Awake()
        {
            _input = GetComponent<PlayerInput>();
            _shifter = GetComponent<Shifter>();
            _holder = GetComponent<WeaponHolder>();
            _carrier = GetComponent<Carrier>();
            _hands = PlayerHands.On(gameObject);
        }

        private void Start() { if (_input != null) HotbarHud.Create(this); }

        private void OnEnable()
        {
            if (_input != null) { _input.Slot += OnSlot; _input.Previous += OnPrevious; _input.Next += OnNext; }
            if (_shifter != null) _shifter.Shifted += OnShifted;
        }

        private void OnDisable()
        {
            if (_input != null) { _input.Slot -= OnSlot; _input.Previous -= OnPrevious; _input.Next -= OnNext; }
            if (_shifter != null) _shifter.Shifted -= OnShifted;
        }

        // ---------- what comes and goes (the WeaponHolder and the Carrier tell us) ----------

        /// <summary>A weapon was taken: into the first free slot (or where the one it swapped for was).</summary>
        public void Added(Weapon w)
        {
            if (w != null && _items.FindIndex(i => i.Weapon == w) < 0) { _items.Insert(NextSlot >= 0 && NextSlot < _items.Count ? NextSlot : _items.Count, new Item { Weapon = w }); Got(w.DisplayName, w.HowTo); }
            NextSlot = -1;
            int slot = _items.FindIndex(i => i.Weapon == w);
            if (slot >= 0 && !CanUse(slot) && _holder != null) _holder.SetDrawn(false);   // taken at a size that cannot use it (a kid and the Dart Line): carried, not in the hand
            Changed?.Invoke();
        }

        /// <summary>A tool was picked up into the hand.</summary>
        public void Added(Carryable t) { if (t != null && _items.FindIndex(i => i.Tool == t) < 0) { _items.Add(new Item { Tool = t }); Got(t.DisplayName, t.HowTo); } if (_hands != null) _hands.MakeRoomFor(t); Changed?.Invoke(); }

        /// <summary>A tool carried in through a door (D-0145): into the bar, not into the hand (the carry puts back what
        /// was in hand afterwards).</summary>
        public void AddedStowed(Carryable t) { if (t != null && _items.FindIndex(i => i.Tool == t) < 0) _items.Add(new Item { Tool = t }); Changed?.Invoke(); }

        /// <summary>A weapon left for good (dropped, or carried off by a door between rooms).</summary>
        public void Removed(Weapon w) { _items.RemoveAll(i => i.Weapon == w || i.Gone); Changed?.Invoke(); }

        /// <summary>A tool left for good (set down in the world).</summary>
        public void Removed(Carryable t) { _items.RemoveAll(i => i.Tool == t || i.Gone); Changed?.Invoke(); }

        /// <summary>True when a tool picked up now has a slot to go in; says why not otherwise.</summary>
        public bool RoomForTool()
        {
            if (!Full) return true;
            Hint(fullText);
            return false;
        }

        // ---------- choosing ----------

        private bool KeysAct() => isActiveAndEnabled && Time.timeScale > 0f && GameMode.Current != GameMode.Mode.Build && !DebugConsole.IsOpen && (_holder == null || !_holder.Locked);

        private void OnSlot(int slot)
        {
            if (!KeysAct() || slot < 0 || slot >= _items.Count) return;
            if (IsInHand(slot)) { PutAway(slot); return; }   // pressed again: that one goes away, the other hand keeps its own
            if (!CanUse(slot)) { Hint(slot >= Usable ? "In the kid's bag: grow to reach it" : Box != null && Box.OutOfReach(_items[slot].Weapon) ? Box.Settings.toyCannot : _items[slot].ToyOnly ? "A toy's tool: shrink to use it" : tooBigText); return; }
            TakeOut(slot);
        }

        private void Update()
        {
            // The mouse wheel steps through the usable slots (not with a prop in first person's hands: the wheel moves it).
            float wheel = _input != null ? _input.Scroll : 0f;
            if (wheel != 0f && KeysAct() && !KeyHelp.IsOpen && !(_holder != null && _holder.HandsBusyInView)) Step(wheel < 0f ? 1 : -1);
            _items.RemoveAll(i => i.Gone);
        }

        private void OnPrevious() { if (KeysAct()) Step(-1); }
        private void OnNext() { if (KeysAct()) Step(1); }

        /// <summary>The next usable slot that way from the one in hand (from the first, with empty hands).</summary>
        private void Step(int way)
        {
            if (_items.Count == 0) return;
            if (_holder != null && _holder.Current != null && _holder.Current.Busy) return;   // mid-swing, mid-reload
            int from = InHand;
            for (int k = 1; k <= _items.Count; k++)
            {
                int slot = ((from < 0 ? (way > 0 ? -1 : 0) : from) + way * k + _items.Count * 4) % _items.Count;
                if (slot == from || !CanUse(slot)) continue;
                TakeOut(slot);
                return;
            }
        }

        /// <summary>Puts away what is in hand and takes out the slot's thing.</summary>
        public void TakeOut(int slot)
        {
            if (!CanUse(slot)) return;
            Item item = _items[slot];
            if (item.Tool != null)
            {
                if (_hands != null) _hands.MakeRoomFor(item.Tool);
                if (_carrier != null && _carrier.Held != item.Tool) { _carrier.Stow(); _carrier.TakeOut(item.Tool); }
            }
            else if (item.Weapon != null && _holder != null)
            {
                if (_hands != null) _hands.MakeRoomFor(item.Weapon);
                _holder.Select(item.Weapon);
                _holder.SetDrawn(true);
            }
            Changed?.Invoke();
        }

        /// <summary>As that slot's key does, but also from the toy box while the game rests (D-0576): out, or away when it is in
        /// the hand. False when the size cannot use it.</summary>
        public bool Toggle(int slot)
        {
            if (slot < 0 || slot >= _items.Count) return false;
            if (IsInHand(slot)) { PutAway(slot); return true; }
            if (!CanUse(slot)) return false;
            TakeOut(slot);
            return true;
        }

        /// <summary>Puts just that slot's thing away (its key pressed again).</summary>
        private void PutAway(int slot)
        {
            Item item = _items[slot];
            if (item.Tool != null && _carrier != null && _carrier.Held == item.Tool) { if (_hands != null) _hands.Forget(item.Tool); _carrier.Stow(true); }
            else if (item.Weapon != null && _holder != null) _holder.SetDrawn(false);
            Changed?.Invoke();
        }

        /// <summary>Nothing in the hands: a tool is stowed in its slot, a weapon holstered.</summary>
        public void EmptyHands()
        {
            if (_carrier != null) _carrier.Stow();
            if (_holder != null) _holder.SetDrawn(false);
            Changed?.Invoke();
        }

        /// <summary>After a shift: what the new size cannot use goes out of the hand.</summary>
        private void OnShifted(ShiftSize _)
        {
            for (int i = 0; i < _items.Count; i++)
                if (IsInHand(i) && !CanUse(i)) PutAway(i);   // each hand on its own: the other keeps what it can still use
            Changed?.Invoke();
        }

        private void Hint(string text)
        {
            var charge = GetComponent<ShiftCharge>();
            if (charge == null) charge = FindFirstObjectByType<ShiftCharge>();
            if (charge != null && !string.IsNullOrEmpty(text)) charge.ShowHint(text, ToastKind.Refused);
        }

        /// <summary>The first time a save takes a thing of this name: a "Got a ..." toast with its keys (D-0162). Later
        /// pickups, and things a door or a loaded save hands back, say nothing.</summary>
        /// <summary>The first-time message's name for a thing called <paramref name="thing"/> (Toasts.Told asks with it).</summary>
        public static string GotId(string thing) => "got:" + thing;

        private void Got(string thing, string howTo)
        {
            if (string.IsNullOrEmpty(thing)) return;
            Toasts.OnceFor(this, GotId(thing), howTo, ToastKind.Got, thing + "!");
        }
    }
}
