using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0352: what a tiered gun was at its first tier (its model, muzzle and numbers), and the tier models made
    /// for it. On the gun; never on a prefab (added the first time a tier is put on).</summary>
    public sealed class TierMark : MonoBehaviour
    {
        public string family;
        public int tier;
        private Transform _model, _first;
        private Transform _muzzle;
        private Vector3 _muzzleAt;
        private Bounds _firstBox;       // the first model's box in the Model node's space
        private Vector3 _barrel;        // the barrel's way, in the Model node's space
        private BlasterWeapon _blaster;
        private int _size, _reserveStart, _reserveMax;
        private float _reload;
        private readonly System.Collections.Generic.Dictionary<GameObject, Transform> _made = new System.Collections.Generic.Dictionary<GameObject, Transform>();

        public bool Take(Weapon weapon, string familyId)
        {
            family = familyId;
            _model = weapon.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Model");
            if (_model == null || _model.childCount == 0) return false;
            _first = _model.GetChild(0);
            _muzzle = weapon.transform.Find("Muzzle");
            if (_muzzle != null) _muzzleAt = _muzzle.localPosition;
            _firstBox = Box(_model, _first);
            _barrel = Vector3.forward;
            if (_muzzle != null)
            {
                Vector3 d = _model.InverseTransformPoint(_muzzle.position) - _firstBox.center;
                Vector3 a = new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z));
                _barrel = a.x >= a.y && a.x >= a.z ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : a.y >= a.z ? new Vector3(0f, Mathf.Sign(d.y), 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
            }
            _blaster = weapon as BlasterWeapon;
            if (_blaster != null)
            {
                Magazine m = _blaster.Magazine;
                _size = m.size; _reserveStart = m.reserveStart; _reserveMax = m.reserveMax; _reload = m.reloadSeconds;
            }
            return true;
        }

        /// <summary>Shows <paramref name="t"/> (null = the first tier) and sets the numbers to match.</summary>
        public void Show(WeaponTiers.Tier t, int index)
        {
            tier = index;
            Transform part = null;
            if (t != null && t.model != null && !_made.TryGetValue(t.model, out part))
            {
                part = Make(t.model);
                _made[t.model] = part;
            }
            if (_first != null) _first.gameObject.SetActive(part == null);
            foreach (Transform made in _made.Values) if (made != null) made.gameObject.SetActive(made == part);

            if (_muzzle != null)
            {
                if (part == null) _muzzle.localPosition = _muzzleAt;
                else
                {
                    Bounds b = Box(_model, part);
                    float reach = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(_barrel.x), Mathf.Abs(_barrel.y), Mathf.Abs(_barrel.z))));
                    _muzzle.position = _model.TransformPoint(b.center + _barrel * reach);
                }
            }

            if (_blaster != null)
            {
                float power = t != null ? t.power : 1f, rate = t != null ? t.rate : 1f, mag = t != null ? t.magazine : 1f, reload = t != null ? t.reload : 1f;
                _blaster.SetTier(power, rate);
                Magazine m = _blaster.Magazine;
                if (_size > 0)
                {
                    m.size = Mathf.Max(1, Mathf.RoundToInt(_size * mag));
                    m.reserveStart = Mathf.RoundToInt(_reserveStart * mag);
                    m.reserveMax = Mathf.RoundToInt(_reserveMax * mag);
                }
                m.reloadSeconds = _reload * reload;
            }
        }

        /// <summary>The tier's model under the Model node, posed as the first one, as long as it was (a little longer), its
        /// middle on the first one's; a picture only (no colliders or bodies), drawn as the first one is (layer, shadows).</summary>
        private Transform Make(GameObject prefab)
        {
            GameObject go = Instantiate(prefab, _model);
            go.name = prefab.name;
            Transform t = go.transform;
            t.localPosition = _first.localPosition;
            t.localRotation = _first.localRotation;
            t.localScale = _first.localScale;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (Rigidbody r in go.GetComponentsInChildren<Rigidbody>(true)) Destroy(r);
            Renderer like = _first.GetComponentInChildren<Renderer>(true);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.gameObject.layer = _first.gameObject.layer;
                if (like != null) { r.gameObject.layer = like.gameObject.layer; r.shadowCastingMode = like.shadowCastingMode; }
            }
            Bounds nb = Box(_model, t);
            float oldLen = Mathf.Max(_firstBox.size.x, Mathf.Max(_firstBox.size.y, _firstBox.size.z));
            float newLen = Mathf.Max(nb.size.x, Mathf.Max(nb.size.y, nb.size.z));
            if (newLen > 1e-5f) t.localScale *= oldLen * 1.1f / newLen;
            nb = Box(_model, t);
            t.localPosition += _firstBox.center - nb.center;
            return t;
        }

        /// <summary>The box round every mesh under <paramref name="root"/>, in <paramref name="space"/>'s own axes (from the
        /// meshes, so it works on a hidden part too).</summary>
        private static Bounds Box(Transform space, Transform root)
        {
            Matrix4x4 to = space.worldToLocalMatrix;
            bool any = false; Vector3 min = Vector3.zero, max = Vector3.zero;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                Matrix4x4 m = to * mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 p = m.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z));
                    if (!any) { min = max = p; any = true; } else { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                }
            }
            return any ? new Bounds((min + max) * 0.5f, max - min) : new Bounds(Vector3.zero, Vector3.zero);
        }
    }
}
