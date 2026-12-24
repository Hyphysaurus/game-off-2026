using System.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0570 (the jam page: "multi-second freezes when the shrink spheres activate"). The first time something new is drawn, the
    /// graphics card's program for it is made there and then and the whole game waits. Growing shows the whole house at once, so
    /// all of that came in one frame. Now it happens behind the loading card: every part of the house and garden is drawn once,
    /// from above and small, with everything the game's own camera uses (its renderer, colour depth, edge smoothing, shadows), so
    /// the programs are there before anybody plays. Once a run: they stay for as long as the game is open. The editor keeps its
    /// own, so there it only runs when InEditor is on. OFF SWITCH: On.
    /// </summary>
    public static class FirstLook
    {
        public const bool On = true;
        public static bool InEditor;               // for a check in the editor
        private const int Side = 512, Tiles = 3;   // the ground plan in Tiles by Tiles pictures, each drawn for Frames frames
        private const int Frames = 2;
        private const float Most = 20f;            // seconds, however slow the PC
        private static bool _done;

        /// <summary>It is drawing: the loading card stays.</summary>
        public static bool Busy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Busy = _done = false; InEditor = false; }

        /// <summary>Run by the loading card when a scene has loaded. Only the house has enough in it to be worth it.</summary>
        public static IEnumerator Run(Scene scene)
        {
            if (!On || _done || Busy || Application.isBatchMode || (Application.isEditor && !InEditor) || scene.name != ObjectiveSet.House) yield break;
            Busy = true;
            yield return null;
            yield return null;   // the scene's own start: covers, dressings and pools are made by then
            Camera main = Camera.main;
            UniversalRenderPipelineAsset urp = UniversalRenderPipeline.asset;
            if (main == null || urp == null) { Busy = false; yield break; }
            _done = true;
            float began = Time.realtimeSinceStartup, lod = QualitySettings.lodBias;

            Bounds all = default; bool any = false;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || r.gameObject.layer == 5 || r.bounds.size.x > 6000f || r.bounds.size.z > 6000f) continue;   // not the sky, the hills or the HUD's stage
                if (any) all.Encapsulate(r.bounds); else { all = r.bounds; any = true; }
            }
            if (!any) { Busy = false; yield break; }

            // the same picture format and edge smoothing as the game's camera: a program belongs to them
            bool hdr = urp.supportsHDR && main.allowHDR;
            GraphicsFormat format = hdr && SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) && urp.hdrColorBufferPrecision == HDRColorBufferPrecision._32Bits ? GraphicsFormat.B10G11R11_UFloatPack32
                : hdr ? GraphicsFormat.R16G16B16A16_SFloat : SystemInfo.GetGraphicsFormat(DefaultFormat.LDR);
            var picture = new RenderTexture(Side, Side, 24, format) { name = "First look", antiAliasing = main.allowMSAA ? Mathf.Max(1, urp.msaaSampleCount) : 1 };
            var go = new GameObject("First look (D-0570)");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            UniversalAdditionalCameraData own = main.GetUniversalAdditionalCameraData(), look = cam.GetUniversalAdditionalCameraData();
            look.renderShadows = own.renderShadows;
            look.renderPostProcessing = own.renderPostProcessing;
            look.requiresColorOption = own.requiresColorOption;
            look.requiresDepthOption = own.requiresDepthOption;
            look.volumeLayerMask = own.volumeLayerMask;
            cam.targetTexture = picture;
            cam.useOcclusionCulling = false;
            cam.orthographic = true;
            float tileX = all.size.x / Tiles, tileZ = all.size.z / Tiles;
            cam.orthographicSize = tileZ * 0.5f;
            cam.aspect = tileX / Mathf.Max(1f, tileZ);
            cam.nearClipPlane = 1f; cam.farClipPlane = all.size.y + 60f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            QualitySettings.lodBias = 1000f;   // nothing is too small to be drawn from up there
            for (int i = 0; i < Tiles * Tiles && Time.realtimeSinceStartup - began < Most; i++)
            {
                go.transform.position = new Vector3(all.min.x + tileX * (i % Tiles + 0.5f), all.max.y + 30f, all.min.z + tileZ * (i / Tiles + 0.5f));
                for (int f = 0; f < Frames; f++) yield return null;
            }
            QualitySettings.lodBias = lod;
            cam.targetTexture = null;
            Object.Destroy(go);
            picture.Release();
            Object.Destroy(picture);
            Busy = false;
            Debug.Log("First look: everything drawn once in " + (Time.realtimeSinceStartup - began).ToString("0.0") + " s (" + all + ")");
        }
    }
}
