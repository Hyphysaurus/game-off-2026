using System.Collections.Generic;
using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Stacking wooden blocks downstairs (D-0431), at either size: E, then one button. The rules are <see cref="StackRun"/>;
    /// this shows them and lets the view climb with the tower. Numbers, words, sounds: Resources/StackSettings.
    /// Lander: Shift Jam > Mini Games > Land Stack (D-0431).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class StackGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The tower's foot.")] private Transform foot;
        [SerializeField, Tooltip("One block, one unit in every direction, its pivot in its middle.")] private Transform block;
        [SerializeField] private Material[] paints = new Material[0];
        [SerializeField, Tooltip("What stands there when nobody plays.")] private GameObject idle;

        private StackSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly List<Transform> _made = new List<Transform>();
        private StackRun _run;
        private Transform _moving;
        private Interactor _asked;
        private Vector3 _eye;
        private float _high;
        private int _exact;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = StackSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _eye = view.position - foot.position; block.gameObject.SetActive(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin();
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            bool press = k.Confirm || k.Click;
            if (_run.Over) { if (k.Confirm) Begin(); }
            else
            {
                _run.Tick(Time.deltaTime);
                if (press) Drop();
                if (_moving != null) Put(_moving, new Rect(_run.At - _run.Size * 0.5f, _run.Size), _run.Blocks.Count);
            }
            _high = Mathf.Lerp(_high, Mathf.Max(0, _run.Count - 2) * _s.height, 1f - Mathf.Exp(-4f * Time.deltaTime));
            session.Follow(foot.position + _eye + Vector3.up * _high, view.rotation, _s.fieldOfView);
        }

        private void Begin()
        {
            Clear();
            idle.SetActive(false);
            _run = new StackRun(_s); _exact = 0;
            Put(Make(0), _run.Blocks[0], 0);
            _moving = Make(1);
            _hud.Show(string.Format(_s.title, 0), _s.keys);
        }

        private Transform Make(int i)
        {
            Transform t = Instantiate(block, foot);
            t.gameObject.SetActive(true);
            if (paints.Length > 0) foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = paints[i % paints.Length];
            _made.Add(t);
            return t;
        }

        private void Put(Transform t, Rect r, int level)
        {
            t.localPosition = new Vector3(r.center.x, (level + 0.5f) * _s.height, r.center.y);
            t.localScale = new Vector3(r.width, _s.height, r.height);
        }

        private void Drop()
        {
            int level = _run.Blocks.Count;
            _run.Drop();
            if (_run.Cut.width > 0f) Tumble(_run.Cut, level);
            if (_run.Over) { Destroy(_moving.gameObject); _made.Remove(_moving); _moving = null; Finish(); return; }
            Put(_moving, _run.Blocks[level], level);
            _exact = _run.Exact ? _exact + 1 : 0;
            if (_run.Exact) { _moving.DOPunchScale(_moving.localScale * 0.06f, 0.2f, 2).SetLink(_moving.gameObject); _voice.Good(_s.exactDrop, 1f, 1f + 0.08f * Mathf.Min(_exact, 8)); }
            else _voice.At(foot).Play(_s.drop);
            _moving = Make(level + 1);
            _hud.Show(string.Format(_s.title, _run.Count), _s.keys);
            if (_run.Count == _s.starBlocks) Objectives.AwardStar(_s.star);
        }

        /// <summary>The cut-off piece falls beside the tower.</summary>
        private void Tumble(Rect r, int level)
        {
            Transform t = Make(level); Put(t, r, level);
            Vector3 away = t.localPosition - new Vector3(_run.Blocks[Mathf.Min(level, _run.Blocks.Count) - 1].center.x, t.localPosition.y, _run.Blocks[Mathf.Min(level, _run.Blocks.Count) - 1].center.y);
            away = away.sqrMagnitude < 0.01f ? Vector3.right : away.normalized;
            _made.Remove(t);
            Vector3 to = t.localPosition + away * 5f; to.y = 0f;
            float seconds = 0.35f + Mathf.Sqrt(level * _s.height) * 0.05f;
            t.DOLocalMoveX(to.x, seconds).SetLink(t.gameObject); t.DOLocalMoveZ(to.z, seconds).SetLink(t.gameObject);
            t.DOLocalRotate(new Vector3(away.z, 0f, -away.x) * 150f, seconds, RotateMode.LocalAxisAdd).SetLink(t.gameObject);
            t.DOLocalMoveY(0f, seconds).SetEase(Ease.InQuad).SetLink(t.gameObject).OnComplete(() => Destroy(t.gameObject));
        }

        private void Finish()
        {
            _voice.Bad(_s.fall);
            MiniGameScores.Keep("stack", _run.Count);
            if (session.User != null) Toasts.ShowFor(session.User, Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Count, MiniGameScores.Best("stack")) : string.Format(_s.starHint, _run.Count, _s.starBlocks));
            _hud.Show(string.Format(_s.title, _run.Count), _s.againKeys);
            PlayLog.Tell("stack: " + _run.Count + " blocks");
        }

        private void Clear() { foreach (Transform t in _made) if (t != null) Destroy(t.gameObject); _made.Clear(); _moving = null; }
        private void Stop() { _hud.Hide(); Clear(); _run = null; _high = 0f; if (idle != null) idle.SetActive(true); }
    }
}
