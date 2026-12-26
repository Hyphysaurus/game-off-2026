using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where a moment happens, and to which piece (D-0547).</summary>
    public struct MiniGameSpot
    {
        public bool Is, Wet;
        public Transform Piece;
        public Vector3 At;
        /// <summary>Half the piece's width.</summary>
        public float Wide;

        public static MiniGameSpot Of(Transform piece, bool wet)
        {
            if (piece == null) return default;
            var s = new MiniGameSpot { Is = true, Wet = wet, Piece = piece, At = piece.position, Wide = 0.4f * Mathf.Abs(piece.lossyScale.x) }; bool first = true; var box = new Bounds();
            foreach (Renderer r in piece.GetComponentsInChildren<Renderer>()) { if (r is ParticleSystemRenderer) continue; if (first) box = r.bounds; else box.Encapsulate(r.bounds); first = false; }
            if (!first) { s.At = box.center; s.Wide = Mathf.Max(box.extents.x, box.extents.z); }
            if (piece.TryGetComponent(out MiniGameCursorFeel cursor)) s.At += cursor.Target - piece.position;
            return s;
        }
    }

    /// <summary>
    /// The feel every mini game shares (D-0541). A game's voice reports a moment; this answers with the panel, the camera and
    /// confetti. Numbers: Resources/MiniGameJuice. It changes nothing a game counts with, and nothing happens for a player who is
    /// not in that game.
    /// </summary>
    public static class MiniGameJuice
    {
        private static GameObject _last;
        private static int _streak;
        private static float _lastAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _last = null; _streak = 0; _lastAt = 0f; }

        /// <summary>A good moment; returns how much higher its sound is, one step up the scale for each in a row.</summary>
        public static float Good(GameObject game, MiniGameSpot spot = default)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); if (!s.on) return 1f;
            _streak = game == _last && Time.time - _lastAt < s.streakSeconds ? _streak + 1 : 0; _last = game; _lastAt = Time.time;
            ClawGameHud.Feel(s.punch, 0f, s.good); bool sits = Seat(game, out MiniGameSession seat); if (sits) seat.Feel(s.zoom, 0f, 0.22f);
            if (spot.Is) Show(game, spot, MiniGamePieceFeel.Kind.Good, s); else if (!sits) Walker(game, true, s);
            Praise(game, spot, sits, s);
            return s.scale.Length == 0 ? 1f : Mathf.Pow(2f, s.scale[Mathf.Min(_streak, s.scale.Length - 1)] / 12f);
        }

        public static void Bad(GameObject game, MiniGameSpot spot = default)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); _streak = 0; _last = null; if (!s.on) return;
            if (spot.Is) Show(game, spot, MiniGamePieceFeel.Kind.Bad, s); else if (!Seat(game, out _)) Walker(game, false, s);
            LightRumble.Kick(s.rumbleBad, 0.2f); if (s.toyCheers) Voice(game)?.Sulk();   // D-0592
            ClawGameHud.Feel(0f, s.panelShake, s.bad); if (Seat(game, out MiniGameSession seat)) { seat.Feel(0f, s.seatedShake, s.shakeSeconds); return; }
            Interactor who = MiniGameTurn.PlayerOf(game); ShoulderCamera rig = who != null ? PlayerSlot.RigFor(who) : null; if (rig != null && rig.isActiveAndEnabled) rig.Shake(s.shake, s.shakeSeconds);
        }

        public static void Win(GameObject game, MiniGameSpot spot = default)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); _streak = 0; _last = null; if (!s.on) return; ClawGameHud.Feel(s.winPunch, 0f, s.good); if (spot.Is) Show(game, spot, MiniGamePieceFeel.Kind.Good, s);
            Crown(game, s);
            ParticleSystem confetti = s.confetti; if (confetti == null) { StarGotSettings star = StarGotSettings.Load(); if (star != null) confetti = star.confetti; } if (confetti == null) return;
            if (Seat(game, out MiniGameSession seat)) { if (seat.View != null) { Transform v = seat.View.transform; Throw(confetti, v.position + v.forward * 5f + v.up * 0.6f, s.seatedConfetti); } return; }
            Interactor who = MiniGameTurn.PlayerOf(game); if (who != null && who.Shifter != null) { float k = who.transform.lossyScale.y; Throw(confetti, who.transform.position + Vector3.up * (2.2f * k), s.confettiSize * k); }
        }

        /// <summary>D-0592: a run of good ones gets a word where it happens (at the 2nd, the 4th, the 7th and so on, so that a game of a hundred
        /// good moments does not shout at each), the pad says yes, and from the third word on the toy is pleased too.</summary>
        private static void Praise(GameObject game, MiniGameSpot spot, bool sits, MiniGameJuiceSettings s)
        {
            LightRumble.Kick(s.rumbleGood, 0.07f);
            int n = Mathf.FloorToInt((Mathf.Sqrt(8f * _streak + 1f) - 1f) * 0.5f); if (n < 1 || n * (n + 1) / 2 != _streak || s.streakWords.Length == 0) return;
            Interactor who = MiniGameTurn.PlayerOf(game); Camera eye = who != null ? PlayerSlot.ViewFor(who) : Camera.main; Vector3? at = null;
            if (spot.Is) at = spot.At + Vector3.up * spot.Wide; else if (!sits && who != null) at = who.transform.position + Vector3.up * (2.2f * who.transform.lossyScale.y);
            MiniGameWords.Pop(string.Format(s.streakWords[Mathf.Min(n, s.streakWords.Length) - 1], _streak + 1), eye, at, s.wordPixels, s.wordSeconds, s.wordColours.Length > 0 ? s.wordColours[(n - 1) % s.wordColours.Length] : Color.white);
            if (n >= 3 && s.toyCheers) Voice(game)?.Pleased();
        }

        /// <summary>D-0592: a win: the word over everything, the pad, and the toy cheers.</summary>
        private static void Crown(GameObject game, MiniGameJuiceSettings s)
        {
            LightRumble.Kick(s.rumbleWin, 0.45f);
            if (s.winWords.Length > 0) MiniGameWords.Pop(s.winWords[Random.Range(0, s.winWords.Length)], null, null, s.winPixels, s.winSeconds, s.wordColours.Length > 0 ? s.wordColours[0] : Color.white, true, 0.2f);
            if (!s.toyCheers) return; Voice(game)?.Cheer();
            Interactor who = MiniGameTurn.PlayerOf(game); if (who != null && !Seat(game, out _) && who.TryGetComponent(out PlayerAntics toy)) toy.Cheer();
        }

        private static PlayerVoice Voice(GameObject game) { Interactor who = MiniGameTurn.PlayerOf(game); return who != null && who.TryGetComponent(out PlayerVoice voice) ? voice : null; }

        /// <summary>A piece is touched, and that is neither good nor bad.</summary>
        public static void Touch(GameObject game, MiniGameSpot spot) { MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); if (s.on) Show(game, spot, MiniGamePieceFeel.Kind.Touch, s); }

        private static void Show(GameObject game, MiniGameSpot spot, MiniGamePieceFeel.Kind kind, MiniGameJuiceSettings s)
        {
            MiniGamePieceFeel.Play(spot.Piece, kind, kind == MiniGamePieceFeel.Kind.Touch ? s.pieceSquash : kind == MiniGamePieceFeel.Kind.Good ? s.piecePop : s.pieceShiver, s.pieceSeconds);
            Transform eye = Seat(game, out MiniGameSession seat) && seat.View != null ? seat.View.transform : null; if (eye == null) { Interactor who = MiniGameTurn.PlayerOf(game); Camera view = who != null ? PlayerSlot.ViewFor(who) : Camera.main; if (view != null) eye = view.transform; }
            Burst(spot, kind, s, eye);
        }

        internal static void Burst(MiniGameSpot spot, MiniGamePieceFeel.Kind kind, MiniGameJuiceSettings s, Transform eye)
        {
            // in front of the piece as it is seen, or the piece hides it
            if (eye != null && !spot.Wet) spot.At = Vector3.MoveTowards(spot.At, eye.position, spot.Wide * 1.1f);
            float wide = Mathf.Clamp(spot.Wide, s.widths.x, s.widths.y);
            bool good = kind == MiniGamePieceFeel.Kind.Good;
            if (spot.Wet) { MiniGameBursts.Play(s.splash, spot.At, s.splashSize * wide); if (good) MiniGameBursts.Play(s.jet, spot.At, s.jetSize * wide); return; }
            if (kind == MiniGamePieceFeel.Kind.Bad) { MiniGameBursts.Play(s.puff, spot.At, s.puffSize * wide); return; }
            MiniGameBursts.Play(s.tap, spot.At, s.tapSize * wide); if (good) MiniGameBursts.Play(s.sparkle, spot.At, s.sparkleSize * wide);
        }

        /// <summary>A game the player walks about in and that names no piece: it happens at the player.</summary>
        private static void Walker(GameObject game, bool good, MiniGameJuiceSettings s)
        {
            Interactor who = MiniGameTurn.PlayerOf(game); if (who == null || who.Shifter == null) return; float k = who.transform.lossyScale.y; Vector3 feet = who.transform.position;
            MiniGameBursts.Play(s.puff, feet + Vector3.up * (0.05f * k), s.puffSize * s.walker * k); if (!good) return;
            MiniGameBursts.Play(s.sparkle, feet + Vector3.up * (1.1f * k), s.sparkleSize * s.walker * k);
            ShoulderCamera rig = PlayerSlot.RigFor(who); if (rig != null && rig.isActiveAndEnabled && s.walkerKick > 0f) rig.PunchFov(s.walkerKick, 0.25f);
        }

        private static bool Seat(GameObject game, out MiniGameSession seat) => game.TryGetComponent(out seat) && seat.Active;

        private static void Throw(ParticleSystem prefab, Vector3 at, float size)
        {
            ParticleSystem ps = Object.Instantiate(prefab, at, Quaternion.identity); ps.transform.localScale = Vector3.one * size; float longest = 0f;
            foreach (ParticleSystem part in ps.GetComponentsInChildren<ParticleSystem>(true)) { ParticleSystem.MainModule m = part.main; m.stopAction = ParticleSystemStopAction.None; longest = Mathf.Max(longest, m.duration + m.startLifetime.constantMax + m.startDelay.constantMax); }
            ps.Play(true); Object.Destroy(ps.gameObject, Mathf.Clamp(longest, 0.5f, 10f) + 0.5f);
        }
    }
}
