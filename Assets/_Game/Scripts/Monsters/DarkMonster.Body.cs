using UnityEngine;

namespace ShiftJam
{
    // Moving, the Animator, eyes, glow, sound and the gizmos. The class and its summary are in DarkMonster.cs.
    public sealed partial class DarkMonster
    {
        // ------------------------------------------------------------------------------------------------ moving

        /// <summary>Moves by <paramref name="velocity"/> with gravity, held inside its leash (when <paramref name="leashed"/>),
        /// out of the way (when <paramref name="lane"/>), clear of the flashlight and inside the cave, never faster than
        /// <paramref name="speed"/>; turns toward <paramref name="face"/>.</summary>
        private void Move(Vector3 velocity, Vector3 face, bool leashed, bool lane, float speed, float dt)
        {
            if (_cc == null || !_cc.enabled) return;
            Vector3 here = transform.position;
            if (velocity.sqrMagnitude > 0f)
            {
                Vector3 next = Keep(here + velocity * dt, leashed, lane);
                velocity = Vector3.ClampMagnitude(Level(next - here) / dt, speed);
            }
            if (_cc.isGrounded && _vertical < 0f) _vertical = -1f;
            _vertical -= _s.gravity * dt;
            // D-0246, kept ours in D-0248 (Feel would move it through walls): the slide back from a hit, through the same
            // controller (walls stop it), kept inside the cave and clear of the flashlight (no leash, no way rule: a hit may
            // push it across the way).
            Vector3 slide = _juice != null ? _juice.SlideStep() : Vector3.zero;
            if (slide.sqrMagnitude > 0f) slide = Vector3.ClampMagnitude(Level(Keep(here + slide, false, false) - here), slide.magnitude);
            _cc.Move((velocity + Vector3.up * _vertical) * dt + slide);
            face.y = 0f;
            if (face.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face, Vector3.up), _s.turnSpeed * dt);
        }

        /// <summary>The nearest point to <paramref name="point"/> it may stand on: inside its leash (if asked), out of the way
        /// from the cave's mouth to the flashlight (if asked), its body clear of the flashlight's spot (always), inside the cave.</summary>
        private Vector3 Keep(Vector3 point, bool leashed, bool lane)
        {
            Vector3 p = point;
            if (leashed)
            {
                Vector3 off = Level(p - _home);
                float most = _s.leash;
                if (off.sqrMagnitude > most * most) p = _home + off.normalized * most;
            }
            if (laneHalfWidth > 0f)
            {
                if (lane)
                {
                    Vector3 near = OnLane(p);
                    Vector3 off = Level(p - near);
                    float keep = laneHalfWidth + BodyRadius;
                    if (off.sqrMagnitude < keep * keep)
                    {
                        Vector3 side = off.sqrMagnitude > 1e-6f ? off.normalized : Level(_home - OnLane(_home)).normalized;
                        if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(Vector3.up, Level(laneTo - laneFrom)).normalized;
                        p = near + side * keep;
                    }
                }
                Vector3 fromTorch = Level(p - laneTo);
                float clear = _s.flashlightClear + BodyRadius;
                if (fromTorch.sqrMagnitude < clear * clear)
                {
                    Vector3 side = fromTorch.sqrMagnitude > 1e-6f ? fromTorch.normalized : Level(_home - laneTo).normalized;
                    if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(Vector3.up, Level(laneTo - laneFrom)).normalized;
                    p = new Vector3(laneTo.x, p.y, laneTo.z) + side * clear;
                }
            }
            if (cave.size.x > 0f)
            {
                float r = BodyRadius;
                p.x = Mathf.Clamp(p.x, cave.min.x + r, Mathf.Max(cave.min.x + r, cave.max.x - r));
                p.z = Mathf.Clamp(p.z, cave.min.z + r, Mathf.Max(cave.min.z + r, cave.max.z - r));
            }
            p.y = point.y;
            return p;
        }

        /// <summary>The nearest point on the kept way (level) to <paramref name="p"/>.</summary>
        private Vector3 OnLane(Vector3 p)
        {
            Vector3 a = Level(laneFrom), ab = Level(laneTo - laneFrom), q = Level(p);
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
            Vector3 on = a + ab * t;
            on.y = p.y;
            return on;
        }

