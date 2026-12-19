#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Fails a release build that has the developer notes in it (D-0546). They are compiled out of one by their symbols; this
    /// looks at what was really built: the game's own assembly (Mono), or the names IL2CPP writes beside the game.</summary>
    public sealed class DevNotesBuildCheck : IPostprocessBuildWithReport
    {
        private const string Mark = "DevNotes";
        public int callbackOrder => 1000;

        public void OnPostprocessBuild(BuildReport report)
        {
            if ((report.summary.options & UnityEditor.BuildOptions.Development) != 0) return;
            string at = report.summary.outputPath, folder = Directory.Exists(at) ? at : Path.GetDirectoryName(at); string found = Find(folder, out int looked);
            if (found != null) throw new BuildFailedException($"[DevNotes] this is a release build and the developer notes are in it: {found}. Do not ship it.");
            Debug.Log(looked > 0 ? $"[DevNotes] not in the build ({looked} file(s) read)" : "[DevNotes] NOT CHECKED: no readable code in " + folder);
        }

        /// <summary>The first built file under a folder that names the notes; null when none does.</summary>
        public static string Find(string folder, out int looked)
        {
            byte[] mark = Encoding.UTF8.GetBytes(Mark); looked = 0;
            foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Where(f => { string n = Path.GetFileName(f); return n == "Assembly-CSharp.dll" || n == "global-metadata.dat"; }))
            {
                looked++; if (((ReadOnlySpan<byte>)File.ReadAllBytes(file)).IndexOf(mark) >= 0) return file;
            }
            return null;
        }
    }
}
#endif
