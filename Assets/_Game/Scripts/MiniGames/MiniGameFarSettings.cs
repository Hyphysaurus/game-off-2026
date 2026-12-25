using UnityEngine;

namespace ShiftJam
{
    /// <summary>From how far away the mini games are no longer drawn (D-0479).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mini Game Far Settings")]
    public sealed class MiniGameFarSettings : ScriptableObject
    {
        public const string ResourceName = "MiniGameFarSettings";
        [Tooltip("The off switch: everything is always drawn.")] public bool on = true;
        [Tooltip("Farther than this from every camera: not drawn. Big parts are drawn from farther, see the next two.")] public float far = 300f;
        [Tooltip("A part is drawn from this many times its own size away (D-0562: at life size 300 is five steps, and boards sprang up on the lawn), up to the second number.")] public float perSize = 20f, farMost = 1100f;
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

        /// <summary>Is a part drawn for an eye there? <paramref name="open"/>: it lies under the open sky, where there are no storeys
        /// (from the balcony the lawn's games are seen from above).</summary>
        public bool Near(Vector3 eye, Bounds b, bool drawn, bool open = false, float most = 0f)
        {
            float slack = drawn ? 0f : edge; Vector3 off = b.ClosestPoint(eye) - eye; if (off.magnitude > Mathf.Clamp(b.size.magnitude * perSize, far, Mathf.Max(far, most > 0f ? most : farMost)) - slack) return false;
            return open || Mathf.Abs(off.y) <= storey - slack || new Vector2(off.x, off.z).magnitude <= storeyNear - slack;
        }
    }
}
