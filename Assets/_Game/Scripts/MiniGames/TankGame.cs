using System.Collections.Generic;
using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Toy tanks in a ring of sandbags (D-0428): E at the ring, at either size, and you drive the orange tank against three
    /// waves. The rules are <see cref="TankBattle"/>; this shows them and reads the keys. With a mouse the turret follows the
    /// pointer; with keys or a pad it points ahead and helps onto an enemy in sight. Numbers, words, sounds:
    /// Resources/TankSettings. Lander: Shift Jam > Mini Games > Land Tanks (D-0428).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TankGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The ring's middle: x to the right, z away.")] private Transform field;
        [SerializeField] private Vector2 half = new Vector2(36f, 24f);
        [SerializeField, Tooltip("The walls' boxes on the field: middle x, y, half width, half depth.")] private Transform[] walls = new Transform[0];
        [SerializeField] private Vector2 wallHalf = new Vector2(4.6f, 0.5f);
        [SerializeField] private Transform mine;
        [SerializeField] private Transform[] standing = new Transform[0], driving = new Transform[0];
        [SerializeField] private Transform shell;

        private TankSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TankBattle _fight;
        private Interactor _asked;
        private readonly List<Transform> _shells = new List<Transform>();
        private readonly Dictionary<TankBattle.Tank, Transform> _bodies = new Dictionary<TankBattle.Tank, Transform>();
        private readonly Dictionary<Transform, Transform> _towers = new Dictionary<Transform, Transform>();
        private readonly Dictionary<Transform, Vector3> _size = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, (Vector3 at, Quaternion turn)> _parked = new Dictionary<Transform, (Vector3, Quaternion)>();
        private bool _finished, _mouse;
        private ToyWreck[] _wrecks;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = TankSettings.Load();
            _voice = new MiniGameVoice(gameObject, 0.3f);
            shell.gameObject.SetActive(false);
            Know(mine); foreach (Transform t in standing) Know(t); foreach (Transform t in driving) Know(t);
        }

        private void Know(Transform t)
        {
            _size[t] = t.localScale; _parked[t] = (t.localPosition, t.localRotation);
            foreach (Transform c in t.GetComponentsInChildren<Transform>()) if (c.name.Contains("tower")) { _towers[t] = c; break; }
        }

        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        /// <summary>The walls as the rules know them; also for the lander's check.</summary>
        public static Rect[] WallBoxes(Transform field, Transform[] walls, Vector2 wallHalf)
        {
            var boxes = new Rect[walls.Length];
            for (int i = 0; i < walls.Length; i++)
            {
                Vector3 at = field.InverseTransformPoint(walls[i].position);
                bool turned = Mathf.Abs(Vector3.Dot(field.InverseTransformDirection(walls[i].right), Vector3.forward)) > 0.7f;
                Vector2 h = turned ? new Vector2(wallHalf.y, wallHalf.x) : wallHalf;
                boxes[i] = new Rect(at.x - h.x, at.z - h.y, h.x * 2f, h.y * 2f);
            }
            return boxes;
        }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin();
            }
            if (!session.Active || _fight == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_finished) { if (k.Confirm) Begin(); return; }
            if (k.PointerMoved || k.Click) _mouse = true; else if (!k.HasPointer) _mouse = false;
            _fight.Tick(Time.deltaTime, k.Stick, Aim(k), k.ConfirmHeld || k.Click);
            Show();
            if (_fight.Over) Finish();
        }

        private float Aim(in MiniGameInput k)
        {
            TankBattle.Tank me = _fight.Me;
            if (_mouse && k.HasPointer)
            {
                Ray ray = session.View.ScreenPointToRay(k.Pointer);
                if (new Plane(field.up, field.position + field.up * 3f).Raycast(ray, out float far))
                {
                    Vector3 p = field.InverseTransformPoint(ray.GetPoint(far));
                    return TankBattle.Angle(new Vector2(p.x, p.z) - me.Pos);
                }
            }
            TankBattle.Tank seen = _fight.Seen();
            return seen != null ? TankBattle.Angle(seen.Pos - me.Pos) : me.Heading;
        }

        private void Begin()
        {
            _finished = false; _mouse = false; Wrecks(true);
            _fight = new TankBattle(_s, half, WallBoxes(field, walls, wallHalf), System.Environment.TickCount);
            _fight.Fired += _ => _voice.Play(_s.fire);
            _fight.Bounced += _ => _voice.Play(_s.bounce);
            _fight.Struck += OnStruck;
            _fight.NewWave += Dress;
            Dress();
        }

        /// <summary>Gives every tank of the wave its toy.</summary>
        private void Dress()
        {
            _bodies.Clear();
            foreach (Transform t in _size.Keys) { t.DOKill(); t.localScale = _size[t]; t.gameObject.SetActive(false); }
            int still = 0, moving = 0;
            foreach (TankBattle.Tank t in _fight.Tanks)
            {
                Transform body = t.Mine ? mine : t.Still ? standing[still++ % standing.Length] : driving[moving++ % driving.Length];
                _bodies[t] = body; body.gameObject.SetActive(true);
            }
            Title(); Show();
        }

        private void Title() => _hud.Show(string.Format(_s.title, _fight.Wave + 1, _s.waves.Length, Mathf.Max(0, _fight.Me.Hits)), _s.keys);

        private void Show()
        {
            foreach (var (tank, body) in _bodies)
            {
                if (!tank.Alive) continue;
                body.localPosition = new Vector3(tank.Pos.x, 0f, tank.Pos.y);
                body.localRotation = Quaternion.Euler(0f, tank.Heading, 0f);
                if (_towers.TryGetValue(body, out Transform tower)) tower.rotation = field.rotation * Quaternion.Euler(0f, tank.Turret, 0f);
                if (tank.Mine) { bool on = !tank.Safe_ || (int)(Time.time * 12f) % 2 == 0; if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on); }
            }
            while (_shells.Count < _fight.Shells.Count) _shells.Add(Instantiate(shell, field));
            for (int i = 0; i < _shells.Count; i++)
            {
                bool on = i < _fight.Shells.Count;
                if (_shells[i].gameObject.activeSelf != on) _shells[i].gameObject.SetActive(on);
                if (on) _shells[i].localPosition = new Vector3(_fight.Shells[i].Pos.x, 3.4f, _fight.Shells[i].Pos.y);
            }
        }

        private void OnStruck(TankBattle.Tank t)
        {
            _voice.At(_bodies.TryGetValue(t, out Transform struck) ? struck : null).Good(_s.hit);
            if (t.Mine) Title();
            if (t.Alive || !_bodies.TryGetValue(t, out Transform body)) return;
            body.gameObject.SetActive(true);
            // D-0557: to pieces, as his other toys
            ToyPopSettings pop = ToyPopSettings.Load();
            if (pop != null) ToyPop.Shatter(body, body.position + field.up * 1.5f, field.up * 6f, 5f, pop);
            body.gameObject.SetActive(false);
        }

        private void Finish()
        {
            _finished = true;
            foreach (Transform s in _shells) s.gameObject.SetActive(false);
            _voice.End(_fight.Won, _s.win, _s.lose);
            _hud.Show(_fight.Won ? _s.won : _s.lost, _s.againKeys);
            if (_fight.Won) Objectives.AwardStar(_s.star);
            PlayLog.Tell("tanks: " + (_fight.Won ? "won" : "lost in wave " + (_fight.Wave + 1)));
        }

        /// <summary>D-0557: parked, they can be shot; in the battle only the rules count.</summary>
        private void Wrecks(bool playing) { if (_wrecks == null) _wrecks = GetComponentsInChildren<ToyWreck>(true); foreach (ToyWreck w in _wrecks) if (w != null) w.Playing(playing); }

        private void Stop()
        {
            _hud.Hide(); bool played = _fight != null;
            _fight = null; _bodies.Clear();
            foreach (Transform s in _shells) if (s != null) s.gameObject.SetActive(false);
            foreach (var (t, at) in _parked)
            {
                if (t == null) continue;
                t.DOKill(); t.localScale = _size[t]; t.localPosition = at.at; t.localRotation = at.turn; t.gameObject.SetActive(true);
                if (_towers.TryGetValue(t, out Transform tower)) tower.localRotation = Quaternion.identity;
            }
            if (played) Wrecks(false);
        }
    }
}
