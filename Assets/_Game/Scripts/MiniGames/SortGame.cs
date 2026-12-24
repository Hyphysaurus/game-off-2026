using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The colour belt (D-0483), at either size: send each piece into the box of its colour, faster and faster. The rules are
    /// <see cref="SortRun"/>. Numbers, words, sounds: Resources/SortSettings. Lander: Shift Jam > Mini Games > Land Colour Belt
    /// (D-0483).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SortGame : MonoBehaviour, IInteractable
    {
        private const int Shapes = 3;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Left, near, right.")] private Transform[] boxes = new Transform[0];
        [SerializeField, Tooltip("Where a piece waits to be sorted, and where it comes onto the belt.")] private Transform front, back;
        [SerializeField, Tooltip("Each holds the three shapes as its children.")] private Transform[] pieces = new Transform[0];
        [SerializeField, Tooltip("By colour.")] private Material[] colours = new Material[0];
        [SerializeField, Tooltip("How much time is left: its x.")] private Transform clock;
        [SerializeField] private float clockWide = 5f;

        private SortSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private SortRun _run;
        private Interactor _asked;
        private Vector3[] _spot;
        private int[] _at = new int[SortRun.Ahead];
        private int _flies = -1, _last = -1, _spare;
        private Vector3 _from, _to;
        private float _fly;
        private bool _told;
        private Transform[] _pieceDots, _boxDots;   // D-0554: one, two or three dots for each colour, for those who cannot tell the colours apart

        private bool Playable => _s.on && boxes.Length == 3 && colours.Length == SortRun.Colours && pieces.Length == SortRun.Ahead + 1 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = SortSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _spot = new Vector3[SortRun.Ahead + 1]; for (int i = 0; i < _spot.Length; i++) _spot[i] = Vector3.Lerp(front.position, back.position, i / (float)SortRun.Ahead);
            _pieceDots = new Transform[pieces.Length]; for (int i = 0; i < pieces.Length; i++) _pieceDots[i] = Dots(pieces[i], 0.78f, 0.17f, true); _boxDots = new Transform[boxes.Length]; for (int i = 0; i < boxes.Length; i++) _boxDots[i] = Dots(boxes[i], 0.96f, 0.26f, false);
            _run = new SortRun(_s, 1); for (int i = 0; i < _at.Length; i++) _at[i] = i; _spare = SortRun.Ahead; Show(true);
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() { _hud.Destroy(); if (_white != null) Destroy(_white); }

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { Begin(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            Show(false); if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            // one press, one piece: the stick or key has to be let go, or go another way
            int box = k.Stick.x < -0.5f ? 0 : k.Stick.x > 0.5f ? 2 : k.Stick.y < -0.5f ? 1 : -1; bool fresh = box != _last; _last = box;
            SortRun.Event what = _run.Tick(Time.deltaTime, fresh ? box : -1); if (what == SortRun.Event.None) return;
            if (what == SortRun.Event.Swap) { _voice.Bad(_s.swapped); if (session.User != null) Toasts.ShowFor(session.User, _s.swap); return; }
            // the front piece flies off, the spare one comes on at the back
            if (_flies >= 0) Away(); _flies = _at[0]; _from = pieces[_flies].position; _to = what == SortRun.Event.Late ? _from - front.up * 2f : boxes[box].position + boxes[box].up * 1.2f; _fly = 0f; for (int i = 1; i < _at.Length; i++) _at[i - 1] = _at[i]; _at[_at.Length - 1] = _spare; _spare = _flies; pieces[_at[_at.Length - 1]].position = back.position; Dress();
            _voice.At(front).Judge(what == SortRun.Event.Right, _s.right, _s.wrong); if (_run.Sorted == _s.starPieces && what == SortRun.Event.Right && !Objectives.HasStar(_s.star)) { Objectives.AwardStar(_s.star); _voice.End(true, _s.win, _s.win); } Title(); if (_run.Over) Finish();
        }

        private void Begin() { _run = new SortRun(_s, System.Environment.TickCount); _told = false; _last = -2; if (_flies >= 0) Away(); Dress(); Show(true); Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Sorted, _run.Lives), _s.keys);
        private void Away() { pieces[_flies].gameObject.SetActive(false); _flies = -1; }
        /// <summary>The right shape and colour for every piece on the belt.</summary>
        private void Dress()
        {
            for (int i = 0; i < _at.Length; i++)
            {
                Transform p = pieces[_at[i]]; if (!p.gameObject.activeSelf) p.gameObject.SetActive(true); p.localScale = Vector3.one;
                for (int s = 0; s < Shapes; s++) { GameObject g = p.GetChild(s).gameObject; bool on = s == _run.Shape[i]; if (g.activeSelf != on) g.SetActive(on); if (on) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = colours[_run.Colour[i]]; }
                Count(_pieceDots[_at[i]], _run.Colour[i] + 1);
            }
        }

        private void Show(bool atOnce)
        {
            if (atOnce) Dress(); float go = atOnce ? 999f : 22f * Time.deltaTime; for (int i = 0; i < _at.Length; i++) pieces[_at[i]].position = Vector3.MoveTowards(pieces[_at[i]].position, _spot[i], go);
            if (_flies >= 0) { _fly += Time.deltaTime * 4.5f; Transform p = pieces[_flies]; p.position = Vector3.Lerp(_from, _to, _fly) + front.up * (Mathf.Sin(Mathf.Clamp01(_fly) * Mathf.PI) * 2.2f); p.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, _fly); if (_fly >= 1f) Away(); }
            Paint(); Vector3 c = clock.localScale; c.x = Mathf.Max(0.01f, clockWide * Mathf.Clamp01(_run.Left / _run.Whole)); clock.localScale = c;
        }
        /// <summary>A row of up to three white dots on something, for now all of them; on a piece they lie on a dark plate. Named "Dark": Paint
        /// leaves those as they are.</summary>
        private Transform Dots(Transform on, float high, float round, bool plate)
        {
            Transform row = new GameObject("Dots").transform; row.SetParent(on, false); row.localPosition = Vector3.up * high;
            Material white = _white != null ? _white : _white = new Material(clock.GetComponentInChildren<Renderer>().sharedMaterial) { name = "Belt dots", color = Color.white };
            Renderer Part(PrimitiveType kind, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = "Dark"; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(row, false); g.transform.localPosition = at; g.transform.localScale = size; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r; }
            Material dark = null; foreach (Renderer r in boxes[0].GetComponentsInChildren<Renderer>()) if (r.name == "Dark") { dark = r.sharedMaterial; break; }
            for (int i = 0; i < 3; i++) Part(PrimitiveType.Cylinder, new Vector3((i - 1) * round * 2.5f, 0.03f, 0f), new Vector3(round * 2f, 0.02f, round * 2f), white);
            if (plate) Part(PrimitiveType.Cube, Vector3.zero, new Vector3(round * 7.8f, 0.04f, round * 3f), dark);
            return row;
        }
        private Material _white;
        private static void Count(Transform row, int n) { for (int i = 0; i < 3; i++) { Transform d = row.GetChild(i); bool on = i < n; if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on); Vector3 at = d.localPosition; at.x = (i - (n - 1) * 0.5f) * d.localScale.x * 1.25f; d.localPosition = at; } }
        private void Paint() { for (int i = 0; i < boxes.Length; i++) { Count(_boxDots[i], _run.Box[i] + 1); Material m = colours[_run.Box[i]]; foreach (Renderer r in boxes[i].GetComponentsInChildren<Renderer>()) if (r.gameObject.name != "Dark" && r.sharedMaterial != m) r.sharedMaterial = m; } }

        private void Finish()
        {
            _told = true; _voice.Good(_s.done); MiniGameScores.Keep("belt", _run.Sorted); _hud.Show(Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Sorted, MiniGameScores.Best("belt")) : string.Format(_s.starHint, _run.Sorted, _s.starPieces), _s.againKeys); PlayLog.Tell("colour belt: " + _run.Sorted);
        }
        private void Stop() { _hud.Hide(); if (_run != null && !_told && _run.Sorted > 0) MiniGameScores.Keep("belt", _run.Sorted); _told = false; }
    }
}
