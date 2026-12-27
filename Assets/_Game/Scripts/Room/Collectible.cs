using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0293, a breadcrumb coin (Mario Odyssey's coins, DK Bananza's bananas). It spins and bobs; once this PC's player
    /// comes near (CollectibleSettings: a toy reach and a kid reach, sliding between them during a shift) it flies to the
    /// player, pops with a sound and a small puff of gold sparks, and the counter on the HUD (CollectibleHud) counts it.
    /// A collected coin stays collected on the save slot (SaveGame's seen list, "coin:trail:number"); New Game or another
    /// slot brings it back. It has no collider: the player is found by distance, and the coin sits on the Ignore Raycast
    /// layer, so aim, sight and the camera never stop on it. Its look (Settings > Model) is made when the scene starts.
    /// Placed by Shift Jam > Collectibles > Land Coins from Data/CollectibleTrails; never placed by hand.
    /// Nothing is collected online (the coins hide in a party: they are not shared), on the title, under the end card,
    /// during the credits or in Build Mode.
    /// D-0302, the finish: the ithappy coin's own material glows three times over in white (an emission map) with a mirror
    /// shine, so under the game's bloom each coin read as a bright yellow ball. Every coin now wears one toned copy of each
    /// of its model's materials (made once, shared by all the coins: the pack's material and its other users are left as
    /// they are): its colour warmed by Coin Tint, its glow cut to Coin Glow, its shine to Coin Shine (CollectibleSettings).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Collectible : MonoBehaviour
    {
        /// <summary>The start of every coin's name on the save slot's seen list.</summary>
        public const string KeyPrefix = "coin:";

        [SerializeField, Tooltip("The trail it belongs to (Data/CollectibleTrails). Part of its save name.")] private string trail = "";
        [SerializeField, Tooltip("Its number along the trail. Part of its save name.")] private int index;
        [SerializeField, Min(0.05f), Tooltip("Its size, world units (its widest side).")] private float size = 1.5f;

        private static readonly List<Collectible> All = new List<Collectible>();
        private static readonly HashSet<string> Saved = new HashSet<string>();
        private static int _savedSlot = -1, _savedVersion = -1;
        private static bool _listening;

        // What every coin needs to know this frame, worked out once by the first coin to ask.
        private static int _frame = -1;
        private static bool _online, _canCollect, _havePlayer;
        private static Vector3 _playerCentre;
        private static float _playerBottom, _playerTop, _playerRadius, _sizeShare;
        private static ShiftCharge _local;
        private static Shifter _localShifter;
        private static CharacterController _localCapsule;
        private static float _findAt;

        // The pop: one sound source and one spark puff for every coin.
        private static AudioSource _audio;
        private static int _streak;
        private static float _lastPickup = -10f;
        private static ParticleSystem _burst;
        private static Material _burstMaterial;
        private static bool _warnedNoModel;
        // D-0302: the toned copy of each of the model's materials, shared by every coin.
        private static readonly Dictionary<Material, Material> Toned = new Dictionary<Material, Material>();
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private const string SparkMaterial = "FX/BoxDust";   // the dust puff's see-through material (as DriftCues)

        private string _id;
        private bool _gem;                // D-0341: a life-size gem (only the kid collects it); else a toy coin
        private bool _ghost;              // D-0341: shown as out of reach at this size (still, smaller, no glow)
        private Renderer[] _looks;
        private MaterialPropertyBlock _block;
        private Transform _pivot;    // spins and bobs; holds the model
        private bool _collected, _flying;
        private float _flyT, _phase;
        private float _restUntil;         // D-0616: unseen and far off, it does nothing until then
        private const float Rest = 0.25f;
        private Vector3 _flyFrom;

        /// <summary>A coin was just collected (the HUD's counter pops).</summary>
        public static event System.Action Picked;

        /// <summary>Coins in the loaded scenes.</summary>
        public static int Count => All.Count;

        /// <summary>D-0341: toy coins and life-size gems, each kind's collected and total in the loaded scenes.</summary>
        public static int CoinsGot { get { int n = 0; foreach (Collectible c in All) if (!c._gem && c._collected) n++; return n; } }
        public static int CoinsTotal { get { int n = 0; foreach (Collectible c in All) if (!c._gem) n++; return n; } }
        public static int GemsGot { get { int n = 0; foreach (Collectible c in All) if (c._gem && c._collected) n++; return n; } }
        public static int GemsTotal { get { int n = 0; foreach (Collectible c in All) if (c._gem) n++; return n; } }

        /// <summary>D-0341: 0 at toy size, 1 at kid size, in between mid-shift (the HUD dims the kind it cannot take).</summary>
        public static float PlayerSizeShare => _sizeShare;

        /// <summary>Of those, the ones collected on this save slot.</summary>
        public static int CollectedCount
        {
            get { int n = 0; foreach (Collectible c in All) if (c._collected) n++; return n; }
        }

        /// <summary>Its name on the save slot's seen list, without the "coin:" in front.</summary>
        public string Id => trail + ":" + index;
        /// <summary>Its size, world units.</summary>
        public float Size => size;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear(); Saved.Clear();
            _savedSlot = _savedVersion = -1; _listening = false;
            _frame = -1; _local = null; _localShifter = null; _localCapsule = null; _findAt = 0f;
            _audio = null; _streak = 0; _lastPickup = -10f; _burst = null; _burstMaterial = null; _warnedNoModel = false;
            Toned.Clear();
            Picked = null;
        }

        /// <summary>Land Coins sets a coin up with this (its trail, its number along it, its size).</summary>
        public void Setup(string trailName, int order, float worldSize)
        {
            trail = trailName ?? "";
            index = order;
            size = Mathf.Max(0.05f, worldSize);
        }

        // ------------------------------------------------------------------ life

        private void Awake()
        {
            _id = Id;
            CollectibleSettings s = CollectibleSettings.Load();
            _phase = index * s.waveStep;
            _pivot = new GameObject("Pivot").transform;
            _pivot.gameObject.layer = gameObject.layer;
            _pivot.SetParent(transform, false);
            _gem = s.splitBySize && size >= s.lifeSizeFrom;   // D-0341
            BuildModel(s);
            _looks = _pivot.GetComponentsInChildren<Renderer>(true);
            if (_gem) Tint(s, false);
        }

        /// <summary>D-0341: a gem wears its blue; a ghost (the other size's piece) loses its glow.</summary>
        private void Tint(CollectibleSettings s, bool ghost)
        {
            if (_looks == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (Renderer r in _looks)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(_block);
                if (_gem) { _block.SetColor(BaseColorId, s.gemTint); _block.SetColor(ColorId, s.gemTint); }
                _block.SetColor(EmissionId, ghost ? Color.black : (_gem ? s.gemTint * s.gemGlow : Color.black));
                if (!ghost && !_gem) { r.SetPropertyBlock(null); continue; }   // a coin in reach: its own toned look
                r.SetPropertyBlock(_block);
            }
        }

        private void OnEnable()
        {
            All.Add(this);
            if (!_listening) { SaveGame.Changed += OnSaveChanged; _listening = true; }
            ApplySaved();
        }

        private void OnDisable() => All.Remove(this);

        /// <summary>A slot was picked, cleared (New Game) or a coin marked: every coin shows what the slot holds now.</summary>
        private static void OnSaveChanged()
        {
            _savedVersion = -1;
            foreach (Collectible c in All) c.ApplySaved();
        }

        /// <summary>Collected on this slot: hidden. Not (New Game, another slot): back where it was.</summary>
        private void ApplySaved()
        {
            if (_pivot == null) return;
            bool got = IsSaved(_id);
            if (got && !_collected)
            {
                _collected = true; _flying = false;
                _pivot.gameObject.SetActive(false);
            }
            else if (!got && _collected)
            {
                _collected = false; _flying = false;
                _pivot.localPosition = Vector3.zero;
                _pivot.localScale = Vector3.one;
                _pivot.gameObject.SetActive(!_online);
            }
        }

        private static bool IsSaved(string id)
        {
            if (!Application.isPlaying || Application.isBatchMode) return false;
            int slot = SaveGame.Slot;
            if (slot != _savedSlot || SaveGame.SeenVersion != _savedVersion)
            {
                SaveGame.CopySeenIds(slot, KeyPrefix, Saved);
                _savedSlot = slot; _savedVersion = SaveGame.SeenVersion;
            }
            return Saved.Contains(id);
        }

        private void Update()
        {
            if (!_flying && Time.unscaledTime < _restUntil && !Seen) return;
            Look();
            if (_collected || _pivot == null) return;
            bool show = !_online;
            if (_pivot.gameObject.activeSelf != show) _pivot.gameObject.SetActive(show);
            if (!show) { _flying = false; return; }

            CollectibleSettings s = CollectibleSettings.Load();
            if (_flying) { Fly(s); return; }

            // Idle: spin, and bob a little, each coin a step behind the one before it.
            float t = Time.time + _phase;
            // D-0341: the other size's piece stays where it is, still and smaller, without its glow
            bool reachable = !s.splitBySize || (_gem ? _sizeShare >= 0.99f : _sizeShare <= 0.01f);
            bool ghost = s.splitBySize && (_gem ? _sizeShare < 0.5f : _sizeShare >= 0.5f);
            if (ghost != _ghost) { _ghost = ghost; Tint(s, ghost); _pivot.localScale = Vector3.one * (ghost ? s.ghostScale : 1f); }
            if (ghost) { _pivot.position = transform.position; _restUntil = Time.unscaledTime + Rest; return; }
            _pivot.localRotation = Quaternion.Euler(0f, t * s.spinDegrees, 0f);
            _pivot.position = transform.position + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / s.bobSeconds) * s.bobShare * size);
            if (!_canCollect || !_havePlayer || !reachable) return;

            float reach = Reach(_pivot.position) - size * 0.5f;
            Settle(s, reach);
            if (reach <= Mathf.Lerp(s.toyPickup, s.kidPickup, _sizeShare)) Collect(s);
            else if (reach <= Mathf.Lerp(s.toyMagnet, s.kidMagnet, _sizeShare) * PrizePerks.MagnetFactor) { _flying = true; _flyT = 0f; _flyFrom = _pivot.position; }   // D-0320: the chest monster on show pulls coins from further
        }

        /// <summary>On some camera's picture (or casting a shadow in it).</summary>
        private bool Seen => _looks != null && _looks.Length > 0 && _looks[0] != null && _looks[0].isVisible;

        /// <summary>D-0616: hundreds of coins, a few near. One too far to be reached in a rest's time takes it, unless it is seen.</summary>
        private void Settle(CollectibleSettings s, float reach)
        {
            float near = Mathf.Max(s.toyMagnet, s.kidMagnet) * PrizePerks.MagnetFactor;
            if (reach > near + s.restBeyond) _restUntil = Time.unscaledTime + Rest;
        }

        /// <summary>Pulled in: it speeds up toward the player, shrinking a little and spinning faster, then pops.</summary>
        private void Fly(CollectibleSettings s)
        {
            if (!_canCollect) { Land(); return; }   // the title or a card came up mid-flight: back to its spot
            _flyT += Time.deltaTime / Mathf.Max(0.02f, s.flySeconds);
            float k = Mathf.Clamp01(_flyT);
            Vector3 target = _havePlayer ? Nearest(_pivot.position) : _flyFrom;
            _pivot.position = Vector3.LerpUnclamped(_flyFrom, target, k * k);
            _pivot.localScale = Vector3.one * Mathf.Lerp(1f, s.flyShrink, k);
            _pivot.localRotation = Quaternion.Euler(0f, (Time.time + _phase) * s.spinDegrees * 3f, 0f);
            if (_flyT >= 1f) Collect(s);
        }

        private void Land()
        {
            _flying = false;
            _pivot.localPosition = Vector3.zero;
            _pivot.localScale = Vector3.one;
        }

        private void Collect(CollectibleSettings s)
        {
            _collected = true; _flying = false;
            Vector3 at = _pivot.position;
            _pivot.gameObject.SetActive(false);
            _pivot.localPosition = Vector3.zero;
            _pivot.localScale = Vector3.one;
            SaveGame.MarkSeen(SaveGame.Slot, KeyPrefix + _id);   // raises SaveGame.Changed: every coin reads the slot again
            Burst(at, s);
            Sound(s, _gem);
            Picked?.Invoke();
        }

        // ------------------------------------------------------------------ the player

        /// <summary>Once a frame: online or not, may coins be collected now, and where this PC's player's body is.</summary>
        private static void Look()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            _online = NetSession.InParty;
            _canCollect = Application.isPlaying && !Application.isBatchMode && !_online && !TitleMenu.IsOpen
                && !GameFlow.ShowingCard && !CreditsRoll.Blocking && GameMode.Current != GameMode.Mode.Build;
            _havePlayer = _canCollect && FindPlayer();
        }

        /// <summary>This PC's player (its shift charge has a HUD), looked for at most once a second while unknown; then its
        /// body as an upright column: the capsule in use (the first-person body's, or its own), else its feet and scale.</summary>
        private static bool FindPlayer()
        {
            if (_local == null || !_local.HasHud)
            {
                _local = null;
                if (Time.unscaledTime < _findAt) return false;
                _findAt = Time.unscaledTime + 1f;
                foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
                    if (c != null && c.HasHud) { _local = c; break; }
                if (_local == null) return false;
                _localShifter = _local.GetComponent<Shifter>();
                _localCapsule = _local.GetComponent<CharacterController>();
            }

            CharacterController capsule = null;
            FirstPersonMode fp = FirstPersonMode.Active;
            if (fp != null && fp.Body != null) capsule = fp.Body.Capsule;
            if (capsule == null || !capsule.enabled) capsule = _localCapsule;
            if (capsule != null && capsule.enabled)
            {
                Bounds b = capsule.bounds;
                _playerCentre = b.center; _playerBottom = b.min.y; _playerTop = b.max.y;
                _playerRadius = Mathf.Min(b.extents.x, b.extents.z);
            }
            else
            {
                // No capsule on (a seat, a ride): its feet and its scale stand in.
                float scale = _localShifter != null ? _localShifter.Scale : 1f;
                Vector3 feet = _local.transform.position;
                _playerCentre = feet + Vector3.up * scale; _playerBottom = feet.y; _playerTop = feet.y + 2f * scale;
                _playerRadius = 0.3f * scale;
            }
            _sizeShare = SizeShare(_localShifter);
            return true;
        }

        /// <summary>0 at toy size, 1 at kid size, in between during a shift.</summary>
        private static float SizeShare(Shifter shifter)
        {
            if (shifter == null || shifter.Settings == null) return 0f;
            float toy = shifter.ScaleOf(ShiftSize.Toy), kid = shifter.ScaleOf(ShiftSize.Kid);
            return Mathf.Approximately(toy, kid) ? 0f : Mathf.Clamp01(Mathf.InverseLerp(toy, kid, shifter.Scale));
        }

        /// <summary>The point of the player's body column nearest <paramref name="p"/>.</summary>
        private static Vector3 Nearest(Vector3 p) => new Vector3(_playerCentre.x, Mathf.Clamp(p.y, _playerBottom, _playerTop), _playerCentre.z);

        /// <summary>How far <paramref name="p"/> is from the player's body (its side, not its middle): 0 touching it.</summary>
        private static float Reach(Vector3 p)
        {
            Vector2 flat = new Vector2(p.x - _playerCentre.x, p.z - _playerCentre.z);
            float side = Mathf.Max(0f, flat.magnitude - _playerRadius);
            float up = p.y - Mathf.Clamp(p.y, _playerBottom, _playerTop);
            return Mathf.Sqrt(side * side + up * up);
        }

        // ------------------------------------------------------------------ the look

        /// <summary>The model from the settings under the pivot: its own scripts (ithappy's spin, bob and pulse) and colliders
        /// taken off, on this coin's layer, stood on its edge, sized to Size and centred on the pivot.</summary>
        private void BuildModel(CollectibleSettings s)
        {
            GameObject model;
            GameObject source = _gem && s.gemModel != null ? s.gemModel : s.model;   // D-0341
            if (source != null) model = Instantiate(source, _pivot);
            else
            {
                if (!_warnedNoModel) { Debug.LogWarning("COINS CollectibleSettings has no Model: plain gold discs stand in. Run Shift Jam > Collectibles > Land Coins."); _warnedNoModel = true; }
                model = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                model.transform.SetParent(_pivot, false);
                model.transform.localScale = new Vector3(1f, 0.08f, 1f);
                var r = model.GetComponent<Renderer>();
                if (r != null)
                {
                    Material m = r.material;   // its own copy
                    if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, s.burstColour);
                    if (m.HasProperty(ColorId)) m.SetColor(ColorId, s.burstColour);
                }
            }
            model.name = "Model";
            foreach (MonoBehaviour mb in model.GetComponentsInChildren<MonoBehaviour>(true)) { mb.enabled = false; Destroy(mb); }
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            if (source != null && !_gem && s.toneDown) ToneDown(model, s);

            Transform mt = model.transform;
            if (!Measure(mt, out Bounds b)) return;
            if (s.autoStand && b.size.y < b.size.x && b.size.y < b.size.z) mt.localRotation = Quaternion.Euler(90f, 0f, 0f) * mt.localRotation;
            mt.localRotation = Quaternion.Euler(s.modelTurn) * mt.localRotation;
            Measure(mt, out b);
            float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (big > 1e-5f) mt.localScale *= size / big;
            Measure(mt, out b);
            mt.position += _pivot.position - b.center;
        }

        /// <summary>D-0302: every renderer of the model wears the toned copy of its materials (made the first time one is
        /// met, then shared).</summary>
        private static void ToneDown(GameObject model, CollectibleSettings s)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (!Toned.TryGetValue(mats[i], out Material toned) || toned == null)
                    {
                        toned = MakeToned(mats[i], s);
                        Toned[mats[i]] = toned;
                    }
                    mats[i] = toned; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>A copy of <paramref name="source"/>: its colour times Coin Tint, its glow Coin Tint times Coin Glow (the
        /// emission map kept, so the face's pattern still reads; no glow at 0), its shine Coin Shine.</summary>
        private static Material MakeToned(Material source, CollectibleSettings s)
        {
            var m = new Material(source) { name = source.name + " (coin, toned)" };
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, source.GetColor(BaseColorId) * s.coinTint);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, source.GetColor(ColorId) * s.coinTint);
            if (m.HasProperty(EmissionColorId))
            {
                Color glow = s.coinTint * s.coinGlow;
                glow.a = 1f;
                m.SetColor(EmissionColorId, glow);   // black at 0: no keyword is switched (a build strips variants no material uses)
            }
            if (m.HasProperty(SmoothnessId)) m.SetFloat(SmoothnessId, s.coinShine);
            if (m.HasProperty(GlossinessId)) m.SetFloat(GlossinessId, s.coinShine);
            return m;
        }

        /// <summary>All the model's renderers' bounds together (world). False when it has none.</summary>
        private static bool Measure(Transform t, out Bounds all)
        {
            all = default;
            bool any = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
            }
            return any;
        }

        // ------------------------------------------------------------------ the pop

        /// <summary>A coin's sound: Pickup Sound a little higher for each coin of a quick streak, else the UI's fallback.</summary>
        private static void Sound(CollectibleSettings s, bool gem = false)
        {
            float now = Time.unscaledTime;
            _streak = now - _lastPickup <= s.streakGap ? Mathf.Min(_streak + 1, s.streakMax) : 0;
            _lastPickup = now;
            CourseSounds.Cue cue = gem && s.gemSound.clip != null ? s.gemSound : s.pickupSound;   // D-0364: the blue gem its own
            if (cue.clip == null || cue.volume <= 0f) { UiAudio.Play(s.fallbackSound); return; }
            if (_audio == null)
            {
                var go = new GameObject("Coin Audio");
                DontDestroyOnLoad(go);
                _audio = go.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            _audio.pitch = 1f + _streak * s.streakPitch + Random.Range(-cue.pitchSpread, cue.pitchSpread);
            _audio.PlayOneShot(cue.clip, cue.volume);
        }

        /// <summary>A small puff of gold sparks at <paramref name="at"/>, sized to this coin.</summary>
        private void Burst(Vector3 at, CollectibleSettings s) => BurstAt(at, s, size);

        /// <summary>D-0317: a bonus coin (BonusCoin) arriving: the same pop, sound and HUD swell as a coin of the trails.</summary>
        internal static void PopLoose(Vector3 at, float worldSize)
        {
            CollectibleSettings s = CollectibleSettings.Load();
            BurstAt(at, s, worldSize);
            Sound(s);   // a bonus coin is a coin
            Picked?.Invoke();
        }

        /// <summary>D-0317: a coin's model under <paramref name="pivot"/>, as a coin of the trails wears it.</summary>
        internal static void BuildLoose(Transform pivot, float worldSize, int layer)
        {
            CollectibleSettings s = CollectibleSettings.Load();
            GameObject model = s.model != null ? Instantiate(s.model, pivot) : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            if (s.model == null) { model.transform.SetParent(pivot, false); model.transform.localScale = new Vector3(1f, 0.08f, 1f); }
            model.name = "Model";
            foreach (MonoBehaviour mb in model.GetComponentsInChildren<MonoBehaviour>(true)) { mb.enabled = false; Destroy(mb); }
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            if (s.model != null && s.toneDown) ToneDown(model, s);
            Transform mt = model.transform;
            if (!Measure(mt, out Bounds b)) return;
            if (s.autoStand && b.size.y < b.size.x && b.size.y < b.size.z) mt.localRotation = Quaternion.Euler(90f, 0f, 0f) * mt.localRotation;
            mt.localRotation = Quaternion.Euler(s.modelTurn) * mt.localRotation;
            Measure(mt, out b);
            float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (big > 1e-5f) mt.localScale *= worldSize / big;
            Measure(mt, out b);
            mt.position += pivot.position - b.center;
        }

        private static void BurstAt(Vector3 at, CollectibleSettings s, float size)
        {
            if (s.burstCount <= 0) return;
            if (_burst == null) MakeBurst();
            ParticleSystem.MainModule main = _burst.main;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.1f, size * 0.25f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(size * 1.2f, size * 3f);
            main.gravityModifier = s.burstGravityPerSize * size;
            main.startColor = s.burstColour;
            ParticleSystem.ShapeModule shape = _burst.shape;
            shape.radius = size * 0.3f;
            _burst.transform.position = at;
            _burst.Emit(s.burstCount);
        }

        /// <summary>The one spark system every coin shares (kept across scene loads), on the dust puff's material.</summary>
        private static void MakeBurst()
        {
            var go = new GameObject("Coin Sparks");
            DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystem.SizeOverLifetimeModule shrink = ps.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = SparkMaterialFor();
            ps.Play();
            _burst = ps;
        }

        /// <summary>A copy of the dust puff's material (URP Particles/Unlit) with a soft round dot; without it, the UI's
        /// default material (always in a build).</summary>
        private static Material SparkMaterialFor()
        {
            if (_burstMaterial != null) return _burstMaterial;
            var source = Resources.Load<Material>(SparkMaterial);
            if (source == null) return _burstMaterial = UnityEngine.UI.Graphic.defaultGraphicMaterial;
            Texture2D dot = Dot();
            _burstMaterial = new Material(source) { name = "Coin Sparks" };
            if (_burstMaterial.HasProperty(BaseMapId)) _burstMaterial.SetTexture(BaseMapId, dot);
            if (_burstMaterial.HasProperty(MainTexId)) _burstMaterial.SetTexture(MainTexId, dot);
            if (_burstMaterial.HasProperty(BaseColorId)) _burstMaterial.SetColor(BaseColorId, Color.white);
            if (_burstMaterial.HasProperty(ColorId)) _burstMaterial.SetColor(ColorId, Color.white);
            return _burstMaterial;
        }

        /// <summary>A small white dot, solid in the middle and fading to nothing at its edge.</summary>
        private static Texture2D Dot()
        {
            const int n = 16;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Coin Spark Dot", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            float mid = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - mid) * (x - mid) + (y - mid) * (y - mid)) / mid;
                    byte a = (byte)(Mathf.Clamp01(1f - d * d) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // ------------------------------------------------------------------ the editor

        /// <summary>A gold ring where the coin is, so the landed coins show in the Scene view before Play.</summary>
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, size * 0.5f);
        }
    }
}
