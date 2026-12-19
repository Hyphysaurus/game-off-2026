using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Pop-up monsters (D-0439), at either size: nine boxes, monsters look out, hit them before they duck; gold ones count more
    /// and the rabbit costs points. The rules are <see cref="PopUpRun"/>. Numbers, words, sounds: Resources/PopUpSettings.
    /// Lander: Shift Jam > Mini Games > Land Pop Up (D-0439).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PopUpGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Nine, from the back left, three in a row.")] private Transform[] boxes = new Transform[0];
        [SerializeField, Tooltip("For each box: the monster, the gold one, the friend. Where they stand now is all the way out.")] private Transform[] figures = new Transform[0];
        [SerializeField, Tooltip("How far down hides a figure.")] private float deep = 5f;
        [SerializeField] private Transform mark;
        [SerializeField, Tooltip("Its pivot is the end of the handle; it comes down by turning round its x.")] private Transform mallet;

        private PopUpSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private PopUpRun _run;
        private Interactor _asked;
        private Vector3[] _out, _size;
        private Vector3 _reach;
        private Quaternion _raised;
        private int _at = PopUpRun.Boxes / 2, _shown;

        private bool Playable => _s.on && figures.Length == PopUpRun.Boxes * PopUpRun.Kinds && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = PopUpSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f);
            _out = new Vector3[figures.Length]; _size = new Vector3[figures.Length];
            for (int i = 0; i < figures.Length; i++) { _out[i] = figures[i].localPosition; _size[i] = figures[i].localScale; }
            _reach = mallet.position - boxes[_at].position; _raised = mallet.localRotation;
            Clear();
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin();
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Over) { if (k.Confirm) Begin(); return; }

            int x = Mathf.Clamp(_at % PopUpRun.Across + k.Step.x, 0, PopUpRun.Across - 1), y = Mathf.Clamp(_at / PopUpRun.Across - k.Step.y, 0, PopUpRun.Across - 1);
            _at = y * PopUpRun.Across + x;
            if (k.HasPointer && (k.PointerMoved || k.Click)) _at = Pointed(k.Pointer);
            mark.position = new Vector3(boxes[_at].position.x, mark.position.y, boxes[_at].position.z);
            mallet.position = boxes[_at].position + _reach;

            int came = _run.Tick(Time.deltaTime);
            if (came >= 0) _voice.Good(_s.pop);
            if ((k.Confirm || k.Click) && _run.Swing(_at, out PopUpRun.Who hit)) Swing(hit);
            Show();
            if (_shown != _run.Points) Title();
            _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Left)), "{0}");
            if (_run.Over) Finish();
        }

        private void Begin()
        {
            _run = new PopUpRun(_s, System.Environment.TickCount);
            mark.gameObject.SetActive(true); mallet.gameObject.SetActive(true);
            Show(); Title();
        }
        private void Title() { _shown = _run.Points; _hud.Show(string.Format(_s.title, _run.Points), string.Format(_s.keys, _s.goldPoints)); }

        /// <summary>The box nearest to the mouse.</summary>
        private int Pointed(Vector2 pixels)
        {
            int best = _at; float near = float.MaxValue;
            for (int i = 0; i < boxes.Length; i++)
            {
                float d = ((Vector2)session.View.WorldToScreenPoint(boxes[i].position) - pixels).sqrMagnitude;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        private void Swing(PopUpRun.Who hit)
        {
            mallet.DOKill(); mallet.localRotation = _raised;
            DOTween.Sequence().SetLink(mallet.gameObject).SetTarget(mallet)
                .Append(mallet.DOLocalRotateQuaternion(_raised * Quaternion.Euler(75f, 0f, 0f), 0.05f).SetEase(Ease.InQuad))
                .Append(mallet.DOLocalRotateQuaternion(_raised, 0.16f).SetEase(Ease.OutQuad));
            if (hit == PopUpRun.Who.Monster || hit == PopUpRun.Who.Gold) _voice.At(mark).Good(hit == PopUpRun.Who.Gold ? _s.gold : _s.hit); else if (hit == PopUpRun.Who.Friend) _voice.At(mark).Bad(_s.friend); else _voice.At(mark).Play(_s.miss);
            if (hit != PopUpRun.Who.Nobody) { boxes[_at].DOKill(true); boxes[_at].DOPunchScale(new Vector3(0.08f, -0.14f, 0.08f), 0.2f, 6).SetLink(boxes[_at].gameObject); }
        }

        private void Show()
        {
            for (int box = 0; box < PopUpRun.Boxes; box++)
                for (int kind = 0; kind < PopUpRun.Kinds; kind++)
                {
                    int i = box * PopUpRun.Kinds + kind; bool on = (int)_run.In(box) == kind;
                    if (figures[i].gameObject.activeSelf != on) figures[i].gameObject.SetActive(on);
                    if (!on) continue;
                    figures[i].localPosition = _out[i] + Vector3.down * (deep * (1f - Mathf.SmoothStep(0f, 1f, _run.Out(box))));
                    figures[i].localScale = _run.WasHit(box) ? Vector3.Scale(_size[i], new Vector3(1.25f, 0.55f, 1.25f)) : _size[i];
                }
        }

        private void Finish()
        {
            Clear(); _voice.Good(_s.done);
            MiniGameScores.Keep("popup", _run.Points);
            if (_run.Points >= _s.starPoints) Objectives.AwardStar(_s.star);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Points, MiniGameScores.Best("popup")) : string.Format(_s.starHint, _run.Points, _s.starPoints);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.title, _run.Points), _s.againKeys);
            PlayLog.Tell("pop-up monsters: " + _run.Points + " points, " + _run.Hits + " hits");
        }

        private void Clear()
        {
            for (int i = 0; i < figures.Length; i++) if (figures[i] != null) { figures[i].localPosition = _out[i]; figures[i].localScale = _size[i]; figures[i].gameObject.SetActive(false); }
            if (mark != null) mark.gameObject.SetActive(false);
            if (mallet != null) { mallet.DOKill(); mallet.localRotation = _raised; mallet.gameObject.SetActive(false); }
        }

        private void Stop() { _hud.Hide(); _run = null; Clear(); }
    }
}
