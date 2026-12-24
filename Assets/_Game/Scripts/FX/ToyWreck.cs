using UnityEngine;

namespace ShiftJam
{
    /// <summary>A parked toy vehicle that can be shot to pieces (D-0557, his note: "tanks, helicopters, should be destructible"): it pops into
    /// its own parts as the monsters do, and stands there whole again after a while. While its mini game is played it is out of
    /// harm's way and not solid (Playing).</summary>
    [RequireComponent(typeof(Damageable))]
    public sealed class ToyWreck : MonoBehaviour
    {
        [SerializeField, Tooltip("What shots hit. On this object or a child.")] private Collider shell;
        [SerializeField, Min(0.1f), Tooltip("How tall it stands, world units: the pieces and the puff are sized by it.")] private float tall = 5f;
        [SerializeField, Min(0f), Tooltip("Seconds until it is back.")] private float backAfter = 20f;
        private Damageable _health;
        private bool _broken, _playing;
        private float _backAt;
        private Renderer[] _looks; private bool[] _were;   // hidden by itself too: far from the player they are switched off, and ToyBreak only hides what is drawn

        public bool Broken => _broken;

        private void Awake() => _health = GetComponent<Damageable>();
        private void OnEnable() => _health.Died += Break;
        private void OnDisable() => _health.Died -= Break;

        private void Break(DamageInfo hit)
        {
            if (_broken || _playing) return;
            _broken = true; _backAt = Time.time + backAfter; if (shell != null) shell.enabled = false;
            ToyBreak.Of(this).Begin(hit, tall, () => false, () => Show(false));   // a wait of its own: no floppy flight, it has no bones
        }

        private void Show(bool on)
        {
            if (!on) { if (!_broken) return; _looks = GetComponentsInChildren<Renderer>(true); _were = new bool[_looks.Length]; for (int i = 0; i < _looks.Length; i++) { _were[i] = true; _looks[i].enabled = false; } return; }
            if (_looks == null) return; for (int i = 0; i < _looks.Length; i++) if (_looks[i] != null && _were[i]) _looks[i].enabled = true; _looks = null;
        }

        private void Update() { if (_broken && !_playing && Time.time >= _backAt) Whole(true); }

        private void Whole(bool grow)
        {
            if (_broken) { Show(true); ToyBreak.Of(this).Restore(grow); }
            _broken = false; _health.ResetState(); if (shell != null) shell.enabled = !_playing;
        }

        /// <summary>Its mini game begins or ends: whole at once, and only a target while nobody plays.</summary>
        public void Playing(bool on) { if (_health == null) return; _playing = on; Whole(false); }
    }
}
