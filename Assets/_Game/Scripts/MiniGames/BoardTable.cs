using System.Collections.Generic;
using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The chess and checkers board on the living room floor (D-0422), played at both sizes on the same pieces.
    /// LIFE SIZE: E by the board sits down to it (MiniGameSession: a framed view from the light side); pick a piece, then the
    /// square, with keys, pad or mouse. THE TOY walks on the board: E at a light piece takes hold of it and drags it along, the
    /// squares it may go to light up, and E puts it down. Either way the computer answers with the dark pieces. The game on the
    /// board stays as it is when the player walks off and can be finished at the other size.
    /// GAMES: chess, checkmate in one (a gold star for the first solved), checkers. The clock beside the board
    /// (BoardSwitch) and the Q key change the game.
    /// It knows no rules: an <see cref="IBoardGame"/> holds them, and after every move the pieces are simply brought in line
    /// with what the game says stands where (<see cref="Match"/>), which covers takes, castling, queening and taking back.
    /// Numbers, words and sounds: Resources/BoardTableSettings. Lander: Shift Jam > Mini Games > Land Board Table (D-0422).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BoardTable : MonoBehaviour, IInteractable
    {
        private sealed class Piece { public int kind; public Transform body; public Collider[] solid; public Sequence move; }

        [SerializeField] private MiniGameSession session;
        [SerializeField, Tooltip("The life-size view, from the light side.")] private Transform view;
        [SerializeField, Tooltip("The middle of square a1; its x runs along the near row, its z away, its y up off the squares.")] private Transform corner;
        [SerializeField, Tooltip("One square, in the corner's own units.")] private float square = 2.174f;
        [SerializeField, Tooltip("Light pawn, knight, bishop, rook, queen, king.")] private GameObject[] lightPieces = new GameObject[6];
        [SerializeField] private GameObject[] darkPieces = new GameObject[6];
        [SerializeField] private GameObject lightChecker, darkChecker;
        [SerializeField, Tooltip("The checkers' scale in the corner's own units (their pack is in metres).")] private float checkerScale = 39.5f;
        [SerializeField, Tooltip("A see-through flat colour; each lit square sets its own.")] private Material glow;

        private BoardTableSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private IBoardGame[] _games;
        private IBoardGame _game;
        private int _index;
        private Transform _pieces, _lights;
        private readonly Piece[] _on = new Piece[64];
        private readonly List<Piece> _taken = new List<Piece>(), _spare = new List<Piece>(), _loose = new List<Piece>();
        private readonly List<int> _targets = new List<int>(32);
        private readonly MeshRenderer[] _tiles = new MeshRenderer[64];
        private readonly int[] _tileShown = new int[64];
        private MaterialPropertyBlock _paint;
        private int _cursor = 12, _chosen = -1, _lastFrom = -1, _lastTo = -1;
        private bool _thinking, _over, _wrong;
        private float _busyUntil, _thinkFrom;
        private Interactor _asked, _toy;       // asked: who pressed E; toy: who drags the chosen piece
        private Interactor _player;            // who gets the words when nobody sits here
        private string _hudShown;
        private string[] _pickWords, _sitWords, _switchWords;

        public bool Playable => _s != null && _s.on && (!NetSession.InParty || _s.online);
        private bool Moving => Time.time < _busyUntil;

        private void Awake()
        {
            _s = BoardTableSettings.Load();
            Build();
        }

        private void OnEnable() { if (session != null) session.Ended += OnEnded; }
        private void OnDisable()
        {
            if (session != null) session.Ended -= OnEnded;
            _toy = null; _asked = null;
            _hud.Hide();
            if (_game != null) { Drop(false); Match(-1, -1, true); }
        }
        private void OnDestroy() => _hud.Destroy();

        /// <summary>Makes the games and sets the first one up (also used for the lander's picture, outside play).</summary>
        public void Build()
        {
            if (_games != null) return;
            if (_s == null) _s = BoardTableSettings.Load();
            _voice = new MiniGameVoice(gameObject);
            int seed = System.Environment.TickCount;
            _games = new IBoardGame[]
            {
                new ChessBoard(_s.chess, _s.chessDepth, _s.chessSlack, seed),
                new ChessPuzzles(_s.puzzle, _s.puzzles),
                new CheckersBoard(_s.checkers, _s.checkersDepth, _s.checkersSlack, seed + 1),
            };
            _sitWords = new string[_games.Length]; _switchWords = new string[_games.Length];
            for (int i = 0; i < _games.Length; i++)
            {
                _sitWords[i] = string.Format(_s.sitPrompt, _games[i].Title);
                _switchWords[i] = string.Format(_s.switchPrompt, _games[(i + 1) % _games.Length].Title);
            }
            _pickWords = new string[7];
            for (int i = 0; i < 6; i++) _pickWords[i] = string.Format(_s.pickPrompt, _s.pieceNames[i]);
            _pickWords[6] = string.Format(_s.pickPrompt, _s.checkerName);
            _pieces = Holder("Pieces (run time)"); _lights = Holder("Lit squares (run time)");
            _paint = new MaterialPropertyBlock();
            Mesh quad = Quad();
            for (int i = 0; i < 64; i++)
            {
                var go = new GameObject("Square " + ChessRules.Name(i), typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(_lights, false);
                go.transform.localPosition = Spot(i) + Vector3.up * 0.03f;
                go.transform.localScale = Vector3.one * (square * 0.96f);
                go.GetComponent<MeshFilter>().sharedMesh = quad;
                _tiles[i] = go.GetComponent<MeshRenderer>();
                _tiles[i].sharedMaterial = glow;
                _tiles[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _tiles[i].enabled = false;
            }
            Open(0, true);
        }

        private Transform Holder(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(corner, false);
            return t;
        }

        private static Mesh Quad()
        {
            var m = new Mesh { name = "Lit square" };
            m.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            m.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return m;
        }

        // ------------------------------------------------------------------------------------------------ E

        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || _game == null) return "";
            if (session != null && session.Active) return "";
            if (who.Shifter.Size == ShiftSize.Kid) return _toy == null ? _sitWords[_index] : "";
            if (Moving || _thinking) return "";
            if (_over) return _s.againPrompt;
            if (_toy == who) { int at = Under(_chosen); return at >= 0 && _targets.Contains(at) ? _s.placePrompt : _game.MustGoOn >= 0 ? "" : _s.backPrompt; }
            if (_toy != null) return "";
            int near = NearestTo(who.transform);
            return near < 0 ? "" : _pickWords[_game is CheckersBoard ? 6 : Mathf.Abs(_game[near]) - 1];
        }

        public void Interact(Interactor who) => _asked = who;   // done from Update, outside the input callback

        private void Answer(Interactor who)
        {
            if (PromptFor(who).Length == 0) return;
            _player = who;
            if (who.Shifter.Size == ShiftSize.Kid)
            {
                if (session == null || !session.Begin(who, view, _s.fieldOfView, true)) return;
                if (_over) Open(_index, false);
                _hudShown = null;
                PlayLog.Tell("board: sat down to " + _game.Title);
                return;
            }
            if (_over) { Open(_index, false); return; }
            if (_toy == who)
            {
                int at = Under(_chosen);
                if (at >= 0 && _targets.Contains(at)) { int from = _chosen; _toy = null; PlayerMoves(from, at); }
                else Drop(true);
                return;
            }
            int near = NearestTo(who.transform);
            if (near >= 0) { _toy = who; Choose(near); }
        }

        /// <summary>The next game on the board (the clock, or Q while sitting).</summary>
        public void NextGame(Interactor who)
        {
            if (!Playable || _game == null || Moving) return;
            _player = who;
            Open((_index + 1) % _games.Length, false);
            if (who != null && (session == null || !session.Active)) Toasts.ShowFor(who, _index == 1 ? _s.puzzleTitle : _game.Title);
        }

        public string SwitchPromptFor(Interactor who) =>
            Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !Moving && _toy == null && (session == null || !session.Active) ? _switchWords[_index] : "";

        // ------------------------------------------------------------------------------------------------ the turn

        private void Update()
        {
            if (_game == null) return;
            if (_asked != null) { Interactor who = _asked; _asked = null; Answer(who); }
            if (session != null && session.Active) Sitting();
            if (_toy != null) Dragging();
            if (_wrong && !Moving)   // a wrong answer to a puzzle goes back
            {
                _wrong = false;
                _game.TakeBack();
                _lastFrom = _lastTo = -1;
                Match(-1, -1, false);
            }
            if (!_over && !_wrong && !Moving) Computer();
            Paint();
            Words();
        }

        private void Computer()
        {
            if (_game.PlayersTurn) return;
            if (!Playable) return;
            if (!_thinking) { _thinking = true; _thinkFrom = Time.time; _game.BeginThinking(); }
            if (!_game.Think(_s.thinkPerFrame, out int from, out int to) || Time.time - _thinkFrom < _s.thinkAtLeast) return;
            _thinking = false;
            Move(from, to);
        }

        private void PlayerMoves(int from, int to)
        {
            _chosen = -1; _targets.Clear();
            Move(from, to);
            if (_game.TakesBack && _game.Over != BoardEnd.Won)
            {
                _wrong = true; _over = false;
                _busyUntil += 0.7f;
                _voice.End(false, _s.lose, _s.lose);
                Tell(_s.puzzleWrong, ToastKind.Refused);
                return;
            }
            // a double jump: the same piece is still in hand
            if (_game.MustGoOn >= 0 && _game.PlayersTurn) Choose(_game.MustGoOn);
        }

        private void Move(int from, int to)
        {
            _game.Play(from, to);
            _lastFrom = from; _lastTo = to; _cursor = _game.PlayersTurn ? _cursor : to;
            Match(from, to, false);
            BoardEnd end = _game.Over;
            if (end == BoardEnd.None || (_game.TakesBack && end != BoardEnd.Won)) return;
            _over = true;
            PlayLog.Tell("board: " + _game.Title + " ended, " + end);
            if (_game.TakesBack)
            {
                _voice.End(true, _s.win, _s.win);
                Tell(_s.puzzleSolved, ToastKind.Got);
                Objectives.AwardStar(_s.puzzleStar);
                return;
            }
            _voice.End(end == BoardEnd.Won, _s.win, _s.lose);
            Tell(string.Format(end == BoardEnd.Won ? _s.won : end == BoardEnd.Lost ? _s.lost : _s.draw, _game.Title), end == BoardEnd.Won ? ToastKind.Got : ToastKind.Tip);
            if (end == BoardEnd.Won) MiniGameRewards.CoinsOnce("board" + _index, _s.winCoins);
        }

        private void Tell(string words, ToastKind kind) { if (_player != null) Toasts.ShowFor(_player, words, kind); }

        private void Open(int index, bool atOnce)
        {
            _toy = null; _chosen = -1; _targets.Clear();
            _index = index; _game = _games[index];
            _game.Restart();
            _thinking = _over = _wrong = false;
            _lastFrom = _lastTo = -1;
            Match(-1, -1, atOnce);
            if (!atOnce && _voice != null) _voice.Play(_s.pick);
        }

        // ------------------------------------------------------------------------------------------------ choosing

        private void Choose(int at)
        {
            _chosen = at; _cursor = at;
            _game.Targets(at, _targets);
            foreach (Collider c in _on[at].solid) if (c != null) c.enabled = false;   // in hand it must not push whoever holds it
            _voice.Play(_s.pick);
        }

        /// <summary>The chosen piece goes back to its square.</summary>
        private void Drop(bool sound)
        {
            int at = _chosen;
            _chosen = -1; _toy = null; _targets.Clear();
            if (at < 0 || _on[at] == null) return;
            Slide(_on[at], Spot(at), 0f, 0.2f);
            if (sound) _voice.Good(_s.place, 0.6f);
        }

        private void Sitting()
        {
            MiniGameInput k = session.Read;
            if (k.Back)
            {
                if (_chosen >= 0 && _game.MustGoOn < 0) Drop(true);
                else session.End();
                return;
            }
            if (k.Alt && !Moving && !_thinking) { NextGame(session.User); _hudShown = null; return; }
            if (k.Step != Vector2Int.zero)
            {
                int x = Mathf.Clamp((_cursor & 7) + k.Step.x, 0, 7), y = Mathf.Clamp((_cursor >> 3) + k.Step.y, 0, 7);
                _cursor = y * 8 + x;
            }
            bool press = k.Confirm;
            if (k.HasPointer && (k.PointerMoved || k.Click) && Pointed(k.Pointer, out int at)) { _cursor = at; press |= k.Click; }
            if (!press || Moving || _thinking || _wrong) return;
            if (_over) { Open(_index, false); return; }
            if (!_game.PlayersTurn) return;
            if (_chosen >= 0 && _targets.Contains(_cursor)) { PlayerMoves(_chosen, _cursor); return; }
            if (_chosen >= 0 && _game.MustGoOn >= 0) { _voice.Good(_s.place, 0.4f, 0.7f); return; }
            bool same = _cursor == _chosen;
            if (_chosen >= 0) Drop(same);
            if (!same && _game[_cursor] > 0 && _game.CanMove(_cursor)) Choose(_cursor);
            else if (!same) _voice.Good(_s.place, 0.4f, 0.7f);
        }

        private bool Pointed(Vector2 pixels, out int at)
        {
            at = -1;
            Ray ray = session.View.ScreenPointToRay(pixels);
            if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return false;
            at = SquareAt(corner.InverseTransformPoint(ray.GetPoint(far)));
            return at >= 0;
        }

        // ------------------------------------------------------------------------------------------------ the toy

        private void Dragging()
        {
            Shifter size = _toy != null ? _toy.Shifter : null;
            Vector3 at = size != null ? corner.InverseTransformPoint(_toy.transform.position) : Vector3.zero;
            float edge = square * 2f;
            bool gone = size == null || !_toy.isActiveAndEnabled || size.Shifting || size.Size != ShiftSize.Toy || _chosen < 0 ||
                        at.x < -edge || at.z < -edge || at.x > square * 7f + edge || at.z > square * 7f + edge || Mathf.Abs(at.y) > square * 2f;
            if (gone) { Drop(true); return; }
            Piece p = _on[_chosen];
            Vector3 ahead = corner.InverseTransformDirection(_toy.transform.forward); ahead.y = 0f;
            Vector3 want = at + ahead.normalized * (square * _s.dragAhead);
            want.x = Mathf.Clamp(want.x, 0f, square * 7f); want.z = Mathf.Clamp(want.z, 0f, square * 7f); want.y = 0.12f;
            if (p.move != null && p.move.IsActive()) p.move.Kill();
            p.body.localPosition = Vector3.Lerp(p.body.localPosition, want, 1f - Mathf.Exp(-14f * Time.deltaTime));
            _cursor = Mathf.Max(0, SquareAt(p.body.localPosition));
        }

        /// <summary>The square the chosen piece is over now.</summary>
        private int Under(int chosen) => chosen < 0 || _on[chosen] == null ? -1 : SquareAt(_on[chosen].body.localPosition);

        /// <summary>The light piece in front of the toy that can move, or -1.</summary>
        private int NearestTo(Transform toy)
        {
            if (!_game.PlayersTurn) return -1;
            Vector3 at = corner.InverseTransformPoint(toy.position + toy.forward * (0.5f * square * corner.lossyScale.x * 0.5f));
            if (Mathf.Abs(at.y) > square) return -1;
            int best = -1; float nearest = square * 0.95f;
            for (int i = 0; i < 64; i++)
            {
                if (_game[i] <= 0) continue;
                Vector3 d = Spot(i) - at; d.y = 0f;
                if (d.magnitude < nearest && _game.CanMove(i)) { nearest = d.magnitude; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------------------------------------ the pieces

        private Vector3 Spot(int at) => new Vector3((at & 7) * square, 0f, (at >> 3) * square);

        private int SquareAt(Vector3 local)
        {
            int x = Mathf.RoundToInt(local.x / square), y = Mathf.RoundToInt(local.z / square);
            return x < 0 || x > 7 || y < 0 || y > 7 ? -1 : y * 8 + x;
        }

        /// <summary>Brings the pieces in line with the game: the moved one slides, whatever else is out of place finds its
        /// square (a castled rook, a piece taken back), and what has no square any more goes beside the board.</summary>
        private void Match(int from, int to, bool atOnce)
        {
            if (!Application.isPlaying) atOnce = true;   // the lander's pictures
            float seconds = atOnce ? 0f : _s.slideSeconds;
            bool tookOne = false;
            if (from >= 0 && _on[from] != null)
            {
                Piece p = _on[from]; _on[from] = null;
                if (_on[to] != null) { Take(_on[to], seconds); tookOne = true; }
                _on[to] = p;
                Slide(p, Spot(to), _s.lift * square, seconds);
                if (p.kind != Kind(to))   // a pawn that became a queen, a checker that became a king
                {
                    Piece now = Spare(Kind(to));
                    now.body.localPosition = p.body.localPosition;
                    Put(p);
                    _on[to] = now;
                    Slide(now, Spot(to), _s.lift * square, seconds);
                }
            }
            _loose.Clear();
            for (int i = 0; i < 64; i++) if (_on[i] != null && _on[i].kind != Kind(i)) { _loose.Add(_on[i]); _on[i] = null; }
            for (int i = 0; i < 64; i++)
            {
                int kind = Kind(i);
                if (kind == 0) continue;
                if (_on[i] == null) { _on[i] = From(_loose, kind) ?? From(_taken, kind) ?? Spare(kind); Slide(_on[i], Spot(i), _s.lift * square, seconds); }
                else if (from < 0) Slide(_on[i], Spot(i), 0f, seconds);
            }
            foreach (Piece p in _loose) { Take(p, seconds); tookOne = true; }
            _loose.Clear();
            if (from < 0) { foreach (Piece p in _taken) Put(p); _taken.Clear(); }   // a new game clears the sides
            _busyUntil = Time.time + seconds + (atOnce ? 0f : 0.05f);
            if (atOnce) return;
            if (from >= 0) _voice.Good(_s.place);
            if (tookOne) _voice.Play(_s.take);
        }

        /// <summary>A piece's kind: the game's own number, checkers apart from chess pieces.</summary>
        private int Kind(int at) { int v = _game[at]; return v == 0 ? 0 : _game is CheckersBoard ? v + (v > 0 ? 10 : -10) : v; }

        private static Piece From(List<Piece> list, int kind)
        {
            for (int i = list.Count - 1; i >= 0; i--) if (list[i].kind == kind) { Piece p = list[i]; list.RemoveAt(i); return p; }
            return null;
        }

        private Piece Spare(int kind)
        {
            Piece p = From(_spare, kind);
            if (p == null) p = Make(kind);
            p.body.gameObject.SetActive(true);
            return p;
        }

        private void Put(Piece p)
        {
            if (p.move != null && p.move.IsActive()) p.move.Kill();
            p.body.gameObject.SetActive(false);
            _spare.Add(p);
        }

        private Piece Make(int kind)
        {
            int size = Mathf.Abs(kind);
            var root = new GameObject("Piece " + kind).transform;
            root.SetParent(_pieces, false);
            if (size < 10)
            {
                GameObject go = Instantiate((kind > 0 ? lightPieces : darkPieces)[size - 1], root);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.Euler(0f, kind > 0 ? 0f : 180f, 0f);
                go.transform.localScale = Vector3.one;
                // a slim post instead of the model's wide foot: the toy walks between two pieces side by side
                Bounds b = go.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                foreach (Collider c in go.GetComponentsInChildren<Collider>()) { c.enabled = false; if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }
                var post = root.gameObject.AddComponent<CapsuleCollider>();
                post.height = b.size.y; post.center = Vector3.up * (b.size.y * 0.5f); post.radius = Mathf.Min(b.size.x, b.size.z) * 0.3f;
            }
            else
            {
                GameObject what = kind > 0 ? lightChecker : darkChecker;
                float tall = 0f;
                for (int i = 0; i < size - 10; i++)   // a king is two, one on the other
                {
                    GameObject go = Instantiate(what, root);
                    go.transform.localScale = Vector3.one * checkerScale;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localPosition = Vector3.up * tall;
                    MeshFilter f = go.GetComponentInChildren<MeshFilter>();
                    if (f != null)
                    {
                        tall += f.sharedMesh.bounds.size.y * checkerScale;
                        var solid = f.gameObject.AddComponent<BoxCollider>();
                        solid.center = f.sharedMesh.bounds.center; solid.size = f.sharedMesh.bounds.size;
                    }
                }
            }
            return new Piece { kind = kind, body = root, solid = root.GetComponentsInChildren<Collider>() };
        }

        /// <summary>A taken piece stands in two rows beside the board, the dark ones on the right.</summary>
        private void Take(Piece p, float seconds)
        {
            int n = 0;
            foreach (Piece t in _taken) if (t.kind > 0 == p.kind > 0) n++;
            _taken.Add(p);
            float side = p.kind < 0 ? square * 8.55f + (n / 8) * square * 0.95f : -square * 1.55f - (n / 8) * square * 0.95f;
            Slide(p, new Vector3(side, -corner.localPosition.y, (n % 8) * square), square, seconds * 1.4f);
        }

        private void Slide(Piece p, Vector3 to, float lift, float seconds)
        {
            if (p.move != null && p.move.IsActive()) p.move.Kill();
            if (p.body == null) return;   // the scene is going, and took the piece first
            if (seconds <= 0f || (p.body.localPosition - to).sqrMagnitude < 1e-4f)
            {
                p.body.localPosition = to;
                foreach (Collider c in p.solid) if (c != null) c.enabled = true;
                return;
            }
            foreach (Collider c in p.solid) if (c != null) c.enabled = false;
            p.move = p.body.DOLocalJump(to, lift, 1, seconds).SetEase(Ease.InOutSine).SetLink(p.body.gameObject)
                .OnComplete(() => { foreach (Collider c in p.solid) if (c != null) c.enabled = true; });
        }

        // ------------------------------------------------------------------------------------------------ what shows

        private void Paint()
        {
            bool live = (session != null && session.Active) || _toy != null;
            int danger = _game.Danger;
            for (int i = 0; i < 64; i++)
            {
                int state = 0;
                if (i == _lastFrom || i == _lastTo) state = 1;
                if (i == danger && !_wrong) state = 2;
                if (live && _chosen >= 0 && _targets.Contains(i)) state = 3;
                if (live && i == _chosen) state = 4;
                if (live && i == _cursor && !_over && _game.PlayersTurn) state = _chosen >= 0 && _targets.Contains(i) ? 6 : i == _chosen ? 4 : 5;
                if (_tileShown[i] == state) continue;
                _tileShown[i] = state;
                _tiles[i].enabled = state != 0;
                if (state == 0) continue;
                Color c = state == 1 ? _s.last : state == 2 ? _s.danger : state == 3 ? _s.target : state == 4 ? _s.chosen : state == 5 ? _s.cursor : Color.Lerp(_s.target, Color.white, 0.5f);
                if (state == 6) c.a = 0.85f;
                _paint.SetColor("_BaseColor", c); _paint.SetColor("_Color", c);
                _tiles[i].SetPropertyBlock(_paint);
            }
        }

        private void Words()
        {
            if (session == null || !session.Active) return;
            BoardEnd end = _over ? _game.Over : BoardEnd.None;
            string form = _game.TakesBack ? (_over ? _s.puzzleSolved : _s.puzzleTitle)
                : end == BoardEnd.Won ? _s.won : end == BoardEnd.Lost ? _s.lost : end == BoardEnd.Draw ? _s.draw
                : !_game.PlayersTurn ? _s.thinking : _game.MustGoOn >= 0 ? _s.goOn : _game.Danger >= 0 ? _s.check : _s.yourMove;
            if (ReferenceEquals(form, _hudShown)) return;
            _hudShown = form;
            _hud.Show(string.Format(form, _game.Title), _s.keys);
        }

        private void OnEnded()
        {
            _hud.Hide(); _hudShown = null;
            if (_toy == null && _chosen >= 0) { if (_game.MustGoOn >= 0) _chosen = -1; else Drop(false); _targets.Clear(); }
        }

#if UNITY_EDITOR
        /// <summary>Plays whole games with random moves for the player and looks after every move that the pieces on the board
        /// are the game's, each once (the lander's check, outside play). Returns what is wrong, or "".</summary>
        public string Check(int games, out int moves)
        {
            moves = 0;
            var dice = new System.Random(7);
            for (int g = 0; g < _games.Length; g++)
                for (int n = 0; n < games; n++)
                {
                    Open(g, true);
                    string bad = Wrong();
                    for (int turn = 0; bad.Length == 0 && !_over && turn < 120; turn++, moves++)
                    {
                        if (_game.PlayersTurn)
                        {
                            var own = new List<int>();
                            for (int i = 0; i < 64; i++) if (_game.CanMove(i)) own.Add(i);
                            if (own.Count == 0) return _game.Title + ": no move and not over";
                            int from = own[dice.Next(own.Count)];
                            _game.Targets(from, _targets);
                            if (_targets.Count == 0) return _game.Title + ": a piece that can move has nowhere to go";
                            PlayerMoves(from, _targets[dice.Next(_targets.Count)]);
                            if (_wrong) { _wrong = false; _game.TakeBack(); Match(-1, -1, true); }
                        }
                        else
                        {
                            _game.BeginThinking();
                            while (!_game.Think(50, out int a, out int b)) { }
                            _game.Think(50, out int from, out int to);
                            if (!_game.CanMove(from)) return _game.Title + ": the computer chose a move that is not allowed";
                            Move(from, to);
                        }
                        bad = Wrong();
                    }
                    if (bad.Length > 0) return _game.Title + ", game " + n + ": " + bad;
                }
            Open(0, true);
            return "";
        }

        private string Wrong()
        {
            var seen = new HashSet<Transform>();
            for (int i = 0; i < 64; i++)
            {
                int kind = Kind(i);
                if ((_on[i] == null ? 0 : _on[i].kind) != kind) return ChessRules.Name(i) + " holds " + (_on[i] == null ? 0 : _on[i].kind) + ", the game says " + kind;
                if (_on[i] == null) continue;
                if (!seen.Add(_on[i].body)) return "one piece on two squares";
                if (!_on[i].body.gameObject.activeSelf) return "a hidden piece on " + ChessRules.Name(i);
                if ((_on[i].body.localPosition - Spot(i)).sqrMagnitude > 1e-4f) return "a piece off its square at " + ChessRules.Name(i);
            }
            int shown = 0;
            foreach (Transform t in _pieces) if (t.gameObject.activeSelf) shown++;
            return shown == seen.Count + _taken.Count ? "" : shown + " pieces shown, " + seen.Count + " on the board and " + _taken.Count + " beside it";
        }
#endif
    }
}
