using System.IO;
using UnityEditor;
using UnityEngine;

public static class MapScanner
{
    private const string ScanAssetPath = "Assets/WorldMapScan.png";
    private const int ScanResolution = 2048;
    private const int DepthBufferBits = 24;

    [MenuItem("Tools/Scan Selected Camera to PNG")]
    private static void ScanMap()
    {
        Camera camera = Selection.activeGameObject?.GetComponent<Camera>();
        if (camera == null)
        {
            Debug.LogError("Select a Camera in the Hierarchy first!");
            return;
        }

        // A reference capture must never overwrite the authored house plan or the archived original.
        string assetPath = AssetDatabase.GenerateUniqueAssetPath(ScanAssetPath);
        string filePath = Path.Combine(Application.dataPath, Path.GetFileName(assetPath));
        RenderTexture previousTarget = camera.targetTexture;
        RenderTexture previousActive = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(ScanResolution, ScanResolution, DepthBufferBits);
        Texture2D capture = null;
        try
        {
            capture = new Texture2D(ScanResolution, ScanResolution, TextureFormat.RGBA32, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            capture.ReadPixels(new Rect(0, 0, ScanResolution, ScanResolution), 0, 0);
            byte[] bytes = capture.EncodeToPNG();
            using (var file = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write))
                file.Write(bytes, 0, bytes.Length);
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            if (capture != null) Object.DestroyImmediate(capture);
            RenderTexture.ReleaseTemporary(target);
        }

        AssetDatabase.ImportAsset(assetPath);
        Debug.Log($"Reference scan saved to {assetPath}.");
    }
}
