using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0570 (the jam page: "players don't know where to go next at the start"): a small pink pixel arrow bobbing over the place
    /// where the current step happens (Objectives.CurrentTarget), at the screen's edge and turned towards it while it is out of
    /// sight. Through the first steps (ObjectiveSet > First Steps) it comes Arrow After seconds into a step; later only with the
    /// stall nudge, for a while. It goes once the player is there (the thing's own prompt takes over) and while the thing is in the
    /// hands: then it shows what the step wants of it (Objectives.CurrentGoal). Never over menus, cards, the opening or the letters'
    /// hallway. One for the whole game, built in code, nothing made per frame. OFF SWITCH: ObjectiveSet > Arrow On.
    /// </summary>
    public sealed class StepPointer : MonoBehaviour
    {
        private const int Sorting = 30;            // under the objective card (35)
        private const float Pixel = 3f, Over = 34f, Bob = 7f, BobsPerSecond = 1.6f, EdgeRoom = 90f, Fade = 0.25f;
        private static readonly string[] Rows =
        {
            "...ooooo...",
            "...opppo...",
            "...opppo...",
            "...opppo...",
            "ooooPPPoooo",
            "opppPPPpppo",
            ".opppPpppo.",
            "..opppppo..",
            "...opppo...",
            "....opo....",
            ".....o.....",
        };

        private static StepPointer _instance;
        private static Sprite _sprite;
        private RectTransform _canvasRt, _arrow;
        private CanvasGroup _group;
        private ObjectiveStep _step;
        private Transform _of;
        private Bounds _box;
        private float _on, _until = float.NegativeInfinity, _boxAt;
        private bool _stepsHere;
        private int _scene = -1;
        private Transform _player;
        private Shifter _shifter;
        private Interactor _hands;
        private float _findAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make()
        {
            if (_instance != null || Application.isBatchMode) return;
            var go = new GameObject("Step Pointer (D-0570)");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<StepPointer>();
            _instance.Build();
        }

        /// <summary>The arrow shows for this long from now (the stall nudge).</summary>
        public static void Show(float seconds) { if (_instance != null) _instance._until = Mathf.Max(_instance._until, Time.unscaledTime + seconds); }

        private void Build()
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform));
            canvas.transform.SetParent(transform, false);
            _group = PixelKit.MakeCanvas(canvas, Sorting);
            _group.alpha = 0f;
            _canvasRt = (RectTransform)canvas.transform;
            _arrow = BuildUiKit.Rect("Arrow", _canvasRt, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(Rows[0].Length, Rows.Length) * Pixel);
            var img = _arrow.gameObject.AddComponent<Image>();
            img.sprite = Picture();
            img.raycastTarget = false;
        }

        private static Sprite Picture()
        {
            if (_sprite != null) return _sprite;
            int w = Rows[0].Length, h = Rows.Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = Rows[y][x];
                    px[(h - 1 - y) * w + x] = c == 'o' ? (Color32)PixelKit.Ink : c == 'p' ? (Color32)PixelKit.Pink : c == 'P' ? (Color32)PixelKit.Cream : new Color32(255, 255, 255, 0);
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "StepPointer", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            _sprite.hideFlags = HideFlags.DontSave;
            return _sprite;
        }

        private static bool Quiet() =>
            PauseMenu.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen || Opening.Playing || GameMode.Current == GameMode.Mode.Build
            || TeamMatch.Running || FlatZone.Current != null || StickerChart.IsOpen || StarGot.TakesScreen || GunSnatch.CameraBusy;

        private void LateUpdate()
        {
            ObjectiveSet set = Objectives.Set;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.handle != _scene) { _scene = scene.handle; _stepsHere = Objectives.StepsIn(scene.name); _step = null; _player = null; }
            ObjectiveStep step = _stepsHere && set.arrowOn && Objectives.Live ? Objectives.Current : null;
            if (step != _step) { _step = step; _on = 0f; _of = null; if (!Objectives.AtStart) _until = float.NegativeInfinity; }
            bool quiet = step == null || Quiet();
            if (!quiet) _on += dt;
            bool want = !quiet && (now < _until || (Objectives.AtStart && _on >= set.arrowAfter));
            Vector2 at = default; float turn = 0f;
            if (want) want = Place(now, out at, out turn);
            _group.alpha = Mathf.MoveTowards(_group.alpha, want ? 1f : 0f, dt / Fade);
            if (!want) return;
            _arrow.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            _arrow.localRotation = Quaternion.Euler(0f, 0f, turn);
        }

        /// <summary>Where on the canvas the arrow's tip goes and how it is turned; false: nothing to point at, or the player is there.</summary>
        private bool Place(float now, out Vector2 at, out float turn)
        {
            at = default; turn = 0f;
            if (_player == null)
            {
                if (now < _findAt) return false;
                _findAt = now + 0.5f;
                GameObject p = GameObject.Find("Player");
                if (p == null) return false;
                _player = p.transform; _shifter = p.GetComponent<Shifter>(); _hands = p.GetComponent<Interactor>();
            }
            Transform of = Objectives.CurrentTarget;
            if (of == null) return false;
            Grabbable held = Grabbable.HeldBy(_player.gameObject);
            if (held != null && (held.transform == of || held.transform.IsChildOf(of) || of.IsChildOf(held.transform))) { Transform goal = Objectives.CurrentGoal; if (goal != null) of = goal; }
            if (of != _of || now >= _boxAt) { _of = of; _boxAt = now + 0.5f; _box = BoxOf(of); }

            Camera cam = Camera.main;
            if (cam == null) return false;
            // there: the thing's own prompt speaks now
            float scale = _shifter != null ? _shifter.Scale : 1f;
            if (_box.SqrDistance(_player.position + Vector3.up * scale) < 4f * scale * scale) return false;
            if (_hands != null && _hands.Target is Component near && near != null && (near.transform == of || near.transform.IsChildOf(of) || of.IsChildOf(near.transform))) return false;

            Vector2 size = _canvasRt.rect.size;
            Vector3 v = cam.WorldToViewportPoint(new Vector3(_box.center.x, _box.max.y, _box.center.z));
            var spot = new Vector2(v.x * size.x, v.y * size.y);
            if (v.z > cam.nearClipPlane && spot.x > EdgeRoom && spot.x < size.x - EdgeRoom && spot.y > EdgeRoom && spot.y < size.y - EdgeRoom - Over)
            {
                at = spot + Vector2.up * (Over + Mathf.Sin(now * BobsPerSecond * Mathf.PI * 2f) * Bob);
                return true;
            }
            // out of sight: at the screen's edge, turned towards it (an eighth of a turn at a time)
            Vector3 local = cam.transform.InverseTransformPoint(_box.center);
            var way = new Vector2(local.x, local.y);
            if (local.z < 0f) way.y = Mathf.Min(way.y, -Mathf.Abs(way.x) * 0.3f);   // behind: down there, to its side
            if (way.sqrMagnitude < 1e-4f) way = Vector2.down;
            way.Normalize();
            Vector2 half = size * 0.5f - new Vector2(EdgeRoom, EdgeRoom);
            float reach = Mathf.Min(half.x / Mathf.Max(1e-3f, Mathf.Abs(way.x)), half.y / Mathf.Max(1e-3f, Mathf.Abs(way.y)));
            turn = Mathf.Round((Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 90f) / 45f) * 45f;
            at = size * 0.5f + way * (reach + Mathf.Sin(now * BobsPerSecond * Mathf.PI * 2f) * Bob);
            return true;
        }

        private static Bounds BoxOf(Transform t)
        {
            Bounds b = default; bool any = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            if (any) return b;
            foreach (Collider c in t.GetComponentsInChildren<Collider>()) { if (any) b.Encapsulate(c.bounds); else { b = c.bounds; any = true; } }
            return any ? b : new Bounds(t.position, Vector3.zero);
        }
    }
}
