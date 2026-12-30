using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A chest holding one TreasureItem. The toy presses E and TreasureGet plays; the item is given when the card closes.
    /// The chest's model is built here from the item, so placing one is: an empty object, this, the item. Its front (the
    /// lock's side) is turned to the object's forward.
    /// </summary>
    public sealed class TreasureChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private TreasureItem item;
        [SerializeField] private string prompt = "Open the chest";
        [SerializeField] private string tooBig = "Too big to open this";

        private Transform _model;
        private Transform[] _lid = new Transform[0];
        private Vector3[] _lidAt;
        private Quaternion[] _lidTurn;
        private Vector3 _hinge;
        private float _sign = 1f;
        [SerializeField, Tooltip("To try the moment out: it opens again and again and never writes the save (the Device Lab, the console).")] private bool _preview;
        private bool _built, _opened; private Interactor _looks; private float _nextLook;

        public TreasureItem Item => item;

        /// <summary>For the maker of a scene.</summary>
        internal void Fit(TreasureItem holds, bool tryOut) { item = holds; _preview = tryOut; }

        /// <summary>A chest to try out, made from the console: it opens again and again and never writes the save.</summary>
        public static TreasureChest Preview(TreasureItem item, float unit, Vector3 at, Vector3 facing)
        {
            var go = new GameObject("Treasure chest (" + item.name + ")");
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing, Vector3.up));
            var chest = go.AddComponent<TreasureChest>();
            chest.item = item;
            chest._preview = true;
            chest.Build(unit);
            return chest;
        }

        private void Start()
        {
            if (_built || item == null) return;
            var player = FindFirstObjectByType<Interactor>();
            float unit = player != null && player.TryGetComponent(out Collider body) ? body.bounds.size.y : 1.8f;
            if (player != null && player.Shifter != null && player.Shifter.Size == ShiftSize.Kid) unit *= Shifter.ToyShareOfKid;
            Build(unit);
            if (!_preview) PickupCue.Attach(this, _model != null ? _model : transform);
        }

        /// <summary>What it held was found before (a save): it stands open, and there is nothing left to do at it.</summary>
        private void Update()
        {
            if (_preview || !_built || item == null || item.grants == TreasureItem.Grants.Nothing || TreasureGet.Playing || Time.unscaledTime < _nextLook) return; _nextLook = Time.unscaledTime + 1f;
            if (_looks == null) _looks = FindFirstObjectByType<Interactor>(); if (_looks == null) return;
            bool has = Has(_looks); if (has == _opened) return; _opened = has; SetOpen(has ? 1f : 0f);   // and shut again when a new game takes it back
        }

        private void Build(float unit)
        {
            _built = true;
            if (item.chest == null) return;
            _model = TreasureGet.Dummy(item.chest, transform);
            Bounds b = TreasureGet.BoundsOf(_model);
            float wide = Mathf.Max(b.size.x, b.size.z);
            if (wide > 0.001f) _model.localScale *= item.chestSize * unit / wide;

            var parts = _model.GetComponentsInChildren<Transform>(true);
            var lockPart = parts.FirstOrDefault(t => t.name.Contains("_Lock"));
            if (lockPart != null)
            {
                Vector3 front = Vector3.ProjectOnPlane(TreasureGet.BoundsOf(lockPart).center - TreasureGet.BoundsOf(_model).center, Vector3.up);
                if (front.sqrMagnitude > 0.0001f) _model.rotation = Quaternion.FromToRotation(front.normalized, transform.forward) * _model.rotation;
            }
            b = TreasureGet.BoundsOf(_model);
            _model.position += transform.position - new Vector3(b.center.x, b.min.y, b.center.z);

            // solid, and what Interact finds: without it nobody could open it
            var low = Vector3.positiveInfinity; var most = Vector3.negativeInfinity; b = TreasureGet.BoundsOf(_model);
            foreach (Renderer r in _model.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue; Bounds own = r.localBounds;
                for (int i = 0; i < 8; i++) { Vector3 p = transform.InverseTransformPoint(r.transform.TransformPoint(own.center + Vector3.Scale(own.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); low = Vector3.Min(low, p); most = Vector3.Max(most, p); }
            }
            if (low.x < most.x) { var solid = gameObject.AddComponent<BoxCollider>(); solid.center = (low + most) * 0.5f; solid.size = most - low; }

            _lid = parts.Where(t => t.name.Contains("_Lid") && !t.parent.name.Contains("_Lid")).ToArray();
            _lidAt = _lid.Select(t => t.position).ToArray();
            _lidTurn = _lid.Select(t => t.rotation).ToArray();
            if (_lid.Length == 0) return;
            Bounds lid = TreasureGet.BoundsOf(_lid[0]);
            for (int i = 1; i < _lid.Length; i++) lid.Encapsulate(TreasureGet.BoundsOf(_lid[i]));
            Vector3 f = transform.forward;
            float depth = Mathf.Abs(f.x) * lid.extents.x + Mathf.Abs(f.z) * lid.extents.z;
            _hinge = new Vector3(lid.center.x, lid.min.y, lid.center.z) - f * depth;
            // whichever way round the hinge lifts the lid's middle is "open"
            Vector3 tried = Quaternion.AngleAxis(30f, transform.right) * (lid.center - _hinge);
            _sign = tried.y > lid.center.y - _hinge.y ? 1f : -1f;
        }

        /// <summary>0 shut, 1 wide open.</summary>
        public void SetOpen(float share)
        {
            Quaternion turn = Quaternion.AngleAxis(_sign * 105f * Mathf.Clamp01(share), transform.right);
            for (int i = 0; i < _lid.Length; i++)
                _lid[i].SetPositionAndRotation(_hinge + turn * (_lidAt[i] - _hinge), turn * _lidTurn[i]);
        }

        public string PromptFor(Interactor who)
        {
            if (who == null || item == null || TreasureGet.Playing) return null;
            if (!_preview && (_opened || Has(who))) return null;
            return who.Shifter != null && who.Shifter.Size == ShiftSize.Kid ? tooBig : prompt;
        }

        public void Interact(Interactor who)
        {
            if (who == null || item == null || TreasureGet.Playing) return;
            if (!_preview && (_opened || Has(who))) return;
            if (who.Shifter != null && who.Shifter.Size == ShiftSize.Kid) return;
            _opened = true;
            TreasureGet.Play(who.gameObject, this);
        }

        private bool Has(Interactor who)
        {
            switch (item.grants)
            {
                case TreasureItem.Grants.Hook: return who.TryGetComponent(out Grapple h) && h.Owned;
                case TreasureItem.Grants.PaperPlane: return who.TryGetComponent(out Glider g) && g.Owned;
                case TreasureItem.Grants.SpringShoes: return who.TryGetComponent(out SpringShoes s) && s.Owned;
                case TreasureItem.Grants.Skates: return who.TryGetComponent(out Skates k) && k.Owned;
                case TreasureItem.Grants.Jetpack: return who.TryGetComponent(out Jetpack j) && j.Owned;
                default: return false;
            }
        }

        internal void Give(GameObject player)
        {
            switch (item.grants)
            {
                case TreasureItem.Grants.Hook:
                    if (player.TryGetComponent(out Grapple h)) { if (_preview) h.SetOwned(true); else h.Give(); }
                    break;
                case TreasureItem.Grants.PaperPlane:
                    if (player.TryGetComponent(out Glider g)) { if (_preview) g.SetOwned(true); else g.Give(); }
                    break;
                case TreasureItem.Grants.SpringShoes:
                    if (player.TryGetComponent(out SpringShoes s)) { if (_preview) s.SetOwned(true); else s.Give(); }
                    break;
                case TreasureItem.Grants.Skates:
                    if (player.TryGetComponent(out Skates k)) { if (_preview) k.SetOwned(true); else k.Give(); }
                    break;
                case TreasureItem.Grants.Jetpack:
                    if (player.TryGetComponent(out Jetpack j)) { if (_preview) { j.SetOwned(true); j.Wear(true); } else j.Give(); }
                    break;
            }
        }
    }
}
