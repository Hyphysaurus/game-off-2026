using UnityEngine;

namespace ShiftJam
{
    // The light rule, what it senses and what it decides to do. The class and its summary are in DarkMonster.cs.
    public sealed partial class DarkMonster
    {
        // ------------------------------------------------------------------------------------------------ the light rule

        /// <summary>An ordinary toy: settles into its rest pose (at once on the first frame, a Continue on a lit slot), eyes
        /// and glow out; a hit tips it over (OnBlocked).</summary>
        private void Freeze(bool atOnce)
        {
            _state = State.Frozen;
            _health.DamageScale = 0f;   // hits are heard through Blocked: they tip it, they take no health
            if (_juice != null) _juice.Clear();   // D-0248: its Feel players stopped
            ShowGlints(false);
            SetMood(Mood.None);
            if (_mark != null) _mark.Hide();
            _beam = _seesToy = _kidNear = false;
            _beamFor = 0f;
            _toy = null;
            if (animator == null) return;
            if (!animator.enabled) { animator.enabled = true; _shown = Clip.None; }
            animator.speed = 1f; _held = false;
            if (atOnce && Resolve())
            {
                if (_hash[(int)Clip.Rest] != 0) { animator.Play(_hash[(int)Clip.Rest], 0, _kind != null ? _kind.restAt : 0f); animator.Update(0f); }
                _want = _shown = Clip.Rest;
                animator.enabled = false;
                return;
            }
            SetClip(Clip.Rest, _s.freezeSeconds);
            _freezeAt = Time.time + _s.freezeSeconds + 0.05f;
        }

        /// <summary>The room went dark again (a New Game or "bedroom reset" in the loaded scene, or the first frame in the
        /// dark): alive.</summary>
        private void Wake()
        {
            EndTip();
            if (animator != null) { if (!animator.enabled) { animator.enabled = true; _shown = Clip.None; } animator.speed = 1f; }
            _held = false;
            _health.DamageScale = mode == Mode.StayPut ? 0f : 1f;   // a prize behind the glass takes no hits
            _state = State.Idle; _stateAt = Time.time;
            SetClip(Clip.Idle);
        }

        /// <summary>A hit turned away (Damage Scale 0): on a frozen cave monster it tips it over like a toy, or, lying
        /// tipped, starts its lie again.</summary>
        private void OnBlocked(DamageInfo hit)
        {
            if (_state != State.Frozen || mode != Mode.Roam || _s.tipAngle <= 0f) return;
            float now = Time.time;
            if (_tip == Tip.Lying) { _tipUntil = now + _s.tipLie; PlayCue(_s.bump, 1f); return; }
            if (_tip != Tip.None) return;
            Vector3 dir = Level(hit.Knock);
            if (dir.sqrMagnitude < 1e-6f) dir = Level(transform.position - hit.Point);
            if (dir.sqrMagnitude < 1e-6f) dir = Level(transform.forward);
            dir.Normalize();
            if (animator != null && animator.enabled) animator.enabled = false;   // the rest pose as it stands
            _tipFromPos = transform.position; _tipFromTurn = transform.rotation;
            _tipAxis = Vector3.Cross(Vector3.up, dir).normalized;
            _tipPivot = _tipFromPos + dir * BodyRadius;   // over its own edge, away from the hit (its capsule stays on: a lying toy still takes a dart)
            _tip = Tip.Falling; _tipAt = now;
            GameEvents.RaiseMonsterTipped(this);
        }

        private void TickTip()
        {
            if (_tip == Tip.None) return;
            float now = Time.time;
            switch (_tip)
            {
                case Tip.Falling:
                {
                    float k = Mathf.Clamp01((now - _tipAt) / _s.tipSeconds);
                    PoseTipped(_s.tipAngle * k * k);   // falls faster as it goes, like a toy
                    if (k >= 1f) { _tip = Tip.Lying; _tipUntil = now + _s.tipLie; PlayCue(_s.bump, 1f); }
                    break;
                }
                case Tip.Lying:
                    if (now >= _tipUntil) { _tip = Tip.Rising; _tipAt = now; }
                    break;
                case Tip.Rising:
                {
                    float k = Mathf.Clamp01((now - _tipAt) / _s.tipRightSeconds);
                    PoseTipped(_s.tipAngle * (1f - Mathf.SmoothStep(0f, 1f, k)));
                    if (k >= 1f) EndTip();
                    break;
                }
            }
        }

