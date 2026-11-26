using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0246, his "we need to add some juice and feel to combatting the small monsters (and find another sound effect for
    /// them)": what a cave monster shows and sounds like in a fight, on top of what DarkMonster does. The monster adds it to
    /// itself (Roam only; the claw machine's prizes never fight) and tells it each moment:
    /// - a hit that does not knock it down: a quick flash of light over its body and its glow (a MaterialPropertyBlock: no
    ///   material is copied), a jiggle (Squash), a short slide back away from the hit (DarkMonster moves it through its own
    ///   CharacterController, so it never goes through a wall, out of the cave or onto the flashlight), a splat of goo in its
    ///   own colour from where the hit landed, a squish, and a blink of hit-stop;
    /// - the hit that knocks it down: the flash and more goo, a bigger squash-pop on top of the soldiers' burst it already
    ///   has, a splat (DarkMonster plays it), a small kick of the player's camera and a longer hit-stop (a dart's or a
    ///   grenade's knock-down already nudges the camera through HitConfirm: in third person the stronger of the two shakes
    ///   plays; in first person, where two kicks of the view would add up, this one is left out);
    /// - dizzy: stars circling over its head (MonsterStars) and a wobble (its body leans round in a slow circle);
    /// - its bump landing on the toy: a small shake of the player's camera and a soft pink flash at the screen's edges
    ///   (EdgeFlash);
    /// - getting up again at its spot: a puff where it lay and where it stands, a pop, a sound;
    /// - a set of sounds for each moment (MonsterSettings > Juice > Sounds): 2 or 3 takes each, never the same one twice in
    ///   a row, a little higher or lower each time. A set left empty, or Sounds off, leaves the moment's D-0228 sound.
    /// The hit-stop and the camera's kick come only from this PC's own player's hits; the bump's shake and edge flash only
    /// ever reach this PC's player (the only one a monster bumps). Nothing is networked: online it all shows on this PC
    /// only, and the hit-stop never runs online (HitStop). Every number and switch: Resources/MonsterSettings > Juice.
    /// OFF SWITCH: Juice > Juice On (the monsters then look and sound exactly as before).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MonsterJuice : MonoBehaviour
    {
        /// <summary>The moments that have a sound of their own.</summary>
        public enum Moment { Spotted, Windup, BumpLands, Hit, Knockout, Dizzy, GetsUp }

        private static readonly int BaseColourId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private const float SwayIn = 0.2f;      // seconds the wobble takes to lean in fully (no jump as it goes dizzy)
        private const float SlideLate = 0.25f;  // a slide not moved within this many seconds of its end is dropped (it was held)
        private const float PuffRise = 0.35f;   // a puff starts this share of its height above its feet

        private DarkMonster _monster;
        private MonsterSettings _s;
        private Renderer[] _body = System.Array.Empty<Renderer>();   // what flashes: every renderer of it but its eye glints and glow
        private Renderer _glow;
        private MaterialPropertyBlock _bodyBlock, _glowBlock;
        private AudioSource _voice, _thud;   // two: a squish never bends the pitch of a warble still playing
        private MonsterStars _stars;
        private Color _goo = Color.white;

        private bool _flashing;
        private float _flashUntil;

        private bool _sliding;
        private Vector3 _slideWay;
        private float _slideAt, _slideDone;

        private bool _swaying;
        private float _swayAt;
        private Quaternion _swayBase = Quaternion.identity, _swayWritten = Quaternion.identity;

        // This PC's player, as the monster last told it, and its hands, its hit sounds and its camera rig (found once for
        // each player).
        private Transform _player;
        private WeaponHolder _holder;
        private HitConfirm _confirm;
        private ShoulderCamera _rig;
        // A first-person knock-down kick waits for the end of the frame: a dart's knock-down already kicks the view
        // (HitConfirm, told right after the hit), and two kicks of the view add up, so this one is dropped then.
        private bool _punchDue;
        private Vector2 _punch;
        private int _nudgesThen;

        private bool On => _s != null && _s.juice != null && _s.juice.juiceOn;

        /// <summary>Called once by the monster as it wakes: what flashes (every renderer of it but its eye glints and its
        /// glow), its glow, its goo colour, and two sound sources heard from where it is (as its own).</summary>
        public void Init(DarkMonster monster, Renderer[] glints, Renderer glow, MonsterSettings settings, string kind)
        {
            _monster = monster;
            _s = settings;
            _glow = glow;
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            var body = new List<Renderer>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null || r == glow || Contains(glints, r)) continue;
                body.Add(r);
            }
            _body = body.ToArray();
            _bodyBlock = new MaterialPropertyBlock();
            _glowBlock = new MaterialPropertyBlock();
            _voice = Source();
            _thud = Source();
            if (_s.juice != null) _goo = _s.juice.GooFor(kind);
        }

        private AudioSource Source()
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 1f; a.dopplerLevel = 0f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = _s.soundNear; a.maxDistance = Mathf.Max(_s.soundNear + 1f, _s.soundFar);
            return a;
        }

        private static bool Contains(Renderer[] list, Renderer r)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Length; i++) if (list[i] == r) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the moments

        /// <summary>A hit that did not knock it down: the flash, the jiggle, the slide back, the goo, the squish, and a blink
        /// of hit-stop when <paramref name="player"/> (this PC's player; null when not known) dealt it.</summary>
        public void Hit(in DamageInfo hit, Transform player)
        {
            if (!On) return;
            MonsterSettings.Juice j = _s.juice;
            Flash();
            if (j.jiggleOn) Squash.Hit(transform, j.jiggle, j.jiggleSeconds);
            if (j.slideOn && j.slideDistance > 0f) StartSlide(hit);
            Goo(hit, 1f);
            Play(Moment.Hit);
            if (j.hitStopOn && Mine(hit, player)) HitStop.Hold(j.hitStopSeconds);
        }

        /// <summary>The hit that knocked it down: the flash, more goo, the bigger squash-pop, and when this PC's player
        /// dealt it, the camera's kick and the longer hit-stop. (Its splat is played by the monster, which falls back to its
        /// old squeak.)</summary>
        public void KnockedDown(in DamageInfo hit, Transform player)
        {
            _sliding = false;   // it lies where it fell
            if (!On) return;
            MonsterSettings.Juice j = _s.juice;
            Flash();
            Goo(hit, j.gooDownTimes);
            if (j.popOn) Squash.Hit(transform, j.pop, j.popSeconds);
            if (!Mine(hit, player)) return;
            if (j.kickOn) Kick(player, j.kickShake, j.kickSeconds, new Vector2(-j.kickDegrees, 0f), true);
            if (j.hitStopOn) HitStop.Hold(j.downStopSeconds);
        }

        /// <summary>Its bump landed on <paramref name="player"/> (this PC's player, the only one a monster bumps): a small
        /// shake of its camera and a soft flash at the screen's edges.</summary>
        public void Bumped(Transform player)
        {
            if (!On || player == null) return;
            MonsterSettings.Juice j = _s.juice;
            if (j.bumpShakeOn)
            {
                float side = Random.value < 0.5f ? -j.bumpDegrees : j.bumpDegrees;
                Kick(player, j.bumpShake, j.bumpShakeSeconds, new Vector2(-0.5f * j.bumpDegrees, side), false);
            }
            if (j.edgeOn) EdgeFlash.Show(j.edgeColour, j.edgeAlpha, j.edgeSeconds, j.edgeWidth);
        }

        /// <summary>It got up again at its spot (it lay at <paramref name="lay"/>): a puff there and where it stands, a pop,
        /// its sound.</summary>
        public void CameBack(Vector3 lay)
        {
            if (!On) return;
            MonsterSettings.Juice j = _s.juice;
            if (j.comeBackOn)
            {
                PaintSplats keeper = PaintSplats.InScene();
                Vector3 at = transform.position;
                Vector3 rise = Vector3.up * (PuffRise * Mathf.Max(0.1f, _monster.BodyTall));
                if ((lay - at).sqrMagnitude > 1f) keeper.Puff(lay + rise, Vector3.up, j.puffColour, j.puffBits, j.puffSpeed, j.puffSize, 0f, j.puffSeconds);
                keeper.Puff(at + rise, Vector3.up, j.puffColour, j.puffBits, j.puffSpeed, j.puffSize, 0f, j.puffSeconds);
                if (j.comeBackPop > 0f) Squash.Hit(transform, j.comeBackPop, j.comeBackPopSeconds);
            }
            Play(Moment.GetsUp);
        }

        /// <summary>Everything stopped at once (a reset, switched off, taken by a scene moment): the flash off, no slide,
        /// the wobble ended upright, the stars hidden.</summary>
        public void Clear()
        {
            EndFlash();
            _sliding = false;
            _punchDue = false;
            Sway(false);
            if (_stars != null && _stars.Showing) _stars.Show(false);
        }

        // ------------------------------------------------------------------------------------------------ sounds

        /// <summary>A take of <paramref name="moment"/>'s set, heard from the monster. False when it has nothing to play (the
        /// juice or its sounds switched off, or the set empty): the caller then plays the moment's old sound, if it has one.
        /// A set with takes but no volume plays nothing and still answers true (silenced on purpose).</summary>
        public bool Play(Moment moment)
        {
            if (!On || !_s.juice.soundsOn) return false;
            MonsterSettings.Sfx set = Set(moment);
            if (set == null) return false;
            AudioClip clip = set.Pick();
            if (clip == null) return false;
            if (set.volume <= 0f) return true;
            AudioSource source = moment == Moment.Hit || moment == Moment.Knockout || moment == Moment.BumpLands ? _thud : _voice;
            if (source == null) return false;
            source.pitch = Mathf.Max(0.1f, set.pitch * (1f + Random.Range(-set.pitchSpread, set.pitchSpread)));
            source.PlayOneShot(clip, set.volume);
            return true;
        }

        private MonsterSettings.Sfx Set(Moment moment)
        {
            MonsterSettings.Juice j = _s.juice;
            switch (moment)
            {
                case Moment.Spotted: return j.spotted;
                case Moment.Windup: return j.windup;
                case Moment.BumpLands: return j.bumpLands;
                case Moment.Hit: return j.hit;
                case Moment.Knockout: return j.knockout;
                case Moment.Dizzy: return j.dizzy;
                default: return j.getsUp;
            }
        }

        // ------------------------------------------------------------------------------------------------ the slide back

        private void StartSlide(in DamageInfo hit)
        {
            Vector3 way = Level(hit.Knock);                                         // along the shot
            if (way.sqrMagnitude < 1e-6f) way = Level(transform.position - hit.Point);   // a hit with no shove: away from where it landed
            if (way.sqrMagnitude < 1e-6f) way = -Level(transform.forward);
            if (way.sqrMagnitude < 1e-6f) return;
            _slideWay = way.normalized;
            _slideAt = Time.time;
            _slideDone = 0f;
            _sliding = true;
        }

        /// <summary>How far the slide back from a hit moves it this frame (world, level; zero when there is none): fast first,
        /// easing out, Slide Distance in all over Slide Seconds. The monster moves it through its own CharacterController and
        /// keeps it inside the cave. A slide held past its time (the monster frozen or taken meanwhile) is dropped, never
        /// made up in one jump.</summary>
        public Vector3 SlideStep()
        {
            if (!_sliding) return Vector3.zero;
            if (!On || !_s.juice.slideOn) { _sliding = false; return Vector3.zero; }
            MonsterSettings.Juice j = _s.juice;
            float seconds = Mathf.Max(0.01f, j.slideSeconds);
            float since = Time.time - _slideAt;
            if (since > seconds + SlideLate) { _sliding = false; return Vector3.zero; }
            float u = Mathf.Clamp01(since / seconds);
            float reach = j.slideDistance * (1f - (1f - u) * (1f - u));
            float step = reach - _slideDone;
            _slideDone = reach;
            if (u >= 1f) _sliding = false;
            return _slideWay * step;
        }

        // ------------------------------------------------------------------------------------------------ flash, goo, camera

        private void Flash()
        {
            MonsterSettings.Juice j = _s.juice;
            if (!j.flashOn || j.flashSeconds <= 0f) return;
            Color c = j.flashColour;
            // The body: its own texture swapped for plain white and lit brighter than white, so it reads even in the dark.
            _bodyBlock.Clear();
            _bodyBlock.SetColor(BaseColourId, new Color(c.r * j.flashBright, c.g * j.flashBright, c.b * j.flashBright, 1f));
            _bodyBlock.SetTexture(BaseMapId, Texture2D.whiteTexture);
            _glowBlock.Clear();
            _glowBlock.SetColor(BaseColourId, new Color(c.r * j.flashGlow, c.g * j.flashGlow, c.b * j.flashGlow, 1f));
            _flashUntil = Time.time + j.flashSeconds;
            _flashing = true;
            ApplyFlash();
        }

        /// <summary>The flash's blocks on (every frame while it lasts: Damageable's own hit tint clears every renderer's block
        /// when its time is up, and this runs after it).</summary>
        private void ApplyFlash()
        {
            for (int i = 0; i < _body.Length; i++) if (_body[i] != null) _body[i].SetPropertyBlock(_bodyBlock);
            if (_glow != null && _s.juice.flashGlow > 0f) _glow.SetPropertyBlock(_glowBlock);
        }

        private void EndFlash()
        {
            if (!_flashing) return;
            _flashing = false;
            for (int i = 0; i < _body.Length; i++) if (_body[i] != null) _body[i].SetPropertyBlock(null);
            if (_glow != null) _glow.SetPropertyBlock(null);
        }

        /// <summary>Goo in its own colour thrown from where the hit landed, back the way the hit came and up, falling.</summary>
        private void Goo(in DamageInfo hit, float times)
        {
            MonsterSettings.Juice j = _s.juice;
            if (!j.gooOn || j.gooDrops <= 0) return;
            Vector3 back = -Level(hit.Knock);
            if (back.sqrMagnitude < 1e-6f) back = Level(hit.Point - transform.position);
            back = back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.zero;
            int drops = Mathf.Max(1, Mathf.RoundToInt(j.gooDrops * times));
            PaintSplats.InScene().Puff(hit.Point + back * 0.05f, back * 0.8f + Vector3.up, _goo, drops, j.gooSpeed, j.gooSize, j.gooFall, j.gooSeconds);
        }

        /// <summary>True when this PC's player (or its first-person body) dealt the hit.</summary>
        private static bool Mine(in DamageInfo hit, Transform player)
        {
            Transform by = hit.Source;
            if (by == null || player == null) return false;
            if (by == player || by.IsChildOf(player)) return true;
            FirstPersonMode fp = FirstPersonMode.Active;
            return fp != null && fp.Body != null && by.IsChildOf(fp.Body.transform);
        }

        /// <summary>A small kick of <paramref name="player"/>'s own view: in first person its view is punched by
        /// <paramref name="punch"/> degrees (<paramref name="unlessConfirmed"/>: at the end of the frame, and not at all when
        /// HitConfirm kicked it meanwhile); in third person its camera rig (that player's own, PlayerSlot) shakes, and the
        /// stronger of two shakes plays, they never add up. Never another player's camera.</summary>
        private void Kick(Transform player, float shake, float seconds, Vector2 punch, bool unlessConfirmed)
        {
            if (player == null) return;
            if (player != _player)
            {
                _player = player;
                _holder = player.GetComponent<WeaponHolder>();
                _confirm = player.GetComponent<HitConfirm>();
                _rig = null;
            }
            if (_holder != null && _holder.FirstPerson)
            {
                if (punch.sqrMagnitude <= 0f) return;
                if (!unlessConfirmed) { _holder.Punch(punch); return; }
                if (_confirm == null) _confirm = player.GetComponent<HitConfirm>();   // the holder adds it after it wakes
                _punchDue = true; _punch = punch;
                _nudgesThen = _confirm != null ? _confirm.Nudges : 0;
                return;
            }
            if (_rig == null) _rig = PlayerSlot.RigFor(player);
            if (_rig != null && _rig.isActiveAndEnabled) _rig.Shake(shake, seconds);
        }

        // ------------------------------------------------------------------------------------------------ every frame

        private void LateUpdate()
        {
            if (_s == null || _monster == null) return;
            if (_punchDue)
            {
                _punchDue = false;
                bool kicked = _confirm != null && _confirm.Nudges != _nudgesThen;
                if (!kicked && _holder != null && _holder.FirstPerson) _holder.Punch(_punch);
            }
            if (_flashing)
            {
                if (Time.time >= _flashUntil) EndFlash();
                else ApplyFlash();
            }
            MonsterSettings.Juice j = _s.juice;
            bool dizzy = On && _monster.isActiveAndEnabled && _monster.Dizzy;
            Sway(dizzy && j.wobbleOn && j.wobble > 0f);
            if (dizzy && j.starsOn)
            {
                if (_stars == null) _stars = MonsterStars.Make(_monster, _s);
                if (!_stars.Showing) _stars.Show(true);
            }
            else if (_stars != null && _stars.Showing) _stars.Show(false);
        }

        /// <summary>The dizzy wobble: the whole body leans round in a slow circle (side to side, and half as far fore and aft
        /// a quarter-turn behind) on top of whatever turn it has. Like Flinch, it knows its own last pose: when something else
        /// turned the monster since (a reset putting it home), that turn is the one it leans from; when the wobble ends, the
        /// monster is set back upright only if nothing else has turned it.</summary>
        private void Sway(bool want)
        {
            Quaternion now = transform.rotation;
            if (!want)
            {
                if (!_swaying) return;
                _swaying = false;
                if (now == _swayWritten) transform.rotation = _swayBase;
                return;
            }
            float time = Time.time;
            if (!_swaying) { _swaying = true; _swayAt = time; _swayBase = now; }
            else if (now != _swayWritten) _swayBase = now;
            MonsterSettings.Juice j = _s.juice;
            float age = time - _swayAt;
            float lean = j.wobble * Mathf.Clamp01(age / SwayIn);
            float phase = age * j.wobbleSpeed * 2f * Mathf.PI;
            Vector3 ahead = Level(_swayBase * Vector3.forward);
            ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            Quaternion tilt = Quaternion.AngleAxis(lean * Mathf.Sin(phase), ahead) * Quaternion.AngleAxis(0.5f * lean * Mathf.Cos(phase), side);
            transform.rotation = tilt * _swayBase;
            _swayWritten = transform.rotation;
        }

        private void OnDisable() => Clear();

        private static Vector3 Level(Vector3 v) { v.y = 0f; return v; }
    }
}
