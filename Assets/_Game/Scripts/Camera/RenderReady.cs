using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// True once the render pipeline has drawn a frame this run (D-0276). Asking URP for a camera's renderer before then (a
    /// camera stack, the renderer itself) makes the renderer early, and renderer features that need the volume system at
    /// that moment fail: Gaia's Physically Based Sky threw from its Create and took the title down with it. Code that stages
    /// cameras at the very start of a scene waits for this (TitleMenu); later code never needs to.
    /// </summary>
    public static class RenderReady
    {
        /// <summary>The pipeline has drawn at least one frame since the game started.</summary>
        public static bool Ready { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Ready = false;
            RenderPipelineManager.endContextRendering -= OnRendered;
            RenderPipelineManager.endContextRendering += OnRendered;
        }

        private static void OnRendered(ScriptableRenderContext context, List<Camera> cameras)
        {
            Ready = true;
            RenderPipelineManager.endContextRendering -= OnRendered;
        }
    }
}
