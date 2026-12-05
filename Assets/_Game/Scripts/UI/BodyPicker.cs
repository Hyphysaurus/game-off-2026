using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// "Who are you?" (D-0325, reworked D-0329 at his "instead of MALE OR FEMALE, simply add the image of the character,
    /// make them look alive like in Mario 64, hovering over one triggers their idle animation or an emote"). Shown once, at
    /// the first New Game of this PC, before the opening: the player's own bodies (PlayerBodySettings, copies of the
    /// player's Body_ children) stand side by side on a small lit stage far below the house, idling (the house
    /// characters' controller, PlayerBodySettings > Picker Controller). The one pointed at (the mouse over it, or left /
    /// right, A / D, stick, d-pad) steps forward into a brighter light and waves; the other looks round. Enter / Space /
    /// pad A or a click picks: one last wave, then the choice goes to PlayerOptions.Body (Options can change it later) and
    /// is kept, so it is not asked again. No words on the cards: the bodies are the choice. Unscaled time throughout (the
    /// title holds time at 0); the stage is its own camera over everything, on the UI layer only.
    /// </summary>
    public sealed class BodyPicker : MonoBehaviour
    {
        private const string ChosenKey = "opt.bodyChosen";
        private const string Title = "Who are you?";
        private const int StageLayer = 5;                       // UI: nothing in the house is on it
        private static readonly Vector3 StageAt = new Vector3(0f, -9000f, 0f);
        private const float Apart = 1.6f;                       // between the bodies, toy units (a body is 1.8 tall)
        private const float PickHold = 0.9f;                    // seconds the last wave plays before the game starts
        private static readonly int WaveId = Animator.StringToHash("Wave");
        private static readonly int LookId = Animator.StringToHash("LookAround");

        private static BodyPicker _open;
        private Action<int> _picked;
        private readonly List<Transform> _bodies = new List<Transform>();
        private readonly List<Animator> _animators = new List<Animator>();
        private readonly List<Light> _spots = new List<Light>();
        private Camera _cam;
        private GameObject _stage;
        private int _at = -1, _count;
        private float _openedAt, _pickAt = -1f;
        private Vector2 _lastMouse;

        /// <summary>True when the choice has not been made on this PC and there is more than one body to choose.</summary>
        // D-0353, his "i noticed the character selector wasn't on": asked at EVERY New Game now (it was the first one on
        // this PC only, so after one pick it never showed again), the body worn last pointed at first
        public static bool NeedsChoice => PlayerBody.Count > 1;

        /// <summary>True while the picker is up.</summary>
        public static bool IsOpen => _open != null;

        /// <summary>Shows the picker; <paramref name="picked"/> gets the body's index once one is chosen.</summary>
        public static void Show(Action<int> picked)
        {
            if (_open != null) return;
            var go = new GameObject("Body Picker (D-0329)");
            _open = go.AddComponent<BodyPicker>();
            _open._picked = picked;
            _open.Build();
        }

        private void Build()
        {
            _openedAt = Time.unscaledTime;
            PlayerBodySettings settings = PlayerBodySettings.Load();
            GameObject player = GameObject.Find("Player");
            _count = settings != null ? settings.bodies.Length : 0;

            // the stage: a floor, a camera, a soft fill and one spot per body
            _stage = new GameObject("Picker Stage");
            _stage.transform.position = StageAt;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(_stage.transform, false);
            floor.transform.localScale = new Vector3(Apart * _count + 2f, 0.05f, 3f);
            floor.transform.localPosition = Vector3.down * 0.05f;
            var fm = floor.GetComponent<Renderer>().material;
            if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", new Color(0.22f, 0.1f, 0.36f));
            var camGo = new GameObject("Picker Camera");
            camGo.transform.SetParent(_stage.transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.06f, 0.03f, 0.11f);
            _cam.cullingMask = 1 << StageLayer;
            _cam.depth = 100f;
            _cam.fieldOfView = 30f;
            _cam.nearClipPlane = 0.05f; _cam.farClipPlane = 50f;
            camGo.transform.localPosition = new Vector3(0f, 1.25f, -6.2f);
            camGo.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Soften(camGo);
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(_stage.transform, false);
            fill.type = LightType.Point; fill.range = 14f; fill.intensity = 1.4f; fill.color = new Color(1f, 0.9f, 0.85f);
            fill.transform.localPosition = new Vector3(0f, 2.5f, -3f);
            fill.cullingMask = 1 << StageLayer;

            float x0 = -Apart * (_count - 1) * 0.5f;
            for (int i = 0; i < _count; i++)
            {
                Transform source = player != null ? player.transform.Find(settings.bodies[i].child) : null;
                if (source == null) { _bodies.Add(null); _animators.Add(null); _spots.Add(null); continue; }
                GameObject copy = Instantiate(source.gameObject, _stage.transform, false);
                copy.name = "Body " + i;
                copy.SetActive(true);
                foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = StageLayer;
                copy.transform.localPosition = new Vector3(x0 + Apart * i, 0f, 0f);
                copy.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // facing the camera
                Animator a = copy.GetComponentInChildren<Animator>(true);
                if (a != null)
                {
                    if (settings.pickerController != null) a.runtimeAnimatorController = settings.pickerController;
                    a.updateMode = AnimatorUpdateMode.UnscaledTime;
                    a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    a.applyRootMotion = false;
                    a.enabled = true;
                }
                var spot = new GameObject("Spot " + i).AddComponent<Light>();
                spot.transform.SetParent(_stage.transform, false);
                spot.type = LightType.Spot; spot.spotAngle = 40f; spot.range = 8f; spot.color = new Color(1f, 0.85f, 0.6f);
                spot.transform.localPosition = new Vector3(x0 + Apart * i, 4f, -1.2f);
                spot.transform.LookAt(spot.transform.position + new Vector3(0f, -4f, 1.2f));
                spot.cullingMask = 1 << StageLayer;
                _bodies.Add(copy.transform); _animators.Add(a); _spots.Add(spot);
            }

            // the words: only the question and a small hint
            var canvasGo = new GameObject("Picker Words");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 900;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            Words(canvasGo.transform, new Vector2(0f, 420f), new Vector2(1200f, 120f), 84f, Title, new Color(1f, 0.86f, 0.45f));
            Words(canvasGo.transform, new Vector2(0f, -470f), new Vector2(1400f, 60f), 30f, "← →     Enter / A", new Color(0.8f, 0.8f, 0.9f, 0.8f));

            Point(Mathf.Clamp(PlayerOptions.Body, 0, Mathf.Max(0, _count - 1)));
            if (Mouse.current != null) _lastMouse = Mouse.current.position.ReadValue();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _count; i++)
            {
                if (_bodies[i] == null) continue;
                bool on = i == _at;
                // the one pointed at steps forward and grows a touch; the light follows
                Vector3 want = new Vector3(_bodies[i].localPosition.x, 0f, on ? -0.35f : 0f);
                _bodies[i].localPosition = Vector3.Lerp(_bodies[i].localPosition, want, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
                float s = on ? 1.06f : 1f;
                _bodies[i].localScale = Vector3.Lerp(_bodies[i].localScale, Vector3.one * s, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
                if (_spots[i] != null) _spots[i].intensity = Mathf.Lerp(_spots[i].intensity, on ? 6f : 1.2f, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            }
            if (_pickAt >= 0f) { if (now >= _pickAt) Finish(); return; }
            if (now - _openedAt < 0.25f) return;   // the press that opened it does not pick

            Keyboard k = Keyboard.current; Gamepad p = Gamepad.current; Mouse m = Mouse.current;
            bool left = (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (p != null && (p.dpad.left.wasPressedThisFrame || p.leftStick.left.wasPressedThisFrame));
            bool right = (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (p != null && (p.dpad.right.wasPressedThisFrame || p.leftStick.right.wasPressedThisFrame));
            bool pick = (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) || (p != null && p.buttonSouth.wasPressedThisFrame);
            if (left) Point((_at - 1 + _count) % _count);
            if (right) Point((_at + 1) % _count);
            if (m != null)
            {
                Vector2 mp = m.position.ReadValue();
                if ((mp - _lastMouse).sqrMagnitude > 4f) { _lastMouse = mp; int under = Under(mp); if (under >= 0) Point(under); }
                if (m.leftButton.wasPressedThisFrame && Under(mp) >= 0) { Point(Under(mp)); pick = true; }
            }
            if (pick && _at >= 0) Pick();
        }

        /// <summary>The body whose screen column holds <paramref name="screen"/>, or -1.</summary>
        private int Under(Vector2 screen)
        {
            if (_cam == null) return -1;
            int best = -1; float bestGap = float.MaxValue;
            for (int i = 0; i < _count; i++)
            {
                if (_bodies[i] == null) continue;
                Vector3 sp = _cam.WorldToScreenPoint(_bodies[i].position + Vector3.up * 0.9f);
                float gap = Mathf.Abs(sp.x - screen.x);
                if (gap < bestGap && gap < Screen.width * 0.18f) { best = i; bestGap = gap; }
            }
            return best;
        }

        private void Point(int i)
        {
            if (i == _at || i < 0 || i >= _count) return;
            _at = i;
            UiAudio.Play(UiAudio.Kind.Move);
            for (int b = 0; b < _count; b++)
            {
                Animator a = _animators[b];
                if (a == null || a.runtimeAnimatorController == null) continue;
                a.ResetTrigger(WaveId); a.ResetTrigger(LookId);
                a.SetTrigger(b == _at ? WaveId : LookId);
            }
        }

        private void Pick()
        {
            UiAudio.Play(UiAudio.Kind.Confirm);
            Animator a = _animators[_at];
            if (a != null && a.runtimeAnimatorController != null) { a.ResetTrigger(LookId); a.SetTrigger(WaveId); }
            _pickAt = Time.unscaledTime + PickHold;
        }

        private void Finish()
        {
            if (_open != this) return;
            PlayerPrefs.SetInt(ChosenKey, 1);
            PlayerPrefs.Save();
            _open = null;
            Action<int> picked = _picked;
            int chosen = _at;
            if (_stage != null) Destroy(_stage);
            Destroy(gameObject);
            picked?.Invoke(chosen);
        }

        private void OnDestroy() { if (_stage != null) Destroy(_stage); if (_profile != null) Destroy(_profile); if (_open == this) _open = null; }

        private VolumeProfile _profile;

        /// <summary>D-0360, his "blur out the camera with a bokeh or vignette effect even more on that screen, we are
        /// selecting a character, not shooting at them here": this camera alone gets post-processing and its own volume
        /// (on the stage's layer, so no other camera sees it): a bokeh depth of field focused on the bodies, a deep soft
        /// vignette, and a few soft lights far behind the stage that the bokeh opens into round discs (unlit, the sprite
        /// shader every build has). Made with the stage, gone with it.</summary>
        private void Soften(GameObject camGo)
        {
            var data = _cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.volumeLayerMask = 1 << StageLayer;
            // The bokeh finds what is in focus by depth. The PC level makes a depth texture for every camera, the Mobile
            // level (the web's) does not, and without one the bodies blurred as much as the background (D-0398).
            data.requiresDepthOption = CameraOverrideOption.On;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var dof = _profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(6.2f);
            dof.focalLength.Override(85f);
            dof.aperture.Override(1.6f);
            var vignette = _profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.04f, 0.01f, 0.08f));
            vignette.intensity.Override(0.52f);
            vignette.smoothness.Override(0.55f);
            var volumeGo = new GameObject("Picker Look (D-0360)") { layer = StageLayer };
            volumeGo.transform.SetParent(_stage.transform, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 200f;
            volume.sharedProfile = _profile;

            // soft lights far behind: the bokeh makes discs of them
            Shader unlit = Shader.Find("Sprites/Default");
            if (unlit == null) return;
            Color[] tints = { new Color(1f, 0.78f, 0.4f, 0.85f), new Color(0.75f, 0.55f, 1f, 0.8f), new Color(1f, 0.55f, 0.75f, 0.8f), new Color(0.55f, 0.8f, 1f, 0.75f) };
            var rng = new System.Random(7);
            float wide = Apart * Mathf.Max(2, _count) + 6f;
            for (int i = 0; i < 16; i++)
            {
                var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(orb.GetComponent<Collider>());
                orb.name = "Bokeh light";
                orb.layer = StageLayer;
                orb.transform.SetParent(_stage.transform, false);
                float z = 7f + (float)rng.NextDouble() * 12f;
                orb.transform.localPosition = new Vector3(((float)rng.NextDouble() - 0.5f) * wide * (1f + z / 10f), 0.4f + (float)rng.NextDouble() * (2.5f + z * 0.2f), z);
                orb.transform.localScale = Vector3.one * (0.12f + (float)rng.NextDouble() * 0.22f);
                var r = orb.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.material = new Material(unlit) { color = tints[i % tints.Length] };
            }
        }

        private static void Words(Transform parent, Vector2 at, Vector2 size, float fontSize, string text, Color colour)
        {
            var go = new GameObject("Words", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = PixelKit.Regular;
            if (font != null) t.font = font;
            t.text = text; t.fontSize = fontSize; t.color = colour;
            t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        }
    }
}
