using System.Collections.Generic;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Copycat on four foam mats (D-0430): E in the middle starts it. The mats light up in a row, the player steps on them in
    /// the same order, and the row grows by one. Either size; nothing is taken over. The same mat never comes twice running, so
    /// every step is a new mat. Numbers, words, sounds: Resources/CopycatSettings.
    /// Lander: Shift Jam > Mini Games > Land Copycat (D-0430).
    /// </summary>
    public sealed class CopycatGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        private enum State { Idle, Waiting, Showing, Stepping }

        [SerializeField, Tooltip("The four mats' middles.")] private Transform[] mats = new Transform[0];
        [SerializeField, Tooltip("The light over each mat.")] private GameObject[] lights = new GameObject[0];
        [SerializeField, Tooltip("Half a mat, world units.")] private float half = 8f;

        private CopycatSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly List<int> _row = new List<int>();
        private State _state;
        private Interactor _asked, _player;
        private int _at, _on = -1, _lit = -1;
        private float _until;
        private bool _gap;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = CopycatSettings.Load();
            _voice = new MiniGameVoice(gameObject, 0.3f);
            foreach (GameObject l in lights) l.SetActive(false);
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _state == State.Idle && who != null && who.Shifter != null && !who.Shifter.Shifting ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _row.Clear(); while (_row.Count < _s.startLength) Grow(); _on = Under(); Wait(0.5f); }
            }
            if (_state == State.Idle) return;
            if (_player == null || _player.Shifter == null || (_player.transform.position - transform.position).sqrMagnitude > half * half * 36f) { Close(); return; }
            int now = Under();
            bool stepped = now >= 0 && now != _on;
            _on = now;
            switch (_state)
            {
                case State.Waiting:
                    if (Time.time >= _until) { _state = State.Showing; _at = -1; _gap = true; _until = 0f; _hud.Show(string.Format(_s.title, _row.Count), _s.watch); }
                    break;
                case State.Showing: Show(); break;
                case State.Stepping:
                    if (_lit >= 0 && Time.time > _until - _s.stepSeconds + 0.3f) Light(-1);
                    if (stepped) Step(now); else if (Time.time > _until) Lose();
                    break;
            }
        }

        private void Grow()
        {
            int last = _row.Count > 0 ? _row[_row.Count - 1] : -1, next = Random.Range(0, last < 0 ? mats.Length : mats.Length - 1);
            _row.Add(last >= 0 && next >= last ? next + 1 : next);
        }

        private void Wait(float seconds) { _state = State.Waiting; _until = Time.time + seconds; }

        private void Show()
        {
            if (Time.time < _until) return;
            if (!_gap) { Light(-1); _gap = true; _until = Time.time + _s.between; return; }
            if (++_at >= _row.Count) { _state = State.Stepping; _at = 0; if (_on == _row[0]) _on = -1;   // already on the first mat: that counts
                 _until = Time.time + _s.stepSeconds; Ask(); return; }
            _gap = false;
            Light(_row[_at]);
            _until = Time.time + Mathf.Lerp(_s.lit.x, _s.lit.y, _row.Count / 10f);
        }

        private void Ask() => _hud.Show(string.Format(_s.title, _row.Count), string.Format(_s.step, _at, _row.Count));

        private void Step(int mat)
        {
            if (mat != _row[_at]) { Light(mat); Lose(); return; }
            Light(mat);
            _at++; _until = Time.time + _s.stepSeconds;
            Ask();
            if (_at < _row.Count) return;
            MiniGameScores.Keep("copycat", _row.Count);
            if (_row.Count >= _s.starLength) Objectives.AwardStar(_s.star);
            Grow();
            Wait(0.9f);
            Invoke(nameof(Cheer), 0.35f);
        }

        private void Cheer() { if (_state != State.Waiting) return; Light(-1); _voice.Play(_s.right); }

        private void Lose()
        {
            _voice.Play(_s.wrong);
            int done = Mathf.Max(0, _row.Count - 1); if (done < _s.startLength) done = 0;
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, done, MiniGameScores.Best("copycat")) : string.Format(_s.starHint, done, _s.starLength));
            PlayLog.Tell("copycat: " + done + " in a row");
            Close();
        }

        private void Light(int mat)
        {
            _lit = mat;
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null && lights[i].activeSelf != (i == mat)) lights[i].SetActive(i == mat);
            if (mat >= 0) _voice.Play(_s.note, 1f, _s.pitch[mat]);
        }

        /// <summary>The mat the player's feet are on, or -1 (in the air over it does not count).</summary>
        private int Under()
        {
            float high = 0.35f * _player.Shifter.Scale + 1f;
            for (int i = 0; i < mats.Length; i++)
            {
                Vector3 d = mats[i].InverseTransformDirection(_player.transform.position - mats[i].position);
                if (Mathf.Abs(d.x) < half && Mathf.Abs(d.z) < half && d.y < high && d.y > -high) return i;
            }
            return -1;
        }

        private void Close() { CancelInvoke(); _state = State.Idle; _player = null; _hud.Hide(); if (_s != null) Light(-1); }
    }
}
