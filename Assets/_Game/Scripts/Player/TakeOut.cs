using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0590, his "we should see our character equip it, same with other devices, bonus points if we can animate him taking it out of
    /// the backpack". A weapon or a tool chosen from the bar: the hand goes back over the shoulder with what it holds, that goes into
    /// the backpack, and the hand comes forward with the new one, which grows out of the pack with a small overshoot. Put away, the hand
    /// takes it back there. The right arm is the weapons', the left the flashlight's; each on its own layer over the walk (TakeRight,
    /// TakeLeft), so it is done on the run, in the air, anywhere.
    /// It never holds the player up: the choice itself is made at once as before (WeaponHolder, Carrier), and a trigger or an aim ends the
    /// move there and then. In first person, where the hands are on the gun, the gun comes up from under the view instead.
    /// Added by the WeaponHolder of a player with keys. Numbers and sounds: Resources/Antics.
    /// </summary>
    [DefaultExecutionOrder(95)]   // after the Inventory (90) has chosen, before the WeaponHolder (100) asks how far the arm is
    [DisallowMultipleComponent]
    public sealed class TakeOut : MonoBehaviour
    {
        private const float Nothing = 0.001f;   // as good as gone, and still a size to measure by

        private enum Step { None, Back, Out }

        private sealed class Arm
        {
            public bool left; public string layer; public int index = -1, time;
            public Step step; public float t, weight; public bool hurry;
            public Transform hand, coming, going;
            public Vector3 size, at; public Quaternion turn;
        }

        private readonly Arm _right = new Arm { layer = "TakeRight", time = Animator.StringToHash("TakeRight") };
        private readonly Arm _left = new Arm { left = true, layer = "TakeLeft", time = Animator.StringToHash("TakeLeft") };
        private AnticsSettings _s; private WeaponHolder _holder; private PlayerBody _body; private Animator _animator; private Shifter _shifter;
        private AudioSource _ear; private float _view;

        /// <summary>First person: how far under the view the gun still is, 1 to 0 (a little under 0 as it overshoots).</summary>
        public float Dip { get; private set; }

        private void Awake() { _s = AnticsSettings.Load(); _holder = GetComponent<WeaponHolder>(); TryGetComponent(out _body); TryGetComponent(out _shifter); }
        private void OnEnable() { if (_shifter != null) _shifter.ShiftStarted += OnShift; }
        private void OnDisable() { if (_shifter != null) _shifter.ShiftStarted -= OnShift; Stop(); }
        private void OnShift(ShiftSize _) => Stop();

        // ---------- what the hands ask ----------

        /// <summary>The weapon in hand changes (either may be null: put away, taken out of an empty hand).</summary>
        public void Weapons(Weapon going, Weapon coming)
        {
            if (!_s.takeOut || !isActiveAndEnabled) return;
            if (_holder != null && _holder.FirstPerson) { End(_right); if (coming != null) { _view = _s.viewSeconds; Dip = 1f; Sound(_s.open, _s.openVolume); } return; }
            Begin(_right, going != null ? going.transform : null, coming != null ? coming.transform : null);
        }

        /// <summary>A one-handed tool comes out of its slot. False: it is in the hand as it is.</summary>
        public bool Tool(Transform coming, bool left) => _s.takeOut && isActiveAndEnabled && !(_holder != null && _holder.FirstPerson) && Begin(left ? _left : _right, null, coming);

        /// <summary>A one-handed tool goes into its slot: true if this carries it there, and switches it off when it is.</summary>
        public bool ToolAway(Transform going, bool left) => _s.takeOut && isActiveAndEnabled && !(_holder != null && _holder.FirstPerson) && Begin(left ? _left : _right, going, null);

        /// <summary>The hook's gun, its line wound in: the right hand takes it back, on the same way that may bring a weapon out.</summary>
        public bool HookAway(Transform gun)
        {
            if (!_s.takeOut || !isActiveAndEnabled || (_holder != null && _holder.FirstPerson)) return false;
            if (_right.step == Step.None) return Begin(_right, gun, null);
            if (_right.step != Step.Back || _right.going != null || _right.hand == null || _right.t > _s.backSeconds * 0.6f) return false;
            _right.going = gun; Sits(_right);
            return true;
        }
        private static void Sits(Arm a) { a.at = a.hand.InverseTransformPoint(a.going.position); a.turn = Quaternion.Inverse(a.hand.rotation) * a.going.rotation; }

        /// <summary>True until the arm is done with the backpack and may hold this thing its own way.</summary>
        public bool Reaching(Component thing) => thing != null && (Has(_right, thing.transform) || Has(_left, thing.transform));
        private bool Has(Arm a, Transform thing) => a.coming == thing && (a.step == Step.Back || (a.step == Step.Out && a.t < _s.outSeconds * _s.armsFree));

        /// <summary>True while this thing is still on its way into the backpack: it stays switched on, in the hand.</summary>
        public bool Leaves(Component thing) => thing != null && (_right.going == thing.transform || _left.going == thing.transform);

        /// <summary>The trigger or the aim: the weapon is in the hand now.</summary>
        public void Hurry() => Hurry(_right);

        /// <summary>This thing is somebody else's from here on (dropped, boxed, carried through a door): its size back, and hands off.</summary>
        public void Forget(Component thing) { if (thing == null) return; if (_right.coming == thing.transform || _right.going == thing.transform) End(_right); if (_left.coming == thing.transform || _left.going == thing.transform) End(_left); }

        /// <summary>Both arms at once where they would have ended.</summary>
        public void Stop() { End(_right); End(_left); Dip = 0f; _view = 0f; }

        // ---------- the move ----------

        private bool Begin(Arm a, Transform going, Transform coming)
        {
            End(a);
            if ((going == null && coming == null) || !Ready(a)) return false;
            a.going = going; a.coming = coming; a.step = Step.Back; a.t = 0f; a.hurry = false;
            if (going != null) Sits(a);
            if (coming != null) { a.size = coming.localScale; coming.localScale = a.size * Nothing; }
            Sound(_s.open, _s.openVolume);
            return true;
        }

        private bool Ready(Arm a)
        {
            Animator body = _body != null && _body.Animator != null ? _body.Animator : _animator != null ? _animator : GetComponentInChildren<Animator>();
            if (body == null || !body.isActiveAndEnabled || !body.isHuman) return false;
            if (body != _animator || a.index < 0) { _animator = body; a.index = body.GetLayerIndex(a.layer); a.hand = body.GetBoneTransform(a.left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); }
            return a.index >= 0 && a.hand != null;
        }

        private void Hurry(Arm a)
        {
            if (a.step == Step.Back) Arrive(a);
            if (a.step != Step.Out) return;
            a.hurry = true; a.t = Mathf.Max(a.t, _s.outSeconds * _s.armsFree);
            if (a.coming != null) a.coming.localScale = a.size;
        }

        /// <summary>The hand is in the backpack: one goes in, the other comes out.</summary>
        private void Arrive(Arm a)
        {
            if (a.going != null) a.going.gameObject.SetActive(false);
            a.going = null; a.step = Step.Out; a.t = 0f;
            if (a.coming == null) { Sound(_s.stow, _s.stowVolume); return; }
            Sound(_s.grab, _s.grabVolume);
            if (_s.puff != null) MiniGameBursts.Play(_s.puff, transform.TransformPoint(_s.backpack), _s.puffSize * Scale);
        }

        private void End(Arm a)
        {
            if (a.going != null) a.going.gameObject.SetActive(false);
            if (a.coming != null) a.coming.localScale = a.size;
            a.going = a.coming = null; a.step = Step.None; a.hurry = false;
        }

        private float Scale => _holder != null ? _holder.Scale : Mathf.Max(1e-4f, transform.lossyScale.y);

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool locked = _holder != null && _holder.Locked;   // a roll, a hit: the arms are that move's
            Run(_right, dt, locked); Run(_left, dt, locked);
            if (_view > 0f)
            {
                _view = Mathf.Max(0f, _view - dt);
                float k = -_view / Mathf.Max(0.02f, _s.viewSeconds);   // -1 to 0: up, a touch too far, and back
                Dip = -(2.2f * k * k * k + 1.2f * k * k);
            }
        }

        private void Run(Arm a, float dt, bool locked)
        {
            if (a.step == Step.None && a.weight <= 0f) return;
            if (_animator == null || !_animator.isActiveAndEnabled) { End(a); a.weight = 0f; return; }
            if (locked && a.step != Step.None) Hurry(a);
            float clip = _s.clipTo; a.t += dt;
            if (a.step == Step.Back)
            {
                float k = Mathf.Clamp01(a.t / _s.backSeconds);
                clip = Mathf.Lerp(_s.clipFrom, _s.clipIn, Mathf.SmoothStep(0f, 1f, k));
                a.weight = Mathf.MoveTowards(a.weight, 1f, dt / (0.4f * _s.backSeconds));
                if (k >= 1f) Arrive(a);
            }
            else if (a.step == Step.Out)
            {
                float k = Mathf.Clamp01(a.t / _s.outSeconds);
                clip = Mathf.Lerp(_s.clipIn, _s.clipTo, 1f - (1f - k) * (1f - k));
                if (k > _s.armsFree || a.coming == null && k > 0.35f) a.weight = Mathf.MoveTowards(a.weight, 0f, dt / (a.hurry ? 0.06f : Mathf.Max(0.05f, _s.outSeconds * (1f - _s.armsFree))));
                float grown = a.hurry ? 1f : Mathf.Clamp01(a.t / _s.popSeconds);
                if (a.coming != null) a.coming.localScale = a.size * Grown(grown);
                if (k >= 1f && grown >= 1f && a.weight <= 0f) End(a);
            }
            else a.weight = Mathf.MoveTowards(a.weight, 0f, dt / 0.08f);
            _animator.SetFloat(a.time, clip / Mathf.Max(0.01f, _s.clipLength));
            _animator.SetLayerWeight(a.index, a.weight);
        }

        private float Grown(float k) => k >= 1f ? 1f : k < 0.6f ? Mathf.Lerp(_s.popFrom, _s.popMost, Mathf.Sin(k / 0.6f * Mathf.PI * 0.5f)) : Mathf.Lerp(_s.popMost, 1f, Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f));

        private void LateUpdate() { Hold(_right); Hold(_left); }

        /// <summary>What goes away stays in the hand as it sat there, wherever the hand is taken.</summary>
        private static void Hold(Arm a) { if (a.going != null && a.hand != null) a.going.SetPositionAndRotation(a.hand.TransformPoint(a.at), a.hand.rotation * a.turn); }

        private void Sound(AudioClip[] of, float volume)
        {
            if (of == null || of.Length == 0 || volume <= 0f) return;
            AudioClip c = of[Random.Range(0, of.Length)]; if (c == null) return;
            if (_ear == null) { var noise = new GameObject("Backpack sound"); noise.transform.SetParent(transform, false); _ear = noise.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            _ear.pitch = _s.pitch * Random.Range(0.94f, 1.06f) * (Scale > 2f ? 0.72f : 1f); _ear.PlayOneShot(c, volume);
        }
    }
}
