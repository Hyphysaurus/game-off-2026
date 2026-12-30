using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Makes the settings asset, then draws one character before and after into a picture.
/// -executeMethod BotwLookShot.Run -botwPrefab <asset path> -botwOut <png>
public static class BotwLookShot
{
    static string Arg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        return args[System.Array.IndexOf(args, name) + 1];
    }

    public static void Run()
    {
        var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(Resources.Load<Shader>("BotwLook/BotwCel"))).Replace('\\', '/');
        var path = folder + "/BotwLookSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<BotwLookSettings>(path);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<BotwLookSettings>();
            AssetDatabase.CreateAsset(settings, path);
            AssetDatabase.SaveAssets();
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sun = new GameObject("sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.transform.rotation = Quaternion.Euler(35f, -110f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.34f, 0.42f);

        var host = new GameObject("look").AddComponent<BotwLook>();
        var sheet = new Texture2D(1400, 700, TextureFormat.RGB24, false);
        var note = "";
        for (var side = 0; side < 2; side++)
        {
            var thing = (GameObject)Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Arg("-botwPrefab")));
            var bodies = thing.GetComponentsInChildren<SkinnedMeshRenderer>();
            var bounds = bodies[0].bounds;
            foreach (var body in bodies) bounds.Encapsulate(body.bounds);
            if (side == 1) foreach (var body in bodies) host.Apply(body, settings);
            foreach (var body in bodies)
                foreach (var m in body.sharedMaterials) note += $"side {side} {body.name}: {(m ? m.name + " / " + m.shader.name : "none")}\n";

            var camera = new GameObject("cam").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.23f, 0.33f, 0.2f);
            camera.fieldOfView = 30f;
            var size = bounds.extents.magnitude;
            var from = new Vector3(0.6f, 0.25f, 1f).normalized;
            camera.transform.position = bounds.center + from * size * 3.6f;
            camera.transform.LookAt(bounds.center);
            camera.nearClipPlane = size * 0.05f;
            var target = new RenderTexture(700, 700, 24);
            camera.targetTexture = target;
            camera.Render(); camera.Render();
            RenderTexture.active = target;
            sheet.ReadPixels(new Rect(0, 0, 700, 700), side * 700, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(thing);
        }
        File.WriteAllBytes(Arg("-botwOut"), sheet.EncodeToPNG());
        Debug.Log("[botw]\n" + note);
    }
}
