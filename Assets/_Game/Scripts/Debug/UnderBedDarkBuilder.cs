#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// D-0251, his 26 Nov: "from OUTSIDE the bed, its pretty clear whats going on under the bed, its clearly lit up, we
    /// need to make it pitch black except the glows of the monsters, the gun, a faint glow of the pre-activated sky lamp,
    /// and the ammo", and "fold in Magica cloth". Landed into the OPEN Greybox (it never opens or saves a scene: Ctrl+S
    /// keeps it). Menu: Shift Jam / House / Land Under Bed Dark (D-0251). Run it after Land Bedroom Light Beats, Land
    /// Bedroom Monsters and Land Bedroom Gate, and again after any CourseBuilder rebuild of Room. Every run replaces what
    /// the last made; nothing is added twice. Numbers on Resources/BedroomGateSettings (Under the bed, seen from the room)
    /// and Resources/ClothSettings (Skirt).
    /// 1. The project: a rendering layer named "Cave Shade" (TagManager) and Decal Layers on in both URP renderers, so the
    ///    shade can leave the player out.
    /// 2. The shade: Room/Bedroom/CaveShade (D-0251), a URP decal pointing down over the bed's footprint, Shade Height
    ///    deep, a plain black colour (Art/Bedroom/CaveShade.mat), and its CaveShade (fades out while the camera is inside
    ///    UnderBed/UnderBedDark).
    /// 3. The skirt: Room/Bedroom/BedSkirt (D-0251), one cloth panel (a mesh made here, saved under Art/Bedroom) for each
    ///    stretch of each bed side not against a wall, the monsters' way in and the gun's line from it left open; the
    ///    bed's own fabric, two-sided and tinted; a ClothDresser (Skirt, place BedSkirt) on each. No colliders: anything
    ///    walks through it, and the players push it.
    /// 4. The ammo under the bed glints by itself (an emissive copy of its material, Art/Bedroom/AmmoGlint.mat, and a
    ///    LightGlow with an idle glint).
    /// 5. A paper plane on the bed (his "paper airplane on the bed of course"): a GliderPickup on the mattress Plane In from
    ///    the edge the toy climbs onto (by the StepBox), glinting now and then (Art/Bedroom/PaperPlaneGlint.mat + LightGlow).
    /// 6. Resources/ShiftMoments (made if missing; his words kept) and a BedHint at the monsters' way in.
    /// A report that starts "[Under Bed Dark] NOT " changed nothing.
    /// </summary>
    public static class UnderBedDarkBuilder
    {
        const string Tag = "[Under Bed Dark]";
        const string ArtFolder = "Assets/_Game/Art/Bedroom";
        const string ShadeMatPath = ArtFolder + "/CaveShade.mat";
        const string ShadeTexPath = ArtFolder + "/CaveShadeBlack.asset";
        const string SkirtMatPath = ArtFolder + "/BedSkirt.mat";
        const string AmmoMatPath = ArtFolder + "/AmmoGlint.mat";
        const string PlaneMatPath = ArtFolder + "/PaperPlaneGlint.mat";
        const string MomentsPath = "Assets/_Game/Resources/" + ShiftMomentsSettings.ResourceName + ".asset";
        const string PlaneName = "Glider_Bed (D-0251)", HintName = "BedHint (D-0251)";
        const string ClothSettingsPath = "Assets/_Game/Resources/" + ClothSettings.ResourceName + ".asset";
        const string LayerName = "Cave Shade";
        const string ShadeName = "CaveShade (D-0251)", SkirtName = "BedSkirt (D-0251)";
        static readonly string[] RendererPaths = { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" };

        static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Shift Jam/House/Land Under Bed Dark (D-0251)")]
        public static void Land()
        {
            Log.Clear();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning($"{Tag} NOT run: stop Play first."); return; }
            GameObject bedroomGo = GameObject.Find("Room/Bedroom");
            Transform bedroom = bedroomGo != null ? bedroomGo.transform : null;
            Transform bed = bedroom != null ? bedroom.Find("Bed") : null;
            Transform zoneT = bedroom != null ? bedroom.Find("UnderBed/UnderBedDark") : null;
            DarkZone zone = zoneT != null ? zoneT.GetComponent<DarkZone>() : null;
            if (bed == null || zone == null)
            {
                Debug.LogWarning($"{Tag} NOT run: {(bed == null ? "no Room/Bedroom/Bed in the open scene (open Greybox)" : "no Room/Bedroom/UnderBed/UnderBedDark (run Land Bedroom Light Beats first)")}.");
                return;
            }
            BedroomGateSettings s = AssetDatabase.LoadAssetAtPath<BedroomGateSettings>("Assets/_Game/Resources/" + BedroomGateSettings.ResourceName + ".asset");
            if (s == null) { Debug.LogWarning($"{Tag} NOT run: no Resources/BedroomGateSettings (run Land Bedroom Gate first)."); return; }
            EnsureFolder(ArtFolder);

            Bounds bb = BoundsOf(bed.gameObject);
            Log.AppendLine($"{Tag} the bed's footprint x {bb.min.x:F1}..{bb.max.x:F1}, z {bb.min.z:F1}..{bb.max.z:F1}.");

            int layer = ShadeLayer();
            DecalLayersOn();
            Shade(bedroom, bb, zone, s, layer);
            Skirt(bedroom, bed, bb, s);
            AmmoGlint(bedroom, s);
            PlaneOnBed(bedroom, bed, bb, s);
            Moments(bedroom);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bedroom.gameObject.scene);
            AssetDatabase.SaveAssets();
            Log.AppendLine("Save the scene (Ctrl+S) to keep it. NOT PLAYED.");
            Debug.Log(Log.ToString());
        }

        // ------------------------------------------------------------------------------------------------ the project

        /// <summary>The rendering layer "Cave Shade" (made in the first free slot past Default if missing): its index.</summary>
        static int ShadeLayer()
        {
            Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(tagManager);
            SerializedProperty names = so.FindProperty("m_RenderingLayers");
            int free = -1;
            for (int i = 1; i < names.arraySize; i++)
            {
                string n = names.GetArrayElementAtIndex(i).stringValue;
                if (n == LayerName) { Log.AppendLine($"RENDERING LAYER: '{LayerName}' already at {i}."); return i; }
                if (free < 0 && string.IsNullOrEmpty(n)) free = i;
            }
            if (free < 0) { free = Mathf.Max(1, names.arraySize); names.arraySize = free + 1; }
            names.GetArrayElementAtIndex(free).stringValue = LayerName;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Log.AppendLine($"RENDERING LAYER: '{LayerName}' made at {free} (ProjectSettings/TagManager).");
            return free;
        }

        /// <summary>Decal Layers on in each URP renderer's decal feature (the shade leaves the player out by layer).</summary>
        static void DecalLayersOn()
        {
            foreach (string path in RendererPaths)
            {
                bool found = false;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(o is DecalRendererFeature)) continue;
                    found = true;
                    var so = new SerializedObject(o);
                    SerializedProperty on = so.FindProperty("m_Settings.decalLayers");
                    if (on == null) { Log.AppendLine($"DECAL LAYERS: {path} has no m_Settings.decalLayers (URP changed?): NOT set; the toy may go dark under the bed while the camera is outside."); continue; }
                    if (on.boolValue) { Log.AppendLine($"DECAL LAYERS: already on in {path}."); continue; }
                    on.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(o);
                    Log.AppendLine($"DECAL LAYERS: on in {path}.");
                }
                if (!found) Log.AppendLine($"DECAL LAYERS: {path} has no Decal feature: the shade does not draw with that renderer.");
            }
        }

        // ------------------------------------------------------------------------------------------------ the shade

        static void Shade(Transform bedroom, Bounds bb, DarkZone zone, BedroomGateSettings s, int layer)
        {
            Remove(bedroom, ShadeName);
            if (!s.shadeOn) { Log.AppendLine("SHADE: off (Shade On unticked): none."); return; }
            // URP's own decal Shader Graph: found by name only once something uses it, so read from its file first.
            Shader decal = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Decal.shadergraph");
            if (decal == null) decal = Shader.Find("Shader Graphs/Decal");
            if (decal == null) { Log.AppendLine("SHADE: NOT made: URP's 'Shader Graphs/Decal' shader is not found."); return; }

            var black = AssetDatabase.LoadAssetAtPath<Texture2D>(ShadeTexPath);
            if (black == null)
            {
                black = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "CaveShadeBlack", filterMode = FilterMode.Point };
                var px = new Color32[16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 255);
                black.SetPixels32(px);
                black.Apply(false, false);
                AssetDatabase.CreateAsset(black, ShadeTexPath);
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ShadeMatPath);
            if (mat == null) { mat = new Material(decal) { name = "CaveShade" }; AssetDatabase.CreateAsset(mat, ShadeMatPath); }
            mat.shader = decal;
            mat.SetTexture("Base_Map", black);
            if (mat.HasProperty("Normal_Blend")) mat.SetFloat("Normal_Blend", 0f);   // colour only: the surfaces keep their own shape
            EditorUtility.SetDirty(mat);

            float depth = s.shadeHeight + 0.5f;   // down to just under the floor
            var go = new GameObject(ShadeName);
            go.transform.SetParent(bedroom, true);
            go.transform.SetPositionAndRotation(new Vector3(bb.center.x, s.shadeHeight, bb.center.z), Quaternion.Euler(90f, 0f, 0f));   // pointing down
            var p = go.AddComponent<DecalProjector>();
            p.material = mat;
            p.size = new Vector3(bb.size.x + 0.6f, bb.size.z + 0.6f, depth);   // 0.3 past the footprint: onto a wall's face behind the bed, short of the skirt (Skirt Out 0.4)
            p.pivot = new Vector3(0f, 0f, depth * 0.5f);
            p.renderingLayerMask = 1u << layer;
            p.fadeFactor = s.shadeStrength;
            go.AddComponent<CaveShade>().Setup(zone, s.shadeStrength, s.shadeFade, layer);
            Log.AppendLine($"SHADE: {Path(go.transform)}, a decal {bb.size.x:F1} x {bb.size.z:F1} over the bed's footprint, from {s.shadeHeight:F1} down to the floor, black at {s.shadeStrength:F2}; fades out over {s.shadeFade:F2} s while the camera is inside {Path(zone.transform)}. Shades rendering layer {layer} ('{LayerName}'): given at Play's start to everything in its box and every monster, never a player.");
        }

        // ------------------------------------------------------------------------------------------------ the skirt

        static void Skirt(Transform bedroom, Transform bed, Bounds bb, BedroomGateSettings s)
        {
            Remove(bedroom, SkirtName);
            if (!s.skirtOn) { Log.AppendLine("SKIRT: off (Skirt On unticked): none."); return; }

            // The room's floor: a side of the bed is against a wall when the floor ends right past it.
            Bounds room = new Bounds(bb.center, Vector3.zero);
            bool anyFloor = false;
            foreach (Transform c in bedroom)
            {
                if (!c.name.StartsWith("Floor_")) continue;
                Bounds fb = BoundsOf(c.gameObject);
                if (!anyFloor) { room = fb; anyFloor = true; } else room.Encapsulate(fb);
            }
            if (!anyFloor) { Log.AppendLine("SKIRT: NOT made: no Floor_ pieces under Room/Bedroom to tell the walls by."); return; }

            // The way in, and the gun under the bed, from the cave monsters' own numbers and the gate's pickup.
            bool haveMouth = Mouth(out Vector3 mouth);
            Transform gun = bedroom.Find("GunSnatch/BedDartGun");
            if (!haveMouth) Log.AppendLine("SKIRT: no cave monster with a way in (Land Bedroom Monsters not run?): no opening is left.");

            Material fabric = SkirtMaterial(bed, s);
            var root = new GameObject(SkirtName).transform;
            root.SetParent(bedroom, true);

            // The four sides: their outward way, the line they run along, and their reach.
            var sides = new[]
            {
                new Side("West", Vector3.left, bb.min.x, bb.min.z, bb.max.z, room.min.x),
                new Side("East", Vector3.right, bb.max.x, bb.min.z, bb.max.z, room.max.x),
                new Side("South", Vector3.back, bb.min.z, bb.min.x, bb.max.x, room.min.z),
                new Side("North", Vector3.forward, bb.max.z, bb.min.x, bb.max.x, room.max.z),
            };
            Side mouthSide = null;
            if (haveMouth)
            {
                float best = float.MaxValue;
                foreach (Side sd in sides)
                {
                    float d = Mathf.Abs(sd.Across(mouth) - sd.line);
                    if (d < best) { best = d; mouthSide = sd; }
                }
            }
            int panels = 0;
            float height = s.skirtTop - s.skirtHem;
            foreach (Side sd in sides)
            {
                float room2wall = Mathf.Abs(sd.wall - sd.line);
                if (room2wall < s.skirtOut + 1f) { Log.AppendLine($"SKIRT {sd.name}: against the wall ({room2wall:F1} to it): none."); continue; }
                var stretches = new List<Vector2> { new Vector2(sd.from, sd.to) };
                string open = "";
                if (sd == mouthSide)
                {
                    float a = sd.Along(mouth) - s.skirtMouthHalf, b = sd.Along(mouth) + s.skirtMouthHalf;
                    if (gun != null) { float g = sd.Along(gun.position); a = Mathf.Min(a, g - s.skirtGunRoom); b = Mathf.Max(b, g + s.skirtGunRoom); }
                    stretches = Cut(stretches, a, b);
                    open = $" open from {a:F1} to {b:F1} (the way in at {sd.Along(mouth):F1}{(gun != null ? $", the gun at {sd.Along(gun.position):F1}" : "")})";
                }
                var made = new List<string>();
                foreach (Vector2 st in stretches)
                {
                    float length = st.y - st.x;
                    if (length < s.skirtCell * 2f) continue;
                    string name = $"BedSkirt_{sd.name}_{panels + 1}";
                    Mesh mesh = PanelMesh(name, length, height, s.skirtCell, out int points);
                    var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(root, true);
                    float mid = (st.x + st.y) * 0.5f;
                    Vector3 at = sd.Point(mid, s.skirtOut);
                    go.transform.SetPositionAndRotation(new Vector3(at.x, s.skirtHem, at.z), Quaternion.LookRotation(sd.outward, Vector3.up));
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = fabric;
                    go.AddComponent<ClothDresser>().Setup(ClothSettings.ClothKind.Skirt, "BedSkirt");
                    made.Add($"{st.x:F1}..{st.y:F1} ({points} points)");
                    panels++;
                }
                Log.AppendLine($"SKIRT {sd.name}: {(made.Count > 0 ? string.Join(", ", made) : "nothing long enough")}{open}.");
            }

            var cloth = AssetDatabase.LoadAssetAtPath<ClothSettings>(ClothSettingsPath);
            if (cloth != null)
            {
                int added = cloth.AddMissingPlaces();
                if (added > 0) { EditorUtility.SetDirty(cloth); Log.AppendLine($"CLOTH SETTINGS: {added} place(s) added (BedSkirt: no breeze)."); }
            }
            else Log.AppendLine("CLOTH SETTINGS: no Resources/ClothSettings (run Land Cloth): the skirt uses the defaults.");
            Log.AppendLine($"SKIRT: {panels} panels under {Path(root)}, {height:F1} high from {s.skirtHem:F1} over the floor, {s.skirtOut:F1} out from the bed, {AssetDatabase.GetAssetPath(fabric)}; ClothDresser (Skirt, BedSkirt) on each; no colliders.");
        }

        /// <summary>The monsters' way in under the bed, from the cave monsters' own numbers (Land Bedroom Monsters).</summary>
        static bool Mouth(out Vector3 mouth)
        {
            foreach (DarkMonster m in Object.FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mso = new SerializedObject(m);
                if (mso.FindProperty("cave").boundsValue.size.x <= 0f) continue;
                mouth = mso.FindProperty("laneFrom").vector3Value;
                return true;
            }
            mouth = Vector3.zero;
            return false;
        }

        sealed class Side
        {
            public readonly string name;
            public readonly Vector3 outward;
            public readonly float line, from, to, wall;
            public Side(string n, Vector3 o, float l, float f, float t, float w) { name = n; outward = o; line = l; from = f; to = t; wall = w; }
            bool AlongX => Mathf.Abs(outward.z) > 0.5f;   // a north or south side runs along x
            public float Along(Vector3 p) => AlongX ? p.x : p.z;
            public float Across(Vector3 p) => AlongX ? p.z : p.x;
            public Vector3 Point(float along, float outBy) => AlongX ? new Vector3(along, 0f, line + outward.z * outBy) : new Vector3(line + outward.x * outBy, 0f, along);
        }

        /// <summary>The stretches with a..b cut out.</summary>
        static List<Vector2> Cut(List<Vector2> stretches, float a, float b)
        {
            var left = new List<Vector2>();
            foreach (Vector2 st in stretches)
            {
                if (b <= st.x || a >= st.y) { left.Add(st); continue; }
                if (a > st.x) left.Add(new Vector2(st.x, a));
                if (b < st.y) left.Add(new Vector2(b, st.y));
            }
            return left;
        }

        /// <summary>A flat grid of cloth points, Length along its x and Height up its y from its hem at 0, facing +z (the
        /// panel's outside), saved under Art/Bedroom (Magica builds from a readable mesh; a mesh only in the scene would be
        /// lost).</summary>
        static Mesh PanelMesh(string name, float length, float height, float cell, out int points)
        {
            int cols = Mathf.Max(2, Mathf.CeilToInt(length / cell) + 1), rows = Mathf.Max(2, Mathf.CeilToInt(height / cell) + 1);
            var verts = new Vector3[cols * rows];
            var uv = new Vector2[verts.Length];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float u = (float)i / (cols - 1), v = (float)j / (rows - 1);
                    verts[j * cols + i] = new Vector3((u - 0.5f) * length, v * height, 0f);
                    uv[j * cols + i] = new Vector2(u * length / height, v);
                }
            var tris = new int[(cols - 1) * (rows - 1) * 6];
            int k = 0;
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = j * cols + i, b = a + 1, c = a + cols, d = c + 1;
                    tris[k++] = a; tris[k++] = b; tris[k++] = c;
                    tris[k++] = b; tris[k++] = d; tris[k++] = c;
                }
            string path = ArtFolder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.vertices = verts;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            if (mesh.normals[0].z < 0f)   // wound the other way: turn every triangle so the panel faces +z (out of the bed)
            {
                for (int t = 0; t < tris.Length; t += 3) { int x = tris[t + 1]; tris[t + 1] = tris[t + 2]; tris[t + 2] = x; }
                mesh.triangles = tris;
                mesh.RecalculateNormals();
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            points = verts.Length;
            return mesh;
        }

        /// <summary>The bed's own fabric (its Sofa material, else its last), copied two-sided and tinted.</summary>
        static Material SkirtMaterial(Transform bed, BedroomGateSettings s)
        {
            Material from = null;
            foreach (Renderer r in bed.GetComponentsInChildren<Renderer>())
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name.ToLowerInvariant().Contains("sofa")) { from = m; break; }
                    from = m;
                }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkirtMatPath);
            if (mat == null)
            {
                mat = from != null ? new Material(from) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.name = "BedSkirt";
                AssetDatabase.CreateAsset(mat, SkirtMatPath);
            }
            else if (from != null) mat.CopyPropertiesFromMaterial(from);
            Color baseCol = from != null && from.HasProperty("_BaseColor") ? from.GetColor("_BaseColor") : Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol * s.skirtTint);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // both faces: seen from under the bed too
            mat.doubleSidedGI = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------------------------------------ the ammo

        static void AmmoGlint(Transform bedroom, BedroomGateSettings s)
        {
            Transform under = bedroom.Find("UnderBed");
            Transform ammo = null;
            if (under != null)
                foreach (Transform c in under)
                    if (c.name.StartsWith("BedAmmo")) { ammo = c; break; }
            if (ammo == null) { Log.AppendLine("AMMO: no UnderBed/BedAmmo: no glint."); return; }
            LightGlow had = ammo.GetComponent<LightGlow>();
            if (!s.ammoGlint)
            {
                if (had != null) { Object.DestroyImmediate(had); Log.AppendLine("AMMO: glint off (Ammo Glint unticked): its LightGlow taken off (its material stays the glint copy, dark)."); }
                else Log.AppendLine("AMMO: glint off: none.");
                return;
            }
            Renderer[] parts = ammo.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) { Log.AppendLine($"AMMO: {Path(ammo)} has no renderers: no glint."); return; }
            Material source = parts[0].sharedMaterial;
            var glintMat = AssetDatabase.LoadAssetAtPath<Material>(AmmoMatPath);
            if (glintMat == null && source != null)
            {
                glintMat = new Material(source) { name = "AmmoGlint" };
                AssetDatabase.CreateAsset(glintMat, AmmoMatPath);
            }
            if (glintMat == null) { Log.AppendLine("AMMO: its renderer has no material: no glint."); return; }
            glintMat.EnableKeyword("_EMISSION");
            glintMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (glintMat.HasProperty("_EmissionColor")) glintMat.SetColor("_EmissionColor", new Color(0.004f, 0.004f, 0.004f));   // all but black: LightGlow lights it (D-0245's lesson: pure black lost _EMISSION)
            EditorUtility.SetDirty(glintMat);
            foreach (Renderer r in parts)
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == source && source != glintMat) { mats[i] = glintMat; changed = true; }
                if (!changed) continue;
                r.sharedMaterials = mats;
                if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            LightGlow glow = had != null ? had : ammo.gameObject.AddComponent<LightGlow>();
            var so = new SerializedObject(glow);
            SerializedProperty list = so.FindProperty("parts");
            list.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            so.FindProperty("glow").colorValue = s.ammoGlow;
            so.FindProperty("idlePeak").floatValue = s.ammoIdlePeak;
            so.FindProperty("idleEvery").floatValue = s.ammoIdleEvery;
            so.FindProperty("idleSeconds").floatValue = s.ammoIdleSeconds;
            so.FindProperty("keepEmissionOn").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(glow)) PrefabUtility.RecordPrefabInstancePropertyModifications(glow);
            Log.AppendLine($"AMMO: {Path(ammo)} ({parts.Length} parts) wears {AmmoMatPath}; LightGlow glints {s.ammoIdlePeak:F2} of {s.ammoGlow} every {s.ammoIdleEvery:F1} s for {s.ammoIdleSeconds:F1} s.");
        }

        // ------------------------------------------------------------------------------------------------ the plane on the bed

        static void PlaneOnBed(Transform bedroom, Transform bed, Bounds bb, BedroomGateSettings s)
        {
            Remove(bedroom, PlaneName);
            if (!s.planeOnBed) { Log.AppendLine("PLANE ON THE BED: off (Plane On Bed unticked): none."); return; }
            GlideSettings glide = AssetDatabase.LoadAssetAtPath<GlideSettings>("Assets/_Game/Resources/Glide.asset");
            if (glide == null || glide.planePrefab == null) { Log.AppendLine("PLANE ON THE BED: NOT placed: no Resources/Glide or no plane prefab on it."); return; }

            // The bed's top: flat points hit from above that belong to the bed; the mattress is the height most of them share
            // (the pillows and the headboard stand higher and cover less).
            Physics.SyncTransforms();
            var tops = new List<Vector3>();
            for (float x = bb.min.x + 2f; x <= bb.max.x - 2f; x += 2f)
                for (float z = bb.min.z + 2f; z <= bb.max.z - 2f; z += 2f)
                {
                    if (!Physics.Raycast(new Vector3(x, bb.max.y + 5f, z), Vector3.down, out RaycastHit h, bb.size.y + 10f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!h.transform.IsChildOf(bed) || h.normal.y < 0.95f) continue;
                    tops.Add(h.point);
                }
            if (tops.Count == 0) { Log.AppendLine("PLANE ON THE BED: NOT placed: no flat top found on the bed (its colliders?)."); return; }
            var counts = new Dictionary<int, int>();
            foreach (Vector3 p in tops) { int k = Mathf.RoundToInt(p.y * 2f); counts.TryGetValue(k, out int c); counts[k] = c + 1; }
            int mattressKey = 0, most = -1;
            foreach (var kv in counts) if (kv.Value > most) { most = kv.Value; mattressKey = kv.Key; }
            float mattress = mattressKey * 0.5f;

            // On the step's side (the books and the box the toy climbs), Plane In from the edge, level with the step.
            Transform step = bedroom.Find("StepBox");
            Vector3 stepAt = step != null ? BoundsOf(step.gameObject).center : new Vector3(bb.min.x - 1f, 0f, bb.center.z);
            Vector3 want = new Vector3(Mathf.Clamp(stepAt.x, bb.min.x + s.planeIn, bb.max.x - s.planeIn), mattress, Mathf.Clamp(stepAt.z, bb.min.z + s.planeIn, bb.max.z - s.planeIn));
            if (stepAt.x < bb.min.x) want.x = bb.min.x + s.planeIn;
            else if (stepAt.x > bb.max.x) want.x = bb.max.x - s.planeIn;
            else if (stepAt.z < bb.min.z) want.z = bb.min.z + s.planeIn;
            else want.z = bb.max.z - s.planeIn;
            Vector3 at = want;
            float best = float.MaxValue;
            foreach (Vector3 p in tops)
            {
                if (Mathf.Abs(p.y - mattress) > 0.3f) continue;
                float d = (new Vector3(p.x, 0f, p.z) - new Vector3(want.x, 0f, want.z)).sqrMagnitude;
                if (d < best) { best = d; at = p; }
            }

            var plane = (GameObject)PrefabUtility.InstantiatePrefab(glide.planePrefab);
            plane.name = "PaperPlane";
            foreach (Collider c in plane.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Vector3 nose = stepAt.x < bb.min.x || stepAt.x > bb.max.x ? Vector3.forward : Vector3.right;   // along the edge the toy climbs onto
            plane.transform.rotation = Quaternion.LookRotation(nose, Vector3.up) * Quaternion.Euler(glide.planeEuler);
            Bounds pb = BoundsOf(plane);
            plane.transform.localScale = Vector3.one * (glide.planeLength / Mathf.Max(0.01f, Mathf.Max(pb.size.x, pb.size.z)));
            pb = BoundsOf(plane);
            plane.transform.position += new Vector3(at.x - pb.center.x, at.y + 0.02f - pb.min.y, at.z - pb.center.z);
            pb = BoundsOf(plane);

            var root = new GameObject(PlaneName).transform;
            root.SetParent(bedroom, true);
            root.position = pb.center;
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(pb.size.x + 1f, Mathf.Max(3f, pb.size.y + 2f), pb.size.z + 1f);
            var display = new GameObject("Display").transform;
            display.SetParent(root, false);
            plane.transform.SetParent(display, true);
            var pickup = root.gameObject.AddComponent<GliderPickup>();
            var pso = new SerializedObject(pickup);
            pso.FindProperty("display").objectReferenceValue = display.gameObject;
            pso.ApplyModifiedPropertiesWithoutUndo();

            // Its glint: an emissive copy of its paper, lit now and then by a LightGlow (as the gun and the ammo).
            Renderer[] parts = plane.GetComponentsInChildren<Renderer>();
            string glint = "no renderers: no glint";
            if (parts.Length > 0 && parts[0].sharedMaterial != null)
            {
                Material source = parts[0].sharedMaterial;
                var mat = AssetDatabase.LoadAssetAtPath<Material>(PlaneMatPath);
                if (mat == null) { mat = new Material(source) { name = "PaperPlaneGlint" }; AssetDatabase.CreateAsset(mat, PlaneMatPath); }
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.004f, 0.004f, 0.004f));
                EditorUtility.SetDirty(mat);
                foreach (Renderer r in parts)
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) if (mats[i] == source) mats[i] = mat;
                    r.sharedMaterials = mats;
                    if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                var glow = display.gameObject.AddComponent<LightGlow>();
                var gso = new SerializedObject(glow);
                SerializedProperty list = gso.FindProperty("parts");
                list.arraySize = parts.Length;
                for (int i = 0; i < parts.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
                gso.FindProperty("glow").colorValue = s.planeGlow;
                gso.FindProperty("idlePeak").floatValue = s.planeIdlePeak;
                gso.FindProperty("idleEvery").floatValue = s.planeIdleEvery;
                gso.FindProperty("idleSeconds").floatValue = s.planeIdleSeconds;
                gso.FindProperty("keepEmissionOn").boolValue = true;
                gso.ApplyModifiedPropertiesWithoutUndo();
                glint = $"glints {s.planeIdlePeak:F2} of {s.planeGlow} every {s.planeIdleEvery:F1} s ({PlaneMatPath})";
            }
            Log.AppendLine($"PLANE ON THE BED: {Path(root)} (GliderPickup, its own default words) on the mattress (top {mattress:F1}, {tops.Count} flat points found) at {pb.center.ToString("F1")}, {s.planeIn:F1} in from the edge by the step ({(step != null ? "StepBox" : "no StepBox: the west edge")}); {glint}. The playroom desk's plane stays.");
        }

        // ------------------------------------------------------------------------------------------------ the moments

        /// <summary>Resources/ShiftMoments (made if missing; his words kept) and the bed hint at the monsters' way in.</summary>
        static void Moments(Transform bedroom)
        {
            if (AssetDatabase.LoadAssetAtPath<ShiftMomentsSettings>(MomentsPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ShiftMomentsSettings>(), MomentsPath);
                Log.AppendLine($"MOMENTS: {MomentsPath} made (the first shift's line, the shrink warning and its line, the bed line: placeholders).");
            }
            else Log.AppendLine($"MOMENTS: {MomentsPath} kept as it is.");
            Remove(bedroom, HintName);
            if (!Mouth(out Vector3 mouth)) { Log.AppendLine("BED HINT: NOT placed: no cave monster with a way in."); return; }
            var hint = new GameObject(HintName);
            hint.transform.SetParent(bedroom, true);
            hint.transform.position = mouth;
            hint.AddComponent<BedHint>();
            Log.AppendLine($"BED HINT: {Path(hint.transform)} at the way in {mouth.ToString("F1")}: the kid within Bed Hint Radius says Bed Line once a save.");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        static void Remove(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name == name) Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        static Bounds BoundsOf(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static string Path(Transform t) => t == null ? "(none)" : t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
#endif
