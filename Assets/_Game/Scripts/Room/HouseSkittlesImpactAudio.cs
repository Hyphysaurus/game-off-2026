using UnityEngine;

namespace ShiftJam
{
    /// <summary>Plays one accent per roll, followed by lighter, rate-limited wooden clacks.</summary>
    internal sealed class HouseSkittlesImpactAudio
    {
        private const float LeadClackGain = 0.8f;
        private const float LeadBodyGain = 0.36f;
        private const float FollowMinGain = 0.12f;
        private const float FollowMaxGain = 0.30f;
        private const float FollowMinImpact = 2f;
        private const float FollowFullImpact = 18f;
        private const double ContactCooldown = 0.055;
        private const float SourceSpatialBlend = 0.8f;
        private const float SourceMinDistance = 38f;
        private const float SourceMaxDistance = 115f;

        private readonly GameObject _emitter;
        private AudioSource _source;
        private AudioClip _clack;
        private AudioClip _thump;
        private bool _hitBall;
        private double _nextContactTime;

        internal HouseSkittlesImpactAudio(GameObject emitter) => _emitter = emitter;

        internal bool IsRolling { get; private set; }

        internal void BeginRoll()
        {
            Reset();
            IsRolling = true;
        }

        internal void EndRoll() => IsRolling = false; // Allow the last clack's tail to finish when scoring.

        internal void Reset()
        {
            EndRoll();
            _hitBall = false;
            _nextContactTime = 0d;
            if (_source != null) _source.Stop();
        }

        internal void PlayContact(bool hitBall, float impactSpeed)
        {
            if (!IsRolling) return;
            double now = Time.fixedTimeAsDouble;
            if (!_hitBall)
            {
                // Do not let a pin settling or a pin-pin contact steal the first-hit accent.
                if (!hitBall) return;
                _hitBall = true;
                _nextContactTime = now + ContactCooldown;
                EnsureVoice();
                _source.PlayOneShot(_clack, LeadClackGain);
                _source.PlayOneShot(_thump, LeadBodyGain);
                return;
            }

            if (impactSpeed < FollowMinImpact || now < _nextContactTime) return;
            // A shared cooldown also consumes the duplicate callback delivered to the other pin.
            _nextContactTime = now + ContactCooldown;
            float strength = Mathf.InverseLerp(FollowMinImpact, FollowFullImpact, impactSpeed);
            _source.PlayOneShot(_clack, Mathf.Lerp(FollowMinGain, FollowMaxGain, strength));
        }

        internal void Dispose()
        {
            Reset();
            if (_source != null) Object.Destroy(_source);   // the clips are shared baked assets (D-0412): kept
        }

        private void EnsureVoice()
        {
            if (_source != null) return;
            // Use the normal listener path so the game's master volume and mute apply to both cues.
            _source = _emitter.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.dopplerLevel = 0f;
            _source.spatialBlend = SourceSpatialBlend;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = SourceMinDistance;
            _source.maxDistance = SourceMaxDistance;
            _clack = ProceduralClips.WoodClack();
            _thump = ProceduralClips.Thump();
        }
    }
}
