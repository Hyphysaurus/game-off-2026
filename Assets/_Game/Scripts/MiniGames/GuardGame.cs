using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Toy guard (D-0533), at either size: posts beside the road stop the blocks that walk to the castle. The rules are
    /// <see cref="GuardRun"/>. Posts, waves, words, sounds: Resources/GuardSettings. Lander: Shift Jam > Mini Games > Land Toy Guard
    /// (D-0533).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class GuardGame : MonoBehaviour, IInteractable
    {
        /// <summary>So many of each post, block and shot lie ready.</summary>
        public const int PostCopies = 14, ShotCopies = 12;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left cell, on the board; x to the right, z away.")] private Transform corner;
        [SerializeField, Tooltip("Copies of the first post, then of the second, and so on; pivots under them, looking along +z.")] private Transform[] posts = new Transform[0];
        [SerializeField, Tooltip("GuardRun.MostBlocks of the first kind, then of the second, and so on.")] private Transform[] blocks = new Transform[0];
        [SerializeField, Tooltip("One over each block: stretched along x, full is 1.")] private Transform[] bars = new Transform[0];
        [SerializeField, Tooltip("A thin piece along z, one long.")] private Transform[] shots = new Transform[0];
        [SerializeField, Tooltip("Balls, one for each burst.")] private Transform[] bursts = new Transform[0];
        [SerializeField, Tooltip("Round the cell that is pointed at, and as wide as the chosen post reaches (1 = a cell).")] private Transform cursor, reach;
        [SerializeField] private float cell = 1.6f;

        private GuardSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private GuardRun _run;
        private Interactor _asked;
        private Transform[] _on;
        private float[] _shotFor, _burstFor;
        private int[] _used;
        private int _at, _post, _coins, _wave, _lives;
        private bool _told;

        private int Kinds => blocks.Length / GuardRun.MostBlocks;
        private bool Playable => _s.on && _s.posts.Length > 0 && posts.Length == _s.posts.Length * PostCopies && Kinds >= 3 && bars.Length == GuardRun.MostBlocks && shots.Length == ShotCopies && bursts.Length == ShotCopies && (!NetSession.InParty || _s.online);

        private void Awake() { _s = GuardSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _on = new Transform[GuardRun.Wide * GuardRun.Deep]; _shotFor = new float[shots.Length]; _burstFor = new float[bursts.Length]; _used = new int[_s.posts.Length]; Away(); }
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
            int was = _at; if (k.Step != Vector2Int.zero) _at = Mathf.Clamp(_at % GuardRun.Wide + k.Step.x, 0, GuardRun.Wide - 1) + Mathf.Clamp(_at / GuardRun.Wide + k.Step.y, 0, GuardRun.Deep - 1) * GuardRun.Wide; bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } bool fresh = was != _at; if (k.Alt) { _post = (_post + 1) % _s.posts.Length; fresh = true; } if (fresh) { Point(); Title(); }
            if (k.Confirm || (k.Click && on)) Build(); GuardRun.Event what = _run.Tick(Time.deltaTime); Show();
            if (_run.Fell > 0) _voice.Play(_s.gone); if (_run.Shots.Count > 0) _voice.Play(_s.posts[_run.Shots[0].Post].splash > 0f ? _s.boom : _s.shot);
            switch (what) { case GuardRun.Event.Wave: _voice.Play(_s.wave); break; case GuardRun.Event.Hurt: _voice.Bad(_s.hurt); break; case GuardRun.Event.Won: case GuardRun.Event.Lost: Finish(); return; }
            if (_coins != _run.Coins || _wave != _run.Wave || _lives != _run.Lives) Title();
        }

        private Vector3 Place(Vector2 c) => new Vector3(c.x * cell, 0f, c.y * cell);
        private int Pointed(Vector2 pixels) { Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1; Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / cell; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.z); return x < 0 || y < 0 || x >= GuardRun.Wide || y >= GuardRun.Deep ? -1 : y * GuardRun.Wide + x; }
        private void Point()
        {
            Vector3 p = Place(GuardRun.Cell(_at)); p.y = cursor.localPosition.y; cursor.localPosition = p; bool free = !_run.OnRoad[_at]; reach.gameObject.SetActive(free); if (!free) return; int post = _run.Post[_at] >= 0 ? _run.Post[_at] : _post; p.y = reach.localPosition.y; reach.localPosition = p; float r = _s.posts[post].range * 2f * cell; reach.localScale = new Vector3(r, reach.localScale.y, r);
        }

        private void Build()
        {
            GuardRun.Event what = _used[_post] >= PostCopies && _run.Post[_at] < 0 ? GuardRun.Event.Wrong : _run.Build(_at, _post); if (what == GuardRun.Event.Wrong) { _voice.At(cursor).Bad(_s.wrong); return; } _voice.At(cursor).Play(_s.build);
            if (what == GuardRun.Event.Built) { Transform t = posts[_post * PostCopies + _used[_post]++]; t.gameObject.SetActive(true); t.localPosition = Place(GuardRun.Cell(_at)); t.localRotation = Quaternion.Euler(0f, 180f, 0f); _on[_at] = t; } _on[_at].localScale = Vector3.one * (0.85f + 0.15f * _run.Level[_at]); Point(); Title();
        }

        private void Show()
        {
            for (int i = 0; i < GuardRun.MostBlocks; i++)
            {
                GuardRun.Block b = _run.Blocks[i]; for (int k = 0; k < Kinds; k++) { Transform t = blocks[k * GuardRun.MostBlocks + i]; bool on = b.On && b.Kind == k; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue; t.localPosition = Place(b.At) + Vector3.up * (Mathf.Abs(Mathf.Sin(b.Far * Mathf.PI * 1.5f)) * 0.16f); }
                bool hurt = b.On && b.Health < b.Full; if (bars[i].gameObject.activeSelf != hurt) bars[i].gameObject.SetActive(hurt); if (hurt) { bars[i].localPosition = Place(b.At) + Vector3.up * (b.Kind == 2 ? 1.75f : 1.35f); bars[i].localScale = new Vector3(Mathf.Clamp01(b.Health / b.Full), 1f, 1f); }
            }
            foreach (GuardRun.Shot s in _run.Shots)
            {
                Vector3 from = Place(GuardRun.Cell(s.Cell)) + Vector3.up * 0.9f, to = Place(s.To) + Vector3.up * 0.5f; if (_on[s.Cell] != null) _on[s.Cell].localRotation = Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.z - from.z));
                int n = Free(_shotFor); shots[n].gameObject.SetActive(true); shots[n].localPosition = from; shots[n].localRotation = Quaternion.LookRotation(to - from); shots[n].localScale = new Vector3(1f, 1f, (to - from).magnitude); _shotFor[n] = 0.07f; float splash = _s.posts[s.Post].splash; if (splash <= 0f) continue; n = Free(_burstFor); bursts[n].gameObject.SetActive(true); bursts[n].localPosition = to; bursts[n].localScale = Vector3.one * (splash * 2f * cell); _burstFor[n] = 0.16f;
            }
            Fade(_shotFor, shots); Fade(_burstFor, bursts);
        }
        private static int Free(float[] left) { int best = 0; for (int i = 1; i < left.Length; i++) if (left[i] < left[best]) best = i; return best; }
        private static void Fade(float[] left, Transform[] all) { for (int i = 0; i < left.Length; i++) if (left[i] > 0f && (left[i] -= Time.deltaTime) <= 0f) all[i].gameObject.SetActive(false); }

        private void Begin() { Away(); _run = new GuardRun(_s); _told = false; _post = 0; _at = 3 * GuardRun.Wide + 4; cursor.gameObject.SetActive(true); Point(); Title(); }
        private void Title() { _coins = _run.Coins; _wave = _run.Wave; _lives = _run.Lives; _hud.Show(string.Format(_s.title, Mathf.Min(_run.Wave + 1, _s.waves), _s.waves, _run.Coins, _run.Lives, _run.Post[_at] >= 0 ? _s.posts[_run.Post[_at]].name + " +" : _s.posts[_post].name, _run.Price(_at, _post)), _s.keys); }
        private void Away()
        {
            foreach (Transform[] all in new[] { posts, blocks, bars, shots, bursts }) foreach (Transform t in all) if (t != null) t.gameObject.SetActive(false); if (cursor != null) cursor.gameObject.SetActive(false); if (reach != null) reach.gameObject.SetActive(false); if (_on == null) return; System.Array.Clear(_on, 0, _on.Length); System.Array.Clear(_used, 0, _used.Length); System.Array.Clear(_shotFor, 0, _shotFor.Length); System.Array.Clear(_burstFor, 0, _burstFor.Length);
        }

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); reach.gameObject.SetActive(false); bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("guard", _run.Wave * 100 + _run.Lives); _hud.Show(won ? string.Format(_s.won, _s.waves) : string.Format(_s.lost, _run.Wave + 1, _s.waves), _s.againKeys); PlayLog.Tell("toy guard: " + _run.Wave + " waves, castle " + _run.Lives);
        }
        private void Stop() { _hud.Hide(); bool was = _run != null; _run = null; _told = false; if (was) Away(); }
    }
}
