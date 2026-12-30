using System.Collections.Generic;
using UnityEngine;

/// Swaps character materials for cel copies while the game runs. No prefab or material asset is changed.
public sealed class BotwLook : MonoBehaviour
{
    readonly Dictionary<Material, Material> cels = new();
    readonly Dictionary<Material, Material> rims = new();
    BotwLookSettings settings;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var settings = Resources.Load<BotwLookSettings>("BotwLook/BotwLookSettings");
        if (settings == null || !settings.on || Application.isBatchMode) return;
        var host = new GameObject("BotwLook") { hideFlags = HideFlags.DontSave };
        DontDestroyOnLoad(host);
        host.AddComponent<BotwLook>().settings = settings;
    }

    // characters arrive and change clothes at any time, so look again now and then
    void Start() => InvokeRepeating(nameof(Sweep), 0f, 2f);

    void Sweep()
    {
        foreach (var body in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Apply(body, settings);
    }

    public void Apply(SkinnedMeshRenderer body, BotwLookSettings use)
    {
        settings = use;
        if (body.sharedMesh == null || !BotwLookTargets.Wants(body)) return;
        var materials = body.sharedMaterials;
        var changed = false;
        for (var i = 0; i < materials.Length; i++)
        {
            var source = materials[i];
            if (source == null || source.renderQueue >= 2500 || source.shader.name.StartsWith("BotwLook/")) continue;
            if (Texture(source) == null && !source.HasProperty("_BaseColor") && !source.HasProperty("_Color")) continue;
            if (!cels.TryGetValue(source, out var cel)) cels[source] = cel = Cel(source);
            materials[i] = cel;
            changed = true;
        }
        if (!changed) return;

        // an extra material redraws only the last part of a mesh, so the rim is for one-part meshes
        var wantsRim = settings.rim && (settings.rimOnWeb || Application.platform != RuntimePlatform.WebGLPlayer);
        if (wantsRim && materials.Length == 1 && body.sharedMesh.subMeshCount == 1)
        {
            var cel = materials[0];
            if (!rims.TryGetValue(cel, out var rim)) rims[cel] = rim = Rim(cel);
            materials = new[] { cel, rim };
        }
        body.sharedMaterials = materials;
    }

    static Texture Texture(Material m) =>
        m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap")
        : m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;

    Material Cel(Material source)
    {
        var cel = new Material(Resources.Load<Shader>("BotwLook/BotwCel")) { name = source.name + " (cel)", hideFlags = HideFlags.DontSave };
        cel.SetTexture("_BaseMap", Texture(source));
        var tint = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor")
            : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
        if (source.IsKeywordEnabled("_EMISSION") && source.HasProperty("_EmissionColor"))
        {
            var emission = source.GetColor("_EmissionColor");
            var map = source.HasProperty("_EmissionMap") ? source.GetTexture("_EmissionMap") : null;
            if (map != null) cel.SetTexture("_EmissionMap", map);
            // lit by its own picture: give most of that back as shadeable colour. A glow map (eyes, runes) stays as it was.
            if (map != null && map == Texture(source))
            {
                var lifted = tint.linear + emission * (1f - settings.glowKept);
                lifted.a = tint.a;
                tint = lifted.gamma;
                emission *= settings.glowKept;
            }
            cel.SetColor("_Glow", emission);
        }
        cel.SetColor("_BaseColor", tint);
        var cutout = source.IsKeywordEnabled("_ALPHATEST_ON") && source.HasProperty("_Cutoff");
        cel.SetFloat("_Cutoff", cutout ? source.GetFloat("_Cutoff") : 0f);
        cel.SetColor("_ShadowColor", settings.shadowColor);
        cel.SetFloat("_Ambient", settings.ambient);
        return cel;
    }

    Material Rim(Material cel)
    {
        var rim = new Material(Resources.Load<Shader>("BotwLook/BotwRim")) { name = cel.name + " rim", hideFlags = HideFlags.DontSave };
        rim.SetTexture("_BaseMap", cel.GetTexture("_BaseMap"));
        rim.SetColor("_BaseColor", cel.GetColor("_BaseColor"));
        rim.SetFloat("_RimWidth", settings.rimWidth);
        rim.SetFloat("_RimAmount", settings.rimAmount);
        return rim;
    }
}
