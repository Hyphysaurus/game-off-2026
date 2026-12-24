using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The code safe downstairs (D-0438), at either size: E before it, then its own buttons. Nine tries to find four different
    /// digits; the screen on top keeps every try. The rules are <see cref="SafeRun"/>. Numbers, words, sounds:
    /// Resources/SafeSettings. Lander: Shift Jam > Mini Games > Land Safe (D-0438).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SafeGame : MonoBehaviour, IInteractable
    {
        private const int Clear = 9, Zero = 10, Enter = 11, Across = 3;

        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Turns at its hinge.")] private Transform door;
        [SerializeField] private Transform handle;
        [SerializeField, Tooltip("1 to 9, clear, 0, enter; three in a row, from the top left.")] private Transform[] buttons = new Transform[12];
        [SerializeField, Tooltip("Frames the chosen button.")] private Transform mark;
        [SerializeField] private MeshRenderer screen;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private SafeSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly PixelScreen _dots = new PixelScreen();
        private Texture2D _texture;
        private SafeRun _run;
        private Interactor _asked;
        private Vector3[] _rest;
        private Quaternion _doorShut, _handleShut;
        private int _at = 4;
        private bool _isOpen;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = SafeSettings.Load(); _voice = new MiniGameVoice(gameObject, 0.2f); _voice.Cursor(mark);
            _rest = new Vector3[buttons.Length]; for (int i = 0; i < buttons.Length; i++) _rest[i] = buttons[i].localPosition;
            _doorShut = door.localRotation; _handleShut = handle.localRotation;
            mark.gameObject.SetActive(false);
            _texture = new Texture2D(PixelScreen.Width, PixelScreen.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Safe screen" };
            var block = new MaterialPropertyBlock(); block.SetTexture(BaseMap, _texture); screen.SetPropertyBlock(block);
            Draw();
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() { _hud.Destroy(); if (_texture != null) Destroy(_texture); }

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_run == null || _run.Over) NewCode(); else Title(); mark.gameObject.SetActive(true); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Over) { if (k.Confirm) NewCode(); return; }
            int x = Mathf.Clamp(_at % Across + k.Step.x, 0, Across - 1), y = Mathf.Clamp(_at / Across - k.Step.y, 0, buttons.Length / Across - 1);
            _at = y * Across + x;
            bool on = true;
            if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; }
            mark.position = buttons[_at].position;
            if (k.Alt) Press(Clear); else if (k.Confirm || (k.Click && on)) Press(_at);
        }

        /// <summary>The button under the mouse, or -1.</summary>
        private int Pointed(Vector2 pixels)
        {
            Camera cam = session.View; int best = -1;
            float near = (cam.WorldToScreenPoint(buttons[0].position) - cam.WorldToScreenPoint(buttons[1].position)).magnitude * 0.6f;
            for (int i = 0; i < buttons.Length; i++)
            {
                float d = ((Vector2)cam.WorldToScreenPoint(buttons[i].position) - pixels).magnitude;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        private void Press(int button)
        {
            Transform b = buttons[button];
            b.DOKill(); b.localPosition = _rest[button];
            b.DOLocalMove(_rest[button] + Vector3.back * 0.14f, 0.06f).SetLoops(2, LoopType.Yoyo).SetLink(b.gameObject);   // in is the door's own -z
            if (button == Clear) { _run.Clear(); _voice.At(b).Play(_s.press, 1f, 0.8f); }
            else if (button == Enter)
            {
                if (!_run.Enter()) { _voice.At(b).Bad(_s.refused); return; }
                if (_run.Over) { Finish(); return; }
                _voice.At(b).Play(_s.tried); Title();
            }
            else _voice.At(b).Play(_run.Press(button == Zero ? 0 : button + 1) ? _s.press : _s.refused);
            Draw();
        }

        private void NewCode()
        {
            _run = new SafeRun(_s.tries, System.Environment.TickCount);
            if (_isOpen) Swing(false);
            Title(); Draw();
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Left), _s.keys);

        private void Swing(bool open)
        {
            _isOpen = open;
            door.DOKill(); handle.DOKill();
            _voice.Play(open ? _s.open : _s.close);
            if (open)
            {
                handle.DOLocalRotateQuaternion(_handleShut * Quaternion.Euler(0f, 0f, 120f), 0.4f).SetLink(gameObject);
                door.DOLocalRotateQuaternion(_doorShut * Quaternion.Euler(0f, -_s.openAngle, 0f), _s.swing).SetDelay(0.35f).SetEase(Ease.OutBounce).SetLink(gameObject);
            }
            else
            {
                door.DOLocalRotateQuaternion(_doorShut, _s.swing * 0.6f).SetEase(Ease.InQuad).SetLink(gameObject);
                handle.DOLocalRotateQuaternion(_handleShut, 0.4f).SetDelay(_s.swing * 0.6f).SetLink(gameObject);
            }
        }

        private void Finish()
        {
            Draw();
            mark.gameObject.SetActive(false);
            if (_run.Open) { Swing(true); _voice.At(handle).End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); MiniGameScores.Keep("safe", 11 - _run.Tries.Count); }
            else _voice.End(false, _s.lose, _s.lose);
            _hud.Show(_run.Open ? _s.opened : string.Format(_s.shut, string.Join(" ", _run.Code)), _s.againKeys);
            PlayLog.Tell("safe: " + (_run.Open ? "opened in " + _run.Tries.Count : "not opened"));
        }

        private void Draw() { Draw(_dots, _s, _run); _texture.SetPixels32(_dots.Dots); _texture.Apply(false); }

        /// <summary>The screen: every try with its two answers, then the digits pressed so far.</summary>
        public static void Draw(PixelScreen p, SafeSettings s, SafeRun run)
        {
            p.Clear(PixelScreen.Night);
            if (run == null) { p.Middle(s.screenIdle, 56, PixelScreen.Gold, 2); return; }
            p.Text(s.screenTop, 8, 4, PixelScreen.Dim); p.Text(s.screenPlace, 58, 4, PixelScreen.Mint); p.Text(s.screenRight, 108, 4, PixelScreen.Amber);
            p.Box(6, 11, PixelScreen.Width - 12, 1, PixelScreen.Dim);
            int y = 15;
            foreach (SafeRun.Try t in run.Tries)
            {
                for (int i = 0; i < SafeRun.Digits; i++) p.Text(t.Code[i].ToString(), 8 + i * 8, y, PixelScreen.Ink);
                for (int i = 0; i < t.Place; i++) p.Box(58 + i * 8, y, 5, 5, PixelScreen.Mint);
                for (int i = 0; i < t.Elsewhere; i++) p.Frame(108 + i * 8, y, 5, 5, PixelScreen.Amber);
                y += 9;
            }
            if (run.Open) { p.Middle(s.screenOpen, 104, PixelScreen.Gold, 2); return; }
            if (run.Over) return;
            p.Middle(s.screenFoot, 112, PixelScreen.Dim);
            for (int i = 0; i < SafeRun.Digits; i++)
            {
                if (i < run.Now.Count) p.Text(run.Now[i].ToString(), 8 + i * 8, y, PixelScreen.Gold);
                else p.Box(8 + i * 8, y + 4, 3, 1, PixelScreen.Dim);
            }
        }

        /// <summary>Walking away keeps the tries: the next E goes on with them.</summary>
        private void Stop() { _hud.Hide(); if (mark != null) mark.gameObject.SetActive(false); }
    }
}
