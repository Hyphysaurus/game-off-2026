#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0412: Shift Jam > Audio > Bake Generated Sounds. Writes every sound ProceduralClips makes from numbers (engine,
    /// wind, skid, thump, drift cues, skittles' clack) to a 16-bit mono .wav in Resources/GeneratedAudio, which the game
    /// loads on every platform. Run it again after changing a number in ProceduralClips. Imported as PCM, decompressed on
    /// load: they are small (the longest is two seconds), and a compressed loop can pick up a gap at its seam in a browser.
    /// Batch: -executeMethod ShiftJam.ProceduralClipsBake.Batch (bakes, then quits with 0, or 1 on a failure).
    /// </summary>
    public static class ProceduralClipsBake
    {
        private const string OutFolder = "Assets/_Game/Resources/" + ProceduralClips.Folder;

        [MenuItem("Shift Jam/Audio/Bake Generated Sounds")]
        public static void Bake()
        {
            Directory.CreateDirectory(OutFolder);
            foreach (var (name, make) in ProceduralClips.All)
                WriteWav(Path.Combine(OutFolder, name + ".wav"), make(), ProceduralClips.Rate);
            AssetDatabase.Refresh();
            foreach (var (name, _) in ProceduralClips.All)
            {
                string path = OutFolder + "/" + name + ".wav";
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                    throw new InvalidOperationException("[ProceduralClipsBake] not imported as audio: " + path);
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false;   // already mono; forcing would also let Unity normalise the clack
                importer.loadInBackground = false;
                foreach (string platform in new[] { "WebGL", "Standalone" }) importer.ClearSampleSettingOverride(platform);
                importer.SaveAndReimport();
            }
            Debug.Log($"[ProceduralClipsBake] {ProceduralClips.All.Length} sounds baked to {OutFolder}.");
        }

        public static void Batch()
        {
            int code = 0;
            try { Bake(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>A mono 16-bit PCM .wav of <paramref name="samples"/> (-1..1), clamped.</summary>
        private static void WriteWav(string path, float[] samples, int rate)
        {
            using var writer = new BinaryWriter(File.Create(path));
            int bytes = samples.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);                // fmt chunk size
            writer.Write((short)1);          // PCM
            writer.Write((short)1);          // mono
            writer.Write(rate);
            writer.Write(rate * 2);          // bytes a second
            writer.Write((short)2);          // bytes a frame
            writer.Write((short)16);         // bits a sample
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(bytes);
            foreach (float s in samples)
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
        }
    }
}
#endif
