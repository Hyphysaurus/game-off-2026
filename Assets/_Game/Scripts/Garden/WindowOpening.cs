using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The end window opens onto the garden (D-0239). Window_01 is one mesh with no separate sash, so its glass goes: it
    /// fades away (DOTween) and stops blocking. Closed, the window's own collider (glass and all) blocks; open, that
    /// collider is switched off and the frame's boxes (measured by the backyard maker, under Frame) take over: the frame,
    /// its ledge, the mullion and the transom still block, the two lower panes are open (a toy walks out through one; the
    /// kid is too big for any of them). Opens when the sill's checkpoint is claimed (its On Claimed calls Open), or as
    /// the scene starts with Backyard Settings > Open On Sill unticked. Nothing is saved: a load starts it closed until
    /// the sill is reached again.
    /// D-0646: with Needs filled in it stays shut until this save has that (RailRidden marks it: the string of lights from the
    /// wardrobe was ridden) or has already been in Been In; asked too early it says why. A party and the console's codes
    /// (LockCode) count first, and "relock" puts the glass back.
    /// The size shift's bend (WorldBend) borrows the window's materials for a moment; if a bend that began before the
    /// window opened gives the old glass back, it is taken away again (watched for a short while, nothing allocated).
    /// </summary>
    public sealed class WindowOpening : MonoBehaviour
    {
        private const float WatchAfter = 2f;   // seconds after the glass has gone that a late swap-back is watched for

        [SerializeField, Tooltip("The window's renderer (Window_01's own).")] private Renderer window;
        [SerializeField, Tooltip("The window's own collider (glass and all): switched off when it opens.")] private Collider closedCollider;
        [SerializeField, Min(0), Tooltip("Which of the window's materials is the glass.")] private int glassSlot = 1;
        [SerializeField, Tooltip("The open frame's boxes (made by the backyard maker): switched on when it opens.")] private GameObject frame;

        [Header("Shut until (D-0646)")]
        [SerializeField, Tooltip("What this save must have seen (SaveGame.Seen). Empty: it opens when asked.")] private string needs = "";
        [SerializeField, Tooltip("Or a room it has been in: old saves that flew out before.")] private string beenIn = "";
        [SerializeField, TextArea] private string shutWords = "";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        private readonly List<Material> _now = new List<Material>(4);
        private Material _glass, _fading;
        private Material[] _open, _gone;   // the window's materials while the glass fades, and once it has gone
        private Color _tint;
        private float _alpha, _watchUntil;
        private bool _opened, _faded, _asked;
        private float _toldAt;
        private Tween _fade;
        private AudioSource _audio;

        /// <summary>True once the window has opened (this play).</summary>
        public bool Opened => _opened;

        /// <summary>Nothing keeps it shut.</summary>
        public bool May => string.IsNullOrEmpty(needs) || (LockCode.Says ?? (NetSession.Online || SaveGame.Seen(SaveGame.Slot, needs) || !string.IsNullOrEmpty(beenIn) && MapRoom.Been(beenIn)));

        private void Awake()
        {
            LockCode.Changed += OnCode;   // not in OnEnable: this script switches itself off
            if (frame != null) frame.SetActive(false);
            enabled = false;   // Update only runs while the glass is watched
            // Asked here, not in Start: a script that is off never gets Start, and this one switches itself off above.
            if (!BackyardSettings.Load().openOnSill) Open();
        }

        /// <summary>Opens the window: the sill's checkpoint calls this. Once a play.</summary>
        [ContextMenu("Open now")]
        public void Open()
        {
            if (_opened) return;
            _asked = true;
            if (!May) { if (Time.unscaledTime >= _toldAt && shutWords.Length > 0) { _toldAt = Time.unscaledTime + 4f; Toasts.Show(shutWords, ToastKind.Refused); } return; }
            _opened = true;
            BackyardSettings s = BackyardSettings.Load();
            if (closedCollider != null) closedCollider.enabled = false;
            if (frame != null) frame.SetActive(true);
            Play(s.windowOpens);
            if (window == null) return;
            window.GetSharedMaterials(_now);
            if (glassSlot >= _now.Count || _now[glassSlot] == null) return;
            _glass = _now[glassSlot];
            _fading = new Material(_glass) { name = _glass.name + " (opening)" };
            _tint = _fading.HasProperty(BaseColorId) ? _fading.GetColor(BaseColorId) : _fading.HasProperty(ColorId) ? _fading.GetColor(ColorId) : Color.white;
            _alpha = _tint.a;
            _open = _now.ToArray();
            _open[glassSlot] = _fading;
            // The last slot can simply be left off (a renderer draws only as many parts as it has materials); any other
            // slot keeps the copy, fully clear.
            if (glassSlot == _now.Count - 1)
            {
                _gone = new Material[_now.Count - 1];
                for (int i = 0; i < _gone.Length; i++) _gone[i] = _now[i];
            }
            else _gone = _open;
            window.sharedMaterials = _open;
            enabled = true;
            _fade = DOTween.To(() => _alpha, a => { _alpha = a; Tint(a); }, 0f, Mathf.Max(0.05f, s.glassFadeSeconds))
                .SetEase(Ease.InQuad)
                .SetLink(gameObject)
                .OnComplete(Gone);
        }

        private void OnCode()
        {
            if (string.IsNullOrEmpty(needs)) return;
            if (_opened && !May) Shut(); else if (LockCode.Says == true || _asked && May) Open();
        }

        /// <summary>The glass is back and blocks.</summary>
        private void Shut()
        {
            _fade?.Kill(); _fade = null; _opened = _faded = enabled = false;
            if (closedCollider != null) closedCollider.enabled = true;
            if (frame != null) frame.SetActive(false);
            if (window != null && _glass != null && _open != null) { _open[glassSlot] = _glass; window.sharedMaterials = _open; }
            if (_fading != null) Destroy(_fading);
            _fading = null;
        }

        private void Tint(float alpha)
        {
            if (_fading == null) return;
            var c = new Color(_tint.r, _tint.g, _tint.b, alpha);
            if (_fading.HasProperty(BaseColorId)) _fading.SetColor(BaseColorId, c);
            if (_fading.HasProperty(ColorId)) _fading.SetColor(ColorId, c);
        }

        private void Gone()
        {
            _faded = true;
            _watchUntil = Time.time + WatchAfter;
            if (window != null) window.sharedMaterials = _gone;
        }

        private void Update()
        {
            // A bend that took the materials before the window opened puts the old glass back when it ends: take it again.
            if (window != null && _glass != null)
            {
                window.GetSharedMaterials(_now);
                if (glassSlot < _now.Count && _now[glassSlot] == _glass) window.sharedMaterials = _faded ? _gone : _open;
            }
            if (_faded && Time.time >= _watchUntil) enabled = false;
        }

        private void Play(CourseSounds.Cue cue)
        {
            if (cue.clip == null || cue.volume <= 0f) return;
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            _audio.pitch = 1f + Random.Range(-cue.pitchSpread, cue.pitchSpread);
            _audio.PlayOneShot(cue.clip, cue.volume);
        }

        private void OnDestroy()
        {
            LockCode.Changed -= OnCode;
            if (_fading != null) Destroy(_fading);
        }
    }
}
