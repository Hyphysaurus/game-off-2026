using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Headlight numbers every car on one ArcadeCarSettings shares (D-0255). Lengths are units at car scale 1 (a
    /// toy's car, 3.8 long; the toy is 1.8 tall); a bigger car's lamps reach further in step and shine brighter with the
    /// square, as a flashlight does with its size (D-0138).</summary>
    [Serializable]
    public sealed class HeadlightTuning
    {
        public enum When { Off, InTheDark, Always }

        [Tooltip("Off: no headlights. In The Dark: they come on while the car is inside a Dark Zone that is dark (the bedroom with the lights off, the cave, the toy box). Always: on whenever they may be (see Only When Driven).")]
        public When on = When.InTheDark;
        [Tooltip("Only while someone drives the car (the player or a rival). Off: a parked car's lamps light too (and stun any monster in front of it).")]
        public bool onlyWhenDriven = true;
        [Range(0.05f, 1f), Tooltip("How dark the zone must be, 0 lit to 1 as dark as it goes, before they come on.")]
        public float darkFrom = 0.35f;
        [Min(0.05f), Tooltip("Seconds between looks at the dark (not every frame).")]
        public float lookEvery = 0.25f;
        [Min(0f), Tooltip("Seconds the lamps take to come on or go out.")]
        public float fadeSeconds = 0.15f;

        [Header("The beams")]
        [Min(0.1f), Tooltip("How far each lamp reaches, units at car scale 1 (a toy's flashlight reaches 10).")]
        public float range = 14f;
        [Min(0f), Tooltip("Each lamp's brightness at car scale 1 (a toy's flashlight is about 16).")]
        public float brightness = 14f;
        [Range(10f, 120f), Tooltip("Each beam's cone, degrees.")]
        public float angle = 60f;
        [Range(1f, 120f), Tooltip("The bright middle of the cone, degrees (no wider than the cone).")]
        public float innerAngle = 35f;
        [Range(-10f, 30f), Tooltip("Degrees each beam points down from level, so it lights the road ahead.")]
        public float tiltDown = 6f;
        [Range(0f, 20f), Tooltip("Degrees each beam turns outward, away from the car's middle.")]
        public float spreadOut = 3f;
        public Color colour = new Color(1f, 0.94f, 0.82f, 1f);
        [Tooltip("The beams cast shadows. Off by default: two more shadowed lights per car cost a lot.")]
        public bool shadows;

        [Header("What they do")]
        [Tooltip("The beams count as a flashlight's (D-0149): aimed at a cave monster they stun it, at a LightTarget they fill it (the star lamp), at a sleeping core's sensor they wake it. Off: they only light the way.")]
        public bool countAsLight = true;
        [Tooltip("Show each beam as a soft glowing cone in the air (the flashlight's BeamShaft, D-0140), ending at the first wall it meets.")]
        public bool beamInAir = true;
        [Range(0.05f, 1f), Tooltip("How long the cone in the air is, as a share of the lamp's reach.")]
        public float beamLength = 0.45f;
        [Range(0f, 2f), Tooltip("How bright the cone in the air is (the flashlight's is 0.22).")]
        public float beamStrength = 0.15f;

        [Header("Where the lamps go")]
        [Tooltip("A part whose name has this in it is a headlight (the Cyber cars' Car_05_Headlight_Simple / _Cool). The lamps sit at its front; without one, at the front corners of the body.")]
        public string partName = "Headlight";
        [Range(0.2f, 1f), Tooltip("Where each lamp sits across a headlight part that spans the car's nose in one piece (or across the body without one): a share of the way from the middle to the side.")]
        public float spread = 0.72f;
        [Range(0.1f, 0.9f), Tooltip("Without a headlight part: the lamps' height, as a share of the body's height from its bottom.")]
        public float fallbackHeight = 0.45f;
        [Range(0f, 0.3f), Tooltip("How far in front of the lens each lamp sits, units at car scale 1.")]
        public float lensForward = 0.03f;

        [Header("The lens's glow")]
        [Min(0f), Tooltip("How bright the headlight's glass glows while lit (0 = no glow; over 1 blooms).")]
        public float lensGlow = 2.5f;
        [Tooltip("The glass's material name (the Cyber pack's: Glass). Only that material on the headlight part glows.")]
        public string lensMaterial = "Glass";
    }

    /// <summary>
    /// A car's headlights (D-0255, his "we need to add headlights to our cars so we can drive around in the dark AND they
    /// can run over monsters"): two spot lights at the front of the car's own headlight part (the Cyber pack's
    /// Car_NN_Headlight_Simple / _Cool, whichever the garage shows), or at the front corners of the body when it has
    /// none, aimed ahead and a little down. They come on by themselves in the dark (the car inside a Dark Zone that is dark)
    /// or always (Settings > Headlights > On), only while the car is driven unless told otherwise, and go out when it is
    /// wrecked. Each lamp is a Flashlight (D-0149), so LightQuery, LightTarget, LightSensor and the cave monsters count
    /// the beams as a light: aimed at a monster they stun it, at the star lamp they set it off. Never picked up: the lamp
    /// has no collider for a hand to find. Dark Zones never dim them (a Flashlight, and under a KeepLit). The cone in the
    /// air is a BeamShaft that passes the whole car; the headlight's glass glows while lit. Added by the ArcadeCar at
    /// start; numbers: ArcadeCarSettings > Headlights.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarHeadlights : MonoBehaviour
    {
        private const string RootName = "Headlights (D-0255)";
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private static DarkZone[] _zones = Array.Empty<DarkZone>();
        private static float _zonesAt = float.NegativeInfinity;
        private static bool _warned;

        private sealed class Lamp
        {
            public Light Light;
            public Flashlight Torch;   // null when it does not count as a light
            public BeamShaft Shaft;
        }

        private ArcadeCar _car;
        private Transform _root;
        private readonly Lamp[] _lamps = new Lamp[2];
        private readonly List<GameObject> _parts = new List<GameObject>();   // every headlight part, shown or not
        private readonly List<Material> _lenses = new List<Material>();      // this car's own glowing glass
        private int _shown = -1;                                             // which parts were shown when last placed
        private float _level, _want, _nextLook, _scale;

        /// <summary>The lamps are lit now (or coming on).</summary>
        public bool IsOn => _want > 0f;

        private HeadlightTuning Tuning => _car != null && _car.Settings != null ? _car.Settings.headlights : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _zones = Array.Empty<DarkZone>(); _zonesAt = float.NegativeInfinity; _warned = false; }

        private void Start()
        {
            _car = GetComponent<ArcadeCar>();
            var t = Tuning;
            // A copy of a live car (Build Mode, the garage) carries the original's lamps: they go, and this car makes its own.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name != RootName) continue;
                child.gameObject.SetActive(false);   // off the lit list at once
                Destroy(child.gameObject);
            }
            if (t == null || t.on == HeadlightTuning.When.Off) { enabled = false; return; }
            FindParts(t);
            _root = new GameObject(RootName).transform;
            _root.SetParent(transform, false);
            _root.gameObject.AddComponent<KeepLit>();   // no Dark Zone dims them, whenever it was made (D-0150)
            for (int i = 0; i < 2; i++) _lamps[i] = MakeLamp(i == 0 ? "Headlight L" : "Headlight R", t);
            Place(t);
            Fit(t);
            Apply(0f);
        }

        private void OnDestroy()
        {
            foreach (var m in _lenses) if (m != null) Destroy(m);
            _lenses.Clear();
        }

        private void Update()
        {
            var t = Tuning;
            if (t == null || _root == null) return;
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + t.lookEvery;
                _want = Wanted(t) ? 1f : 0f;
                if (Shown() != _shown) Place(t);   // the garage swapped the headlight part
                if (!Mathf.Approximately(_car.Scale, _scale)) Fit(t);
            }
            if (_level == _want) return;
            _level = t.fadeSeconds > 0f ? Mathf.MoveTowards(_level, _want, Time.deltaTime / t.fadeSeconds) : _want;
            Apply(_level);
        }

        /// <summary>Should the lamps be lit: switched on, driven (if it must be), in one piece, and dark (if it must be).</summary>
        private bool Wanted(HeadlightTuning t)
        {
            if (t.on == HeadlightTuning.When.Off || _car == null || _car.Wrecked) return false;
            if (t.onlyWhenDriven && !_car.Occupied) return false;
            return t.on == HeadlightTuning.When.Always || InTheDark(transform.position, t.darkFrom);
        }

        /// <summary>True when <paramref name="point"/> is inside a Dark Zone that is at least <paramref name="from"/> dark.
        /// The zones are looked up again every two seconds (a door to another room loads its own).</summary>
        private static bool InTheDark(Vector3 point, float from)
        {
            if (Time.unscaledTime - _zonesAt > 2f)
            {
                _zones = FindObjectsByType<DarkZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                _zonesAt = Time.unscaledTime;
            }
            foreach (var z in _zones)
                if (z != null && z.isActiveAndEnabled && z.Darkness >= from && z.Contains(point)) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the lamps

        private Lamp MakeLamp(string label, HeadlightTuning t)
        {
            var go = new GameObject(label);
            go.SetActive(false);   // its Flashlight wakes only once its beam is set
            go.transform.SetParent(_root, false);
            var lamp = new Lamp { Light = go.AddComponent<Light>() };
            lamp.Light.type = LightType.Spot;
            lamp.Light.enabled = false;
            if (t.countAsLight) lamp.Torch = MakeTorch(go, lamp.Light);
            go.SetActive(true);
            if (t.beamInAir) lamp.Shaft = BeamShaft.Add(lamp.Light, t.beamLength, 0.06f, t.beamStrength, transform, true, 0.02f);   // passes the whole car
            return lamp;
        }

        /// <summary>A Flashlight on the lamp, so everything that reacts to a flashlight's beam reacts to it (D-0149). Its
        /// beam is this lamp's light, its own brightness the light's, and its own cone and bulb glow are off (this car makes
        /// the cone; a bulb ball would sit inside the bonnet). Null (a plain light) if the Flashlight's fields have changed.</summary>
        private static Flashlight MakeTorch(GameObject go, Light light)
        {
            var torch = go.AddComponent<Flashlight>();   // brings its Carryable; with no collider no hand ever finds it
            bool ok = SetField(torch, "beam", light) && SetField(torch, "beamIntensity", 0f) && SetField(torch, "showShaft", false)
                      && SetField(torch, "bulbGlow", 0f) && SetField(torch, "startOn", false);
            if (ok) return torch;
            if (!_warned) { Debug.LogWarning("CarHeadlights (D-0255): the Flashlight's fields have changed; headlights light the way but no longer count as a light."); _warned = true; }
            DestroyImmediate(torch);
            var carry = go.GetComponent<Carryable>();
            if (carry != null) DestroyImmediate(carry);
            return null;
        }

        private static bool SetField(Flashlight torch, string field, object value)
        {
            FieldInfo f = typeof(Flashlight).GetField(field, Private);
            if (f == null || !f.FieldType.IsInstanceOfType(value)) return false;
            f.SetValue(torch, value);
            return true;
        }

        /// <summary>Reach, brightness, cone, colour and shadows from the tuning, at the car's size now.</summary>
        private void Fit(HeadlightTuning t)
        {
            _scale = _car.Scale;
            foreach (var lamp in _lamps)
            {
                if (lamp == null || lamp.Light == null) continue;
                Light l = lamp.Light;
                l.range = t.range * _scale;
                l.spotAngle = t.angle;
                l.innerSpotAngle = Mathf.Min(t.angle, t.innerAngle);
                l.color = t.colour;
                l.shadows = t.shadows ? LightShadows.Soft : LightShadows.None;
            }
            Apply(_level);
        }

        /// <summary>The lamps at <paramref name="level"/> of their brightness (0 = out: off the lit list too) and the glass
        /// glowing with them.</summary>
        private void Apply(float level)
        {
            var t = Tuning;
            if (t == null) return;
            float bright = t.brightness * _scale * _scale * level;
            foreach (var lamp in _lamps)
            {
                if (lamp == null || lamp.Light == null) continue;
                lamp.Light.intensity = bright;
                bool lit = level > 0f;
                if (lamp.Torch != null) { if (lamp.Torch.IsOn != lit) lamp.Torch.Set(lit, silent: true); }
                else lamp.Light.enabled = lit;
            }
            Color glow = t.colour * (t.lensGlow * level);
            foreach (var m in _lenses) if (m != null) m.SetColor(EmissionId, glow);
        }

        // ------------------------------------------------------------------------------------------------ where they go

        /// <summary>The headlight parts (the garage's Simple and Cool versions when there are any: a bare part beside them
        /// is another piece, Car 12's roof light) and their glass, made this car's own so it can glow.</summary>
        private void FindParts(HeadlightTuning t)
        {
            _parts.Clear();
            if (string.IsNullOrEmpty(t.partName)) return;
            var named = new List<GameObject>();
            bool versions = false;
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                if (tr == transform || tr.name.IndexOf(t.partName, StringComparison.OrdinalIgnoreCase) < 0) continue;
                bool nested = false;
                for (var p = tr.parent; p != null && p != transform; p = p.parent) if (p.name.IndexOf(t.partName, StringComparison.OrdinalIgnoreCase) >= 0) { nested = true; break; }
                if (nested) continue;
                named.Add(tr.gameObject);
                versions |= tr.name.EndsWith("_Simple", StringComparison.OrdinalIgnoreCase) || tr.name.EndsWith("_Cool", StringComparison.OrdinalIgnoreCase);
            }
            foreach (var go in named)
                if (!versions || go.name.EndsWith("_Simple", StringComparison.OrdinalIgnoreCase) || go.name.EndsWith("_Cool", StringComparison.OrdinalIgnoreCase)) _parts.Add(go);
            if (t.lensGlow <= 0f || string.IsNullOrEmpty(t.lensMaterial)) return;
            var made = new Dictionary<Material, Material>();
            foreach (var part in _parts)
                foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null || !m.name.StartsWith(t.lensMaterial, StringComparison.OrdinalIgnoreCase) || !m.HasProperty(EmissionId)) continue;
                        if (!made.TryGetValue(m, out Material own))
                        {
                            own = new Material(m) { name = m.name.Replace(" (Instance)", "") + " (headlight)" };
                            own.EnableKeyword("_EMISSION");
                            own.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                            own.SetColor(EmissionId, Color.black);
                            made.Add(m, own);
                            _lenses.Add(own);
                        }
                        mats[i] = own; changed = true;
                    }
                    if (changed) r.sharedMaterials = mats;
                }
        }

        /// <summary>Which headlight parts are shown, as bits (the garage swaps them).</summary>
        private int Shown()
        {
            int bits = 0;
            for (int i = 0; i < _parts.Count && i < 30; i++) if (_parts[i] != null && _parts[i].activeInHierarchy) bits |= 1 << i;
            return bits;
        }

        /// <summary>The lamps at the front of the shown headlight part: one at each side's own lamp when the part is two
        /// pieces, else Spread of the way out from its middle; at the body's front corners without one. Car space.</summary>
        private void Place(HeadlightTuning t)
        {
            _shown = Shown();
            var boxes = new List<Bounds>();
            foreach (var part in _parts)
            {
                if (part == null || !part.activeInHierarchy) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>(false))
                    if (r.enabled && !(r is ParticleSystemRenderer) && LocalBox(r, out Bounds b)) boxes.Add(b);
            }
            BuildBounds.Local(transform, out Bounds body);
            float mid = body.size.x > 1e-4f ? body.center.x : 0f;
            Vector3 left, right;
            if (boxes.Count > 0)
            {
                bool any = false, anyL = false, anyR = false;
                Bounds all = default, l = default, r = default;
                foreach (var b in boxes)
                {
                    if (!any) { all = b; any = true; } else all.Encapsulate(b);
                    if (b.size.x > 0.4f * body.size.x) continue;   // a piece across the nose: no side of its own
                    if (b.center.x < mid) { if (!anyL) { l = b; anyL = true; } else l.Encapsulate(b); }
                    else { if (!anyR) { r = b; anyR = true; } else r.Encapsulate(b); }
                }
                if (anyL && anyR)
                {
                    left = new Vector3(l.center.x, l.center.y, l.max.z);
                    right = new Vector3(r.center.x, r.center.y, r.max.z);
                }
                else
                {
                    float half = all.extents.x * t.spread;
                    left = new Vector3(all.center.x - half, all.center.y, all.max.z);
                    right = new Vector3(all.center.x + half, all.center.y, all.max.z);
                }
            }
            else
            {
                float half = body.extents.x * t.spread, y = body.min.y + body.size.y * t.fallbackHeight;
                left = new Vector3(mid - half, y, body.max.z);
                right = new Vector3(mid + half, y, body.max.z);
            }
            Vector3 ahead = Vector3.forward * t.lensForward;   // car space: the car's own scale makes it world units
            SetLamp(_lamps[0], left + ahead, -t.spreadOut, t.tiltDown);
            SetLamp(_lamps[1], right + ahead, t.spreadOut, t.tiltDown);
        }

        private static void SetLamp(Lamp lamp, Vector3 local, float yaw, float tilt)
        {
            if (lamp == null || lamp.Light == null) return;
            lamp.Light.transform.localPosition = local;
            lamp.Light.transform.localRotation = Quaternion.Euler(tilt, yaw, 0f);
        }

        /// <summary>A renderer's box in the car's own space (its mesh's box through its own transform, so a turned car
        /// measures the same).</summary>
        private bool LocalBox(Renderer r, out Bounds box)
        {
            box = default;
            Bounds mb;
            Matrix4x4 m;
            if (r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null) { mb = mf.sharedMesh.bounds; m = transform.worldToLocalMatrix * r.transform.localToWorldMatrix; }
            else if (r is SkinnedMeshRenderer skinned && skinned.sharedMesh != null) { mb = skinned.sharedMesh.bounds; m = transform.worldToLocalMatrix * r.transform.localToWorldMatrix; }
            else return false;
            Vector3 c = mb.center, e = mb.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                if (i == 0) box = new Bounds(p, Vector3.zero); else box.Encapsulate(p);
            }
            return true;
        }
    }
}
