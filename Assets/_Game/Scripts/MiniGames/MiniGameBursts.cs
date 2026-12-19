using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The small puffs, sparkles and splashes of the mini games (D-0547). A few of each are made once and played again in
    /// turn, so a lively game makes nothing new.</summary>
    internal static class MiniGameBursts
    {
        private const int Each = 4;
        private sealed class Set { public readonly ParticleSystem[] All = new ParticleSystem[Each]; public int Next; }
        private static readonly Dictionary<ParticleSystem, Set> Made = new Dictionary<ParticleSystem, Set>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Made.Clear();

        internal static ParticleSystem Play(ParticleSystem prefab, Vector3 at, float size)
        {
            if (prefab == null || size <= 0f) return null;
            if (!Made.TryGetValue(prefab, out Set set)) Made[prefab] = set = new Set();
            ParticleSystem ps = set.All[set.Next]; if (ps == null) set.All[set.Next] = ps = Make(prefab); set.Next = (set.Next + 1) % Each;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.transform.position = at; ps.transform.localScale = Vector3.one * size; ps.Play(true); return ps;
        }

        private static ParticleSystem Make(ParticleSystem prefab)
        {
            ParticleSystem ps = Object.Instantiate(prefab); ps.name = prefab.name + " (mini games)";
            foreach (ParticleSystem part in ps.GetComponentsInChildren<ParticleSystem>(true))
            {
                part.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ParticleSystem.MainModule m = part.main; m.playOnAwake = false; m.loop = false;
                m.stopAction = ParticleSystemStopAction.None; m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.simulationSpace = ParticleSystemSimulationSpace.World;
            }
            return ps;
        }
    }
}
