#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The grounds' terrain (D-0280): the yard terrain laid over the plot and its margin. Inside the fence a flat lawn (gentle
    /// bumps away from the house, the fence and the paths), just below the floors under the house, each pond dug from its
    /// outline with a lip a hair above the water so the water's edge tucks under the bank; past the fence berms then hills;
    /// just past the gate a level patch where the Goal stands. Painted: grass (two kinds), worn dirt on the paths, earth on the
    /// pond banks, sand in the playgrounds, soil in the flower beds. Layer copies are the kit's (made from the packs' once).
    /// </summary>
    public static class GroundsTerrain
    {
        private const string TerrainFolder = "Assets/_Game/Art/Garden/Terrain";
        public const float WaterBelowLawn = 3f;   // the water's surface, under the lawn

        public static void Shape(GroundsKit k, List<Rect> house, GroundsFence.Gate gate)
        {
            GroundsLayout L = k.layout; GaiaYardSettings S = k.kit; float g = S.groundY;
            Rect plot = Rect.MinMaxRect(L.plotMin.x, L.plotMin.y, L.plotMax.x, L.plotMax.y);
            float x0 = plot.xMin - L.margin, x1 = plot.xMax + L.margin, z0 = plot.yMin - L.margin, z1 = plot.yMax + L.margin;
            float deepest = 0f;
            foreach (GroundsLayout.Pond p in L.ponds) deepest = Mathf.Max(deepest, p.depth);
            float bottom = g - deepest - 30f, span = S.hillHeight + deepest + 80f;
            TerrainData td = k.ground.terrainData;
            int res = S.heightmapResolution;
            td.heightmapResolution = res;
            td.size = new Vector3(x1 - x0, span, z1 - z0);
            var h = new float[res, res];
            var pondBounds = new List<Rect>();
            foreach (GroundsLayout.Pond p in L.ponds) { Rect r = GroundsShape.Bounds(p.outline); pondBounds.Add(Rect.MinMaxRect(r.xMin - p.bank - 4f, r.yMin - p.bank - 4f, r.xMax + p.bank + 4f, r.yMax + p.bank + 4f)); }
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = Mathf.Lerp(x0, x1, ix / (res - 1f)), z = Mathf.Lerp(z0, z1, iz / (res - 1f));
                    h[iz, ix] = Mathf.Clamp01((HeightAt(k, plot, house, gate, pondBounds, x, z) - bottom) / span);
                }
            td.SetHeights(0, 0, h);
            k.ground.transform.SetPositionAndRotation(new Vector3(x0, bottom, z0), Quaternion.identity);
            if (k.ground.TryGetComponent(out TerrainCollider col)) col.terrainData = td;
            Paint(k, td, plot, x0, z0, x1, z1);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssetIfDirty(td);
            k.log.AppendLine($"[Grounds] TERRAIN: {td.size.x:F0} x {td.size.z:F0} (x {x0:F0}..{x1:F0}, z {z0:F0}..{z1:F0}), lawn y {g}, {L.ponds.Length} pond(s) dug, {res} samples a side.");
        }

        private static float HeightAt(GroundsKit k, Rect plot, List<Rect> house, GroundsFence.Gate gate, List<Rect> pondBounds, float x, float z)
        {
            GroundsLayout L = k.layout; GaiaYardSettings S = k.kit; float g = S.groundY;
            var p = new Vector2(x, z);
            foreach (Rect r in house) if (Grow(r, 2f).Contains(p)) return g - 1.5f;   // under the floors, out of sight
            Vector2[] fence = L.Fence;
            float signed = GroundsShape.SignedDistance(fence, p), outside = Mathf.Max(0f, signed);
            if (outside > 0f)
            {
                if (gate.Pen(L).Contains(p)) return g;   // the level patch past the gate, where the Goal stands
                float berm = S.bermHeight * Smooth(outside / 70f);
                float hills = S.hillHeight * Smooth((outside - 60f) / Mathf.Max(1f, L.margin - 60f)) * (0.55f + 0.45f * Mathf.PerlinNoise(x * 0.006f + 3.1f, z * 0.006f + 7.7f));
                // The last stretch settles to one edge height, so the mountain backdrop (sampled far more coarsely) meets
                // this terrain on a flat line and no crack or steep bare slope shows where the two join.
                float fromRim = Mathf.Min(Mathf.Min(x - (plot.xMin - L.margin), plot.xMax + L.margin - x), Mathf.Min(z - (plot.yMin - L.margin), plot.yMax + L.margin - z));
                float toEdge = Smooth((70f - fromRim) / 60f);
                return g + Mathf.Lerp(Mathf.Max(berm, hills), S.edgeLift, toEdge);
            }
            float water = g - WaterBelowLawn;
            float dug = float.MaxValue;   // where a stream meets a pond, the lower ground wins
            for (int i = 0; i < L.ponds.Length; i++)
            {
                if (!pondBounds[i].Contains(p)) continue;
                GroundsLayout.Pond pond = L.ponds[i];
                float sd = GroundsShape.SignedDistance(pond.outline, p);
                if (sd < 0f) dug = Mathf.Min(dug, water + 0.3f - (0.3f + pond.depth) * Smooth(-sd / 30f));
                else if (sd < pond.bank) dug = Mathf.Min(dug, Mathf.Lerp(water + 0.3f, g, Smooth(sd / pond.bank)));
            }
            if (dug < float.MaxValue) return dug;
            float flat = Smooth((DistanceToAny(house, p) - L.houseClearance) / 40f);
            float edge = -signed;
            flat = Mathf.Min(flat, Smooth((edge - 20f) / 30f));
            foreach (GroundsLayout.Path path in L.paths) flat = Mathf.Min(flat, Smooth((PathDistance(path, p) - path.width) / 30f));
            foreach (GroundsLayout.Field field in L.fields) flat = Mathf.Min(flat, Smooth(Distance(Corners(field.min, field.max), p) / 30f));
            return g + S.lawnBumps * flat * (Mathf.PerlinNoise(x * 0.02f, z * 0.02f) * 2f - 1f);
        }

        // ------------------------------------------------------------------ paint

        private static void Paint(GroundsKit k, TerrainData td, Rect plot, float x0, float z0, float x1, float z1)
        {
            GroundsLayout L = k.layout;
            td.terrainLayers = Layers(k);
            int res = 1024;
            td.alphamapResolution = res;
            var a = new float[res, res, 6];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = Mathf.Lerp(x0, x1, ix / (res - 1f)), z = Mathf.Lerp(z0, z1, iz / (res - 1f));
                    var p = new Vector2(x, z);
                    float vary = Smooth((Mathf.PerlinNoise(x * 0.012f + 11f, z * 0.012f + 5f) - 0.45f) * 4f) * 0.6f;
                    float w0 = 1f - vary, w1 = vary, w2 = 0f, w3 = 0f, w4 = 0f, w5 = 0f;
                    foreach (GroundsLayout.Field field in L.fields) Mown(field, p, ref w0, ref w1);
                    float dirt = 0f;
                    foreach (GroundsLayout.Path path in L.paths) dirt = Mathf.Max(dirt, 1f - Smooth((PathDistance(path, p) - path.width * 0.5f + 4f) / 8f));
                    Over(ref w0, ref w1, ref w2, ref w3, ref w4, ref w5, 2, dirt * 0.85f);
                    float sand = 0f;
                    foreach (GroundsLayout.Playground pg in L.playgrounds) sand = Mathf.Max(sand, 1f - Smooth(Distance(Corners(pg.min, pg.max), p) / 6f));
                    Over(ref w0, ref w1, ref w2, ref w3, ref w4, ref w5, 4, sand);
                    float soil = 0f;
                    foreach (GroundsLayout.FlowerBed fb in L.flowerBeds) soil = Mathf.Max(soil, 1f - Smooth(Distance(Corners(fb.min, fb.max), p) / 5f));
                    Over(ref w0, ref w1, ref w2, ref w3, ref w4, ref w5, 5, soil);
                    float earth = 0f;
                    foreach (GroundsLayout.Pond pond in L.ponds)
                    {
                        float sd = GroundsShape.SignedDistance(pond.outline, p);
                        if (sd < pond.bank + 10f) earth = Mathf.Max(earth, 1f - Smooth((sd - pond.bank + 2f) / 8f));
                    }
                    Over(ref w0, ref w1, ref w2, ref w3, ref w4, ref w5, 3, earth);
                    a[iz, ix, 0] = w0; a[iz, ix, 1] = w1; a[iz, ix, 2] = w2; a[iz, ix, 3] = w3; a[iz, ix, 4] = w4; a[iz, ix, 5] = w5;
                }
            td.SetAlphamaps(0, 0, a);
        }

        /// <summary>The two kinds of grass in stripes, inside a mown field.</summary>
        private static void Mown(GroundsLayout.Field f, Vector2 p, ref float w0, ref float w1)
        {
            float on = 1f - Smooth(Distance(Corners(f.min, f.max), p) / 4f); if (on <= 0f) return; float both = w0 + w1, light = Mathf.FloorToInt((p.y - f.min.y) / Mathf.Max(1f, f.stripe)) % 2 == 0 ? both : 0f; w0 = Mathf.Lerp(w0, light, on); w1 = Mathf.Lerp(w1, both - light, on);
        }

        /// <summary>Paths painted, fields mown and both levelled in the ground as it stands, without making the whole garden again (D-0568: the fair's square and the football
        /// pitch). Making it again does the same from the layout.</summary>
        public static void Touch(Terrain ground, float lawn, GroundsLayout.Path[] paths, GroundsLayout.Field[] fields)
        {
            TerrainData td = ground.terrainData; Vector3 o = ground.transform.position, size = td.size;
            RectInt Part(Rect r, int n) { int x = Mathf.Clamp(Mathf.FloorToInt((r.xMin - o.x) / size.x * (n - 1)), 0, n - 1), z = Mathf.Clamp(Mathf.FloorToInt((r.yMin - o.z) / size.z * (n - 1)), 0, n - 1); return new RectInt(x, z, Mathf.Clamp(Mathf.CeilToInt((r.xMax - o.x) / size.x * (n - 1)), x, n - 1) - x + 1, Mathf.Clamp(Mathf.CeilToInt((r.yMax - o.z) / size.z * (n - 1)), z, n - 1) - z + 1); }
            Vector2 At(int x, int z, int n) => new Vector2(o.x + x / (n - 1f) * size.x, o.z + z / (n - 1f) * size.z);
            void Level(Rect r, System.Func<Vector2, float> keep) { int n = td.heightmapResolution; RectInt b = Part(r, n); float[,] h = td.GetHeights(b.x, b.y, b.width, b.height); for (int i = 0; i < b.height; i++) for (int j = 0; j < b.width; j++) h[i, j] = Mathf.Lerp((lawn - o.y) / size.y, h[i, j], keep(At(b.x + j, b.y + i, n))); td.SetHeights(b.x, b.y, h); }
            void Colour(Rect r, System.Action<float[,,], int, int, Vector2> with) { int n = td.alphamapResolution; RectInt b = Part(r, n); float[,,] a = td.GetAlphamaps(b.x, b.y, b.width, b.height); for (int i = 0; i < b.height; i++) for (int j = 0; j < b.width; j++) with(a, i, j, At(b.x + j, b.y + i, n)); td.SetAlphamaps(b.x, b.y, a); }
            foreach (GroundsLayout.Path path in paths)
            {
                Rect r = Grow(GroundsShape.Bounds(path.points), path.width * 0.5f); Level(Grow(r, 24f), p => Smooth((PathDistance(path, p) - path.width * 0.5f - 4f) / 18f));
                Colour(Grow(r, 6f), (a, i, j, p) => { float want = 0.85f * (1f - Smooth((PathDistance(path, p) - path.width * 0.5f + 4f) / 8f)), has = a[i, j, 2]; if (want <= has) return; for (int k = 0; k < a.GetLength(2); k++) if (k != 2) a[i, j, k] *= (1f - want) / (1f - has); a[i, j, 2] = want; });
            }
            foreach (GroundsLayout.Field field in fields)
            {
                Rect r = Corners(field.min, field.max); Level(Grow(r, 30f), p => Smooth(Distance(r, p) / 30f)); Colour(Grow(r, 5f), (a, i, j, p) => Mown(field, p, ref a[i, j, 0], ref a[i, j, 1]));
            }
            EditorUtility.SetDirty(td); AssetDatabase.SaveAssetIfDirty(td);
        }

        /// <summary>Lays layer <paramref name="layer"/> over the others at weight <paramref name="w"/> (the sum stays 1).</summary>
        private static void Over(ref float w0, ref float w1, ref float w2, ref float w3, ref float w4, ref float w5, int layer, float w)
        {
            if (w <= 0f) return;
            float keep = 1f - w;
            w0 *= keep; w1 *= keep; w2 *= keep; w3 *= keep; w4 *= keep; w5 *= keep;
            switch (layer) { case 2: w2 += w; break; case 3: w3 += w; break; case 4: w4 += w; break; case 5: w5 += w; break; }
        }

        private static TerrainLayer[] Layers(GroundsKit k)
        {
            GaiaYardSettings S = k.kit;
            string[] from =
            {
                "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Grass_1A_D.terrainlayer",
                "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Grass_2A_D.terrainlayer",
                "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Dirt_Road_1A_D.terrainlayer",
                "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Earth_1A_D.terrainlayer",
                "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Sand_1A_D.terrainlayer",
                "Assets/Toon Fantasy Nature/Terrain/Layer_TFF_Terrain_Earth_3A_D.terrainlayer",
            };
            string[] names = { "Yard_Grass_1A", "Yard_Grass_2A", "Yard_Dirt_Road_1A", "Yard_Earth_1A", "Yard_Sand_1A", "Yard_Soil_3A" };
            var layers = new TerrainLayer[6];
            bool changed = S.layers == null || S.layers.Length < 6;
            for (int i = 0; i < 6; i++)
            {
                TerrainLayer have = S.layers != null && i < S.layers.Length ? S.layers[i] : null;
                if (have != null) { layers[i] = have; continue; }
                string path = $"{TerrainFolder}/{names[i]}.terrainlayer";
                var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
                var pack = AssetDatabase.LoadAssetAtPath<TerrainLayer>(from[i]);
                if (pack != null) { l.diffuseTexture = pack.diffuseTexture; l.normalMapTexture = pack.normalMapTexture; l.diffuseRemapMin = pack.diffuseRemapMin; l.diffuseRemapMax = pack.diffuseRemapMax; }
                else k.log.AppendLine($"[Grounds] LAYERS: no pack layer at {from[i]}: {path} stays plain.");
                l.tileSize = new Vector2(S.textureTile, S.textureTile);
                EditorUtility.SetDirty(l);
                layers[i] = l;
                changed = true;
            }
            if (changed) { S.layers = layers; EditorUtility.SetDirty(S); }
            return layers;
        }

        // ------------------------------------------------------------------ sums

        public static Rect Corners(Vector2 a, Vector2 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        public static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        /// <summary>Distance from a rectangle (0 inside).</summary>
        public static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), 0f), dz = Mathf.Max(Mathf.Max(r.yMin - p.y, p.y - r.yMax), 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static float DistanceToAny(List<Rect> rects, Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Rect r in rects) best = Mathf.Min(best, Distance(r, p));
            return best;
        }

        public static float PathDistance(GroundsLayout.Path path, Vector2 p)
        {
            float best = float.MaxValue;
            Vector2[] pts = path.points;
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = pts[i], ab = pts[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
#endif
