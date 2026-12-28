using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The treasure moment, the same for every TreasureItem: the camera closes on the chest, the lid lifts in its light,
    /// the camera comes round to the toy as it cheers and the item rises over its head, then a card says what it is and
    /// its key. Hold confirm to skip to the card; press it to close. The keys and the camera are given back even if this
    /// is destroyed half way. Runs after the ShoulderCamera so the way back eases into the camera's own pose.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class TreasureGet : MonoBehaviour
    {
        private const float SkipHold = 0.7f, OutSeconds = 0.6f, CloseAfter = 0.5f;
        private static readonly int Cheer = Animator.StringToHash(StarGotSettings.CheerState);
        private static TreasureGet _now;

        /// <summary>The moment is on: the player has no control.</summary>
        public static bool Playing => _now != null && !_now._leaving;

        private TreasureItem _item;
        private TreasureChest _chest;
        private GameObject _player;
        private PlayerInput _input;
        private PlayerAnimation _anim;
        private ShoulderCamera _rig;
        private Transform _cam, _prize;
        private Light _light;
        private CanvasGroup _card, _skip;
        private readonly List<Canvas> _hudOff = new List<Canvas>();
        private Vector3 _feet, _toChest, _startPos, _outPos;
        private Quaternion _startRot, _outRot;
        private float _unit = 1.8f, _t, _held, _out, _carded = -1f;
        private bool _tookInput, _cheering, _sung, _leaving;

        public static void Play(GameObject player, TreasureChest chest)
        {
            if (Playing || player == null || chest == null || chest.Item == null) return;
            if (_now != null) Destroy(_now.gameObject);
            _now = new GameObject("Treasure get").AddComponent<TreasureGet>();
            _now.Begin(player, chest);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _now = null;

        /// <summary>A copy of a prefab to look at only: no scripts, no colliders, no physics.</summary>
        internal static Transform Dummy(GameObject prefab, Transform parent)
        {
            var holder = new GameObject("holder");
            holder.SetActive(false);   // nothing on the copy wakes before it is stripped
            var copy = Instantiate(prefab, holder.transform);
            foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (script != null) DestroyImmediate(script);
            foreach (var body in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
            foreach (var hit in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(hit);
            copy.transform.SetParent(parent, false);
            copy.transform.localPosition = Vector3.zero;
            Destroy(holder);
            copy.SetActive(true);
            return copy.transform;
        }

        internal static Bounds BoundsOf(Transform t)
        {
            var all = t.GetComponentsInChildren<Renderer>();
            Bounds b = new Bounds(t.position, Vector3.zero);
            bool first = true;
            foreach (var r in all)
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private void Begin(GameObject player, TreasureChest chest)
        {
            _player = player; _chest = chest; _item = chest.Item;
            _feet = player.transform.position;
            if (player.TryGetComponent(out Collider body) && body.bounds.size.y > 0.01f) _unit = body.bounds.size.y;
            _toChest = Vector3.ProjectOnPlane(chest.transform.position - _feet, Vector3.up);
            _toChest = _toChest.sqrMagnitude < 0.0001f ? player.transform.forward : _toChest.normalized;
            player.transform.rotation = Quaternion.LookRotation(_toChest, Vector3.up);

            _input = player.GetComponent<PlayerInput>();
            _tookInput = _input != null && _input.enabled;
            if (_tookInput) _input.enabled = false;
            _anim = player.GetComponent<PlayerAnimation>();

            _rig = PlayerSlot.RigFor(player.transform);
            Camera view = _rig != null ? _rig.View : PlayerSlot.ViewFor(player.transform);
            _cam = view != null ? view.transform : null;
            if (_cam != null) { _startPos = _cam.position; _startRot = _cam.rotation; }
            if (_rig != null) _rig.enabled = false;

            var hud = GameObject.Find("HUD");
            if (hud != null)
                foreach (var c in hud.GetComponentsInChildren<Canvas>())
                    if (c.enabled) { c.enabled = false; _hudOff.Add(c); }

            _light = new GameObject("chest light").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            _light.transform.position = chest.transform.position + Vector3.up * 0.5f * _unit;
            _light.color = _item.light; _light.range = 3f * _unit; _light.intensity = 0f;

            if (_item.model != null)
            {
                _prize = Dummy(_item.model, transform);
                Bounds b = BoundsOf(_prize);
                float wide = Mathf.Max(b.size.x, b.size.y, b.size.z);
                if (wide > 0.001f) _prize.localScale *= _item.modelSize * _unit / wide;
                _prize.gameObject.SetActive(false);
            }
            BuildCard();
            UiAudio.Play(UiAudio.Kind.Open);
        }

        private void BuildCard()
        {
            var host = new GameObject("card", typeof(RectTransform));
            host.transform.SetParent(transform, false);
            _card = PixelKit.MakeCanvas(host, 90);
            var panel = Rect("panel", host.transform, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(880f, 232f));
            PixelKit.Panel(panel, PixelKit.Frame.Reward);
            Line(panel, "GOT THE " + _item.title + "!", PixelKit.Huge, PixelKit.Gold, true, 62f);
            Line(panel, _item.line, PixelKit.Big, PixelKit.Cream, false, 0f);
            bool pad = DrivingHud.UsingPad();
            Line(panel, "[" + (pad ? _item.padKey : _item.key) + "]  to use it", PixelKit.Big, PixelKit.Cyan, true, -62f);
            _card.alpha = 0f;

            var hint = new GameObject("skip", typeof(RectTransform));
            hint.transform.SetParent(transform, false);
            _skip = PixelKit.MakeCanvas(hint, 90);
            Line(Rect("words", hint.transform, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(600f, 40f)), "Hold Space to skip", PixelKit.Body, PixelKit.Lilac, false, 0f);
            _skip.alpha = 0f;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = at; rt.sizeDelta = size;
            return rt;
        }

        private static void Line(RectTransform parent, string words, int size, Color colour, bool bold, float y)
        {
            var rt = Rect("line", parent, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(parent.sizeDelta.x - 48f, size + 16f));
            var text = PixelKit.Text(rt, size, colour, bold, TextAlignmentOptions.Center);
            text.text = words;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_leaving) { _out += dt; if (_out >= OutSeconds) Destroy(gameObject); return; }
            if (_player == null || _chest == null) { Destroy(gameObject); return; }
            if (PauseMenu.IsOpen || DebugConsole.IsOpen) return;
            _t += dt;

            _chest.SetOpen(Ease((_t - _item.lidAt) / _item.lidSeconds));
            _light.intensity = 4f * Ease((_t - _item.lidAt) / _item.lidSeconds);

            if (_t >= _item.riseAt)
            {
                if (!_sung)
                {
                    _sung = true;
                    if (_item.fanfare != null) AudioSource.PlayClipAtPoint(_item.fanfare, _cam != null ? _cam.position : _feet, _item.fanfareVolume);
                    else UiAudio.Play(UiAudio.Kind.Win);
                    if (_anim != null && _anim.Has(Cheer)) { _anim.Play(Cheer, 0.8f, 1.35f / 0.8f); _cheering = true; }
                    if (_prize != null) _prize.gameObject.SetActive(true);
                }
                if (_prize != null)
                {
                    float up = Ease((_t - _item.riseAt) / 0.6f);
                    Vector3 from = _chest.transform.position + Vector3.up * 0.4f * _unit;
                    Vector3 to = _feet + Vector3.up * (1.3f * _unit);
                    _prize.rotation = Quaternion.Euler(0f, _t * 90f, 0f);
                    _prize.position += Vector3.Lerp(from, to, up) - BoundsOf(_prize).center;
                    _light.transform.position = Vector3.Lerp(from, to, up);
                }
            }

            if (_t >= _item.cardAt) { if (_carded < 0f) _carded = _t; _card.alpha = Mathf.Clamp01((_t - _carded) / 0.2f); }
            Keys(dt);
        }

        private void Keys(float dt)
        {
            var k = Keyboard.current; var p = Gamepad.current;
            bool held = k != null && (k.spaceKey.isPressed || k.enterKey.isPressed) || p != null && p.buttonSouth.isPressed;
            bool pressed = k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
                           || p != null && p.buttonSouth.wasPressedThisFrame;
            if (_carded >= 0f)
            {
                _skip.alpha = 0f;
                if (pressed && _t - _carded >= CloseAfter) Close();
                return;
            }
            _held = held ? _held + dt : 0f;
            _skip.alpha = _held > 0.1f ? 1f : 0.6f;
            if (_held >= SkipHold) _t = Mathf.Max(_t, _item.cardAt);
        }

        private void Close()
        {
            _leaving = true;
            if (_cam != null) { _outPos = _cam.position; _outRot = _cam.rotation; }
            _card.alpha = 0f;
            if (_prize != null) _prize.gameObject.SetActive(false);
            _light.intensity = 0f;
            GiveBack();
            _chest.Give(_player);
        }

        private void LateUpdate()
        {
            if (_cam == null || _player == null) return;
            if (_leaving)
            {
                // the rig has placed itself this frame: ease from the last shot into that
                float e = Ease(_out / OutSeconds);
                _cam.SetPositionAndRotation(Vector3.Lerp(_outPos, _cam.position, e), Quaternion.Slerp(_outRot, _cam.rotation, e));
                return;
            }
            Vector3 right = Vector3.Cross(Vector3.up, _toChest);
            Vector3 chest = _chest != null ? _chest.transform.position : _feet;

            // on the chest from beside the toy, then round past the chest to face the toy
            Vector3 openPos = chest - _toChest * 1.5f * _unit + right * 1.6f * _unit + Vector3.up * 1.4f * _unit;
            Vector3 openAt = chest + Vector3.up * 0.45f * _unit;
            Vector3 heroPos = _feet + _toChest * 2.6f * _unit + right * 0.5f * _unit + Vector3.up * 0.9f * _unit;
            Vector3 heroAt = _feet + Vector3.up * 0.95f * _unit;

            float round = Ease((_t - _item.riseAt + 0.3f) / 0.8f);
            Vector3 at = Vector3.Lerp(openAt, heroAt, round);
            Vector3 pos = Clear(at, Vector3.Lerp(openPos, heroPos, round));
            float start = Ease(_t / 0.7f);
            _cam.SetPositionAndRotation(Vector3.Lerp(_startPos, pos, start),
                Quaternion.Slerp(_startRot, Quaternion.LookRotation(at - pos, Vector3.up), start));
        }

        /// <summary>The camera pulled in front of anything solid between it and what it looks at.</summary>
        private Vector3 Clear(Vector3 at, Vector3 pos)
        {
            Vector3 way = pos - at;
            float far = way.magnitude, near = far;
            foreach (var hit in Physics.SphereCastAll(at, 0.12f * _unit, way / far, far, ~0, QueryTriggerInteraction.Ignore))
                if (hit.distance > 0f && hit.distance < near && !hit.transform.IsChildOf(_player.transform) && (_chest == null || !hit.transform.IsChildOf(_chest.transform))) near = hit.distance;
            return at + way / far * near;
        }

        private static float Ease(float share) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(share));

        private void GiveBack()
        {
            if (_tookInput && _input != null && !DebugConsole.IsOpen) _input.enabled = true;
            _tookInput = false;
            if (_cheering && _anim != null && _anim.isActiveAndEnabled) _anim.Resume();
            _cheering = false;
            if (_rig != null && !_rig.enabled) _rig.enabled = true;
            foreach (var c in _hudOff) if (c != null) c.enabled = true;
            _hudOff.Clear();
        }

        private void OnDestroy()
        {
            GiveBack();
            if (_now == this) _now = null;
        }
    }
}
