using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// On the root of a mini game (D-0479): its parts are not drawn, and cast no shadows, while every camera is far away or on another
    /// storey. Only the drawing stops; colliders and rules stay. Each child of the root is looked at by itself (the discs for the
    /// PC lie all over the house). Numbers: Resources/MiniGameFarSettings. The landers add it.
    /// </summary>
    public sealed class MiniGameFar : MonoBehaviour
    {
        [SerializeField, Tooltip("Children that are always drawn: what shows over a fence or from the balcony (D-0581).")] private Transform[] always = new Transform[0];
        [SerializeField, Min(0f), Tooltip("Big parts are drawn no farther than this. 0: as far as the settings say.")] private float most;

        private sealed class Part { public Transform On; public Renderer[] Looks; public Bounds Box; public Vector3 Was; public bool Drawn = true; public bool? Open; }
        private static Camera[] _eyes = new Camera[8];
        private readonly List<Part> _parts = new List<Part>();
        private MiniGameFarSettings _s;
        private float _wait;

        private void Awake() { _s = MiniGameFarSettings.Load(); Collect(); _wait = Random.value * _s.every; }
        private void OnDisable() { foreach (Part p in _parts) Draw(p, true); }

        private void Collect()
        {
            _parts.Clear();
            foreach (Transform child in transform)
            {
                if (System.Array.IndexOf(always, child) >= 0) continue;
                Renderer[] looks = child.GetComponentsInChildren<Renderer>(true); if (looks.Length == 0) continue;
                Bounds b = looks[0].bounds; foreach (Renderer r in looks) b.Encapsulate(r.bounds); _parts.Add(new Part { On = child, Looks = looks, Box = b, Was = child.position });
            }
        }

        /// <summary>Nothing solid over it: it lies out in the garden.</summary>
        private static bool Sky(Bounds b) => !Physics.Raycast(new Vector3(b.center.x, b.max.y + 0.5f, b.center.z), Vector3.up, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private void Update()
        {
            if ((_wait -= Time.unscaledDeltaTime) > 0f) return; _wait = _s.every;
            int n = Camera.allCamerasCount; if (n > _eyes.Length) _eyes = new Camera[n * 2]; n = Camera.GetAllCameras(_eyes); if (n == 0) return;
            foreach (Part p in _parts)
            {
                if (p.On == null) continue; Bounds b = p.Box; b.center += p.On.position - p.Was;   // it may have been moved since
                bool near = !_s.on; for (int i = 0; i < n && !near; i++) near = _s.Near(_eyes[i].transform.position, b, p.Drawn, p.Open ??= Sky(p.Box), most); Draw(p, near);
            }
        }

        private static void Draw(Part p, bool yes) { if (p.Drawn == yes) return; p.Drawn = yes; foreach (Renderer r in p.Looks) if (r != null) r.forceRenderingOff = !yes; }

        /// <summary>For the check: how many active parts would be drawn for an eye there.</summary>
        public int Count(Vector3 eye, MiniGameFarSettings s) { Collect(); int n = 0; foreach (Part p in _parts) if (s.Near(eye, p.Box, true, Sky(p.Box), most)) foreach (Renderer r in p.Looks) if (r.enabled && r.gameObject.activeInHierarchy) n++; return n; }
    }
}
