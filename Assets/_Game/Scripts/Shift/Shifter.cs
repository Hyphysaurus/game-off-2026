using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    public enum ShiftSize { Toy, Kid }

    /// <summary>
    /// Owns the player's size. One number, Scale, that the motor, the camera and the interactor all read,
    /// so a shift is a single change in one place. The change is eased over time and moves through
    /// the sizes geometrically (each step the same proportion), which reads right to the eye.
    /// </summary>
    public sealed class Shifter : MonoBehaviour
    {
        [SerializeField] private ShiftSettings settings;
        [SerializeField] private ShiftSize startSize = ShiftSize.Toy;
        [SerializeField, Tooltip("Editor convenience while the room has no shift source yet: this key toggles the size. None to disable.")]
        private Key devToggleKey = Key.T;

        private float _from, _to;
        private float _progress = 1f;
        private Vector3 _slide;   // D-0570: how far the feet move while the size changes, and the share of it done
        private float _slid;

        public ShiftSize Size { get; private set; }
        /// <summary>The shift settings this player uses (the core rules read them, D-0261).</summary>
        public ShiftSettings Settings => settings;
        /// <summary>The player's scale right now: 1 at kid size, settings.toyScale at toy size, in between while shifting.</summary>
        public float Scale { get; private set; } = 1f;
        public bool Shifting => _progress < 1f;
        /// <summary>How far the current shift has run, 0 to 1 (1 when not shifting). ShiftWarp follows this, not the clock.</summary>
        public float Progress => _progress;
        /// <summary>The last shift keeps the body's middle where it was, not the feet (a shift in the air, D-0094): the motor
        /// moves the feet as the size changes. Stays set until the next shift or SetSizeNow, so the motor sees the last step.</summary>
        public bool AroundMiddle { get; private set; }
        /// <summary>Raised on this player when a shift begins.</summary>
        public event Action<ShiftSize> ShiftStarted;
        /// <summary>Raised on this player when a shift ends.</summary>
        public event Action<ShiftSize> Shifted;

        public float ScaleOf(ShiftSize size) => size == ShiftSize.Kid ? settings.kidScale : settings.toyScale;

        /// <summary>The toy's size as a share of the kid's, from the shift settings (D-0146): a tool made at toy size
        /// (Carryable Made At) reads it. Set when a Shifter wakes; 1 until then.</summary>
        public static float ToyShareOfKid { get; private set; } = 1f;

        private void Awake()
        {
            if (settings != null && settings.kidScale > 0f) ToyShareOfKid = settings.toyScale / settings.kidScale;
            // The carried shift (D-0045) rides on every shifting player; TryGetComponent, since ?? cannot see Unity's fake null.
            if (!TryGetComponent(out ShiftCharge charge)) charge = gameObject.AddComponent<ShiftCharge>();
            charge.Init(settings);
            // His yellow bolts mark the end of a shift that no core started (D-0062): they ride along the same way.
            if (!TryGetComponent(out ShiftEndBolts _)) gameObject.AddComponent<ShiftEndBolts>();
            // The item slot (D-0610): before the parachute and the hook, which ask it.
            if (GetComponent<PlayerMotor>() != null && GetComponent<ItemSlot>() == null) gameObject.AddComponent<ItemSlot>();
            // So does the paper-plane glider (D-0095), on a player that has a motor to fly.
            if (GetComponent<PlayerMotor>() != null && GetComponent<Glider>() == null) gameObject.AddComponent<Glider>();   // plain form for Fast Script Reload
            // And the toy's moments round shifting (D-0251): the first shift's line, the shrink-in-the-air warning.
            if (GetComponent<PlayerMotor>() != null && GetComponent<ShiftMoments>() == null) gameObject.AddComponent<ShiftMoments>();
            // And stamina for sprinting and gliding (D-0257): its wheel shows beside the player played on this PC.
            if (GetComponent<PlayerMotor>() != null && GetComponent<PlayerStamina>() == null) gameObject.AddComponent<PlayerStamina>();
            // And a way out of a gap it no longer fits through (D-0570).
            if (GetComponent<PlayerMotor>() != null && GetComponent<WiggleFree>() == null) gameObject.AddComponent<WiggleFree>();
            // The grappling hook (D-0572): does nothing until it is found.
            if (GetComponent<PlayerMotor>() != null && GetComponent<Grapple>() == null) gameObject.AddComponent<Grapple>();
            // The spring shoes (D-0582): nothing until they are found.
            if (GetComponent<PlayerMotor>() != null && GetComponent<SpringShoes>() == null) gameObject.AddComponent<SpringShoes>();
            // The skates (D-0657): found once, on the feet when a rail is under them.
            if (GetComponent<PlayerMotor>() != null && GetComponent<Skates>() == null) gameObject.AddComponent<Skates>();
            // The jetpack (D-0628): nothing until its chest is opened.
            if (GetComponent<PlayerMotor>() != null && GetComponent<PlayerInput>() != null && GetComponent<Jetpack>() == null) gameObject.AddComponent<Jetpack>();
            // The air rushing by, on the plane, the parachute, the hook and a rope (D-0573).
            if (GetComponent<PlayerMotor>() != null && GetComponent<AirFx>() == null) gameObject.AddComponent<AirFx>();
            // What the body does by itself, flips, swaying at an edge, sleep, and its voice (D-0590).
            if (GetComponent<PlayerMotor>() != null && GetComponent<PlayerAntics>() == null) gameObject.AddComponent<PlayerAntics>();
            if (GetComponent<PlayerMotor>() != null && GetComponent<PlayerVoice>() == null) gameObject.AddComponent<PlayerVoice>();
            // Its feet on wood, carpet, tiles, grass (D-0596).
            if (GetComponent<PlayerMotor>() != null && GetComponent<PlayerSteps>() == null) gameObject.AddComponent<PlayerSteps>();
            // And on stairs, slopes and books: each foot on what is under it (D-0614).
            if (GetComponent<PlayerMotor>() != null && GetComponent<PlayerFeet>() == null) gameObject.AddComponent<PlayerFeet>();
            Size = startSize;
            Scale = ScaleOf(Size);
            Apply(Scale);
            // Climbing, rails, wall runs, bars and the trellis (D-0641): nothing away from what is marked for them. Last: they ask the parts above, and the size.
            PlayerTravel.Give(gameObject);
        }

        /// <summary>Begins growing or shrinking to the given size, the feet staying where they are. Nothing happens if already
        /// that size or mid-shift.</summary>
        public void ShiftTo(ShiftSize size) => ShiftTo(size, false);

        /// <summary>Begins growing or shrinking to the given size; <paramref name="aroundMiddle"/>: the body's middle stays
        /// where it is instead of the feet (the carried shift in the air, D-0094). Nothing happens if already that size or mid-shift.</summary>
        public void ShiftTo(ShiftSize size, bool aroundMiddle) => ShiftTo(size, aroundMiddle, Vector3.zero);

        /// <summary>The same, and the feet end <paramref name="slide"/> from where they are (D-0570: a toy too near a wall or a piece of
        /// furniture steps out to the nearest spot with room for the kid as it grows, ShiftCharge.RoomNear).</summary>
        public void ShiftTo(ShiftSize size, bool aroundMiddle, Vector3 slide)
        {
            if (Shifting || size == Size) return;
            AroundMiddle = aroundMiddle;
            _slide = slide; _slid = 0f;
            Size = size;
            _from = Scale;
            _to = ScaleOf(size);
            _progress = 0f;
            ShiftStarted?.Invoke(size);
            GameEvents.RaiseShiftStarted(this, size);
        }

        /// <summary>Becomes the size at once: no shift, no events, no warp. Loading a save uses it.</summary>
        public void SetSizeNow(ShiftSize size)
        {
            AroundMiddle = false; _slide = Vector3.zero; Size = size; Scale = ScaleOf(size); _progress = 1f; Apply(Scale);
        }

        public void Toggle() => ShiftTo(Size == ShiftSize.Toy ? ShiftSize.Kid : ShiftSize.Toy);

        private void Update()
        {
#if UNITY_EDITOR
            if (devToggleKey != Key.None && Keyboard.current != null && Keyboard.current[devToggleKey].wasPressedThisFrame) Toggle();
#endif
            if (!Shifting) return;
            _progress = Mathf.Min(1f, _progress + Time.deltaTime / Mathf.Max(0.01f, settings.duration));
            float k = settings.ease.Evaluate(_progress);
            // Geometric blend: halfway between 0.125 and 1 is 0.35, not 0.56. Growth looks even that way.
            Scale = _from * Mathf.Pow(_to / _from, k);
            Apply(Scale);
            if (_slide != Vector3.zero) SlideTo(Mathf.SmoothStep(0f, 1f, _progress * 1.6f));   // there before the body is big
            // D-0570: the character controller keeps its MIDDLE where it was when only the size changes, until it is told to look at the
            // transform again. A shrinking player's feet left the floor (10 units up, five times the toy's height), and off a bed or a
            // sofa the fall that followed broke the toy and sent it back to the checkpoint; a growing one's feet went under the floor,
            // into the net there, and back it went too.
            Physics.SyncTransforms();
            if (!Shifting)
            {
                Scale = _to;
                Apply(Scale);
                Shifted?.Invoke(Size);
                GameEvents.RaiseShifted(this, Size);
            }
        }

        private void SlideTo(float share)
        {
            transform.position += _slide * (share - _slid);
            _slid = share;
            if (share >= 1f) _slide = Vector3.zero;
        }

        private void Apply(float scale) => transform.localScale = Vector3.one * scale;
    }
}
