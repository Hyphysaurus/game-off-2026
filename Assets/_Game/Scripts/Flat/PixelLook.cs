using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// The PixelShift pass on the game's own picture (D-0615). The pass sits on the renderer all cameras share, so its weight is told to it
    /// camera by camera: a camera that shows the game (GameView) gets it, any other (the toy box and its pictures, the maps, the small orb)
    /// gets none and stays sharp. The numbers are globals, so playing never writes the material asset.
    /// </summary>
    internal static class PixelLook
    {
        private static readonly int WeightId = Shader.PropertyToID("_PixelShiftWeight"), RowsId = Shader.PropertyToID("_PixelShiftRows"),
            DitherId = Shader.PropertyToID("_PixelShiftDither"), PaletteId = Shader.PropertyToID("_PixelShiftPalette");

        private static ScriptableRendererFeature _pass; private static CommandBuffer _tell; private static float _weight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Stop();

        /// <summary>On, this strong (0..1). Every frame it shows.</summary>
        internal static void Show(ScriptableRendererFeature pass, float weight, FlatViewSettings v)
        {
            _weight = weight;
            Shader.SetGlobalFloat(RowsId, v.pixelRows); Shader.SetGlobalFloat(DitherId, v.dither); Shader.SetGlobalFloat(PaletteId, v.paletteStrength);
            if (_pass != null) return;
            _pass = pass; _tell ??= new CommandBuffer { name = "Pixel look: this camera's share" };
            RenderPipelineManager.beginCameraRendering += Tell;
            if (!pass.isActive) pass.SetActive(true);
        }

        /// <summary>Off at once.</summary>
        internal static void Stop()
        {
            RenderPipelineManager.beginCameraRendering -= Tell;
            _weight = 0f; Shader.SetGlobalFloat(WeightId, 0f);
            if (_pass != null && _pass.isActive) _pass.SetActive(false);
            _pass = null;
        }

        private static void Tell(ScriptableRenderContext context, Camera eye)
        {
            _tell.Clear(); _tell.SetGlobalFloat(WeightId, ShowsTheGame(eye) ? _weight : 0f);
            context.ExecuteCommandBuffer(_tell);
        }

        private static bool ShowsTheGame(Camera eye)
        {
            for (int i = 0; i < GameView.All.Count; i++) if (GameView.All[i] != null && GameView.All[i].View == eye) return true;
            return false;
        }
    }
}