        private static Vector3 Level(Vector3 v) { v.y = 0f; return v; }

        // ------------------------------------------------------------------------------------------------ the Animator

        /// <summary>Asks for a clip; it is played (cross-faded over <paramref name="fade"/> seconds) at the end of the frame.
        /// <paramref name="restart"/>: play it again from its start even if it is already the one shown (a second bump).</summary>
        private void SetClip(Clip clip, float fade = 0.2f, bool restart = false)
        {
            if (clip == _want && !restart) return;
            _want = clip; _wantFade = fade;
            _restart |= restart;
        }

        private void ApplyClip()
        {
            if (animator == null || !animator.enabled || (_want == _shown && !_restart) || !Resolve()) return;
            int hash = _hash[(int)_want];
            if (_held || animator.speed != 1f) { _held = false; animator.speed = 1f; }   // a new clip ends a wind-up's hold
            if (hash != 0) animator.CrossFadeInFixedTime(hash, _wantFade, 0, 0f);
            _shown = _want; _restart = false;
        }

        /// <summary>Each clip's state, worked out once the Animator runs: a name the controller does not have falls back
        /// (sense to the alert, dizzy to the hide, the rest to the kind's idle; no warning every frame); no idle either: 0
        /// (nothing played).</summary>
        private bool Resolve()
        {
            if (_resolved) return true;
            if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized || _kind == null) return false;
            int idle = Has(_kind.idle);
            _hash[(int)Clip.Idle] = idle;
            _hash[(int)Clip.Alert] = Or(Has(_kind.alert), idle);
            _hash[(int)Clip.Walk] = Or(Has(_kind.walk), idle);
            _hash[(int)Clip.Run] = Or(Has(_kind.run), _hash[(int)Clip.Walk]);
            _hash[(int)Clip.Back] = Or(Has(_kind.back), _hash[(int)Clip.Walk]);
            _hash[(int)Clip.Attack] = Or(Has(_kind.attack), idle);
            _hash[(int)Clip.Hit] = Or(Has(_kind.hit), idle);
            _hash[(int)Clip.Hide] = Or(Has(_kind.hide), _hash[(int)Clip.Alert]);
            _hash[(int)Clip.Die] = Or(Has(_kind.die), _hash[(int)Clip.Hit]);
            _hash[(int)Clip.Rest] = Or(Has(_kind.rest), idle);
            _hash[(int)Clip.Sense] = Or(Has(_kind.sense), _hash[(int)Clip.Alert]);
            _hash[(int)Clip.Dizzy] = Or(Has(_kind.dizzy), _hash[(int)Clip.Hide]);
            if (idle == 0 && !string.IsNullOrEmpty(_kind.idle))
            {
                // Not even the idle was found by name: the names are taken as written (the maker's report checked them
                // against the controller), so a mismatch costs one warning per change of clip, not a frozen monster.
                string[] names = { _kind.idle, _kind.alert, _kind.walk, _kind.run, _kind.back, _kind.attack, _kind.hit, _kind.hide, _kind.die, _kind.rest, _kind.sense, _kind.dizzy };
                for (int i = 0; i < names.Length; i++) _hash[i] = string.IsNullOrEmpty(names[i]) ? Animator.StringToHash(_kind.idle) : Animator.StringToHash(names[i]);
            }
            _resolved = true;
            return true;
        }

        /// <summary>The state's hash when layer 0 has it (by its own name, or under the layer's name), else 0.</summary>
        private int Has(string state)
        {
            if (string.IsNullOrEmpty(state)) return 0;
            int hash = Animator.StringToHash(state);
            if (animator.HasState(0, hash)) return hash;
            int full = Animator.StringToHash(animator.GetLayerName(0) + "." + state);
            return animator.HasState(0, full) ? full : 0;
        }

        private static int Or(int hash, int fallback) => hash != 0 ? hash : fallback;

        // ------------------------------------------------------------------------------------------------ eyes, glow and sound

        /// <summary>Calm, hunting or dizzy: the eye glints' and the glow's materials (only on a change); None: the glow out
        /// (the eyes are switched by ShowGlints).</summary>
        private void SetMood(Mood mood)
        {
            if (mood == _mood || _s == null) return;
            _mood = mood;
            if (mood == Mood.None)
            {
                if (halo != null && halo.enabled) halo.enabled = false;
                return;
            }
            Material eye = mood == Mood.Hunt ? _s.eyeHunt : mood == Mood.Dizzy ? _s.eyeDizzy : null;
            if (eye == null) eye = _s.eyeCalm;
            if (eye != null && glints != null)
                for (int i = 0; i < glints.Length; i++) if (glints[i] != null && glints[i].sharedMaterial != eye) glints[i].sharedMaterial = eye;
            if (halo == null) return;
            bool show = mode == Mode.Roam && _s.haloOn;
            Material glow = mood == Mood.Hunt ? _s.haloHunt : mood == Mood.Dizzy ? _s.haloDizzy : null;
            if (glow == null) glow = _s.haloCalm;
            if (glow == null) show = false;
            else if (halo.sharedMaterial != glow) halo.sharedMaterial = glow;
            if (halo.enabled != show) halo.enabled = show;
        }

        /// <summary>The glint while awake: breathing a little, blinking now and then, smaller when sleepy.</summary>
        private void Glints()
        {
            if (_glintScale.Length == 0) return;
            float now = Time.time;
            if (now >= _nextBlink)
            {
                _blinkEnd = now + _s.blinkSeconds;
                _nextBlink = now + _s.blinkEvery * Random.Range(0.6f, 1.4f);
            }
            bool open = (mode == Mode.Roam || _s.prizeGlint) && now >= _blinkEnd;
            float breath = 1f - _s.glintDepth * 0.5f * (1f + Mathf.Sin((now + _phase) * _s.glintBreath * 2f * Mathf.PI));
            if (_sleepy) breath *= _s.sleepyEyes;
            for (int i = 0; i < _glintScale.Length; i++)
            {
                Renderer r = glints[i];
                if (r == null) continue;
                if (r.enabled != open) r.enabled = open;
                if (open) r.transform.localScale = _glintScale[i] * breath;
            }
        }

        private void ShowGlints(bool show)
        {
            if (glints == null) return;
            for (int i = 0; i < glints.Length; i++) if (glints[i] != null && glints[i].enabled != show) glints[i].enabled = show;
        }

        private void PlayCue(CourseSounds.Cue cue, float pitch)
        {
            if (_audio == null || cue.clip == null || cue.volume <= 0f) return;
            _audio.pitch = pitch * (1f + Random.Range(-cue.pitchSpread, cue.pitchSpread));
            _audio.PlayOneShot(cue.clip, cue.volume);
        }

        /// <summary>D-0248: the moment's Feel player (its MonsterFeel instance: the sound and whatever else the moment
        /// has); with Feel Juice On off or no MonsterFeel under it, the moment's D-0228 cue as before.</summary>
        private void Say(MonsterJuice.Moment moment, CourseSounds.Cue old, float pitch)
        {
            if (_juice != null && _juice.Play(moment)) return;
            PlayCue(old, pitch);
        }

        /// <summary>This PC's player's root (the one named Player, found by Look), or null before it is found.</summary>
        private Transform PlayerRoot => _player != null ? _player.transform : null;

        private void OnDrawGizmosSelected()
        {
            if (mode != Mode.Roam) return;
            Vector3 home = Application.isPlaying ? _home : transform.position;
            MonsterSettings s = Application.isPlaying ? _s : Resources.Load<MonsterSettings>(MonsterSettings.ResourceName);
            if (s == null) return;
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
            DrawCircle(home, s.leash);
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.4f);
            DrawCircle(home, s.sight);
            Gizmos.color = new Color(0.6f, 1f, 1f, 0.6f);
            DrawCircle(home, s.wanderRadius);
            if (laneHalfWidth > 0f)
            {
                Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.8f);
                Gizmos.DrawLine(laneFrom, laneTo);
                DrawCircle(laneTo, s.flashlightClear);
            }
            if (cave.size.x > 0f)
            {
                Gizmos.color = new Color(0.4f, 0.4f, 1f, 0.5f);
                Gizmos.DrawWireCube(cave.center, cave.size);
                Gizmos.DrawSphere(caveBack, 0.5f);
            }
        }

        private static void DrawCircle(Vector3 centre, float radius)
        {
            const int sides = 32;
            Vector3 prev = centre + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                Vector3 next = centre + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