        private void PoseTipped(float degrees)
        {
            Quaternion turn = Quaternion.AngleAxis(degrees, _tipAxis);
            transform.SetPositionAndRotation(_tipPivot + turn * (_tipFromPos - _tipPivot), turn * _tipFromTurn);
        }

        /// <summary>Upright again where it stood before the tip (at once).</summary>
        private void EndTip()
        {
            if (_tip == Tip.None) return;
            _tip = Tip.None;
            bool on = _cc != null && _cc.enabled;
            if (on) _cc.enabled = false;   // off and on again: the controller takes the moved spot (it may walk this frame)
            transform.SetPositionAndRotation(_tipFromPos, _tipFromTurn);
            if (on) _cc.enabled = true;
        }

        // ------------------------------------------------------------------------------------------------ senses

        private void Senses()
        {
            float now = Time.time;
            if (now >= _nextLight)
            {
                _nextLight = now + _s.lightEvery;
                float since = now - _lightCheckedAt;
                _lightCheckedAt = now;
                _beam = Beamed(out _beamFrom);
                if (_beam) { _lastScare = now; _beamFor += since; }
                else if (now - _lastScare > _s.beamForget) _beamFor = 0f;
            }
            if (now >= _nextLook)
            {
                _nextLook = now + _s.lookEvery;
                Look(now);
            }
        }

        /// <summary>True when a switched-on flashlight's beam is on its middle; <paramref name="from"/> is that beam's lens.</summary>
        private bool Beamed(out Vector3 from)
        {
            from = Vector3.zero;
            Vector3 middle = Middle;
            for (int i = 0; i < Flashlight.Lit.Count; i++)
            {
                Flashlight torch = Flashlight.Lit[i];
                if (torch == null || !LightQuery.Shines(torch, middle, transform)) continue;
                from = torch.Beam.transform.position;
                return true;
            }
            return false;
        }

        /// <summary>Finds this PC's own player (the one named Player) and asks: a toy it can see within its sight (longer
        /// once it is after it, shorter when sleepy), or the kid near?</summary>
        private void Look(float now)
        {
            _seesToy = _kidNear = false;
            if (_player == null)
            {
                if (now < _findAgain) return;
                _findAgain = now + 1f;
                GameObject own = GameObject.Find("Player");   // online, this PC's own player (others' copies are "Player 2"...)
                if (own == null || !own.TryGetComponent(out _player)) return;
                _shifter = own.GetComponent<Shifter>();
                _playerBody = own.GetComponent<CharacterController>();
            }
            Transform body = PlayerBody();
            if (body == null) { _toy = null; return; }
            Vector3 at = body.position;
            bool toySized = _shifter == null || _shifter.Size == ShiftSize.Toy;
            if (!toySized)
            {
                Vector3 flat = at - transform.position; flat.y = 0f;
                if (flat.sqrMagnitude <= _s.kidReach * _s.kidReach) { _kidNear = true; _kidAt = at; _lastScare = now; }
                _toy = null;
                return;
            }
            float sight = _s.sight * (_sleepy ? _s.sleepySight : 1f) * (Hunting ? _s.keepTrack : 1f);
            if ((at - transform.position).sqrMagnitude > sight * sight) return;
            Vector3 chest = at + Vector3.up * (0.5f * 1.8f * PlayerScale);
            Vector3 eye = transform.TransformPoint(_cc.center + Vector3.up * (_cc.height * 0.25f));
            if (!Clear(eye, chest, body)) return;
            _seesToy = true; _toy = body; _lastSeen = now;
        }

