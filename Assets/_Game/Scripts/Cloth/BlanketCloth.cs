using System.Collections.Generic;
using UnityEngine;
using MC = MagicaCloth2;

namespace ShiftJam
{
    /// <summary>
    /// D-0371, his "can we add magica cloth to the blanket on the blanket fort so that it sways and drapes realistically?"
    /// then "proceed with ... the full build on the magica cloth blanket". The fort's blanket was three flat carpet pieces
    /// of 80 points each (a crown on the chairs, a fold down each side): too few for cloth. This builds ONE fine sheet in
    /// the blanket's own shape at start (flat over the chairs, slanting down each side to where the old folds ended, Grid
    /// points along each way), in the blanket's own material shown on both faces (one is under it), and makes it Magica's
    /// MeshCloth (the project's way, ClothDresser): pinned where it rests on the chair tops (Held rectangles), free
    /// everywhere else, so the span between the chairs sags a little and the side drapes swing; it takes the players'
    /// pushing capsules (ClothDresser.PushersNow), so a toy walking into a drape moves it, and an indoor draught (a Magica
    /// wind zone) keeps it breathing. The old carpet pieces stay as the fort's solid parts (their looks hidden by the maker).
    /// Built at the cloth's own scale (Units Per Metre, as ClothDresser does) so Magica's metres fit the house.
    /// Placed by Shift Jam > House > Land Blanket Cloth (D-0371). Off: untick (the maker's carpets show again only by
    /// re-running it with Cloth Off).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BlanketCloth : MonoBehaviour
    {
        [Header("Shape (world units, from the old carpet pieces)")]
        [SerializeField] private float top = 0f;            // the crown's height
        [SerializeField] private float left = 0f, right = 0f;   // the crown's two side edges (x)
        [SerializeField] private float back = 0f, front = 0f;   // its two ends (z)
        [SerializeField] private float leftHem = 0f, rightHem = 0f;   // where each side drape ends: x
        [SerializeField] private float hemHeight = 0f;           // and y
        [SerializeField, Tooltip("Points along the cloth's run (side, crown, side) and across it.")] private Vector2Int grid = new Vector2Int(64, 34);
        [SerializeField, Tooltip("The material's tiles per 10 world units.")] private float uvPer10 = 0.6f;
        [SerializeField, Tooltip("The chair tops it rests on (x/z rectangles, world): points over them are held.")] private Rect[] held = new Rect[0];
        [SerializeField, Tooltip("Also hold the crown's two side edges (the blanket's fold over the chair backs).")] private bool holdEdges = true;

        [Header("How it moves")]
        [SerializeField, Min(1f)] private float unitsPerMetre = 60f;
        [SerializeField] private float gravity = 4f;
        [SerializeField, Range(0f, 1f)] private float damping = 0.06f;
        [SerializeField, Range(0f, 1f)] private float stretch = 1f;
        [SerializeField, Range(0f, 1f)] private float bend = 0.35f;
        [SerializeField, Min(0f)] private float thickness = 0.02f;
        [SerializeField, Range(0f, 2f)] private float windInfluence = 1f;
        [SerializeField, Min(0f), Tooltip("The indoor draught's strength (0 = still air).")] private float draught = 0.6f;
        [SerializeField, Min(0f)] private float draughtGusts = 0.35f;

        private MC.MagicaCloth _cloth;
        private MeshRenderer _look;
        private bool _built;

        private void Start()
        {
            _look = GetComponent<MeshRenderer>();
            Mesh sheet = Sheet(out List<MC.VertexAttribute> marks);
            GetComponent<MeshFilter>().sharedMesh = sheet;
            if (_look.sharedMaterial != null)
            {
                var both = new Material(_look.sharedMaterial) { name = _look.sharedMaterial.name + " (both faces)" };
                if (both.HasProperty("_Cull")) both.SetFloat("_Cull", 0f);   // URP Lit: Render Face Both
                both.doubleSidedGI = true;
                _look.sharedMaterial = both;
            }
            Build(marks);
        }

        /// <summary>The sheet in the blanket's shape, in this object's space (it stands at the world's origin, unturned).</summary>
        private Mesh Sheet(out List<MC.VertexAttribute> marks)
        {
            int nu = Mathf.Max(4, grid.x), nv = Mathf.Max(4, grid.y);
            float sideL = Vector2.Distance(new Vector2(left, top), new Vector2(leftHem, hemHeight));
            float sideR = Vector2.Distance(new Vector2(right, top), new Vector2(rightHem, hemHeight));
            float crown = right - left, run = sideL + crown + sideR;
            var verts = new Vector3[nu * nv];
            var uvs = new Vector2[nu * nv];
            marks = new List<MC.VertexAttribute>(nu * nv);
            for (int j = 0; j < nv; j++)
            {
                float z = Mathf.Lerp(back, front, j / (float)(nv - 1));
                for (int i = 0; i < nu; i++)
                {
                    float s = run * i / (nu - 1);
                    Vector3 p;
                    if (s < sideL) { float k = s / Mathf.Max(1e-3f, sideL); p = new Vector3(Mathf.Lerp(leftHem, left, k), Mathf.Lerp(hemHeight, top, k), z); }
                    else if (s <= sideL + crown) p = new Vector3(left + (s - sideL), top, z);
                    else { float k = (s - sideL - crown) / Mathf.Max(1e-3f, sideR); p = new Vector3(Mathf.Lerp(right, rightHem, k), Mathf.Lerp(top, hemHeight, k), z); }
                    int at = j * nu + i;
                    verts[at] = transform.InverseTransformPoint(p);
                    uvs[at] = new Vector2(s, z - back) * (uvPer10 / 10f);
                    bool onCrown = s >= sideL - 0.01f && s <= sideL + crown + 0.01f;
                    bool hold = onCrown && (Over(p) || (holdEdges && (Mathf.Abs(p.x - left) < 0.6f || Mathf.Abs(p.x - right) < 0.6f) && Over(new Vector3(p.x, p.y, p.z), 6f)));
                    marks.Add(hold ? MC.VertexAttribute.Fixed : MC.VertexAttribute.Move);
                }
            }
            var tris = new List<int>((nu - 1) * (nv - 1) * 6);
            for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < nu - 1; i++)
                {
                    int a = j * nu + i, b = a + 1, c = a + nu, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            var mesh = new Mesh { name = "Blanket cloth" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.MarkDynamic();
            return mesh;
        }

        /// <summary>Over one of the chair tops (grown by <paramref name="grow"/>).</summary>
        private bool Over(Vector3 p, float grow = 0f)
        {
            foreach (Rect r in held)
                if (p.x >= r.xMin - grow && p.x <= r.xMax + grow && p.z >= r.yMin - grow && p.z <= r.yMax + grow) return true;
            return false;
        }

        private void Build(List<MC.VertexAttribute> marks)
        {
            Transform t = transform;
            Vector3 size = t.localScale;
            try
            {
                t.localScale = size / unitsPerMetre;   // Magica's metres at the house's size (ClothDresser's way)
                _cloth = gameObject.AddComponent<MC.MagicaCloth>();
                MC.ClothSerializeData sd = _cloth.SerializeData;
                sd.clothType = MC.ClothProcess.ClothType.MeshCloth;
                sd.sourceRenderers.Add(_look);
                sd.paintMode = MC.ClothSerializeData.PaintMode.Manual;
                sd.reductionSetting.simpleDistance = 0f;
                sd.reductionSetting.shapeDistance = 0f;
                sd.updateMode = MC.ClothUpdateMode.Normal;
                sd.disableMode = MC.ClothDisableMode.Reset;
                sd.gravity = gravity;
                sd.gravityFalloff = 0f;
                sd.damping.SetValue(damping);
                sd.radius.SetValue(thickness);
                sd.distanceConstraint.stiffness.SetValue(stretch);
                sd.triangleBendingConstraint.stiffness = bend;
                sd.angleRestorationConstraint.useAngleRestoration = false;
                sd.angleLimitConstraint.useAngleLimit = false;
                sd.colliderCollisionConstraint.mode = MC.ColliderCollisionConstraint.Mode.Point;
                sd.wind.influence = windInfluence;
                sd.wind.frequency = 0.6f;
                sd.wind.turbulence = 0.6f;
                foreach (MC.ColliderComponent c in ClothDresser.PushersNow)
                    if (c != null && !sd.colliderCollisionConstraint.colliderList.Contains(c)) sd.colliderCollisionConstraint.colliderList.Add(c);
                _cloth.GetSerializeData2().vertexAttributeList.Add(marks.ToArray());
                _cloth.OnBuildComplete += OnBuilt;
                _cloth.BuildAndRun();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e, this);
                if (_cloth != null) Destroy(_cloth);
            }
            finally { t.localScale = size; }
        }

        private void OnBuilt(MC.MagicaCloth cloth, bool ok)
        {
            if (cloth != _cloth) return;
            if (!ok)
            {
                if (cloth.Process.IsState(MC.ClothProcess.State_DisableAutoBuild) && !cloth.Process.Result.IsError()) return;   // ClothDresser's lesson: Magica's own auto build calls back first
                Debug.LogWarning("[Blanket] the cloth did not build: " + cloth.Process.Result.GetResultString() + " (the sheet stays still)", this);
                return;
            }
            _built = true;
            if (draught > 0f)
            {
                var go = new GameObject("Draught (D-0371)");
                go.transform.SetParent(transform, false);
                Bounds b = _look.bounds;
                go.transform.position = b.center;
                go.transform.rotation = Quaternion.LookRotation(Vector3.right + Vector3.forward * 0.3f, Vector3.up);
                var zone = go.AddComponent<MC.MagicaWindZone>();
                zone.mode = MC.MagicaWindZone.Mode.BoxDirection;
                float side = b.size.magnitude / Mathf.Max(0.01f, transform.lossyScale.x) + 10f;
                zone.size = new Vector3(side, side, side);
                zone.main = draught;
                zone.turbulence = draughtGusts;
            }
            Playtest.PlayLog.Tell("blanket cloth built");
        }

        /// <summary>A player's pushing capsule made after the cloth was built joins it (ClothDresser calls).</summary>
        private void LateUpdate()
        {
            if (!_built || _cloth == null) return;
            var list = _cloth.SerializeData.colliderCollisionConstraint.colliderList;
            bool changed = false;
            foreach (MC.ColliderComponent c in ClothDresser.PushersNow)
                if (c != null && !list.Contains(c)) { list.Add(c); changed = true; }
            if (changed) _cloth.SetParameterChange();
        }

#if UNITY_EDITOR
        public void Setup(float topY, float l, float r, float b, float f, float lh, float rh, float hemY, Rect[] chairs)
        { top = topY; left = l; right = r; back = b; front = f; leftHem = lh; rightHem = rh; hemHeight = hemY; held = chairs; }
#endif
    }
}
