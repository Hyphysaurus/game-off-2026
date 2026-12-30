using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0570 (jam feedback, 23 Dec: "lag at life size"). A lamp drew the shadows of everything in its reach, through walls and
    /// floors: the playroom's reaches 520, so all three storeys, six times over (once for each side it shines to). Measured as the
    /// kid in the kitchen: 12,900 shadows drawn a frame. Now every lamp and every thing knows its room (the zone boxes) and
    /// - a lamp draws the shadows of what stands in its own room, and of what moves;
    /// - a lamp in a room that is neither the player's nor next to it draws none (walls are between, nobody sees them);
    /// - the sun draws what is out of doors, the house's own walls and roofs, and what moves;
    /// - at life size a room's smallest things (a brick, a soldier: smaller than Small, about a hand's width to the kid) draw none.
    /// The light itself is untouched: only who casts. A torch that is carried shines anywhere and keeps everything.
    /// It works through URP's rendering layers (layers 8 to 30 here; 0 to 2 are the game's others). One for the whole game, made
    /// before the first scene; it reads a scene once as it loads and then costs next to nothing. OFF SWITCH: On.
    /// </summary>
    public sealed class RoomShadows : MonoBehaviour
    {
        /// <summary>Off: every lamp draws every shadow in its reach, as before.</summary>
        public const bool On = true;
        private const int First = 8, MostRooms = 10, Outside = 10, MovingLayer = 30;   // two layers a room: its things, its small things
        private const float Small = 5f, Pokes = 3f, NextDoor = 50f, LookEvery = 0.25f, NewEvery = 0.5f;
        private const uint Moving = 1u << MovingLayer;

        private sealed class Lamp { public Light light; public UniversalAdditionalLightData data; public LightShadows own; public int rooms; public bool sun, carried, off; }

        private static RoomShadows _instance;
        private readonly List<(string id, Bounds box)> _boxes = new List<(string, Bounds)>();
        private readonly List<string> _names = new List<string>();
        private readonly List<Lamp> _lamps = new List<Lamp>();
        private readonly HashSet<int> _roots = new HashSet<int>();
        private readonly List<GameObject> _rootList = new List<GameObject>();
        private readonly List<Renderer> _few = new List<Renderer>();
        private Transform _player;
        private Shifter _shifter;
        private float _lookAt, _newAt;
        private bool _kid, _knowsSize;
        private int _here = -1;
        private bool _paused;

        /// <summary>For a check of what it saves: true = every lamp draws everything in its reach again.</summary>
        public static bool Paused { get; set; }
        /// <summary>For PerfCheck: at work in a hidden run too.</summary>
        internal static bool InBatch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            if (!On || _instance != null || (Application.isBatchMode && !InBatch)) return;
            var go = new GameObject("Room Shadows (D-0570)");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RoomShadows>();
            // not "== Single": the scene the game starts with comes as neither, in the editor and in a build (D-0616: it never worked in the house)
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene scene, LoadSceneMode mode) { if (_instance != null && mode != LoadSceneMode.Additive) _instance.StartCoroutine(_instance.Learn(scene)); }

        /// <summary>Which rooms (bits) hold or touch this box; the outside too when it pokes out of all of them.</summary>
        private int RoomsOf(Bounds b)
        {
            int rooms = 0; bool within = false;
            for (int i = 0; i < _boxes.Count; i++)
            {
                Bounds r = _boxes[i].box;
                if (!r.Intersects(b)) continue;
                rooms |= 1 << _names.IndexOf(_boxes[i].id);
                r.Expand(Pokes * 2f);
                if (r.Contains(b.min) && r.Contains(b.max)) within = true;
            }
            return within ? rooms : rooms | 1 << Outside;
        }

        private static uint Things(int rooms) { uint m = 0; for (int i = 0; i <= Outside; i++) if ((rooms & 1 << i) != 0) m |= 1u << (First + i * 2); return m; }
        private static uint Smalls(int rooms) => Things(rooms) << 1;

        /// <summary>A scene just loaded: a frame later (its rooms' boxes have reported by then) everything in it learns its room.</summary>
        private System.Collections.IEnumerator Learn(Scene scene)
        {
            _lamps.Clear(); _boxes.Clear(); _names.Clear(); _roots.Clear(); _here = -1; _player = null; _knowsSize = false;
            yield return null;
            if (!scene.isLoaded || UniversalRenderPipeline.asset == null || !UniversalRenderPipeline.asset.useRenderingLayers) yield break;
            ZoneBox.Rooms(scene.handle, _boxes);
            foreach (var b in _boxes) if (!_names.Contains(b.id) && _names.Count < MostRooms) _names.Add(b.id);
            _boxes.RemoveAll(b => !_names.Contains(b.id));
            if (_names.Count == 0) yield break;   // the Raceway, the Stadium: one big place, left as it is
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r.gameObject.scene != scene) continue;
                if (Moves(r)) { r.renderingLayerMask |= Moving; continue; }
                Bounds b = r.bounds; int rooms = RoomsOf(b); Vector3 s = b.size;
                r.renderingLayerMask |= Mathf.Max(s.x, Mathf.Max(s.y, s.z)) < Small ? Smalls(rooms) : Things(rooms);
            }
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.shadows == LightShadows.None || l.gameObject.scene != scene) continue;
                bool sun = l.type == LightType.Directional;
                var lamp = new Lamp { light = l, data = l.GetUniversalAdditionalLightData(), own = l.shadows, sun = sun, carried = !sun && l.GetComponentInParent<Flashlight>(true) != null };
                lamp.rooms = sun ? 1 << Outside : RoomsOf(new Bounds(l.transform.position, Vector3.one * 0.1f));
                _lamps.Add(lamp);
            }
            scene.GetRootGameObjects(_rootList);
            foreach (GameObject g in _rootList) _roots.Add(g.GetInstanceID());
            _lookAt = _newAt = 0f;
        }

        /// <summary>Things that get about: figures, animals, cars, loose toys, doors.</summary>
        private static bool Moves(Renderer r)
        {
            if (r is SkinnedMeshRenderer || r is TrailRenderer || r is LineRenderer) return true;
            var body = r.GetComponentInParent<Rigidbody>(true);
            if (body != null && !body.isKinematic) return true;
            return r.GetComponentInParent<CharacterController>(true) != null || r.GetComponentInParent<Animator>(true) != null || r.GetComponentInParent<HouseDoor>(true) != null;
        }

        private void Update()
        {
            if (_lamps.Count == 0) return;
            if (Paused != _paused) { _paused = Paused; if (_paused) GiveBack(); else _knowsSize = false; }
            if (_paused) return;
            float now = Time.unscaledTime;
            if (now >= _newAt) { _newAt = now + NewEvery; Newcomers(); }
            if (_player == null)
            {
                if (now < _lookAt) return;
                _lookAt = now + LookEvery;
                GameObject p = GameObject.Find("Player");
                if (p == null) return;
                _player = p.transform; _shifter = p.GetComponent<Shifter>(); _knowsSize = false;
            }
            bool kid = _shifter != null && _shifter.Size == ShiftSize.Kid;
            if (now < _lookAt && kid == _kid && _knowsSize) return;
            _lookAt = now + LookEvery;
            bool size = !_knowsSize || kid != _kid;
            _kid = kid; _knowsSize = true;
            Vector3 at = ZoneBox.PointOf(_player);
            int here = 0;
            for (int i = 0; i < _boxes.Count; i++) if (_boxes[i].box.SqrDistance(at) < NextDoor * NextDoor) here |= 1 << _names.IndexOf(_boxes[i].id);
            here |= 1 << Outside;   // the garden's lamps are few and far between
            if (!size && here == _here) return;
            _here = here;
            for (int i = 0; i < _lamps.Count; i++)
            {
                Lamp l = _lamps[i];
                if (l.light == null || l.data == null) continue;
                if (size && !l.carried)
                {
                    uint mask = Moving | Things(l.rooms) | (kid ? 0u : Smalls(l.rooms));
                    l.data.customShadowLayers = true;
                    l.data.shadowRenderingLayers = mask;
                }
                bool off = !l.sun && !l.carried && (l.rooms & here) == 0;
                if (off == l.off) continue;
                if (off) l.own = l.light.shadows;   // whatever the game has made of it meanwhile
                l.off = off;
                l.light.shadows = off ? LightShadows.None : l.own;
            }
        }

        private void GiveBack()
        {
            foreach (Lamp l in _lamps)
            {
                if (l.light == null || l.data == null) continue;
                if (!l.carried) l.data.customShadowLayers = false;
                if (l.off) { l.off = false; l.light.shadows = l.own; }
            }
        }

        /// <summary>What it knows now, for a check: rooms, lamps, lamps that draw none.</summary>
        public static string Report()
        {
            if (_instance == null) return "none";
            int off = 0; string rooms = "";
            foreach (Lamp l in _instance._lamps) if (l.off) off++;
            for (int i = 0; i < _instance._names.Count; i++) rooms += (rooms.Length > 0 ? ", " : "") + _instance._names[i] + ((_instance._here & 1 << i) != 0 ? "*" : "");
            return _instance._boxes.Count + " boxes of " + rooms + "; " + _instance._lamps.Count + " lamps with shadows, " + off + " quiet; kid " + _instance._kid + (_instance._paused ? "; PAUSED" : "");
        }

        /// <summary>What has come into the scene since (a dropped gun, a monster) and what the player wears or holds now: it moves.</summary>
        private void Newcomers()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded) return;
            scene.GetRootGameObjects(_rootList);
            for (int i = 0; i < _rootList.Count; i++) if (_roots.Add(_rootList[i].GetInstanceID())) Stamp(_rootList[i]);
            if (_player != null) Stamp(_player.gameObject);
        }

        private void Stamp(GameObject g)
        {
            g.GetComponentsInChildren(true, _few);
            for (int i = 0; i < _few.Count; i++) if ((_few[i].renderingLayerMask & Moving) == 0) _few[i].renderingLayerMask |= Moving;
        }
    }
}