        /// <summary>The body that stands for this PC's player on foot: the first-person body while it is in use, else the
        /// player. Null while it drives (the motor is parked) or is gone.</summary>
        private Transform PlayerBody()
        {
            if (_player == null || !_player.gameObject.activeInHierarchy) return null;
            FirstPersonMode fp = FirstPersonMode.Active;
            if (fp != null && fp.Body != null && fp.Body.isActiveAndEnabled) return fp.Body.transform;
            return _player.isActiveAndEnabled ? _player.transform : null;
        }

        /// <summary>Nothing solid between its eyes and the toy's chest (itself and the player aside).</summary>
        private bool Clear(Vector3 from, Vector3 to, Transform body)
        {
            Vector3 way = to - from;
            float distance = way.magnitude;
            if (distance < 1e-4f) return true;
            int count = Physics.RaycastNonAlloc(from, way / distance, Hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform t = Hits[i].transform;
                if (t.IsChildOf(transform) || t.IsChildOf(body) || (_player != null && t.IsChildOf(_player.transform))) continue;
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------------------------------------------ what it does

        /// <summary>This frame's level velocity (world units a second), where it faces, whether its leash holds it, whether
        /// the way to the flashlight is kept (everything but a chase and its bump), and the most speed it may have.</summary>
        private Vector3 Think(out Vector3 face, out bool leashed, out bool lane, out float speed)
        {
            float now = Time.time;
            face = Vector3.zero; leashed = false; lane = true; speed = 0f;
            Vector3 here = transform.position;

            // A beam or the kid comes first (not while dizzy or flinching from a hit).
            if (_state != State.Dizzy && _state != State.Hurt)
            {
                bool scared = _state == State.Flinch || _state == State.Flee || _state == State.Hide;
                if (_beam && _beamFor >= _s.dizzyAfter) { StartDizzy(now); return Vector3.zero; }
                bool beamScares = _beam && !_s.lightStuns;   // D-0241: the light stuns; it no longer sends them running
                if (!scared)
                {
                    if (beamScares) StartFlinch();
                    else if (_kidNear) StartFlee(_kidAt);
                }
                else if (_state == State.Hide && (beamScares || _kidNear)) _scareFrom = beamScares ? _beamFrom : _kidAt;
                // D-0318: in the light it gives ground, facing the beam, until the beam makes it dizzy
                if (_beam && _s.lightStuns && _s.beamPushes && !scared && _state != State.Strike && _state != State.Windup)
                {
                    Vector3 away = Level(here - _beamFrom);
                    if (away.sqrMagnitude > 1e-4f)
                    {
                        face = -away;
                        SetClip(Clip.Walk);
                        speed = _s.creepSpeed * _s.beamPushShare * Pace;
                        return away.normalized * speed;
                    }
                }
            }

            switch (_state)
            {
                case State.Idle:
                {
                    if (_seesToy) { StartSense(now); return Vector3.zero; }
                    if (Level(here - _home).sqrMagnitude > _s.wanderRadius * _s.wanderRadius + 0.25f) { StartReturn(); return Vector3.zero; }
                    SetClip(Clip.Idle);
                    if (now >= _wanderAt && _s.wanderRadius > 0f) StartWander(now, here);
                    return Vector3.zero;
                }
                case State.Wander:
                {
                    if (_seesToy) { StartSense(now); return Vector3.zero; }
                    Vector3 step = Level(_wanderTo - here);
                    if (step.magnitude <= 0.3f || now >= _stateAt + _s.wanderSeconds) { ToIdle(now); return Vector3.zero; }
                    face = step;
                    SetClip(Clip.Walk);
                    speed = _s.creepSpeed * Pace;
                    return step.normalized * speed;
                }
                case State.Sense:
                {
                    if (_toy != null) face = Level(_toy.position - here);
                    SetClip(Clip.Sense);
                    if (now >= _stateAt + _s.senseSeconds) { _state = State.Chase; _stateAt = now; }
                    return Vector3.zero;
                }
                case State.Chase:
                {
                    if (_toy == null || (!_seesToy && now - _lastSeen > _s.loseAfter)) { StartReturn(); return Vector3.zero; }
                    Vector3 to = Level(_toy.position - here);
                    float distance = to.magnitude;
                    float reach = BodyRadius + ToyRadius + _s.bumpGap;
                    face = to;
                    if (distance <= reach && !OverHead && now >= _bumpReady && BumpAllowed(now)) { StartWindup(now); return Vector3.zero; }
                    Vector3 want = _toy.position - (distance > 1e-4f ? to / distance : transform.forward) * (reach * 0.9f);
                    Vector3 goal = Keep(want, true, false);
                    if (Level(goal - want).sqrMagnitude > 0.01f) goal = Keep(goal, true, true);   // held back: it waits outside the way
                    Vector3 step = Level(goal - here);
                    leashed = true; lane = false;
                    if (step.magnitude > 0.15f)
                    {
                        speed = _s.chaseSpeed * Pace;
                        SetClip(Clip.Run);
                        return step.normalized * speed;
                    }
                    SetClip(Clip.Alert);   // at the end of its leash (or the flashlight's edge): it watches
                    return Vector3.zero;
                }
                case State.Windup:
                {
                    if (_toy != null) face = Level(_toy.position - here);
                    lane = false;
                    SetClip(Clip.Attack);
                    if (!_held && now >= _stateAt + _s.windupPoseAt && animator != null && _shown == Clip.Attack)
                    {
                        _held = true; animator.speed = 0f;   // the tell: it rears back and holds
                    }
                    if (now >= _stateAt + _s.windupSeconds)
                    {
                        if (animator != null) animator.speed = 1f;
                        _held = false;
                        _state = State.Strike; _stateAt = now; _bumped = false;
                    }
                    return Vector3.zero;
                }
                case State.Strike:
                {
                    if (_toy != null) face = Level(_toy.position - here);
                    lane = false;
                    SetClip(Clip.Attack);
                    if (!_bumped && now >= _stateAt + _s.strikeSeconds) { _bumped = true; Push(); }
                    if (now >= _stateAt + _s.strikeSeconds + _s.bumpFollow)
                    {
                        _state = State.Back; _stateAt = now;
                        _bumpReady = now + _s.bumpCooldown;
                    }
                    return Vector3.zero;
                }
                case State.Back:
                {
                    Vector3 away = _toy != null ? Level(here - _toy.position) : -Level(transform.forward);
                    if (away.sqrMagnitude < 1e-6f) away = -Level(transform.forward);
                    face = -away;
                    SetClip(Clip.Back);
                    if (now >= _stateAt + _s.backSeconds)
                    {
                        if (_seesToy) { _state = State.Chase; _stateAt = now; }
                        else StartReturn();
                        return Vector3.zero;
                    }
                    leashed = true;
                    speed = _s.backSpeed * Pace;
                    return away.normalized * speed;
                }
                case State.Flinch:
                {
                    face = Level(_scareFrom - here);
                    SetClip(Clip.Hit);
                    if (now >= _stateAt + _s.flinchSeconds) StartFlee(_scareFrom);
                    return Vector3.zero;
                }
                case State.Flee:
                {
                    Vector3 step = Level(_fleeTo - here);
                    if (step.magnitude <= Mathf.Max(0.3f, BodyRadius) || now >= _stateAt + _s.fleeSeconds)
                    {
                        _state = State.Hide; _stateAt = now;
                        return Vector3.zero;
                    }
                    face = step;
                    SetClip(Clip.Run);
                    speed = _s.runSpeed * Pace;
                    return step.normalized * speed;
                }
                case State.Hide:
                {
                    face = Level(_scareFrom - here);
                    SetClip(Clip.Hide);
                    if (!_beam && !_kidNear && now - _lastScare >= _s.returnAfter) StartReturn();
                    return Vector3.zero;
                }
                case State.Dizzy:
                {
                    SetClip(Clip.Dizzy);
                    if (now >= _stateAt + _s.dizzySeconds)
                    {
                        _health.DamageScale = 1f;
                        _beamFor = 0f;
                        if (_beam && !_s.lightStuns) StartFlinch();   // D-0241: still in the beam, it is stunned again Dizzy After later
                        else if (_seesToy) { _state = State.Chase; _stateAt = now; }
                        else StartReturn();
                    }
                    return Vector3.zero;
                }
                case State.Return:
                {
                    if (_seesToy) { StartSense(now); return Vector3.zero; }
                    Vector3 step = Level(_home - here);
                    if (step.magnitude <= 0.2f) { ToIdle(now); return Vector3.zero; }
                    if (Stuck(now, here)) { StandAtHome(); ToIdle(now); return Vector3.zero; }
                    face = step;
                    lane = false;   // it may cross the way on its walk home; it never stops in it
                    SetClip(Clip.Walk);
                    speed = _s.creepSpeed * Pace;
                    return step.normalized * speed;
                }
                case State.Hurt:
                {
                    SetClip(Clip.Hit);
                    if (now >= _stateAt + _s.hurtSeconds)
                    {
                        if (_seesToy || (_toy != null && now - _lastSeen <= _s.loseAfter)) { _state = State.Chase; _stateAt = now; _lastSpot = now; }
                        else StartReturn();
                    }
                    return Vector3.zero;
                }
            }
            return Vector3.zero;
        }

        private void ToIdle(float now)
        {
            _state = State.Idle; _stateAt = now;
            _wanderAt = now + Random.Range(_s.wanderPauseMin, Mathf.Max(_s.wanderPauseMin, _s.wanderPauseMax));
        }

        /// <summary>A little walk to a point near its spot (never into the way, near the flashlight or out of the cave).</summary>
        private void StartWander(float now, Vector3 here)
        {
            Vector2 r = Random.insideUnitCircle * _s.wanderRadius;
            Vector3 to = Keep(_home + new Vector3(r.x, 0f, r.y), true, true);
            if (Level(to - here).sqrMagnitude < 0.5f * 0.5f) { ToIdle(now); return; }
            _wanderTo = to;
            _state = State.Wander; _stateAt = now;
        }

        /// <summary>It has seen the toy: it stops and stares, the "!" pops, a squeak, then the chase. Seen again soon after
        /// the last time: straight back to the chase.</summary>
        private void StartSense(float now)
        {
            if (now - _lastSpot < _s.spotAgainAfter) { _state = State.Chase; _stateAt = now; _lastSpot = now; return; }
            _lastSpot = now;
            _state = State.Sense; _stateAt = now;
            SetClip(Clip.Sense, 0.1f, true);
            if (_mark == null) _mark = MonsterMark.Make(transform, _cc);
            _mark.Pop();
            Say(MonsterJuice.Moment.Spotted, _s.spotSqueak, _s.spotPitch);
            GameEvents.RaiseMonsterSpotted(this);
        }

        private void StartReturn()
        {
            _state = State.Return; _stateAt = Time.time;
            _checkPos = transform.position; _checkAt = Time.time + 1f; _stuckFor = 0f;
        }

        /// <summary>On its way home and not getting anywhere for Stuck Seconds.</summary>
        private bool Stuck(float now, Vector3 here)
        {
            if (now < _checkAt) return false;
            float moved = Level(here - _checkPos).magnitude;
            _stuckFor = moved < 0.3f ? _stuckFor + 1f : 0f;
            _checkPos = here; _checkAt = now + 1f;
            return _stuckFor >= _s.stuckSeconds;
        }

        /// <summary>The wind-up: its attack clip, held still a moment early on (the tell). Counted toward Bumps At Most from
        /// here, so no other monster piles in meanwhile.</summary>
        private void StartWindup(float now)
        {
            _state = State.Windup; _stateAt = now; _bumped = false; _held = false;
            Bumps[_bumpNext] = now; _bumpNext = (_bumpNext + 1) % Bumps.Length;
            SetClip(Clip.Attack, 0.1f, true);
            if (_juice != null) _juice.Play(MonsterJuice.Moment.Windup);   // D-0248: the tell, heard (its Windup player)
        }

        /// <summary>Fewer than Bumps At Most bumps (all monsters) in the last Bump Window seconds.</summary>
        private bool BumpAllowed(float now)
        {
            int recent = 0;
            for (int i = 0; i < Bumps.Length; i++) if (now - Bumps[i] < _s.bumpWindow) recent++;
            return recent < Mathf.Clamp(_s.bumpsAtMost, 1, Bumps.Length);
        }

        /// <summary>D-0647: the toy's feet are well over its head (on a rail, a shelf): it cannot bump up there.</summary>
        private bool OverHead => _toy != null && _cc != null && _toy.position.y > _cc.bounds.max.y + 0.5f * PlayerScale;

        /// <summary>The swing lands: the toy, if still in reach, is pushed away and a little up, and (D-0356, his "getting hit
        /// by monsters doesnt actually reduce my health") takes Bump Damage through its own health, so the hurt, the short
        /// guard after a hit and the knock-out at zero are the player's own.</summary>
        private void Push()
        {
            if (_toy == null) return;
            Vector3 here = transform.position;
            Vector3 away = Level(_toy.position - here);
            float reach = (BodyRadius + ToyRadius + _s.bumpGap) * _s.bumpMissShare;
            if (away.sqrMagnitude > reach * reach || OverHead) return;   // it stepped away in time: the dodge
            away = away.sqrMagnitude > 1e-6f ? away.normalized : Level(transform.forward).normalized;
            float size = PlayerScale;
            if (!Knockback.Apply(_toy.gameObject, away * (_s.bumpPush * size) + Vector3.up * (_s.bumpLift * size), Middle)) return;
            if (_s.bumpDamage > 0f)
            {
                PlayerHurt hurt = _toy.GetComponentInParent<PlayerHurt>();
                if (hurt == null) { GameObject p = GameObject.Find("Player"); if (p != null) hurt = p.GetComponent<PlayerHurt>(); }   // the first-person body
                if (hurt != null && hurt.Health != null) hurt.Health.Hit(new DamageInfo(_s.bumpDamage, Vector3.zero, Middle, transform));
            }
            // D-0248: its Bump Lands player (the boing, this PC's camera's shake, the pink flash at the screen's edges: the
            // toy it bumps is always this PC's player); without it, the D-0228 bounce.
            Say(MonsterJuice.Moment.BumpLands, _s.bump, 1f);
            GameEvents.RaiseMonsterBumped(this);
        }

        private void StartFlinch()
        {
            _state = State.Flinch; _stateAt = Time.time;
            _scareFrom = _beamFrom;
            SetClip(Clip.Hit, 0.08f, true);
            if (Time.time >= _squeakReady) { _squeakReady = Time.time + _s.squeakEvery; PlayCue(_s.squeak, 1f); }
        }

        /// <summary>A second of beam on it: dizzy where it stands; any one hit knocks it down.</summary>
        private void StartDizzy(float now)
        {
            _state = State.Dizzy; _stateAt = now;
            _beamFor = 0f;
            _health.DamageScale = _s.dizzyHitScale;
            SetClip(Clip.Dizzy, 0.1f, true);
            // D-0248: its Dizzy player every time (the stars, the wobble and the warble; stopped when the spell ends); without
            // it, the D-0228 squeak, no oftener than Squeak Every.
            bool felt = _juice != null && _juice.Play(MonsterJuice.Moment.Dizzy);
            if (now >= _squeakReady) { _squeakReady = now + _s.squeakEvery; if (!felt) PlayCue(_s.squeak, 0.8f); }
            GameEvents.RaiseMonsterDizzy(this);
        }

        /// <summary>Runs away from <paramref name="from"/>, bent toward the cave's back, never out of the cave nor into the way.</summary>
        private void StartFlee(Vector3 from)
        {
            float now = Time.time;
            _state = State.Flee; _stateAt = now; _lastScare = now;
            _scareFrom = from;
            Vector3 here = transform.position;
            Vector3 away = Level(here - from);
            if (away.sqrMagnitude < 1e-6f) away = -Level(transform.forward);
            away.Normalize();
            if (cave.size.x > 0f)
            {
                Vector3 back = Level(caveBack - here);
                if (back.sqrMagnitude > 1e-4f) away = (away + back.normalized * _s.fleeToBack).normalized;
            }
            _fleeTo = Keep(here + away * _s.fleeDistance, false, true);
        }
    }
}
