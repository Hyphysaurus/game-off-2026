using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Colour Corner as part of the living room (D-0292, his "dont gate it behind a door, simply gate it behind a zone
    /// gate but it should feel like its a part of the living room"): the corner stands under the blanket fort, and this
    /// box over the fort's inside switches it on and off as this PC's player walks in and out. In: the corner's readout
    /// shows, the corner takes Enter (play again), and the player's blasters load PAINT (an AmmoBelt is put beside its
    /// WeaponHolder if it has none: Darts and Paint; T changes as in the corner's own room). Out: the readout hides and
    /// the darts are loaded again. The fort's grey look is a local Volume on this same object (made by the maker), so it
    /// greys only what is inside. Made by Shift Jam > House > Land Fort Colour Corner (D-0292). Offline only.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ColourCornerZone : MonoBehaviour
    {
        [SerializeField] private ColourCorner corner;
        [SerializeField] private ColourCornerHud hud;
        [SerializeField, Tooltip("What the blasters fire as paint (the paint ball).")] private Projectile paintShot;
        [SerializeField, Tooltip("The paint's firing sounds (PaintSettings > Fire Clips).")] private AudioClip[] paintClips = new AudioClip[0];

        private WeaponHolder _inside;
        private AmmoBelt _belt;
        private int _overlaps;

        /// <summary>True while this PC's player is inside the fort.</summary>
        public bool PlayerInside => _inside != null;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            gameObject.layer = 2;   // Ignore Raycast: aim, sight and paint never stop on the box
            Show(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            WeaponHolder holder = LocalHolder(other);
            if (holder == null) return;
            _overlaps++;
            if (_inside == holder) return;
            _inside = holder;
            if (!holder.TryGetComponent(out _belt)) _belt = holder.gameObject.AddComponent<AmmoBelt>();
            if (_belt.Count < 2 && paintShot != null)
                _belt.SetKinds(new[] { new AmmoBelt.Kind(), new AmmoBelt.Kind { name = "Paint", shot = paintShot, fireClips = paintClips } }, 1);
            else _belt.Select(1);
            if (hud != null) hud.Ammo = _belt;
            Show(true);
        }

        private void OnTriggerExit(Collider other)
        {
            WeaponHolder holder = LocalHolder(other);
            if (holder == null || holder != _inside) return;
            if (--_overlaps > 0) return;
            Leave();
        }

        private void OnDisable() { if (_inside != null) Leave(); }

        private void Leave()
        {
            _overlaps = 0;
            if (_belt != null) _belt.Select(0);   // darts again outside the fort
            _inside = null; _belt = null;
            Show(false);
        }

        private void Show(bool on)
        {
            if (hud != null) hud.Show(on);
            if (corner != null) corner.Armed = on;
        }

        /// <summary>The WeaponHolder of this PC's player when <paramref name="other"/> is part of it; else null.</summary>
        private static WeaponHolder LocalHolder(Collider other)
        {
            if (other == null || NetSession.InParty) return null;
            PlayerMotor motor = other.GetComponentInParent<PlayerMotor>();
            return motor != null ? motor.GetComponentInChildren<WeaponHolder>() : null;
        }
    }
}
