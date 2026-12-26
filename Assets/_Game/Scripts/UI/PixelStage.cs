using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// D-0576: the pictures in the toy box. No picture files: the real models (the guns as they are now, with their skins)
    /// stand far under the house on the map's layer, in the map's soft light (MapToy), and a camera takes them four times too
    /// fine; the PixelToy shader makes that into pixels with an ink line round them.
    /// - THE SHEET: one picture for everything small, 1 unit = 1 pixel. Its top is the weapons' board itself (10 by 5 squares
    ///   of 16), under it the gear (4 by 2 of 32). Move a model and it moves in the box.
    /// - THE TABLE: one thing by itself, big, turned by hand (Look Closer).
    /// It only draws while the box is open.
    /// </summary>
    public sealed class PixelStage : MonoBehaviour
    {
        public const int Square = 16, SheetWide = 160, SheetHigh = 144, BoardHigh = 80, GearSquare = 32, TableSide = 96;
        private const int Layer = 31, Fine = 4;                               // the map's layer: nothing in the game is on it
        private static readonly Vector3 Home = new Vector3(0f, -22000f, 0f), Table = new Vector3(2000f, -22000f, 0f);   // out of every other camera's reach
        private static readonly Color Ground = new Color(1f, 0f, 1f, 1f);     // what the shader takes for nothing
        private const string TemplatePath = "Map/MapToy";
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor"), LegacyTex = Shader.PropertyToID("_MainTex"),
            LegacyColor = Shader.PropertyToID("_Color"), Tint = Shader.PropertyToID("_MapTint"), Cut = Shader.PropertyToID("_MapCut"), Cap = Shader.PropertyToID("_MapCap");

        /// <summary>One model on the sheet or on the table.</summary>
        public sealed class Model
        {
            internal Transform Pivot, Look; internal Quaternion Stand; internal Vector3 Middle; internal readonly List<Material> Made = new List<Material>();
            internal Vector3 To; internal float Scale;
        }

        private Material _template, _pixel;
        private Camera _sheetCamera, _tableCamera;
        private RenderTexture _sheetFine, _sheetPlain, _tableFine, _tablePlain;
        private readonly List<Model> _models = new List<Model>();
        private Model _onTable;

        /// <summary>The sheet and the table, finished: point-filtered, see-through where nothing is.</summary>
        public RenderTexture Sheet { get; private set; }
        public RenderTexture TablePicture { get; private set; }
        public bool Ready => _template != null && _pixel != null;

        public static PixelStage Make(Transform under, Material pixel)
        {
            var stage = new GameObject("Toy box pictures").AddComponent<PixelStage>();
            stage.transform.SetParent(under, false);
            stage._pixel = pixel;
            stage._template = Resources.Load<Material>(TemplatePath);
            stage.Build();
            return stage;
        }

        private void Build()
        {
            _sheetFine = Picture(SheetWide * Fine, SheetHigh * Fine, 24); _sheetPlain = Picture(SheetWide, SheetHigh, 0); Sheet = Picture(SheetWide, SheetHigh, 0);
            _tableFine = Picture(TableSide * Fine, TableSide * Fine, 24); _tablePlain = Picture(TableSide, TableSide, 0); TablePicture = Picture(TableSide, TableSide, 0);
            _sheetCamera = Eye("Toy box sheet camera", Home, SheetHigh * 0.5f, _sheetFine);
            _tableCamera = Eye("Toy box table camera", Table, TableSide * 0.5f, _tableFine);
        }

        private static RenderTexture Picture(int wide, int high, int depth) => new RenderTexture(wide, high, depth, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Toy box picture", hideFlags = HideFlags.HideAndDontSave };

        private static Camera Eye(string name, Vector3 at, float half, RenderTexture into)
        {
            var holder = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };   // a root: a canvas scales its children
            var eye = holder.AddComponent<Camera>();
            eye.enabled = false;
            holder.transform.position = at + Vector3.back * 300f;
            eye.orthographic = true; eye.orthographicSize = half; eye.nearClipPlane = 1f; eye.farClipPlane = 600f;
            eye.cullingMask = 1 << Layer; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Ground;
            eye.allowHDR = false; eye.allowMSAA = false; eye.useOcclusionCulling = false; eye.targetTexture = into;
            UniversalAdditionalCameraData data = eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.renderShadows = false; data.volumeLayerMask = 0; data.antialiasing = AntialiasingMode.None;
            data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off;
            return eye;
        }

        /// <summary>Draw, or rest.</summary>
        public void Run(bool on)
        {
            if (_sheetCamera != null) _sheetCamera.enabled = on;
            if (_tableCamera != null) _tableCamera.enabled = on && _onTable != null;
            enabled = on;
        }

        // The cameras draw after this; what is made into pixels here is their picture of the frame before.
        private void LateUpdate() => MakePixels();

        internal void MakePixels()
        {
            if (!Ready) return;
            Graphics.Blit(_sheetFine, _sheetPlain, _pixel, 0); Graphics.Blit(_sheetPlain, Sheet, _pixel, 1);
            if (_onTable == null) return;
            Graphics.Blit(_tableFine, _tablePlain, _pixel, 0); Graphics.Blit(_tablePlain, TablePicture, _pixel, 1);
        }

        // ------------------------------------------------------------------ the models

        /// <summary>A copy of how <paramref name="look"/> looks (its meshes only), filling <paramref name="px"/> of the sheet (pixels from its
        /// top left), its longest side across. Null when there is nothing to see.</summary>
        public Model Put(Transform look, Rect px, Vector3 turn, float bright)
        {
            Model model = Copy(look, turn, bright);
            if (model == null) return null;
            Fit(model, px.width, px.height);
            Slide(model, px, true);
            _models.Add(model);
            return model;
        }

        /// <summary>Its place on the sheet: at once, or eased towards (<see cref="Ease"/>).</summary>
        public void Slide(Model model, Rect px, bool now)
        {
            if (model == null) return;
            model.To = Home + new Vector3(px.center.x - SheetWide * 0.5f, SheetHigh * 0.5f - px.center.y, 0f);
            if (now) model.Pivot.position = model.To;
        }

        /// <summary>Moves what is on its way, and lets <paramref name="lively"/> sway a little.</summary>
        public void Ease(float dt, Model lively, float time)
        {
            float share = 1f - Mathf.Exp(-22f * dt);
            foreach (Model m in _models)
            {
                m.Pivot.position = Vector3.Lerp(m.Pivot.position, m.To, share);
                m.Pivot.rotation = m == lively ? Quaternion.Euler(0f, Mathf.Sin(time * 2.4f) * 16f, 0f) : Quaternion.identity;
            }
        }

        public void Clear()
        {
            foreach (Model m in _models) Away(m);
            _models.Clear();
            Lay(null, Vector3.zero, 1f);
        }

        public void Remove(Model model) { if (model != null && _models.Remove(model)) Away(model); }

        /// <summary>Lays a copy of <paramref name="look"/> on the table (null: nothing).</summary>
        public bool Lay(Transform look, Vector3 turn, float bright)
        {
            if (_onTable != null) { Away(_onTable); _onTable = null; }
            if (look != null && (_onTable = Copy(look, turn, bright)) != null) { Fit(_onTable, TableSide - 8, TableSide - 8, true); _onTable.Pivot.position = Table; }
            if (_tableCamera != null) _tableCamera.enabled = enabled && _onTable != null;
            return _onTable != null;
        }

        public void TurnTable(Quaternion turn) { if (_onTable != null) _onTable.Pivot.rotation = turn; }

        private void Away(Model m)
        {
            foreach (Material material in m.Made) Drop(material);
            if (m.Pivot != null) Drop(m.Pivot.gameObject);
        }

        private static void Drop(Object made) { if (made == null) return; if (Application.isPlaying) Destroy(made); else DestroyImmediate(made); }   // MenuCheck takes its pictures outside play

        private Model Copy(Transform look, Vector3 turn, float bright)
        {
            if (look == null || !Ready) return null;
            var model = new Model { Pivot = new GameObject("Toy box: " + look.name) { layer = Layer, hideFlags = HideFlags.DontSave }.transform };
            model.Look = new GameObject("Look") { layer = Layer }.transform;
            model.Look.SetParent(model.Pivot, false);
            var toys = new Dictionary<Material, Material>();
            Mirror(look, model.Look, model, toys, bright, true);
            if (!Size(model.Look, model.Look, out Bounds box)) { Away(model); return null; }
            // The longest side across, the next one up, the thin one towards the eye.
            Vector3 s = box.size; int l = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2, a = (l + 1) % 3, b = (l + 2) % 3, m = s[a] >= s[b] ? a : b;
            Vector3 along = Vector3.zero, up = Vector3.zero; along[l] = 1f; up[m] = 1f;
            model.Stand = Quaternion.Euler(turn) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(along, up), up));
            model.Middle = box.center;
            return model;
        }

        // Stands it up and scales it: into wide x high as it stands, or (whole) small enough for any way it is turned.
        private static void Fit(Model model, float wide, float high, bool whole = false)
        {
            model.Look.localRotation = model.Stand; model.Look.localScale = Vector3.one; model.Look.localPosition = Vector3.zero;
            Size(model.Pivot, model.Look, out Bounds box);
            float scale = whole ? Mathf.Min(wide, high) / Mathf.Max(0.0001f, box.size.magnitude) * 1.12f : Mathf.Min((wide - 2f) / Mathf.Max(0.0001f, box.size.x), (high - 2f) / Mathf.Max(0.0001f, box.size.y));
            model.Scale = scale;
            model.Look.localScale = Vector3.one * scale;
            model.Look.localPosition = -box.center * scale;
        }

        /// <summary>The corners' box of all meshes under <paramref name="root"/>, in <paramref name="space"/>.</summary>
        private static bool Size(Transform space, Transform root, out Bounds box)
        {
            box = default; bool any = false; Matrix4x4 into = space.worldToLocalMatrix;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                Matrix4x4 to = into * filter.transform.localToWorldMatrix; Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = to.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (any) box.Encapsulate(p); else { box = new Bounds(p, Vector3.zero); any = true; }
                }
            }
            return any;
        }

        private void Mirror(Transform from, Transform to, Model model, Dictionary<Material, Material> toys, float bright, bool top)
        {
            if (!top) { to.localPosition = from.localPosition; to.localRotation = from.localRotation; to.localScale = from.localScale; }
            if (from.TryGetComponent(out MeshRenderer renderer) && renderer.enabled && from.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
            {
                Material[] own = renderer.sharedMaterials; var mine = new List<Material>(); bool seen = false;
                foreach (Material m in own) { Material toy = Toy(m, model, toys, bright); mine.Add(toy); seen |= toy != null; }
                if (seen)
                {
                    to.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var r = to.gameObject.AddComponent<MeshRenderer>();
                    r.sharedMaterials = mine.ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
            foreach (Transform child in from)
            {
                if (!child.gameObject.activeSelf) continue;
                var copy = new GameObject(child.name) { layer = Layer }.transform;
                copy.SetParent(to, false);
                Mirror(child, copy, model, toys, bright, false);
            }
        }

        // As the 3D map does it: the piece's own texture and colour, one fixed soft light. Glass, glows and words are left off.
        private Material Toy(Material from, Model model, Dictionary<Material, Material> toys, float bright)
        {
            if (from == null || from.renderQueue > 2450) return null;
            if (toys.TryGetValue(from, out Material toy)) return toy;
            toy = new Material(_template) { hideFlags = HideFlags.HideAndDontSave, name = "Toy box " + from.name };
            int map = from.HasProperty(BaseMap) ? BaseMap : from.HasProperty(LegacyTex) ? LegacyTex : 0;
            if (map != 0) { toy.SetTexture(BaseMap, from.GetTexture(map)); toy.SetTextureScale(BaseMap, from.GetTextureScale(map)); toy.SetTextureOffset(BaseMap, from.GetTextureOffset(map)); }
            toy.SetColor(BaseColor, from.HasProperty(BaseColor) ? from.GetColor(BaseColor) : from.HasProperty(LegacyColor) ? from.GetColor(LegacyColor) : Color.white);
            toy.SetFloat(Cut, 100000f); toy.SetFloat(Cap, 0f); toy.SetColor(Tint, new Color(bright, bright, bright, 1f));
            toys[from] = toy; model.Made.Add(toy);
            return toy;
        }

        private void OnDestroy()
        {
            Clear();
            foreach (Camera eye in new[] { _sheetCamera, _tableCamera }) if (eye != null) { eye.targetTexture = null; Destroy(eye.gameObject); }
            foreach (RenderTexture t in new[] { _sheetFine, _sheetPlain, Sheet, _tableFine, _tablePlain, TablePicture }) if (t != null) { t.Release(); Destroy(t); }
        }
    }
}
