using Playtest;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Twin tiles (D-0531), at either size: take two tiles alike that are free, until none is left. The rules are <see cref="TwinRun"/>.
    /// Words, sounds: Resources/TwinSettings. Lander: Shift Jam > Mini Games > Land Twin Tiles (D-0531).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TwinGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The tiles in the order of TwinRun.Place; x to the right, z away, pivots under them.")] private Transform[] tiles = new Transform[0];
        [SerializeField] private MeshRenderer[] bodies = new MeshRenderer[0];
        [SerializeField] private TMP_Text[] faces = new TMP_Text[0];
        [SerializeField, Tooltip("A free tile, one that is not, the one that is held.")] private Material free, blocked, held;
        [SerializeField, Tooltip("Lies round the tile that is pointed at.")] private Transform cursor;
        [SerializeField] private Vector3 step = new Vector3(1.6f, 0.55f, 2.1f);
        [SerializeField] private string signs = "ABCDEFGHKMRS";
        [SerializeField] private Color[] colours = new Color[0];

        private TwinSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TwinRun _run;
        private Interactor _asked;
        private int _at;
        private bool _told;

        private bool Playable => _s.on && tiles.Length == TwinRun.Tiles && bodies.Length == tiles.Length && faces.Length == tiles.Length && signs.Length >= TwinRun.Kinds && colours.Length >= TwinRun.Kinds && (!NetSession.InParty || _s.online);

        private void Awake() { _s = TwinSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) Lay(new TwinRun(_s, 4)); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            int was = _at; if (k.Step != Vector2Int.zero) Step(k.Step); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } if (was != _at) Point(); if (!k.Confirm && !(k.Click && on)) return;
            TwinRun.Event what = _run.Choose(_at); switch (what)
            {
                case TwinRun.Event.Take: case TwinRun.Event.Drop: _voice.Play(_s.take); break;
                case TwinRun.Event.Pair: _voice.Good(_s.pair); break;
                case TwinRun.Event.Blocked: _voice.At(cursor).Bad(_s.wrong); break;
                case TwinRun.Event.Dealt: _voice.Play(_s.deal); break;
                case TwinRun.Event.Won: case TwinRun.Event.Lost: Lay(_run); Finish(); return;
                default: return;
            }
            Lay(_run); if (_run.Gone[_at]) Near(); Point(); Title();
        }

        private void Point() { Vector3 p = tiles[_at].localPosition; cursor.localPosition = p; }
        /// <summary>The tile is gone: to the nearest free one.</summary>
        private void Near() { Vector3 from = tiles[_at].localPosition; float best = float.MaxValue; for (int i = 0; i < tiles.Length; i++) { if (!_run.Free(i)) continue; float d = (tiles[i].localPosition - from).sqrMagnitude; if (d < best) { best = d; _at = i; } } }
        private void Step(Vector2Int way)
        {
            Vector3 from = tiles[_at].localPosition; Vector2 to = ((Vector2)way).normalized; float best = float.MaxValue; int next = _at; for (int i = 0; i < tiles.Length; i++) { if (i == _at || !_run.Free(i)) continue; Vector3 l = tiles[i].localPosition - from; var d = new Vector2(l.x, l.z); float along = Vector2.Dot(d, to), side = Mathf.Abs(Vector2.Dot(d, new Vector2(to.y, -to.x))); if (along < 0.5f || side > along * 4f) continue; float cost = along + side * 1.8f; if (cost < best) { best = cost; next = i; } } _at = next;
        }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); Transform board = tiles[0].parent; Vector3 first = tiles[0].localPosition;
            for (int z = TwinRun.Layers.Length - 1; z >= 0; z--) { if (!new Plane(board.up, board.TransformPoint(Vector3.up * (first.y + (z + 1) * step.y))).Raycast(ray, out float far)) continue; Vector3 p = board.InverseTransformPoint(ray.GetPoint(far)) - first; int i = TwinRun.TileAt(new Vector3Int(Mathf.RoundToInt(p.x / step.x), Mathf.RoundToInt(p.z / step.z), z)); if (i >= 0 && !_run.Gone[i]) return i; }
            return -1;
        }

        private void Begin() { _run = new TwinRun(_s, System.Environment.TickCount); _told = false; _at = 0; for (int i = 0; i < tiles.Length; i++) if (_run.Free(i)) { _at = i; break; } cursor.gameObject.SetActive(true); Lay(_run); Point(); Title(); }
        private void Lay(TwinRun r) => Lay(r, tiles, bodies, faces, free, blocked, held, signs, colours);
        public static void Lay(TwinRun r, Transform[] tiles, MeshRenderer[] bodies, TMP_Text[] faces, Material free, Material blocked, Material held, string signs, Color[] colours)
        {
            for (int i = 0; i < tiles.Length; i++) { bool on = !r.Gone[i]; if (tiles[i].gameObject.activeSelf != on) tiles[i].gameObject.SetActive(on); if (!on) continue; bool open = r.Free(i); bodies[i].sharedMaterial = i == r.Held ? held : open ? free : blocked; faces[i].text = signs[r.Kind[i]].ToString(); Color c = colours[r.Kind[i]]; faces[i].color = open ? c : Color.Lerp(c, new Color(0.35f, 0.35f, 0.35f), 0.35f); }
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Left, _run.Deals), _s.keys);

        private void Finish() { _told = true; cursor.gameObject.SetActive(false); bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("twins", TwinRun.Tiles - _run.Left); _hud.Show(won ? _s.won : string.Format(_s.lost, _run.Left), _s.againKeys); PlayLog.Tell("twin tiles: " + _run.Left + " left"); }
        private void Stop() { _hud.Hide(); if (_run != null && !_told) PlayLog.Tell("twin tiles: left with " + _run.Left); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); }
    }
}
