using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>What a touched thing is called: its material's name and its own, so that a rule can look for "Glass" or "Carpet" in it (steps, climbing).</summary>
    public static class SurfaceName
    {
        /// <summary><paramref name="parts"/>: it wears several materials, so another spot on it may be called something else.</summary>
        public static string Of(RaycastHit h, out bool parts)
        {
            Renderer r = h.collider.GetComponent<Renderer>(); if (r == null) r = h.collider.GetComponentInParent<Renderer>();
            Material[] wears = r != null ? r.sharedMaterials : Array.Empty<Material>(); int part = 0; parts = wears.Length > 1 && h.collider is MeshCollider && h.triangleIndex >= 0;
            if (parts) { Mesh m = ((MeshCollider)h.collider).sharedMesh; int first = h.triangleIndex * 3; for (int i = 0; i < m.subMeshCount && i < wears.Length; i++) { UnityEngine.Rendering.SubMeshDescriptor d = m.GetSubMesh(i); if (first >= d.indexStart && first < d.indexStart + d.indexCount) part = i; } }
            return (wears.Length > 0 && wears[part] != null ? wears[part].name : "") + " " + h.collider.name;
        }
    }
}
