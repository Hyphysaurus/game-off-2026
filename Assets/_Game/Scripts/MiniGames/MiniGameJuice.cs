using UnityEngine;

namespace ShiftJam
{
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
        public static float Good(GameObject game)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); if (!s.on) return 1f;
            _streak = game == _last && Time.time - _lastAt < s.streakSeconds ? _streak + 1 : 0; _last = game; _lastAt = Time.time;
            ClawGameHud.Feel(s.punch, 0f, s.good); if (Seat(game, out MiniGameSession seat)) seat.Feel(s.zoom, 0f, 0.22f);
            return s.scale.Length == 0 ? 1f : Mathf.Pow(2f, s.scale[Mathf.Min(_streak, s.scale.Length - 1)] / 12f);
        }

        public static void Bad(GameObject game)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); _streak = 0; _last = null; if (!s.on) return;
            ClawGameHud.Feel(0f, s.panelShake, s.bad); if (Seat(game, out MiniGameSession seat)) { seat.Feel(0f, s.seatedShake, s.shakeSeconds); return; }
            Interactor who = MiniGameTurn.PlayerOf(game); ShoulderCamera rig = who != null ? PlayerSlot.RigFor(who) : null; if (rig != null && rig.isActiveAndEnabled) rig.Shake(s.shake, s.shakeSeconds);
        }

        public static void Win(GameObject game)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); _streak = 0; _last = null; if (!s.on) return; ClawGameHud.Feel(s.winPunch, 0f, s.good);
            ParticleSystem confetti = s.confetti; if (confetti == null) { StarGotSettings star = StarGotSettings.Load(); if (star != null) confetti = star.confetti; } if (confetti == null) return;
            if (Seat(game, out MiniGameSession seat)) { if (seat.View != null) { Transform v = seat.View.transform; Throw(confetti, v.position + v.forward * 5f + v.up * 0.6f, s.seatedConfetti); } return; }
            Interactor who = MiniGameTurn.PlayerOf(game); if (who != null && who.Shifter != null) { float k = who.transform.lossyScale.y; Throw(confetti, who.transform.position + Vector3.up * (2.2f * k), s.confettiSize * k); }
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
