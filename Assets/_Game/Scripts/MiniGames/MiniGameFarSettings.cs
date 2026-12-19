using UnityEngine;

namespace ShiftJam
{
    /// <summary>From how far away the mini games are no longer drawn (D-0479).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mini Game Far Settings")]
    public sealed class MiniGameFarSettings : ScriptableObject
    {
        public const string ResourceName = "MiniGameFarSettings";
        [Tooltip("The off switch: everything is always drawn.")] public bool on = true;
        [Tooltip("Farther than this from every camera: not drawn.")] public float far = 300f;
        [Tooltip("This much higher or lower is another storey; there it is only drawn within the second number, seen from above (the stairs).")] public float storey = 100f, storeyNear = 90f;
        [Tooltip("Drawn again only this much nearer, so that nothing flickers at the edge.")] public float edge = 15f;
        [Tooltip("Seconds between two looks.")] public float every = 0.3f;

        private static MiniGameFarSettings _loaded;
        public static MiniGameFarSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<MiniGameFarSettings>(ResourceName);
            if (_loaded == null) _loaded = CreateInstance<MiniGameFarSettings>();
            return _loaded;
        }

        public bool Near(Vector3 eye, Bounds b, bool drawn)
        {
            float slack = drawn ? 0f : edge; Vector3 off = b.ClosestPoint(eye) - eye; if (off.magnitude > far - slack) return false;
            return Mathf.Abs(off.y) <= storey - slack || new Vector2(off.x, off.z).magnitude <= storeyNear - slack;
        }
    }
}
