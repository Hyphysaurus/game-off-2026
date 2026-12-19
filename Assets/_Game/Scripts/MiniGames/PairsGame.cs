using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Pairs with the drawings from the walls (D-0434). THE TOY: stand on a card, E turns it over. LIFE SIZE: E sits down over
    /// the cards (keys, pad or mouse). It is one game: started at one size it goes on at the other. The rules are
    /// <see cref="PairsRun"/>. Numbers, words, sounds: Resources/PairsSettings. Lander: Shift Jam > Mini Games > Land Pairs.
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PairsGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The cards' middle: x right, z away.")] private Transform frame;
        [SerializeField, Tooltip("Two and two the same drawing.")] private Transform[] cards = new Transform[0];
        [SerializeField, Tooltip("Lies under the chosen card.")] private Transform mark;
        [SerializeField] private float cell = 9f;
        [SerializeField] private int columns = 4;
        [SerializeField] private float lift = 0.25f;

        private PairsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private PairsRun _run;
        private Interactor _asked, _toy;
        private Vector2Int _at;
        private float _closeAt;
        private bool _shown;

        private int Rows => cards.Length / columns;
        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = PairsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0.2f); mark.gameObject.SetActive(false); Mix(true); }
        private void OnEnable() { session.Ended += Stood; }
        private void OnDisable() { session.Ended -= Stood; _toy = null; Stood(); }
        private void OnDestroy() => _hud.Destroy();

        private Vector3 Place(int i) => new Vector3((i % columns - (columns - 1) * 0.5f) * cell, lift, (i / columns - (Rows - 1) * 0.5f) * cell);

        private void Mix(bool atOnce)
        {
            _run = new PairsRun(cards.Length, System.Environment.TickCount);
            for (int i = 0; i < cards.Length; i++)
            {
                Transform c = cards[_run.At[i]]; c.DOKill();
                if (atOnce) { c.localPosition = Place(i); c.localRotation = Down; continue; }
                c.DOLocalRotateQuaternion(Down, _s.flip).SetLink(c.gameObject);
                c.DOLocalJump(Place(i), 5f, 1, 0.5f).SetDelay(_s.flip).SetLink(c.gameObject);
            }
            Words();
        }
        private static Quaternion Down => Quaternion.Euler(0f, 0f, 180f);

        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || session.Active) return "";
            if (who.Shifter.Size == ShiftSize.Kid) return _s.sitPrompt;
            int i = Under(who);
            if (i < 0) return "";
            return _run.Done ? _s.againPrompt : _run.Open(i) ? "" : _s.turnPrompt;
        }
        public void Interact(Interactor who) => _asked = who;

        /// <summary>The place the toy stands on.</summary>
        private int Under(Interactor who)
        {
            Vector3 p = frame.InverseTransformPoint(who.transform.position);
            int x = Mathf.RoundToInt(p.x / cell + (columns - 1) * 0.5f), z = Mathf.RoundToInt(p.z / cell + (Rows - 1) * 0.5f);
            return x < 0 || z < 0 || x >= columns || z >= Rows || Mathf.Abs(p.y) > 3f ? -1 : z * columns + x;
        }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    if (who.Shifter.Size == ShiftSize.Kid) { if (session.Begin(who, view, _s.fieldOfView, true)) { _at = new Vector2Int(1, 1); mark.gameObject.SetActive(true); Words(); } }
                    else { _toy = who; if (_run.Done) Mix(false); else Turn(Under(who)); }
                }
            }
            if (_run.Waiting && Time.time >= _closeAt) { _run.Close(); Show(); }
            if (session.Active) { Sitting(); return; }
            // the toy's words stay while it is on the cards
            if (_toy != null && (!Playable || _toy.Shifter == null || _toy.Shifter.Size != ShiftSize.Toy || Under(_toy) < 0)) { _toy = null; Words(); }
        }

        private void Sitting()
        {
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            _at = new Vector2Int(Mathf.Clamp(_at.x + k.Step.x, 0, columns - 1), Mathf.Clamp(_at.y + k.Step.y, 0, Rows - 1));
            bool on = true;
            if (k.HasPointer && (k.PointerMoved || k.Click))
            {
                Ray ray = session.View.ScreenPointToRay(k.Pointer); on = false;
                if (new Plane(frame.up, frame.position).Raycast(ray, out float far))
                {
                    Vector3 p = frame.InverseTransformPoint(ray.GetPoint(far));
                    int x = Mathf.RoundToInt(p.x / cell + (columns - 1) * 0.5f), z = Mathf.RoundToInt(p.z / cell + (Rows - 1) * 0.5f);
                    if (x >= 0 && z >= 0 && x < columns && z < Rows) { _at = new Vector2Int(x, z); on = true; }
                }
            }
            int i = _at.y * columns + _at.x;
            Vector3 m = Place(i); m.y = 0.04f; mark.localPosition = m;
            if (!k.Confirm && !(k.Click && on)) return;
            if (_run.Done) Mix(false); else Turn(i);
        }

        private void Turn(int place)
        {
            int what = _run.Turn(place);
            if (what == 0) { Show(); return; }
            _voice.At(mark).Play(_s.turn);
            if (what == 3) _closeAt = Time.time + _s.look;
            if (what == 2) _voice.Good(_s.pair, 1f, 1f + 0.05f * _run.Found);
            Show(); Words();
            if (!_run.Done) return;
            _voice.Good(_s.finished);
            if (_run.Misses <= _s.starMisses) Objectives.AwardStar(_s.star);
            Toasts.Show(Objectives.HasStar(_s.star) ? string.Format(_s.done, _run.Misses) : string.Format(_s.starHint, _run.Misses, _s.starMisses));
            PlayLog.Tell("pairs: done with " + _run.Misses + " misses");
        }

        /// <summary>Turns every card the way the rules have it.</summary>
        private void Show()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                Transform c = cards[_run.At[i]]; Quaternion to = _run.Open(i) ? Quaternion.identity : Down;
                if (Quaternion.Angle(c.localRotation, to) < 1f && !DOTween.IsTweening(c)) continue;
                c.DOKill();
                Vector3 p = Place(i); c.localPosition = p;
                c.DOLocalRotateQuaternion(to, _s.flip).SetEase(Ease.InOutSine).SetLink(c.gameObject);
                c.DOLocalJump(p, cell * 0.55f, 1, _s.flip).SetLink(c.gameObject);   // high enough for its edge to pass the floor
            }
        }

        private void Words()
        {
            bool on = session.Active || _toy != null;
            if (on) _hud.Show(string.Format(_s.title, _run.Found, _run.Pairs, _run.Misses), !session.Active ? _s.toyKeys : _run.Done ? _s.doneKeys : _s.keys);
            else if (_shown) _hud.Hide();
            _shown = on;
        }

        private void Stood() { if (mark != null) mark.gameObject.SetActive(false); _hud.Hide(); _shown = false; }
    }
}
