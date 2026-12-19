using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One mini game at a time for each player: beginning one ends the one this player was still in (a game the player
    /// walks about in goes on until it is left, so without this two panels could lie over each other).</summary>
    public static class MiniGameTurn
    {
        private struct Turn { public Behaviour Game; public Action Stop; }
        private static readonly Dictionary<Interactor, Turn> Now = new Dictionary<Interactor, Turn>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Now.Clear();

        /// <summary>Who is in the game whose script sits on this object; null when nobody is, or it was left for another one.</summary>
        public static Interactor PlayerOf(GameObject game) { foreach (KeyValuePair<Interactor, Turn> t in Now) if (t.Key != null && t.Value.Game != null && t.Value.Game.gameObject == game) return t.Key; return null; }

        /// <param name="stop">Ends the game if this player is still in it; nothing otherwise.</param>
        public static void Take(Interactor who, Behaviour game, Action stop)
        {
            if (who == null) return;
            if (Now.TryGetValue(who, out Turn was) && was.Game != null && was.Game != game) was.Stop();
            Now[who] = new Turn { Game = game, Stop = stop };
        }
    }
}
