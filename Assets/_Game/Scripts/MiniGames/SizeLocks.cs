using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Which mini games are for one size only (D-0556, his note: "lock adult sized interactables to the adult state and toy sized
    /// interactables to the toy sized state"): what you ride, drive or stand in is the toy's, what is thrown or handled is
    /// life size's. A game that is on no list is for both. The wrong size reads why, and E does nothing. Resources/SizeLocks.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Size Locks")]
    public sealed class SizeLocks : ScriptableObject
    {
        public const string ResourceName = "SizeLocks";
        [Tooltip("The off switch: every game is for the sizes it was made for.")] public bool on = true;
        [Tooltip("Toy size only. The game's root in the scene, up to its number.")] public string[] toy =
        { "Helicopter", "Tank Battle", "Toy Yacht", "Raft Race", "Cannon Forts", "Slot Race", "Car Jump", "Goalkeeper", "Penalty Kicks", "Crane", "Balloon Landing", "Tug Of War" };
        [Tooltip("Life size only.")] public string[] lifeSize =
        { "Darts", "Can Throw", "Ring Toss", "Stone Skipping", "Pinball", "Four in a Row", "Shuffleboard", "Five Dice", "Shut The Box", "Sandwich Stand", "Spinning Tops" };
        [Tooltip("Placeholder words.")] public string tooBig = "Too big for this. Shrink first", tooSmall = "Too small for this. Grow first";

        private sealed class Hint : IInteractable, IHintOnly { public string words; public string PromptFor(Interactor who) => words; public void Interact(Interactor who) { } }
        private static readonly Hint Big = new Hint(), Small = new Hint();
        private static readonly Dictionary<Transform, int> Known = new Dictionary<Transform, int>();   // a root: 0 both, 1 toy, 2 life size
        private static SizeLocks _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { Known.Clear(); _loaded = null; }

        public static SizeLocks Load()
        {
            if (_loaded == null) _loaded = Resources.Load<SizeLocks>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<SizeLocks>();
            return _loaded;
        }

        /// <summary>0 both sizes, 1 the toy only, 2 life size only.</summary>
        public int Of(string root)
        {
            bool Has(string[] list) { foreach (string g in list) if (root.StartsWith(g + " (D-", System.StringComparison.OrdinalIgnoreCase)) return true; return false; }
            return Has(toy) ? 1 : Has(lifeSize) ? 2 : 0;
        }

        /// <summary>The thing itself, or words in its place when <paramref name="who"/> has the wrong size for it.</summary>
        public static IInteractable Check(IInteractable thing, Interactor who)
        {
            if (!(thing is Component c) || c == null || who == null || who.Shifter == null) return thing;
            SizeLocks s = Load(); if (!s.on) return thing;
            Transform root = c.transform.root; if (!Known.TryGetValue(root, out int need)) Known[root] = need = s.Of(root.name);
            bool kid = who.Shifter.Size == ShiftSize.Kid;
            if (need == 1 && kid) { Big.words = s.tooBig; return Big; }
            if (need == 2 && !kid) { Small.words = s.tooSmall; return Small; }
            return thing;
        }
    }
}
