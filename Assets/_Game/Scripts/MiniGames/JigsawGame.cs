using System.Collections.Generic;
using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The jigsaw on the playroom floor (D-0425). THE TOY: E takes hold of a piece, it is pulled along by walking, E lets go;
    /// near its place it clicks in. LIFE SIZE: E sits down over it and a hand moves the pieces (keys, pad or mouse). Pieces
    /// always lie the right way up and round. Pieces in place are kept in the save slot. In the scene the pieces lie finished:
    /// that is where each belongs; they are scattered when play starts. Lander: Shift Jam > Mini Games > Land Jigsaw (D-0425).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class JigsawGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Holds the pieces; its middle is the picture's middle, its y up.")] private Transform frame;
        [SerializeField] private Transform[] pieces = new Transform[0];
        [SerializeField, Tooltip("Lights a piece's place.")] private Transform light_;
        [SerializeField, Tooltip("Life size: where the hand is.")] private Transform hand;
        [SerializeField, Tooltip("One piece, in the frame's own units.")] private float cell = 3.2f;
        [SerializeField] private int columns = 5, rows = 4;

        private JigsawSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Vector3[] _home;
        private bool[] _in;
        private int _held = -1, _placed;
        private Interactor _asked, _toy;
        private Vector3 _hand;
        private bool _wordsOld, _mixing;

        private bool Playable => _s != null && _s.on && _home != null && (!NetSession.InParty || _s.online);
        private bool Done => _placed == pieces.Length;
        private static string Key(int i) => "jig:" + i;

        private void Awake()
        {
            _s = JigsawSettings.Load();
            _voice = new MiniGameVoice(gameObject);
            light_.gameObject.SetActive(false); hand.gameObject.SetActive(false);
            _home = new Vector3[pieces.Length]; _in = new bool[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) _home[i] = pieces[i].localPosition;
            if (_s.on) Lay(true);
        }

        private void OnEnable() { session.Ended += Stood; SaveGame.Changed += Relook; }
        private void OnDisable() { session.Ended -= Stood; SaveGame.Changed -= Relook; Stood(); _toy = null; }
        private void OnDestroy() => _hud.Destroy();

        /// <summary>Loose spots round the picture, in the frame's units, never on it.</summary>
        public static List<Vector3> Spots(int columns, int rows, float cell, int seed)
        {
            var spots = new List<Vector3>();
            float x1 = columns * 0.5f + 2f, z1 = rows * 0.5f + 2f;
            for (float x = -x1; x <= x1 + 0.01f; x += x1 * 2f / 6f)
                for (float z = -z1; z <= z1 + 0.01f; z += z1 * 2f / 6f)
                    if (Mathf.Abs(x) > columns * 0.5f + 0.7f || Mathf.Abs(z) > rows * 0.5f + 0.7f) spots.Add(new Vector3(x * cell, 0f, z * cell));
            var dice = new System.Random(seed);
            for (int i = spots.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
            return spots;
        }

        private bool Belongs(int i) => i * 7 % pieces.Length < _s.startInPlace || SaveGame.Seen(SaveGame.Slot, Key(i));

        /// <summary>The saves changed: another slot or a New Game while the room is loaded lays the pieces as that slot has them.</summary>
        private void Relook()
        {
            if (_mixing || !Playable) return;
            for (int i = 0; i < pieces.Length; i++)
                if (_in[i] != Belongs(i)) { if (_toy != null) _toy = null; Lay(true); return; }
        }

        private void Lay(bool keepSaved)
        {
            int seed = keepSaved ? 7 : System.Environment.TickCount;
            List<Vector3> spots = Spots(columns, rows, cell, seed);
            _placed = 0; _held = -1;
            for (int i = 0; i < pieces.Length; i++)
            {
                // the first few are spread over the picture: 7 and 20 share no factor, so every piece comes up once
                _in[i] = i * 7 % pieces.Length < _s.startInPlace || (keepSaved && SaveGame.Seen(SaveGame.Slot, Key(i)));
                if (_in[i]) _placed++;
                Vector3 to = _in[i] ? _home[i] : spots[i % spots.Count];
                pieces[i].DOKill();
                if (keepSaved) pieces[i].localPosition = to; else pieces[i].DOLocalJump(to, 4f, 1, 0.5f).SetLink(pieces[i].gameObject);
            }
            _wordsOld = true;
        }

        private void Mix()
        {
            _mixing = true;
            for (int i = 0; i < pieces.Length; i++) SaveGame.Forget(SaveGame.Slot, Key(i));
            _mixing = false;
            _voice.Play(_s.drop);
            Lay(false);
        }

        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || session.Active) return "";
            if (who.Shifter.Size == ShiftSize.Kid) return _toy == null ? _s.sitPrompt : "";
            if (_toy == who) return Near(_s.snap) ? _s.placePrompt : _s.dropPrompt;
            if (_toy != null) return "";
            Vector3 at = Local(who);
            if (Done) return Mathf.Abs(at.x) < columns * cell * 0.5f && Mathf.Abs(at.z) < rows * cell * 0.5f ? _s.mixPrompt : "";
            return Nearest(at + Ahead(who) * (cell * 0.4f)) >= 0 ? _s.dragPrompt : "";
        }

        public void Interact(Interactor who) => _asked = who;

        private Vector3 Local(Interactor who) => frame.InverseTransformPoint(who.transform.position);
        private Vector3 Ahead(Interactor who) { Vector3 a = frame.InverseTransformDirection(who.transform.forward); a.y = 0f; return a.normalized; }

        private void Update()
        {
            if (!Playable) { if (_toy != null) LetGo(); return; }
            if (_asked != null) { Interactor who = _asked; _asked = null; Answer(who); }
            if (session.Active) Sitting();
            else if (_toy != null) Pulling();
            bool lit = _held >= 0 && Near(_s.hint);
            if (light_.gameObject.activeSelf != lit) light_.gameObject.SetActive(lit);
            if (lit) light_.localPosition = _home[_held] + Vector3.up * 0.03f;
        }

        private void Answer(Interactor who)
        {
            if (PromptFor(who).Length == 0) return;
            if (who.Shifter.Size == ShiftSize.Kid)
            {
                if (!session.Begin(who, view, _s.fieldOfView, true)) return;
                _hand = Vector3.zero; _wordsOld = true; hand.gameObject.SetActive(true);
                return;
            }
            if (_toy == who) { LetGo(); return; }
            if (Done) { Mix(); return; }
            _toy = who;
            Take(Nearest(Local(who) + Ahead(who) * (cell * 0.4f)));
        }

        private void Pulling()
        {
            Shifter size = _toy.Shifter;
            Vector3 at = size != null ? Local(_toy) : Vector3.zero;
            if (size == null || !_toy.isActiveAndEnabled || size.Shifting || size.Size != ShiftSize.Toy || at != Inside(at, 1.5f) || Mathf.Abs(at.y) > cell) { LetGo(); return; }
            Carry(Inside(at + Ahead(_toy) * (cell * _s.dragAhead), 0f));
        }

        private Vector3 Inside(Vector3 at, float extra)
        {
            float x = (columns * 0.5f + 2.6f + extra) * cell, z = (rows * 0.5f + 2.6f + extra) * cell;
            return new Vector3(Mathf.Clamp(at.x, -x, x), at.y, Mathf.Clamp(at.z, -z, z));
        }

        private void Sitting()
        {
            MiniGameInput k = session.Read;
            if (k.Back) { if (_held >= 0) LetGo(); else session.End(); return; }
            if (Done && k.Alt) { Mix(); return; }
            // up on the stick is away from the sitting player, whichever way the frame lies
            Vector3 away = frame.InverseTransformDirection(view.up); away.y = 0f; away.Normalize();
            Vector3 right = frame.InverseTransformDirection(view.right); right.y = 0f; right.Normalize();
            _hand = Inside(_hand + (right * k.Stick.x + away * k.Stick.y) * (_s.handSpeed * cell * Time.deltaTime), 0f);
            if (k.HasPointer && (k.PointerMoved || k.Click))
            {
                Ray ray = session.View.ScreenPointToRay(k.Pointer);
                if (new Plane(frame.up, frame.position).Raycast(ray, out float far)) { _hand = Inside(frame.InverseTransformPoint(ray.GetPoint(far)), 0f); _hand.y = 0f; }
            }
            hand.localPosition = _hand + Vector3.up * 0.8f;
            if (_held >= 0) Carry(_hand);
            if (k.Confirm || k.Click) { if (_held >= 0) LetGo(); else Take(Nearest(_hand)); }
            if (!_wordsOld || !session.Active) return;
            _wordsOld = false;
            _hud.Show(string.Format(_s.title, _placed, pieces.Length), Done ? _s.doneKeys : _s.keys);
        }

        private int Nearest(Vector3 at)
        {
            int best = -1; float near = cell * 0.8f;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (_in[i]) continue;
                Vector3 d = pieces[i].localPosition - at; d.y = 0f;
                if (d.magnitude < near) { near = d.magnitude; best = i; }
            }
            return best;
        }

        private void Take(int i) { if (i < 0) { _toy = null; return; } _held = i; pieces[i].DOKill(); _voice.Play(_s.pick); }

        private void Carry(Vector3 to)
        {
            to.y = 0.25f;
            pieces[_held].localPosition = Vector3.Lerp(pieces[_held].localPosition, to, 1f - Mathf.Exp(-16f * Time.deltaTime));
        }

        private bool Near(float cells)
        {
            if (_held < 0) return false;
            Vector3 d = pieces[_held].localPosition - _home[_held]; d.y = 0f;
            return d.magnitude < cells * cell;
        }

        private void LetGo()
        {
            int i = _held; bool fits = Near(_s.snap);
            _held = -1; _toy = null;
            if (i < 0) return;
            Vector3 to = fits ? _home[i] : pieces[i].localPosition; to.y = _home[i].y;
            pieces[i].DOLocalMove(to, 0.12f).SetLink(pieces[i].gameObject);
            if (fits) _voice.At(hand).Good(_s.place); else _voice.At(hand).Play(_s.drop);
            if (!fits) return;
            _in[i] = true; _placed++; _wordsOld = true;
            SaveGame.MarkSeen(SaveGame.Slot, Key(i));
            if (!Done) return;
            _voice.Good(_s.finished);
            Objectives.AwardStar(_s.star);
            Toasts.Show(_s.done);
            PlayLog.Tell("jigsaw: finished");
        }

        private void Stood()
        {
            _hud.Hide();
            if (hand != null) hand.gameObject.SetActive(false);
            if (_held >= 0 && _toy == null) LetGo();
        }
    }
}
