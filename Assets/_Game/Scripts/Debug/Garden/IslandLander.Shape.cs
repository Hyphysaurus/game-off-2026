#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>The land of the island: how high it is at every place, and the mesh made from that. Places are measured from its middle, on the water's face.</summary>
    public static partial class IslandLander
    {
        private const float Rx = 52f, Rz = 36f, Cell = 1.5f, Wx = 75f, Wz = 54f;
        private const string LandPath = "Assets/_Game/Art/Garden/Terrain/Island_Land.asset";

        /// <summary>A way along the ground: points with their heights, half its width, and how wide its banks are.</summary>
        private sealed class Way
        {
            public Vector3[] at; public float half, side; public bool cut;
            public float Near(float x, float z, out float high)
            {
                float best = 1e9f; high = 0f; var p = new Vector2(x, z);
                for (int i = 0; i + 1 < Mathf.Max(2, at.Length); i++)
                {
                    Vector3 a = at[i], b = at[Mathf.Min(i + 1, at.Length - 1)]; Vector2 a2 = new Vector2(a.x, a.z), d = new Vector2(b.x, b.z) - a2;
                    float t = d.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a2, d) / d.sqrMagnitude), far = Vector2.Distance(p, a2 + d * t); if (far >= best) continue; best = far; high = Mathf.Lerp(a.y, b.y, t);
                }
                return best;
            }
        }

        private static readonly Way Up1 = new Way { half = 2.7f, side = 2.6f, at = new[] { S(-24f, 2.9f, -8f), S(-14f, 3.4f, -14.5f), S(-3f, 5.2f, -19.5f), S(9.6f, 7.8f, -21.5f) } };
        private static readonly Way Up2 = new Way { half = 2.7f, side = 2.4f, at = new[] { S(20.4f, 8.4f, -18.5f), S(30f, 9.8f, -12.5f), S(36.5f, 11.6f, -3f), S(35.5f, 13.1f, 6.5f), S(30f, 13.5f, 10f) } };
        private static readonly Way Gorge = new Way { half = 3.5f, side = 1.7f, cut = true, at = new[] { S(15f, -4f, -44f), S(15f, -2.4f, -26f), S(15.4f, -1.8f, -13f) } };
        private static readonly Way Cave = new Way { half = 4.3f, side = 1.3f, cut = true, at = new[] { S(10f, -4.5f, 42f), S(10.5f, -3.2f, 19f), S(9.6f, -1f, 12f), S(8.5f, 1.1f, 6.5f) } };
        private static readonly Way Room = new Way { half = 6.2f, side = 1.6f, cut = true, at = new[] { S(8.2f, 1.2f, 4.2f) } };
        private static readonly Way[] Roads = { Up1, Up2 }, Open = { Gorge }, Dark = { Cave, Room };

        private static Vector3 S(float x, float h, float z) => new Vector3(x, h, z);
        private static float Soft(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        private static float Rough(float x, float z, float size) => Mathf.PerlinNoise(x / size + 131.7f, z / size + 77.3f) * 2f - 1f;

        /// <summary>1 on the shore line, less further in.</summary>
        private static float Ring(float x, float z) { float a = Mathf.Atan2(z / Rz, x / Rx); return Mathf.Sqrt(x * x / (Rx * Rx) + z * z / (Rz * Rz)) * (1f + 0.07f * Mathf.Sin(3f * a + 0.8f) + 0.05f * Mathf.Sin(5f * a + 2.1f) + 0.025f * Mathf.Sin(9f * a)); }

        private static readonly (float x, float z, float rx, float rz, float high, float edge)[] Tables = { (16f, 4f, 25f, 19.5f, 13.5f, 3f), (8f, 3.5f, 12.5f, 10.5f, 21f, 2.4f) };
        /// <summary>How far inside that table's edge a place is, in units; less than 0 outside.</summary>
        private static float Inside(int table, float x, float z) { var t = Tables[table]; float a = Mathf.Atan2((z - t.z) / t.rz, (x - t.x) / t.rx), r = Mathf.Sqrt(Mathf.Pow((x - t.x) / t.rx, 2f) + Mathf.Pow((z - t.z) / t.rz, 2f)) * (1f + 0.05f * Mathf.Sin(4f * a + 1.2f + table) + 0.03f * Mathf.Sin(7f * a)); return (1f - r) * Mathf.Min(t.rx, t.rz); }

        private static float Land(float x, float z)
        {
            float e = Ring(x, z), h = e > 1.3f ? -11f : e > 1f ? Mathf.Lerp(-1.3f, -11f, Soft(1f, 1.3f, e)) : e > 0.84f ? Mathf.Lerp(1.7f, -1.3f, (e - 0.84f) / 0.16f) : Mathf.Lerp(2.9f, 1.7f, Soft(0.6f, 0.84f, e));
            h += Rough(x, z, 9f) * 0.35f * (1f - Soft(0.8f, 1.1f, e));
            for (int i = 0; i < Tables.Length; i++) h = Mathf.Lerp(h, Mathf.Max(h, Tables[i].high + Rough(x, z, 7f) * 0.28f), Soft(0f, Tables[i].edge, Inside(i, x, z)));
            return h;
        }

        /// <summary>The ground's height over the water at a place; <paramref name="dark"/>: with the cave cut into it.</summary>
        private static float High(float x, float z, bool dark = false)
        {
            float h = Land(x, z);
            foreach (Way w in dark ? Roads.Concat(Open).Concat(Dark) : Roads.Concat(Open)) { float d = w.Near(x, z, out float at); if (d > w.half + w.side) continue; float k = 1f - Soft(w.half, w.half + w.side, d); h = Mathf.Lerp(h, w.cut ? Mathf.Min(h, at) : at, k); }
            return h;
        }

        /// <summary>How far a place is from the nearest way or cut.</summary>
        private static float FromWays(float x, float z) { float d = 1e9f; foreach (Way w in Roads.Concat(Open).Concat(Dark)) d = Mathf.Min(d, w.Near(x, z, out _) - w.half); return d; }

        // ---------- the mesh ----------

        private sealed class Skin
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int>[] t; private readonly Dictionary<(int, int, int), int> _had = new Dictionary<(int, int, int), int>();
            public Skin(int kinds) { t = Enumerable.Range(0, kinds).Select(_ => new List<int>()).ToArray(); }
            /// <summary>Smooth ground: a corner shared by its neighbours of the same kind, on the same floor (the cave's roof lies over the cave's own ground).</summary>
            public int Soft(int kind, int i, int j, Vector3 p, Vector3 up, int floor = 0) { var key = (kind + 10 * floor, i, j); if (_had.TryGetValue(key, out int at)) return at; v.Add(p); n.Add(up); uv.Add(new Vector2(p.x / (2f * Wx) + 0.5f, p.z / (2f * Wz) + 0.5f)); return _had[key] = v.Count - 1; }
            /// <summary>Rock: every face its own.</summary>
            public void Face(int kind, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 up = Vector3.Cross(b - a, c - a).normalized, side = Mathf.Abs(up.y) > 0.8f ? Vector3.right : Vector3.Cross(Vector3.up, up).normalized, high = Vector3.Cross(up, side); int at = v.Count;
                foreach (Vector3 p in new[] { a, b, c }) { v.Add(p); n.Add(up); uv.Add(new Vector2(Vector3.Dot(p, side), Vector3.Dot(p, high)) / 8f); }
                t[kind].AddRange(new[] { at, at + 1, at + 2 });
            }
        }

        /// <summary>The painted ground, and rock where it is steep. The cave's roof is a second skin over the cut: ground on top, rock below and at its mouth.</summary>
        private static Mesh LandMesh()
        {
            var s = new Skin(2); int nx = Mathf.CeilToInt(Rx * 1.42f / Cell), nz = Mathf.CeilToInt(Rz * 1.46f / Cell);
            Vector3 At(int i, int j, bool dark) => S(i * Cell, High(i * Cell, j * Cell, dark), j * Cell);
            Vector3 Up(int i, int j, bool dark) { float x = i * Cell, z = j * Cell, d = 0.6f; return new Vector3(High(x - d, z, dark) - High(x + d, z, dark), 2f * d, High(x, z - d, dark) - High(x, z + d, dark)).normalized; }
            void Tri(bool dark, (int i, int j) a, (int i, int j) b, (int i, int j) c)
            {
                Vector3 p = At(a.i, a.j, dark), q = At(b.i, b.j, dark), r = At(c.i, c.j, dark), up = Vector3.Cross(q - p, r - p).normalized, m = (p + q + r) / 3f;
                if (up.y < 0.74f && m.y > -1.5f) { s.Face(1, p, q, r); return; }
                const int kind = 0; int floor = dark ? 0 : 1;
                s.t[kind].Add(s.Soft(kind, a.i, a.j, p, Up(a.i, a.j, dark), floor)); s.t[kind].Add(s.Soft(kind, b.i, b.j, q, Up(b.i, b.j, dark), floor)); s.t[kind].Add(s.Soft(kind, c.i, c.j, r, Up(c.i, c.j, dark), floor));
            }
            for (int i = -nx; i < nx; i++) for (int j = -nz; j < nz; j++) { if (Ring((i + 0.5f) * Cell, (j + 0.5f) * Cell) > 1.36f) continue; if ((i + j & 1) == 0) { Tri(true, (i, j), (i, j + 1), (i + 1, j + 1)); Tri(true, (i, j), (i + 1, j + 1), (i + 1, j)); } else { Tri(true, (i, j), (i, j + 1), (i + 1, j)); Tri(true, (i + 1, j), (i, j + 1), (i + 1, j + 1)); } }
            // the roof: over every cell the cave has lowered, where the hill stands high enough
            bool Over(int i, int j) { float x = (i + 0.5f) * Cell, z = (j + 0.5f) * Cell; return z < 24f && High(x, z) > 9.5f && High(x, z) - High(x, z, true) > 0.05f; }
            float Below(int i, int j) { float x = i * Cell, z = j * Cell, d = Mathf.Min(Cave.Near(x, z, out _) / (Cave.half + Cave.side), Room.Near(x, z, out _) / (Room.half + Room.side)); return Mathf.Min(High(x, z) - 1.4f, 4.6f + 3.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - d * d)) + Rough(x, z, 4f) * 0.7f); }
            Vector3 Under(int i, int j) => S(i * Cell, Below(i, j), j * Cell);
            for (int i = -nx; i < nx; i++) for (int j = -nz; j < nz; j++)
            {
                if (!Over(i, j)) continue; Tri(false, (i, j), (i, j + 1), (i + 1, j + 1)); Tri(false, (i, j), (i + 1, j + 1), (i + 1, j));
                Vector3 a = Under(i, j), b = Under(i, j + 1), c = Under(i + 1, j + 1), d = Under(i + 1, j); s.Face(1, a, c, b); s.Face(1, a, d, c);
                void Wall(int ai, int aj, int bi, int bj) { Vector3 p = At(ai, aj, false), q = At(bi, bj, false), r = Under(ai, aj), t = Under(bi, bj); s.Face(1, p, q, t); s.Face(1, p, t, r); }
                if (!Over(i, j + 1)) Wall(i, j + 1, i + 1, j + 1); if (!Over(i, j - 1)) Wall(i + 1, j, i, j); if (!Over(i + 1, j)) Wall(i + 1, j + 1, i + 1, j); if (!Over(i - 1, j)) Wall(i, j, i, j + 1);
            }
            var m = new Mesh { name = "Island_Land", indexFormat = IndexFormat.UInt32 }; m.SetVertices(s.v); m.SetNormals(s.n); m.SetUVs(0, s.uv); m.subMeshCount = s.t.Length; for (int k = 0; k < s.t.Length; k++) m.SetTriangles(s.t[k], k); m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        private static Mesh Kept(Mesh made, string path)
        {
            var had = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (had == null) { AssetDatabase.CreateAsset(made, path); return made; }
            had.Clear(); EditorUtility.CopySerialized(made, had); EditorUtility.SetDirty(had); return had;
        }

        /// <summary>The pack's grounds painted into one picture of the island, so that grass, sand and the path run into each other. It holds the
        /// bought pack's textures, so it lies with the other made things that stay out of the public repo.</summary>
        private static Material Painted()
        {
            const int w = 2048, h = 1472, part = 4; const string at = "Assets/_Imports/Generated/Island_Ground.png";
            Color32[] Read(string layer, out TerrainLayer from)
            {
                string where = AssetDatabase.FindAssets(layer + " t:TerrainLayer").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(); from = where != null ? AssetDatabase.LoadAssetAtPath<TerrainLayer>(where) : null; if (from == null) throw new Exception("no ground " + layer);
                var rt = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(from.diffuseTexture, rt); RenderTexture was = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(512, 512, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); t.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); Color32[] c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c;
            }
            Color32[] sand = Read("Layer_TAI_Terrain_Sand_2A", out _), grass = Read("Layer_TAI_Terrain_Grass_1A", out TerrainLayer green), path = Read("Layer_TAI_Terrain_Sand_1A", out _);
            // the heights and the ways on a coarser net, the ragged edges at full size
            int cw = w / part + 2, ch = h / part + 2; var high = new float[cw * ch]; var road = new float[cw * ch];
            for (int j = 0; j < ch; j++) for (int i = 0; i < cw; i++) { float x = (i * part / (float)w - 0.5f) * 2f * Wx, z = (j * part / (float)h - 0.5f) * 2f * Wz; high[j * cw + i] = High(x, z, true); road[j * cw + i] = Mathf.Min(Mathf.Min(Up1.Near(x, z, out _), Up2.Near(x, z, out _)), Mathf.Min(Vector2.Distance(new Vector2(x, z), new Vector2(5f, 2.5f)) - 5.6f, Vector2.Distance(new Vector2(x, z), new Vector2(-24f, 5f)) - 1.6f)); }
            float Net(float[] a, float x, float y) { int i = (int)x, j = (int)y; float u = x - i, v = y - j; int k = j * cw + i; return Mathf.Lerp(Mathf.Lerp(a[k], a[k + 1], u), Mathf.Lerp(a[k + cw], a[k + cw + 1], u), v); }
            Color Tile(Color32[] c, float x, float z, float size) { int i = (int)(Mathf.Repeat(x / size, 1f) * 511f), j = (int)(Mathf.Repeat(z / size, 1f) * 511f); return c[j * 512 + i]; }
            var made = new Color32[w * h]; Color pale = new Color(0.86f, 0.8f, 0.68f), lush = new Color(0.74f, 0.82f, 0.6f), earth = new Color(0.98f, 0.86f, 0.7f), wet = new Color(0.72f, 0.66f, 0.56f);
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                float x = (i / (float)w - 0.5f) * 2f * Wx, z = (j / (float)h - 0.5f) * 2f * Wz, up = Net(high, i / (float)part, j / (float)part), far = Net(road, i / (float)part, j / (float)part), fine = Rough(x, z, 0.8f), rough = Rough(x, z, 3.1f);
                Color c = Tile(sand, x, z, 9f) * pale; c = Color.Lerp(c, c * wet, 1f - Soft(-0.4f, 0.9f, up + rough * 0.25f));
                c = Color.Lerp(c, Tile(grass, x, z, 8f) * lush, Soft(2.25f, 2.6f, up + rough * 0.42f + fine * 0.2f));
                c = Color.Lerp(c, Tile(path, x, z, 7f) * earth, (1f - Soft(1.7f, 2.3f, far + rough * 0.5f + fine * 0.3f)) * Soft(2f, 2.5f, up)); c.a = 1f; made[j * w + i] = c;
            }
            System.IO.Directory.CreateDirectory("Assets/_Imports/Generated"); var pic = new Texture2D(w, h, TextureFormat.RGBA32, false); pic.SetPixels32(made); pic.Apply(); System.IO.File.WriteAllBytes(at, pic.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(pic); AssetDatabase.ImportAsset(at);
            var im = (TextureImporter)AssetImporter.GetAtPath(at); if (im.npotScale != TextureImporterNPOTScale.None || im.maxTextureSize != 2048 || im.anisoLevel != 8) { im.npotScale = TextureImporterNPOTScale.None; im.maxTextureSize = 2048; im.anisoLevel = 8; im.wrapMode = TextureWrapMode.Clamp; im.alphaSource = TextureImporterAlphaSource.None; im.SaveAndReimport(); }
            string mat = GroundsKit.MaterialFolder + "/Island_Ground.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mat); bool fresh = m == null; if (fresh) m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Island_Ground" };
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(at)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.06f);
            if (green.normalMapTexture != null) { m.SetTexture("_DetailNormalMap", green.normalMapTexture); m.SetTextureScale("_DetailAlbedoMap", new Vector2(2f * Wx / 5f, 2f * Wz / 5f)); m.SetFloat("_DetailNormalMapScale", 0.7f); m.EnableKeyword("_DETAIL_MULX2"); }
            if (fresh) AssetDatabase.CreateAsset(m, mat); else EditorUtility.SetDirty(m); return m;
        }
    }
}
#endif
