using MoreMountains.Feedbacks;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0248, his "decent start here however, i like the vision but lets FIX this by prioritizing Feel": the glue between a
    /// cave monster and its Feel players. Every look and sound of a fight is a Feel feedback on the MonsterFeel prefab
    /// (Assets/_Game/Prefabs/FX/MonsterFeel.prefab: one instance under each cave monster, made and wired by Shift Jam >
    /// Monsters > Land Monster Feel (D-0248)), tuned in Feel's inspector on that one prefab. This component sits on the
    /// prefab's root, and the monster finds it there. It only:
    /// - asks the moment's MMF_Player to play when the monster tells it, with the hit point where it matters (the goo
    ///   starts there): Hit, Knock Down, Dizzy (stopped again when it comes round, is knocked down or is reset), Bump
    ///   Lands, Windup, Spotted, Gets Up;
    /// - plays the hit-stops (Hit Stop, Down Stop: Feel's freeze frame) only for this PC's own player's hits, never online
    ///   or in a party, never while a menu is up or time is not running at 1 (Feel's time manager gives time back at 1),
    ///   and once a frame at most (two asked in one frame would add up in Feel's time manager); and the knock-down's
    ///   camera shake (Down Shake) only for this PC's own player's hits;
    /// - settles a squash still running on the same model before another starts (Feel's squash springs back to the scale
    ///   it started from: started in mid-squash, it would leave the model squashed);
    /// - the slide back from a hit, which no Feel feedback can do safely (Feel moves a transform straight through walls):
    ///   DarkMonster moves it through its own CharacterController, kept inside the cave and clear of the flashlight.
    /// OFF SWITCH: MonsterSettings > Juice > Feel Juice On (off: none of the above, and the monsters sound as they did
    /// before D-0246). A monster with no MonsterFeel instance under it is the same as off. Nothing is networked: online
    /// every PC shows its own monsters' players; only the hit-stop is never played online.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MonsterJuice : MonoBehaviour
    {
        /// <summary>The moments that need no hit: each plays its own player.</summary>
        public enum Moment { Spotted, Windup, BumpLands, Dizzy, GetsUp }

        private const float SlideLate = 0.25f;   // a slide not moved within this many seconds of its end is dropped (it was held)

        [Header("The moments (Feel players on this prefab; Land Monster Feel sets them)")]
        [SerializeField, Tooltip("A hit that does not knock it down: the white blink, the squash, its goo from where the hit landed, the squish. Played for every hit, whoever dealt it.")]
        private MMF_Player hitFeel;
        [SerializeField, Tooltip("The hit's hit-stop (Feel's freeze frame; Feel's time manager in the scene does the stop). Played only for this PC's own player's hits, offline, at most once a frame.")]
        private MMF_Player hitStopFeel;
        [SerializeField, Tooltip("The hit that knocks it down: the white blink, the bigger squash, twice the goo, the splat. Played for every knock-down (the soldiers' burst still plays from the monster).")]
        private MMF_Player knockDownFeel;
        [SerializeField, Tooltip("The knock-down's longer hit-stop (Feel's freeze frame). Only for this PC's own player's hits, offline, at most once a frame.")]
        private MMF_Player downStopFeel;
        [SerializeField, Tooltip("The knock-down's camera shake (Feel's camera shake, taken by the camera's FeelCameraShake: third person only). Only for this PC's own player's hits.")]
        private MMF_Player downShakeFeel;
        [SerializeField, Tooltip("Dizzy in the beam: the stars over its head, the wobble, the warble. Stopped when it comes round, is knocked down or is reset.")]
        private MMF_Player dizzyFeel;
        [SerializeField, Tooltip("Its bump landing on the toy (always this PC's player): the boing, the camera shake, the pink flash at the screen's edges.")]
        private MMF_Player bumpLandsFeel;
        [SerializeField, Tooltip("The wind-up before a bump (the tell): its grumble.")]
        private MMF_Player windupFeel;
        [SerializeField, Tooltip("Spotting the toy (with the \"!\"), and the gun snatch's grab: its cry.")]
        private MMF_Player spottedFeel;
        [SerializeField, Tooltip("Getting up again at its spot: a puff where it stands, a pop, its sound.")]
        private MMF_Player getsUpFeel;

        private static int _stoppedAt = -1;   // the frame the last hit-stop was asked for

        private DarkMonster _monster;
        private MonsterSettings _s;
        private bool _dizzyOn;

        private bool _sliding;
        private Vector3 _slideWay;
        private float _slideAt, _slideDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _stoppedAt = -1;   // the editor may enter Play without reloading scripts

        private bool On => _s != null && _s.juice != null && _s.juice.feelJuiceOn;

        /// <summary>Called once by the monster as it wakes.</summary>
        public void Init(DarkMonster monster, MonsterSettings settings)
        {
            _monster = monster;
            _s = settings;
        }

        // ------------------------------------------------------------------------------------------------ the moments

        /// <summary>Plays <paramref name="moment"/>'s player. False when there is nothing to play (Feel Juice On off, or no
        /// player): the caller then plays the moment's old sound, if it has one. True means the player took the moment,
        /// even if it is empty or switched off in Feel (silenced on purpose).</summary>
        public bool Play(Moment moment)
        {
            if (!On) return false;
            MMF_Player player = PlayerFor(moment);
            if (player == null) return false;
            player.PlayFeedbacks();
            if (moment == Moment.Dizzy) _dizzyOn = true;
            return true;
        }

        /// <summary>A hit that did not knock it down: its player (from where the hit landed), the slide back, and the
        /// hit-stop when <paramref name="player"/> (this PC's player; null when not known) dealt it.</summary>
        public void Hit(in DamageInfo hit, Transform player)
        {
            if (!On) return;
            Settle(getsUpFeel);   // shot just as it stands up: that pop gives the true size back first
            if (hitFeel != null) hitFeel.PlayFeedbacks(hit.Point, 1f);
            if (_s.juice.slideDistance > 0f) StartSlide(hit);
            if (hitStopFeel != null && Mine(hit, player) && MayStop()) hitStopFeel.PlayFeedbacks();
        }

        /// <summary>The hit that knocked it down: the dizzy spell ends at once, its player plays from where the hit landed,
        /// and when <paramref name="player"/> (this PC's player) dealt it, the camera's shake and the longer hit-stop.
        /// False when there is nothing to play (the monster then squeaks as it did before).</summary>
        public bool KnockedDown(in DamageInfo hit, Transform player)
        {
            _sliding = false;   // it lies where it fell
            if (!On) return false;
            StopDizzy();
            if (knockDownFeel == null) return false;
            Settle(hitFeel);    // a hit's squash still springing gives the true size back first
            Settle(getsUpFeel);
            knockDownFeel.PlayFeedbacks(hit.Point, 1f);
            if (Mine(hit, player))
            {
                if (downShakeFeel != null) downShakeFeel.PlayFeedbacks();
                if (downStopFeel != null && MayStop()) downStopFeel.PlayFeedbacks();
            }
            return true;
        }

        /// <summary>Everything stopped at once (a reset, switched off, taken by a scene moment): every player stopped and
        /// its targets given back (the model's true size, its colour), the stars hidden, no slide.</summary>
        public void Clear()
        {
            _sliding = false;
            _dizzyOn = false;
            Calm(hitFeel, true);
            Calm(hitStopFeel, false);
            Calm(knockDownFeel, true);
            Calm(downStopFeel, false);
            Calm(downShakeFeel, false);
            Calm(dizzyFeel, false);   // the stars hide on its stop; the Animator puts the wobbled bone back itself
            Calm(bumpLandsFeel, false);
            Calm(windupFeel, false);
            Calm(spottedFeel, false);
            Calm(getsUpFeel, true);
        }

        private MMF_Player PlayerFor(Moment moment)
        {
            switch (moment)
            {
                case Moment.Spotted: return spottedFeel;
                case Moment.Windup: return windupFeel;
                case Moment.BumpLands: return bumpLandsFeel;
                case Moment.Dizzy: return dizzyFeel;
                default: return getsUpFeel;
            }
        }

        /// <summary>Stops a player that has played (and gives its targets back when <paramref name="restore"/>).</summary>
        private static void Calm(MMF_Player player, bool restore)
        {
            if (player == null || player.PlayCount <= 0) return;   // never played: nothing to stop (nor set up yet)
            player.StopFeedbacks();
            if (restore) player.RestoreInitialValues();
        }

        /// <summary>A player still running is stopped and its targets given back, before another squashes the same model.</summary>
        private static void Settle(MMF_Player player)
        {
            if (player == null || !player.IsPlaying) return;
            player.StopFeedbacks();
            player.RestoreInitialValues();
        }

        private void StopDizzy()
        {
            if (!_dizzyOn) return;
            _dizzyOn = false;
            if (dizzyFeel != null && dizzyFeel.PlayCount > 0) dizzyFeel.StopFeedbacks();
        }

        /// <summary>The dizzy spell's end, however it ends (it comes round, a reset, the juice switched off): its player
        /// stops in the same frame. Only a flag is read while it is not dizzy.</summary>
        private void LateUpdate()
        {
            if (_dizzyOn && (!On || _monster == null || !_monster.Dizzy)) StopDizzy();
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

        /// <summary>May a hit-stop play now? Never online or in a party (time is everyone's there), never while a menu or
        /// the console is up, only while time runs at 1 (Feel's time manager gives time back at 1, so a slow-down or a
        /// pause must not be overwritten), and once a frame.</summary>
        private static bool MayStop()
        {
            if (NetSession.Online || NetSession.InParty) return false;
            if (!Mathf.Approximately(Time.timeScale, 1f)) return false;
            if (PauseMenu.IsOpen || TitleMenu.IsOpen || DebugConsole.IsOpen || KeyHelp.IsOpen) return false;
            if (_stoppedAt == Time.frameCount) return false;
            _stoppedAt = Time.frameCount;
            return true;
        }

        // ------------------------------------------------------------------------------------------------ the slide back

        private void StartSlide(in DamageInfo hit)
        {
            Transform body = _monster != null ? _monster.transform : transform;
            Vector3 way = Level(hit.Knock);                                         // along the shot
            if (way.sqrMagnitude < 1e-6f) way = Level(body.position - hit.Point);   // a hit with no shove: away from where it landed
            if (way.sqrMagnitude < 1e-6f) way = -Level(body.forward);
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
            if (!On || _s.juice.slideDistance <= 0f) { _sliding = false; return Vector3.zero; }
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

        private static Vector3 Level(Vector3 v) { v.y = 0f; return v; }
    }
}
