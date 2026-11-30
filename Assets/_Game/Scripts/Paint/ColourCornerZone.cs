using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Colour Corner as part of the living room (D-0292, his "dont gate it behind a door, simply gate it behind a zone
    /// gate but it should feel like its a part of the living room"): the corner stands under the blanket fort, and this
    /// box over the fort's inside switches it on and off as this PC's player walks in and out. In: the corner's readout
    /// shows, the corner takes Enter (play again), and the player's blasters load PAINT (an AmmoBelt is put beside its
    /// WeaponHolder if it has none; Darts and Paint, T changes as in the corner's own room). Out: the readout hides and
    /// the belt is back to darts only (no paint anywhere else in the house). The fort's grey look is a local Volume on
    /// this same object (made by the maker), so it greys only what is inside.
    /// 30 Nov review: inside or not is asked of the box every frame (the player's middle in its bounds), not counted from
    /// trigger enters and exits: switching to first person (V), Build Mode and doors switch the player's capsule off and
    /// on, which loses an exit and doubles an enter. Made by Shift Jam > House > Land Fort Colour Corner (D-0292).
    /// Offline only.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ColourCornerZone : MonoBehaviour
    {
        private const float LookEvery = 0.5f;   // while no player is known, how often one is looked for

        [SerializeField] private ColourCorner corner;
        [SerializeField] private ColourCornerHud hud;
        [SerializeField, Tooltip("What the blasters fire as paint (the paint ball).")] private Projectile paintShot;
        [SerializeField, Tooltip("The paint's firing sounds (PaintSettings > Fire Clips).")] private AudioClip[] paintClips = new AudioClip[0];

        private BoxCollider _box;
        private PlayerMotor _player;
        private WeaponHolder _inside;
        private AmmoBelt _belt;
        private float _lookAt;

        /// <summary>True while this PC's player is inside the fort.</summary>
        public bool PlayerInside => _inside != null;

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
            gameObject.layer = 2;   // Ignore Raycast: aim, sight and paint never stop on the box
            Show(false);
        }

        private void Update()
        {
            if (NetSession.InParty) { if (_inside != null) Leave(); return; }
            if (_player == null)
            {
                if (Time.unscaledTime < _lookAt) return;
                _lookAt = Time.unscaledTime + LookEvery;
                GameObject found = GameObject.Find("Player");
                if (found == null || !found.TryGetComponent(out _player)) { _player = null; return; }
            }
            Vector3 middle = _player.transform.position + Vector3.up * (0.5f * Mathf.Max(0.01f, _player.transform.lossyScale.y));
            bool inside = _player.isActiveAndEnabled && _box.bounds.Contains(middle);
            if (inside && _inside == null) Enter(_player.GetComponentInChildren<WeaponHolder>());
            else if (!inside && _inside != null) Leave();
        }

        private void OnDisable() { if (_inside != null) Leave(); }

        private void Enter(WeaponHolder holder)
        {
            if (holder == null) return;
            _inside = holder;
            if (!holder.TryGetComponent(out _belt)) _belt = holder.gameObject.AddComponent<AmmoBelt>();
            if (_belt.Count < 2 && paintShot != null)
                _belt.SetKinds(new[] { new AmmoBelt.Kind(), new AmmoBelt.Kind { name = "Paint", shot = paintShot, fireClips = paintClips } }, 1);
            else _belt.Select(1);
            if (hud != null) hud.Ammo = _belt;
            Show(true);
        }

        private void Leave()
        {
            if (_belt != null) _belt.SetKinds(null, 0);   // darts only again: T cannot load paint outside the fort
            _inside = null; _belt = null;
            Show(false);
        }

        private void Show(bool on)
        {
            if (hud != null) hud.Show(on);
            if (corner != null) corner.Armed = on;
        }
    }
}
