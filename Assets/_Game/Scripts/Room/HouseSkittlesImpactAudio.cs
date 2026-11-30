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
            if (_source != null) Object.Destroy(_source);
            if (_clack != null) Object.Destroy(_clack);
            if (_thump != null) Object.Destroy(_thump);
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
            _clack = MakeWoodClack();
            _thump = ProceduralClips.Thump();
        }

        // Several short, unevenly spaced resonances and a dry attack sound like wood, without an imported asset.
        private static AudioClip MakeWoodClack()
        {
            const int sampleRate = 22050;
            const int noiseSeed = 19;
            const float seconds = 0.09f, attackSeconds = 0.0008f, tailSeconds = 0.008f;
            const float bodyHz = 710f, edgeHz = 1310f, ringHz = 2390f;
            const float bodyDecay = 62f, edgeDecay = 94f, ringDecay = 135f, noiseDecay = 220f;
            const float bodyGain = 0.44f, edgeGain = 0.25f, ringGain = 0.15f, noiseGain = 0.16f;
            const float radiansPerTurn = 2f * Mathf.PI;
            var samples = new float[Mathf.RoundToInt(seconds * sampleRate)];
            var random = new System.Random(noiseSeed);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float remaining = (float)(samples.Length - 1 - i) / sampleRate;
                float attack = Mathf.Clamp01(t / attackSeconds);
                float tail = Mathf.Clamp01(remaining / tailSeconds);
                float phase = radiansPerTurn * t;
                float noise = (float)(random.NextDouble() * 2d - 1d);
                samples[i] = attack * tail * (
                    bodyGain * Mathf.Sin(phase * bodyHz) * Mathf.Exp(-bodyDecay * t) +
                    edgeGain * Mathf.Sin(phase * edgeHz) * Mathf.Exp(-edgeDecay * t) +
                    ringGain * Mathf.Sin(phase * ringHz) * Mathf.Exp(-ringDecay * t) +
                    noiseGain * noise * Mathf.Exp(-noiseDecay * t));
            }

            var clip = AudioClip.Create("Skittles wood clack (generated)", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
