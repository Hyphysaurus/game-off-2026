using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The skates (D-0657). Found once (their chest in the flat hallway) and never put on or taken off: come down on a rail and they are there, the wheels
    /// springing out from under the sole; at the ground, or a moment after the rail they are the toy's own shoes again. Without them a rail does not hold
    /// (RailGrinder asks). A save that was past the hallway before there were skates has them. Kept in the save slot as the hook is. Added to every
    /// player by the Shifter. Numbers, words, sounds: Resources/Skates.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class Skates : MonoBehaviour
    {
        private const string SaveKey = "item:skates";

        private SkatesSettings _s; private RailGrinder _rail; private Shifter _shifter; private AudioSource _ear;
        private bool _free, _slotOwned, _want; private bool? _live; private int _slot = -1; private float _till = -1f, _at = -10f, _chimed = -100f, _toldAt = -100f;
        private SkinnedMeshRenderer _own, _skates;

        /// <summary>The player has them. Always, where nothing is kept in a save (a party, the Workshop), or when the game has no skates.</summary>
        public bool Owned => _s == null || _free || !UsesSlot || (_live ?? _slotOwned);
        /// <summary>They are on the feet now.</summary>
        public bool Shown => _skates != null && _skates.enabled;
        /// <summary>So much higher the feet are now, own units (the rail asks).</summary>
        public float Lift => Shown ? _s.lift * (1f - _inside) : 0f;
        private float _inside = 1f; private PlayerMotor _motor;
        private bool UsesSlot => Application.isPlaying && !_free && !NetSession.InParty && PartyJoin.Current == null;

        private void Awake()
        {
            _s = SkatesSettings.Load(); TryGetComponent(out _shifter); _motor = GetComponent<PlayerMotor>(); string scene = gameObject.scene.name;
            _free = scene == TitleMenu.WorkshopScene || scene == NetSession.PartyScene || GetComponentInParent<NetPlayer>() != null;
        }

        private void OnEnable() { SaveGame.Changed += OnSave; OnSave(); }
        private void OnDisable() { SaveGame.Changed -= OnSave; Off(); }

        // ---------- having them ----------

        public void Give()
        {
            if (_s == null || _live == true || _slotOwned && _live != false) return; SetOwned(true); if (UsesSlot) SaveGame.MarkSeen(SaveGame.Slot, SaveKey);
            Toasts.Show(_s.gotWords, ToastKind.Got, _s.gotTitle); Playtest.PlayLog.Tell("skates: found");
        }

        /// <summary>Changes it live, without the save (the console, New Game's reset).</summary>
        public void SetOwned(bool owned) => _live = owned;
        internal void RestoreSlotOwnership(int slot) => Read(slot, true);
        private void OnSave() => Read(SaveGame.Slot, false);
        private void Read(int slot, bool force)
        {
            if (!UsesSlot) return; bool owned = SaveGame.Seen(slot, SaveKey) || slot == SaveGame.Slot && (MapRoom.Been("playroom") || MapRoom.Been("garden"));   // the rails held everybody before D-0657
            if (!force && _slot == slot && _slotOwned == owned) return; _slot = slot; _slotOwned = owned; _live = null;
        }

        /// <summary>A rail was under the feet, and they slid off it.</summary>
        internal void Missed() { if (_s == null || Time.time - _toldAt < 12f) return; _toldAt = Time.time; Toasts.Show(_s.missing); Playtest.PlayLog.Tell("skates: missing, the rail does not hold"); }

        // ---------- on the feet ----------

        private void LateUpdate()
        {
            if (_s == null || _s.pairs.Length == 0) return; if (_rail == null && !TryGetComponent(out _rail)) return;
            if (_rail.Riding) _till = Time.time + _s.lingers; else if (_motor.Grounded) _till = -1f;
            bool want = Owned && Time.time < _till && (_shifter == null || _shifter.Size == ShiftSize.Toy && !_shifter.Shifting);
            if (want != _want) { _want = want; _at = Time.time; if (want && !Wear()) { _want = false; return; } if (want) Appears(); }
            if (!Shown) return; if (_own == null || !_own.gameObject.activeInHierarchy) { Off(); return; }   // another body
            float t = (Time.time - _at) / (_want ? _s.comes : _s.goes); if (!_want && t >= 1f) { Off(); return; }
            _own.forceRenderingOff = true; t = Mathf.Clamp01(t); float inside = _inside = _want ? 1f - (1f - (1f - t) * (1f - t) * (1f - t)) : t * t;
            _skates.SetBlendShapeWeight(0, inside * 100f); _skates.SetBlendShapeWeight(1, _want ? Mathf.Sin(t * Mathf.PI) * 100f : 0f);
        }

        private bool Wear()
        {
            _own = null; Mesh into = null;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(false)) foreach (SkatesSettings.Pair p in _s.pairs) if (r != _skates && r.sharedMesh == p.shoes && p.skates != null) { _own = r; into = p.skates; }
            if (_own == null) return false;
            if (_skates == null) { _skates = new GameObject("Skates") { hideFlags = HideFlags.DontSave }.AddComponent<SkinnedMeshRenderer>(); _skates.sharedMaterials = _s.materials; }
            Transform t = _skates.transform; t.SetParent(_own.transform.parent, false); t.SetLocalPositionAndRotation(_own.transform.localPosition, _own.transform.localRotation); t.localScale = _own.transform.localScale; t.gameObject.layer = _own.gameObject.layer;
            _skates.sharedMesh = into; _skates.bones = _own.bones; _skates.rootBone = _own.rootBone; Bounds b = _own.localBounds; b.Expand(b.size * 0.5f); _skates.localBounds = b; _skates.updateWhenOffscreen = _own.updateWhenOffscreen; _skates.renderingLayerMask = _own.renderingLayerMask;
            _inside = 1f; _skates.SetBlendShapeWeight(0, 100f); _skates.enabled = true; return true;
        }

        private void Off() { if (_skates != null) _skates.enabled = false; if (_own != null) _own.forceRenderingOff = false; _own = null; _want = false; }

        private void Appears()
        {
            if (_s.sparkle != null && _s.sparkleSize > 0f) MiniGameBursts.Play(_s.sparkle, transform.position, _s.sparkleSize * transform.lossyScale.y);
            if (_s.chime == null || Time.time - _chimed < _s.chimeEvery) return; _chimed = Time.time;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; } _ear.pitch = _s.chimePitch; _ear.PlayOneShot(_s.chime, _s.chimeLoud);
        }

        private void OnDestroy() { if (_skates != null) Destroy(_skates.gameObject); }
    }
}
