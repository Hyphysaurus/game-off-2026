using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Which camera shows the game now (D-0276). Every camera that can show it carries a ViewSource and is listed here
    /// while switched on. The listed views of the highest priority show; <see cref="Current"/> is the first of them to
    /// have come on (seat 1's in a party, the title's stage on the title). When a showing role is Exclusive the cameras of
    /// lower roles are switched off (their scripts and their places kept) and switched on again when it goes. One
    /// listener hears: the Ears of the first view, highest priority first, that has some.
    /// Nothing here searches the scene or reads a tag: a camera with no ViewSource is never the game's view, whatever it
    /// is called or tagged. Ask PlayerSlot.ViewFor(part) / RigFor(part) for one player's own camera and rig (party seats,
    /// the body's own scripts); ask Current only for what is on the screen (a glow or a label that turns to the viewer).
    /// </summary>
    public static class GameView
    {
        private static readonly List<ViewSource> Sources = new List<ViewSource>();

        /// <summary>The view on the screen now; null when no view is switched on.</summary>
        public static ViewSource Presenting { get; private set; }

        /// <summary>The camera on the screen now; null when no view is switched on.</summary>
        public static Camera Current => Presenting != null ? Presenting.View : null;

        /// <summary>Every switched-on view, in the order they came on.</summary>
        public static IReadOnlyList<ViewSource> All => Sources;

        /// <summary>The view on the screen has changed (null: none is left).</summary>
        public static event Action<ViewSource> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Sources.Clear();
            Presenting = null;
            Changed = null;
        }

        internal static void Add(ViewSource source)
        {
            if (source == null) return;
            Sources.Remove(source);
            Sources.Add(source);
            Rank();
        }

        internal static void Remove(ViewSource source)
        {
            if (Sources.Remove(source)) Rank();
        }

        /// <summary>Decides again which views draw, which hears and which is current. Called on every change of the list
        /// or of a view's role; cheap (a handful of views).</summary>
        public static void Rank()
        {
            Sources.RemoveAll(s => s == null);
            int top = int.MinValue;
            foreach (ViewSource s in Sources) if (s.Priority > top) top = s.Priority;
            ViewSource first = null;
            bool hideLower = false;
            foreach (ViewSource s in Sources)
            {
                if (s.Priority != top) continue;
                if (first == null) first = s;
                if (s.Exclusive) hideLower = true;
            }
            foreach (ViewSource s in Sources)
            {
                bool draws = s.Priority == top || !hideLower;
                Camera view = s.View;
                if (view != null && view.enabled != draws) view.enabled = draws;
            }
            // The one that hears: highest priority first, then the order they came on.
            ViewSource hears = null;
            foreach (ViewSource s in Sources)
                if (s.Ears != null && (hears == null || s.Priority > hears.Priority)) hears = s;
            foreach (ViewSource s in Sources)
                if (s.Ears != null && s.Ears.enabled != (s == hears)) s.Ears.enabled = s == hears;
            if (first == Presenting) return;
            Presenting = first;
            Changed?.Invoke(first);
        }
    }
}
