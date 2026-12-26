using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The one item slot (D-0610, his "hook shot and parachutes must be equipped to use"): the parachute or the grappling hook, never both.
    /// B swaps them, in the air too (on a pad: hold the D-pad down), and so does the toy box's gear wall. Only what is in the slot answers
    /// its key; the other one's key shakes the slot and says which key swaps. Kept in the save slot. The paper plane is not in it: that
    /// one is used up (Glider). Added to every shifting player by the Shifter, before the Glider and the Grapple, which ask it.
    /// Settings and OFF SWITCH: Resources/ItemSlot.
    /// </summary>
    public sealed class ItemSlot : MonoBehaviour
    {
        public enum Item { Parachute, Hook }
        private const string SaveKey = "slot:hook";   // seen = the hook is in it; cleared along with the save slot

        private ItemSlotSettings _s;
        private PlayerInput _input; private Glider _glider; private Grapple _hook;
        private bool _wantsHook;
        private float _nextLine;

        /// <summary>It changed (true), or a key did nothing (false).</summary>
        public event Action<bool> Happened;

        public ItemSlotSettings Settings => _s;
        /// <summary>What is in it. A hook that is not owned (any more) is never in it.</summary>
        public Item Worn => _wantsHook && _hook != null && _hook.Owned ? Item.Hook : Item.Parachute;
        /// <summary>There is something to swap with.</summary>
        public bool CanSwap => _hook != null && _hook.Owned && _glider != null && _glider.HasParachute;
        public static string KeyName => DrivingHud.UsingPad() ? "D-pad down" : "B";

        /// <summary><paramref name="item"/> answers its key now.</summary>
        public bool Wears(Item item) => _s == null || !_s.mustEquip || Worn == item;

        private bool Saves => _glider != null && _glider.UsesSaveSlot;

        private void Awake() => _s = ItemSlotSettings.Load();

        private void OnEnable() { SaveGame.Changed += Read; Find(); if (_input != null) _input.SwapItem += OnSwap; Read(); }
        private void OnDisable() { SaveGame.Changed -= Read; if (_input != null) _input.SwapItem -= OnSwap; }

        private void Start()
        {
            bool had = _input != null;
            Find();   // the Glider and the Grapple are added after it
            if (!had && _input != null) _input.SwapItem += OnSwap;
            Read();
            if (_input != null && !TryGetComponent(out ItemSlotHud _)) gameObject.AddComponent<ItemSlotHud>();
        }

        private void Find()
        {
            TryGetComponent(out _glider); TryGetComponent(out _hook);
            if (_input == null) _input = TryGetComponent(out PlayerMotor motor) && motor.Controls != null ? motor.Controls : GetComponent<PlayerInput>();
        }

        private void Read() { if (Saves) _wantsHook = SaveGame.Seen(SaveGame.Slot, SaveKey); }

        /// <summary>Puts it in the slot. False when it cannot be now: not owned, or the other one is in use.</summary>
        public bool Wear(Item item)
        {
            if (item == Item.Hook ? _hook == null || !_hook.Owned : _glider == null || !_glider.HasParachute) return false;
            if (item == Worn) return true;
            if (_glider != null && _glider.Chuting || _hook != null && _hook.Out) return false;   // not out of the hands that hang on it
            _wantsHook = item == Item.Hook;
            if (Saves) { if (_wantsHook) SaveGame.MarkSeen(SaveGame.Slot, SaveKey); else SaveGame.Forget(SaveGame.Slot, SaveKey); }
            Happened?.Invoke(true);
            return true;
        }

        private void OnSwap()
        {
            if (!_s.mustEquip || Time.timeScale <= 0f || !GameMode.OnFoot || PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen || MiniGameSession.Sitting != null) return;
            if (CanSwap && Wear(Worn == Item.Hook ? Item.Parachute : Item.Hook)) { UiAudio.Play(UiAudio.Kind.Select); return; }
            Refuse();
        }

        /// <summary>The key of a thing that is not in the slot was pressed in the air: it says so.</summary>
        public void Missed(Item item)
        {
            Refuse();
            if (Time.unscaledTime < _nextLine) return;
            _nextLine = Time.unscaledTime + _s.notWornEvery;
            Toasts.ShowFor(this, string.Format(_s.notWorn, KeyName, item == Item.Hook ? _s.hookName : _s.parachuteName));
        }

        private void Refuse() { UiAudio.Play(UiAudio.Kind.Denied); Happened?.Invoke(false); }
    }
}
