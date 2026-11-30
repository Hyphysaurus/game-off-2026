#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    [InitializeOnLoad]
    internal static class OnboardingReview
    {
        private const string Request = "Logs/onboarding-audit.request";
        static OnboardingReview() { EditorApplication.update += Poll; }
        private static double _next;
        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 1;
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string command = File.ReadAllText(Request).Trim();
            File.Delete(Request);
            if (command == "playtest") OnboardingPlaytest.Begin();
            else Audit();
        }
        [MenuItem("Shift Jam/Review/Opening and pickups")]
        public static void Audit()
        {
            var text = new StringBuilder();
            text.AppendLine("Playing: " + EditorApplication.isPlaying);
            foreach (var shifter in Object.FindObjectsByType<Shifter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                text.AppendLine("PLAYER " + Path(shifter.transform) + " at " + shifter.transform.position + " scale " + shifter.Scale + " size " + shifter.Size);
            foreach (var item in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(item is Flashlight) && !(item is GliderPickup) && !(item is GunSnatch)) continue;
                text.AppendLine(item.GetType().Name + " " + Path(item.transform) + " at " + item.transform.position + " scale " + item.transform.lossyScale + " active " + item.gameObject.activeInHierarchy);
                var so = new SerializedObject(item);
                foreach (var key in new[] {"toyUsesE", "display", "prop", "pickup", "mouth"})
                {
                    var property = so.FindProperty(key);
                    if (property != null) text.AppendLine("  " + key + ": " + (property.propertyType == SerializedPropertyType.ObjectReference ? property.objectReferenceValue : property.propertyType == SerializedPropertyType.Boolean ? (object)property.boolValue : property.propertyType == SerializedPropertyType.Vector3 ? property.vector3Value : ""));
                }
                foreach (var r in item.GetComponentsInChildren<Renderer>(true))
                {
                    text.AppendLine("  mesh " + r.name + " bounds " + r.bounds + " enabled " + r.enabled);
                    foreach (var m in r.sharedMaterials) if (m != null) text.AppendLine("    " + m.name + " shader " + m.shader.name + (m.HasProperty("_BaseColor") ? " color " + m.GetColor("_BaseColor") : ""));
                }
            }
            File.WriteAllText("Logs/onboarding-audit.txt", text.ToString());
            Debug.Log("Opening and pickup audit saved to Logs/onboarding-audit.txt");
        }
        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
#endif
