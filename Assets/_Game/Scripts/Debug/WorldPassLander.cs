#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// The world pass (D-0307..D-0312), one lander for all of it, run headless (-executeMethod ShiftJam.WorldPassLander.Land)
    /// or from Shift Jam > World Pass > Land (D-0307..D-0312). It opens Greybox, takes its own last run away (everything it
    /// places hangs under "World Pass (D-0307)" at the scene's top), places everything again from
    /// Resources/WorldPassSettings and Resources/GroundFogSettings (made with their defaults when missing, never
    /// overwritten), saves the scene and logs a report, every line starting [WorldPass], with every placed thing and where.
    /// - D-0307: weapon stands, ammo and two shift cores along the route, each dropped onto the ground under its spot (or the
    ///   nearest clear ground round it), a stand on a softly glowing pedestal under a breathing glint (PickupGlint);
    /// - D-0308: the hallway's way-back star (WayBackStar) and its floor lights; the star is added to ObjectiveSet > Gold
    ///   stars when missing, and the new cores' place words to ObjectiveSet > Core Places;
    /// - D-0309: ground fog patches (GroundFog) in the dark places;
    /// - D-0310: the Bedside Book Run: the ruler bridge's look (its dark edge thinned), a moving book over two pins, a
    ///   checkpoint inside, a secret bounce to a high book, and coins (trails on Data/CollectibleTrails named wp_...);
    /// - D-0311: the Stairway Run: invisible fairings over the seams where the road dips, boost arrows, wall light strips,
    ///   lit window panels and two gentle hops along the tunnel;
    /// - D-0312: a clean copy of the window burst (the Polygon Arsenal prefab without its missing script) under
    ///   Prefabs/FX, and Resources/MomentJuiceSettings pointed at it.
    /// What it changes outside its own root, each written in the report: the ruler's scale and height in the Bedside Book
    /// Run (a prefab instance override, set from the prefab's own value each run, so a second run does not thin it twice),
    /// ObjectiveSet (one star, two core places: added once), CollectibleTrails (its own wp_ trails replaced, then every
    /// coin landed again by the coins' own maker), MomentJuiceSettings' burst.
    /// </summary>
    public static class WorldPassLander
    {
        private const string Tag = "[WorldPass]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string RootName = "World Pass (D-0307)";
        private const string SettingsPath = "Assets/_Game/Resources/WorldPassSettings.asset";
        private const string FogSettingsPath = "Assets/_Game/Resources/GroundFogSettings.asset";
        private const string ObjectiveSetPath = "Assets/_Game/Resources/ObjectiveSet.asset";
        private const string MomentJuicePath = "Assets/_Game/Resources/MomentJuiceSettings.asset";
        private const string BurstSourcePath = "Assets/Magic Pig Games (Infinity PBR)/Archanor Polygon Arsenal/Particles/Impacts & Explosions/Polygon Arsenal - Energy Nova Yellow Impact.prefab";
        private const string Pieces = "Assets/_Game/Prefabs/Pieces/Weapons/";
        private const string ArtFolder = "Assets/_Game/Art/WorldPass";
        private const string GlowMatPath = "Assets/_Game/Data/OrbGlow.mat";
        private const string StarModelPath = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/star_001.prefab";
        private const string StarModelFallback = "Assets/_Game/Art/Star/NitroStar.fbx";
        private const string EraserPath = "Assets/_Imports/ithappy/Playroom/Prefabs/Stationery/Eraser_01.prefab";
        private const string BoostArrowPath = "Assets/_Game/Prefabs/Pieces/Traversal/BoostArrow.prefab";
        private const string TrailPrefix = "wp_";

        private static readonly StringBuilder Log = new StringBuilder();
        private static readonly List<string> Not = new List<string>();
        private static Transform _root, _shell;
        private static Scene _scene;

        [MenuItem("Shift Jam/World Pass/Land (D-0307..D-0312)")]
        public static void LandMenu() => Run(false);

        /// <summary>Batch: -executeMethod ShiftJam.WorldPassLander.Land. Exits with 0 when every part landed.</summary>
        public static void Land() => Run(Application.isBatchMode);

        private static void Run(bool exit)
        {
            Log.Clear(); Not.Clear();
            bool ok = true;
            try
            {
                _scene = SceneManager.GetActiveScene();
                if (_scene.path != ScenePath)
                {
                    if (!exit && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { Debug.Log($"{Tag} not run: the open scene's changes were kept."); return; }
                    _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                }
                var s = EnsureAsset<WorldPassSettings>(SettingsPath);
                var fog = EnsureAsset<GroundFogSettings>(FogSettingsPath);
                Line($"scene {_scene.path}; settings {SettingsPath}, {FogSettingsPath}");

                // Take the last run away, then start from nothing.
                foreach (GameObject top in _scene.GetRootGameObjects())
                    if (top.name == RootName) { Object.DestroyImmediate(top); Line("took the last run away"); }
                Physics.SyncTransforms();
                _root = new GameObject(RootName).transform;
                SceneManager.MoveGameObjectToScene(_root.gameObject, _scene);
                EnsureFolder(ArtFolder);

                ok &= Step("D-0312 window burst", () => Burst(s));
                var trails = new List<CollectibleTrails.Trail>();
                ok &= Step("D-0307 route", () => Route(s));
                ok &= Step("D-0308 hallway star", () => HallStar(s));
                ok &= Step("D-0309 ground fog", () => Fog(s, fog));
                ok &= Step("D-0310 bedside run", () => Bedside(s, trails));
                ok &= Step("D-0311 stairway run", () => Stairway(s));
                ok &= Step("coins", () => { if (!Coins(trails)) throw new System.Exception("the coins were not landed"); });

                EditorSceneManager.MarkSceneDirty(_scene);
                ok &= EditorSceneManager.SaveScene(_scene);
                AssetDatabase.SaveAssets();
                Line(ok ? "LANDED and saved." : "Landed IN PART (see the NOT lines); the scene was saved with what landed.");
            }
            catch (System.Exception e)
            {
                ok = false;
                Line("FAILED: " + e);
            }
            var report = new StringBuilder();
            report.AppendLine($"{Tag} report");
            report.Append(Log);
            foreach (string n in Not) report.AppendLine($"{Tag} NOT: {n}");
            Debug.Log(report.ToString());
            if (exit) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Step(string name, System.Action body)
        {
            try { body(); Physics.SyncTransforms(); return true; }
            catch (System.Exception e) { Not.Add($"{name} stopped: {e}"); return false; }
        }

        // ================================================================================================ D-0312

        private static void Burst(WorldPassSettings s)
        {
            var juice = AssetDatabase.LoadAssetAtPath<MomentJuiceSettings>(MomentJuicePath);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(BurstSourcePath);
            if (source == null) { Not.Add($"the window burst: no {BurstSourcePath}"); return; }
            EnsureFolder(Path.GetDirectoryName(s.burstCopyPath).Replace('\\', '/'));
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
            int removed = 0;
            try
            {
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (Transform t in inst.GetComponentsInChildren<Transform>(true)) removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                inst.name = Path.GetFileNameWithoutExtension(s.burstCopyPath);
                PrefabUtility.SaveAsPrefabAsset(inst, s.burstCopyPath, out bool saved);
                if (!saved) { Not.Add($"the window burst: could not save {s.burstCopyPath}"); return; }
            }
            finally { Object.DestroyImmediate(inst); }
            var copy = AssetDatabase.LoadAssetAtPath<GameObject>(s.burstCopyPath);
            if (juice == null) { Not.Add($"the window burst: no {MomentJuicePath} (run Shift Jam > FX > Make Moment Juice Settings first); the copy is made"); return; }
            var so = new SerializedObject(juice);
            so.FindProperty("windowBurst").objectReferenceValue = copy;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(juice);
            Line($"D-0312 window burst: {s.burstCopyPath} made from the Polygon Arsenal prefab ({removed} missing script(s) taken off); MomentJuiceSettings > Window Burst now points at it.");
        }

        // ================================================================================================ D-0307

        private static void Route(WorldPassSettings s)
        {
            if (!s.placeRoute) { Line("D-0307 route: Place Route is off: nothing placed."); return; }
            var route = Child(_root, "Route (D-0307)");
            var pedestalMat = PedestalMaterial(s);
            int stands = 0, boxes = 0, cores = 0;

            foreach (var spot in s.weapons ?? new WorldPassSettings.Spot[0])
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pieces + spot.piece + ".prefab");
                var pickupAsset = prefab != null ? prefab.GetComponent<WeaponPickup>() : null;
                if (pickupAsset == null) { Not.Add($"{spot.label}: no weapon stand {Pieces}{spot.piece}.prefab"); continue; }
                if (pickupAsset.Weapon == null || !pickupAsset.Weapon.AvailableInGame) { Not.Add($"{spot.label}: {spot.piece} hands out a shelved weapon (Unavailable): skipped"); continue; }
                if (!FindSpot(spot.at, spot.search, 0.8f * spot.scale, 2f * spot.scale, 0f, out Vector3 at, out string how)) { Not.Add($"{spot.label}: no clear ground within {spot.search} of {F(spot.at)} ({how})"); continue; }
                var holder = Child(route, spot.label);
                holder.SetPositionAndRotation(at, Quaternion.Euler(0f, spot.facing, 0f));
                var stand = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
                stand.transform.localPosition = Vector3.zero; stand.transform.localRotation = Quaternion.identity;
                stand.transform.localScale = Vector3.one * spot.scale;
                // the pedestal: a low disc that glows faintly in the stand's colour (no collider: walked over, not into)
                var pedestal = new GameObject("Pedestal");
                pedestal.transform.SetParent(holder, false);
                pedestal.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
                var pr = pedestal.AddComponent<MeshRenderer>(); pr.sharedMaterial = pedestalMat;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float h = s.pedestalHeight * spot.scale, r = s.pedestalRadius * spot.scale;
                pedestal.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);   // the cylinder is 2 tall
                pedestal.transform.localPosition = Vector3.up * (h * 0.5f);
                var glint = new GameObject("Glint").AddComponent<Light>();
                glint.transform.SetParent(holder, false);
                glint.transform.localPosition = Vector3.up * (1.7f * spot.scale);
                glint.type = LightType.Point; glint.range = s.glintRange * spot.scale; glint.intensity = s.glintIntensity;
                glint.color = s.glintColour; glint.shadows = LightShadows.None;
                var breath = holder.gameObject.AddComponent<PickupGlint>();
                SetRef(breath, "pickup", stand.GetComponent<WeaponPickup>());
                SetRef(breath, "glint", glint);
                SetRef(breath, "pedestal", pr);
                stands++;
                Line($"D-0307 WEAPON {spot.label}: {spot.piece} ({pickupAsset.Weapon.DisplayName}) at {F(at)} ({how}), size {spot.scale}{(spot.kid ? " (kid-size)" : "")}: {spot.why}");
            }

            foreach (var spot in s.ammo ?? new WorldPassSettings.Spot[0])
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pieces + spot.piece + ".prefab");
                if (prefab == null || prefab.GetComponent<AmmoBox>() == null) { Not.Add($"{spot.label}: no ammo piece {Pieces}{spot.piece}.prefab"); continue; }
                if (!FindSpot(spot.at, spot.search, 1.6f * spot.scale, 2.5f * spot.scale, 0f, out Vector3 at, out string how)) { Not.Add($"{spot.label}: no clear ground within {spot.search} of {F(spot.at)} ({how})"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, route);
                go.name = spot.label;
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, spot.facing, 0f));
                go.transform.localScale = Vector3.one * spot.scale;
                boxes++;
                Line($"D-0307 AMMO {spot.label}: {spot.piece} at {F(at)} ({how}): {spot.why}");
            }

            var coreSource = FindNamed<ShiftSource>(s.coreSource);
            if (coreSource == null && (s.cores?.Length ?? 0) > 0) Not.Add($"cores: no core named {s.coreSource} to copy");
            else foreach (var c in s.cores ?? new WorldPassSettings.CoreSpot[0])
                {
                    Transform src = coreSource.transform;
                    float lift = Ground(src.position + Vector3.up * 0.5f, 30f, src, out Vector3 under) ? src.position.y - under.y : 2.5f;
                    if (!FindSpot(c.at, c.search, 3f, 6f, c.headroom, out Vector3 at, out string how)) { Not.Add($"core {c.name}: no clear ground with {c.headroom} of headroom within {c.search} of {F(c.at)} ({how})"); continue; }
                    var core = Object.Instantiate(src.gameObject, route);
                    core.name = c.name;
                    core.transform.SetPositionAndRotation(at + Vector3.up * lift, src.rotation);
                    var shift = core.GetComponent<ShiftSource>();
                    var so = new SerializedObject(shift);
                    so.FindProperty("mode").intValue = (int)ShiftSource.Mode.Toggle;
                    so.FindProperty("standWithin").floatValue = 0f;
                    so.FindProperty("startDormant").boolValue = false;
                    so.FindProperty("uses").intValue = 0;
                    SerializedProperty calls = so.FindProperty("onUsed.m_PersistentCalls.m_Calls");
                    for (int i = calls.arraySize - 1; i >= 0; i--)
                        if (calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target").objectReferenceValue is ObjectiveHook) calls.DeleteArrayElementAtIndex(i);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    var marker = core.GetComponent<CoreMarker>();
                    if (marker == null) marker = core.AddComponent<CoreMarker>();
                    marker.Setup(c.name, true, true);
                    AddCorePlace(c.name, c.where);
                    cores++;
                    Line($"D-0307 CORE {c.name}: a copy of {PathOf(src)} (Toggle, awake, never spent, usable from the floor) at {F(core.transform.position)} ({how}; {c.headroom} clear over it so a kid can grow there). 'No charge' names it: \"{c.where}\".");
                }
            Line($"D-0307 route: {stands} weapon stands, {boxes} ammo pieces, {cores} cores under {PathOf(route)}.");
        }

        private static Material PedestalMaterial(WorldPassSettings s)
        {
            string path = ArtFolder + "/Pedestal.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(0.13f, 0.15f, 0.22f));
            m.SetFloat("_Smoothness", 0.55f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", s.pedestalColour * 0.6f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ================================================================================================ D-0308

        private static void HallStar(WorldPassSettings s)
        {
            if (!s.hallStar) { Line("D-0308 hallway star: off: nothing placed."); return; }
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>(ObjectiveSetPath);
            if (set == null) { Not.Add($"hallway star: no {ObjectiveSetPath}"); return; }
            if (set.stars == null || set.stars.All(st => st.id != s.starId))
            {
                var list = (set.stars ?? new ObjectiveStar[0]).ToList();
                list.Add(new ObjectiveStar { id = s.starId, title = s.starTitle, room = s.starRoom, doneWhen = new ObjectiveRule[0] });
                set.stars = list.ToArray();
                EditorUtility.SetDirty(set);
                Line($"D-0308 OBJECTIVESET: added gold star id '{s.starId}', title '{s.starTitle}', room '{s.starRoom}', no Done When rules (WayBackStar awards it in code). Stars now {set.stars.Length}.");
            }
            else Line($"D-0308 OBJECTIVESET: star '{s.starId}' was already there: left as it is.");

            if (!FindSpot(s.starAt, 4f, 0.6f, 2.5f, 0f, out Vector3 floor, out string how)) { Not.Add($"hallway star: no floor at {F(s.starAt)} ({how})"); return; }
            var root = Child(_root, "Hallway Star (D-0308)");
            var star = Child(root, "WayBackStar");
            star.position = floor + Vector3.up * s.starLift;
            var touch = star.gameObject.AddComponent<SphereCollider>();
            touch.isTrigger = true; touch.radius = s.starSize * 0.75f;
            var shown = Child(star, "Shown");
            var model = Child(shown, "Model");
            var glowMat = AssetDatabase.LoadAssetAtPath<Material>(GlowMatPath);
            GameObject starArt = PlaceModel(StarModelPath, model) ?? PlaceModel(StarModelFallback, model);
            if (starArt != null) FitInside(starArt.transform, model, s.starSize);
            else Not.Add("hallway star: no star model (Battle Stadium star_001 or Art/Star/NitroStar): only its glow shows");
            if (glowMat != null)
            {
                var halo = Quad("Halo", shown, star.position, s.starSize * 3f, glowMat);
                halo.AddComponent<Billboard>();
                Tint(halo.GetComponent<Renderer>(), s.starGlow * 0.6f);
            }
            var light = new GameObject("StarLight").AddComponent<Light>();
            light.transform.SetParent(shown, false);
            light.type = LightType.Point; light.range = 22f; light.intensity = 3f; light.color = s.starGlow; light.shadows = LightShadows.None;

            // the floor lights from the tall end to the star, on whatever floor is under each (none over a drop)
            var lights = new List<Renderer>();
            if (glowMat != null && s.trailLights > 1)
            {
                var trail = Child(root, "TrailLights");
                Vector3 a = s.trailFrom, b = new Vector3(floor.x + 3f, s.trailFrom.y, s.trailFrom.z);
                int skipped = 0;
                for (int i = 0; i < s.trailLights; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)(s.trailLights - 1));
                    if (!Ground(p + Vector3.up * 2f, 4f, null, out Vector3 g)) { skipped++; continue; }
                    var q = Quad("Light_" + i, trail, g + Vector3.up * 0.25f, 0.7f, glowMat);
                    q.AddComponent<Billboard>();
                    lights.Add(q.GetComponent<Renderer>());
                }
                Line($"D-0308 TRAIL: {lights.Count} floor lights from {F(a)} to {F(b)} ({skipped} skipped: no floor under them, the pencil bridge's drop).");
            }
            var way = star.gameObject.AddComponent<WayBackStar>();
            var wso = new SerializedObject(way);
            wso.FindProperty("starId").stringValue = s.starId;
            wso.FindProperty("unlockZone").stringValue = s.unlockZone;
            wso.FindProperty("shown").objectReferenceValue = shown.gameObject;
            wso.FindProperty("model").objectReferenceValue = model;
            wso.FindProperty("trailColour").colorValue = s.trailColour;
            var arr = wso.FindProperty("trail");
            arr.arraySize = lights.Count;
            for (int i = 0; i < lights.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
            wso.ApplyModifiedPropertiesWithoutUndo();
            Line($"D-0308 STAR: {PathOf(star)} at {F(star.position)} ({how}; {s.starLift} over the floor, {s.starSize} across): out once the slot has been in zone '{s.unlockZone}', until star '{s.starId}' is held.");
        }

        // ================================================================================================ D-0309

        private static void Fog(WorldPassSettings s, GroundFogSettings fog)
        {
            if (!s.placeFog) { Line("D-0309 fog: Place Fog is off: nothing placed."); return; }
            var mat = FogMaterial();
            if (mat == null) { Not.Add("fog: no URP particle shader (Universal Render Pipeline/Particles/Unlit)"); return; }
            var root = Child(_root, "Ground Fog (D-0309)");
            int made = 0;
            foreach (var p in fog.patches ?? new GroundFogSettings.Patch[0])
            {
                Vector3 centre = p.centre; Vector2 plan = p.size; float floorY; string from = "its own numbers";
                Transform anchor = string.IsNullOrWhiteSpace(p.anchor) ? null : Objectives.Resolve(_scene, p.anchor);
                if (!string.IsNullOrWhiteSpace(p.anchor) && anchor == null) from = $"its own numbers (anchor '{p.anchor}' not found)";
                if (anchor != null)
                {
                    var dark = anchor.GetComponent<DarkZone>();
                    if (dark != null)
                    {
                        var dso = new SerializedObject(dark);
                        Vector3 c = dso.FindProperty("centre").vector3Value, size = dso.FindProperty("size").vector3Value;
                        Vector3 world = anchor.TransformPoint(c), scale = anchor.lossyScale;
                        centre = world; plan = new Vector2(Mathf.Abs(size.x * scale.x), Mathf.Abs(size.z * scale.z)) * p.anchorShare;
                        from = $"the dark box of {PathOf(anchor)}";
                    }
                    else if (Drawn(anchor, out Bounds b))
                    {
                        centre = new Vector3(b.center.x, b.min.y + 0.5f, b.center.z); plan = new Vector2(b.size.x, b.size.z) * p.anchorShare;
                        from = $"the drawn size of {PathOf(anchor)}";
                    }
                }
                if (p.fixedFloor) floorY = centre.y;
                else if (Ground(centre + Vector3.up * (p.height + 1f), p.height + 40f, null, out Vector3 g)) floorY = g.y;
                else { Not.Add($"fog '{p.name}': no floor under {F(centre)}"); continue; }
                var go = new GameObject("Fog: " + p.name);
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(centre.x, floorY, centre.z);
                var ps = go.AddComponent<ParticleSystem>();
                var pr = go.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = mat;
                go.AddComponent<GroundFog>().Setup(plan, p.height, p.density);
                int puffs = ps.main.maxParticles;
                made++;
                Line($"D-0309 FOG '{p.name}': at {F(go.transform.position)}, {plan.x:F0} x {plan.y:F0}, {p.height} high, up to {puffs} puffs (from {from}).");
            }
            Line($"D-0309 fog: {made} patches; the look on {FogSettingsPath} (its On is the off switch while playing).");
        }

        private static Material FogMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) return null;
            string path = ArtFolder + "/GroundFog.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetTexture("_BaseMap", PuffTexture());
            m.SetColor("_BaseColor", Color.white);
            // transparent, alpha blended, no depth write, both sides
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f); m.SetFloat("_ColorMode", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            // soft where it meets the floor and walls, faded out close to the camera (each patch sets its own distances)
            m.SetFloat("_SoftParticlesEnabled", 1f); m.EnableKeyword("_SOFTPARTICLES_ON");
            m.SetFloat("_SoftParticlesNearFadeDistance", 0f); m.SetFloat("_SoftParticlesFarFadeDistance", 1.5f);
            m.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f / 1.5f, 0f, 0f));
            m.SetFloat("_CameraFadingEnabled", 1f); m.EnableKeyword("_FADING_ON");
            m.SetFloat("_CameraNearFadeDistance", 2f); m.SetFloat("_CameraFarFadeDistance", 4f);
            m.SetVector("_CameraFadeParams", new Vector4(2f, 0.5f, 0f, 0f));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A soft, slightly lumpy white puff (alpha only), made once.</summary>
        private static Texture2D PuffTexture()
        {
            string path = ArtFolder + "/GroundFogPuff.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float lump = 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f);
                    float a = Mathf.Clamp01(1f - d / lump);
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ================================================================================================ D-0310

        private static void Bedside(WorldPassSettings s, List<CollectibleTrails.Trail> trails)
        {
            if (!s.bedside) { Line("D-0310 bedside: off: nothing placed."); return; }
            Transform run = Top("Bedside Book Run") ?? Objectives.Resolve(_scene, "Bedside Book Run");
            Transform zone = run != null ? FindDeep(run, "FlatZone_BedsideBooks") : null;
            if (zone == null) { Not.Add("bedside: no 'Bedside Book Run' with FlatZone_BedsideBooks in Greybox"); return; }
            Transform laneT = zone.Find("Lane");
            float laneZ = (laneT != null ? laneT : zone).position.z;
            var root = Child(_root, "Bedside (D-0310)");

            // 1. the glitch: the ruler bridge's mesh was stretched 3.33 times thick, so its unlit edge read as a black slab
            //    hanging in front of the wall all along the bridge. Thinner, its top kept on the bridge's walking top.
            Transform bridge = FindDeep(zone, "Ruler bridge");
            Transform ruler = bridge != null ? bridge.Find("Ruler_01") : null;
            if (ruler != null && bridge.TryGetComponent(out BoxCollider walk))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(ruler);
                Vector3 original = source != null ? source.localScale : ruler.localScale;
                ruler.localScale = new Vector3(original.x, original.y * s.rulerThickness, original.z);
                Physics.SyncTransforms();
                var rr = ruler.GetComponent<Renderer>();
                if (rr != null)
                {
                    float wantTop = walk.bounds.max.y, top = rr.bounds.max.y;
                    ruler.position += Vector3.up * (wantTop - top);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(ruler);
                Line($"D-0310 RULER: {PathOf(ruler)} thickness {original.y:F2} -> {original.y * s.rulerThickness:F2} (scale y), its top kept at the bridge's walking top {walk.bounds.max.y:F2}; the bridge's collider is unchanged.");
            }
            else Not.Add("bedside: no Ruler bridge/Ruler_01 with a BoxCollider: the ruler's look is unchanged");

            Transform book = FindDeep(zone, "Gap landing book");
            if (book == null) { Not.Add("bedside: no 'Gap landing book' to copy for the new books"); return; }

            // 2. a checkpoint just inside the new stretch, so the pins send the toy back a few steps, not out of the run
            var cp = Child(root, "CP_BedsideMid");
            float floorX = s.shuttleX.x - 2.5f;
            if (Ground(new Vector3(floorX, 4f, laneZ), 10f, null, out Vector3 cpFloor))
            {
                cp.position = cpFloor + Vector3.up * 2f;
                var box = cp.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(2.5f, 4f, 6f);
                var check = cp.gameObject.AddComponent<Checkpoint>();
                var cso = new SerializedObject(check);
                cso.FindProperty("anySize").boolValue = false;
                cso.FindProperty("requiredSize").intValue = (int)ShiftSize.Toy;
                cso.FindProperty("repeat").boolValue = true;
                cso.ApplyModifiedPropertiesWithoutUndo();
                Line($"D-0310 CHECKPOINT {PathOf(cp)} at {F(cp.position)} (toy only, claimed every time).");
            }

            // 3. pins on the floor between the bookmark ledge and the final book
            Transform pinSource = null;
            var hall = Objectives.Resolve(_scene, "Environment/Zones/R2_FlatzoneHallway");
            if (hall != null) pinSource = hall.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Pin");
            int pins = 0;
            foreach (float x in s.pinsX ?? new float[0])
            {
                if (!Ground(new Vector3(x, 4f, laneZ), 10f, null, out Vector3 g)) { Not.Add($"bedside pin at x {x}: no floor"); continue; }
                GameObject pin;
                if (pinSource != null)
                {
                    pin = Object.Instantiate(pinSource.gameObject, root);
                    pin.transform.SetPositionAndRotation(g + (pinSource.position.y - FloorUnder(pinSource)) * Vector3.up, pinSource.rotation);
                }
                else
                {
                    pin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pin.transform.SetParent(root, false);
                    pin.transform.position = g + Vector3.up * 0.6f; pin.transform.localScale = new Vector3(0.3f, 0.6f, 0.3f);
                }
                pin.name = "Pin";
                if (pin.GetComponentInChildren<Hazard>(true) == null)
                {
                    var trig = pin.AddComponent<BoxCollider>(); trig.isTrigger = true;
                    pin.AddComponent<Hazard>();
                }
                pins++;
                Line($"D-0310 PIN at {F(pin.transform.position)} (a copy of the hallway's pins: touch = back to the checkpoint).");
            }

            // 4. the moving book: shuttles over the pins at a hop's height
            if (Ground(new Vector3(s.shuttleX.x, 4f, laneZ), 10f, null, out Vector3 sg))
            {
                var shuttle = Object.Instantiate(book.gameObject, root, true);
                shuttle.name = "Shuttle book";
                Physics.SyncTransforms();
                var col = shuttle.GetComponent<Collider>();
                float top = col != null ? col.bounds.max.y : shuttle.transform.position.y;
                shuttle.transform.position = new Vector3(s.shuttleX.x, shuttle.transform.position.y + (sg.y + s.shuttleY - top), laneZ);
                var body = shuttle.AddComponent<Rigidbody>(); body.isKinematic = true; body.interpolation = RigidbodyInterpolation.None;
                var ride = shuttle.AddComponent<RidingPlatform>();
                var rso = new SerializedObject(ride);
                rso.FindProperty("travel").vector3Value = new Vector3(s.shuttleX.y - s.shuttleX.x, 0f, 0f);
                rso.FindProperty("seconds").floatValue = s.shuttleSeconds;
                rso.ApplyModifiedPropertiesWithoutUndo();
                Line($"D-0310 SHUTTLE {PathOf(shuttle.transform)}: a copy of the run's gap landing book, its top {s.shuttleY} over the floor, x {s.shuttleX.x}..{s.shuttleX.y} every {s.shuttleSeconds} s each way, carrying a toy on it (RidingPlatform).");
            }

            // 5. the secret: a bounce eraser just before the exit throws the toy up to a book high over the final one
            if (Ground(new Vector3(s.secretPadX, 4f, laneZ), 10f, null, out Vector3 pg))
            {
                var pad = Child(root, "Secret bounce");
                pad.position = pg;
                GameObject look = PlaceModel(EraserPath, pad);
                if (look != null) FitInside(look.transform, pad, 2.4f, true);
                var trig = pad.gameObject.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.center = Vector3.up * 0.6f; trig.size = new Vector3(2f, 1.2f, 3f);
                var lp = pad.gameObject.AddComponent<LaunchPad>();
                var lso = new SerializedObject(lp);
                lso.FindProperty("requiredSize").intValue = (int)ShiftSize.Toy;
                lso.FindProperty("height").floatValue = s.secretPadHeight;
                if (look != null) lso.FindProperty("visual").objectReferenceValue = look.transform;
                lso.ApplyModifiedPropertiesWithoutUndo();
                var ledge = Object.Instantiate(book.gameObject, root, true);
                ledge.name = "Secret ledge";
                Physics.SyncTransforms();
                var lc = ledge.GetComponent<Collider>();
                float ltop = lc != null ? lc.bounds.max.y : ledge.transform.position.y;
                ledge.transform.position = new Vector3(s.secretLedge.x, ledge.transform.position.y + (s.secretLedge.y - ltop), laneZ);
                var hint = new GameObject("SecretGlint").AddComponent<Light>();
                hint.transform.SetParent(ledge.transform, false); hint.transform.position = new Vector3(s.secretLedge.x, s.secretLedge.y + 1.5f, laneZ);
                hint.type = LightType.Point; hint.range = 6f; hint.intensity = 1.2f; hint.color = new Color(1f, 0.85f, 0.4f); hint.shadows = LightShadows.None;
                trails.Add(new CollectibleTrails.Trail { name = TrailPrefix + "bedside_secret", zone = "R1_Bedroom", perSegment = 2, lift = 1.2f, size = 1.2f,
                    waypoints = new[] { P(s.secretLedge.x - 0.8f, s.secretLedge.y + 1f, laneZ), P(s.secretLedge.x + 0.8f, s.secretLedge.y + 1f, laneZ) } });
                Line($"D-0310 SECRET: a bounce eraser at {F(pg)} (toy only, throws {s.secretPadHeight} toy units up) to a book whose top is at ({s.secretLedge.x}, {s.secretLedge.y}), three coins on it and a small glint over it.");
            }

            // 6. coins along the run, over its steps, the ruler and the stretch past the bookmark (dropped onto what is under each)
            trails.Add(new CollectibleTrails.Trail { name = TrailPrefix + "bedside_run", zone = "R1_Bedroom", perSegment = 3, lift = 1.2f, size = 1.2f,
                waypoints = new[] { P(-19f, 4f, laneZ), P(-9f, 4f, laneZ), P(2f, 5f, laneZ), P(12f, 4f, laneZ), P(19f, 4f, laneZ) } });
            Line($"D-0310 bedside: {pins} pins, the shuttle, the secret, the coin trails {TrailPrefix}bedside_run and {TrailPrefix}bedside_secret (lane z {laneZ:F1}).");
        }

        // ================================================================================================ D-0311

        private sealed class Leg { public Transform Piece; public Vector3 Entry, Exit, Forward; public float Width; public bool Straight; }

        private static void Stairway(WorldPassSettings s)
        {
            if (!s.stairway) { Line("D-0311 stairway: off: nothing placed."); return; }
            Transform run = Objectives.Resolve(_scene, "Environment/Zones/Downstairs/StairwayRun (D-0265)");
            if (run == null) run = Objectives.Resolve(_scene, "StairwayRun (D-0265)");
            Transform track = run != null ? run.Find("Track") : null;
            if (track == null) { Not.Add("stairway: no StairwayRun (D-0265)/Track in Greybox"); return; }
            var root = Child(_root, "Stairway (D-0311)");
            _shell = run.Find("TunnelShell");
            int guard = LayerMask.NameToLayer(Layers.CarGuardName);

            // the pieces in the order they were laid (their names end in their number)
            var pieces = track.Cast<Transform>().Where(t => t.gameObject.activeInHierarchy)
                .OrderBy(t => int.TryParse(t.name.Substring(t.name.LastIndexOf('_') + 1), out int n) ? n : int.MaxValue).ToList();
            var legs = new List<Leg>();
            foreach (Transform p in pieces)
            {
                var mf = p.GetComponent<MeshFilter>();
                if (mf == null) mf = p.GetComponentInChildren<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds lb = mf.sharedMesh.bounds;
                Transform mt = mf.transform;
                bool straight = !(p.name.Contains("Turn") || p.name.Contains("Bend") || p.name.Contains("Curve"));
                Vector3 entryHigh = mt.TransformPoint(new Vector3(lb.center.x, lb.max.y, lb.min.z + 0.02f));
                Vector3 exitHigh = mt.TransformPoint(new Vector3(lb.center.x, lb.max.y, lb.max.z - 0.02f));
                float width = Mathf.Abs(lb.size.x * mt.lossyScale.x);
                bool okA = Road(entryHigh + Vector3.up * 2f, track, guard, out Vector3 ea), okB = Road(exitHigh + Vector3.up * 2f, track, guard, out Vector3 eb);
                if (!okA || !okB) continue;
                legs.Add(new Leg { Piece = p, Entry = ea, Exit = eb, Forward = (eb - ea).normalized, Width = width, Straight = straight });
            }
            Line($"D-0311 track: {pieces.Count} pieces, {legs.Count} with a road found under both ends.");

            // 1. seams: where the road dips between two straight pieces, an invisible slab along the chord over the dip
            int fairings = 0, crests = 0;
            if (s.smoothSeams)
            {
                var fair = Child(root, "Fairings");
                for (int i = 0; i + 1 < legs.Count; i++)
                {
                    Leg a = legs[i], b = legs[i + 1];
                    if (!a.Straight || !b.Straight) continue;
                    if (Vector3.Distance(a.Exit, b.Entry) > 1.5f) continue;   // not neighbours on the road
                    float reachA = Mathf.Min(s.fairReach, Vector3.Distance(a.Entry, a.Exit) * 0.45f), reachB = Mathf.Min(s.fairReach, Vector3.Distance(b.Entry, b.Exit) * 0.45f);
                    if (!Road(a.Exit - a.Forward * reachA + Vector3.up * 3f, track, guard, out Vector3 pa)) continue;
                    if (!Road(b.Entry + b.Forward * reachB + Vector3.up * 3f, track, guard, out Vector3 pb)) continue;
                    Vector3 seam = (a.Exit + b.Entry) * 0.5f;
                    if (!Road(seam + Vector3.up * 3f, track, guard, out Vector3 ps)) continue;
                    float along = Vector3.Distance(pa, ps) / Mathf.Max(0.01f, Vector3.Distance(pa, ps) + Vector3.Distance(ps, pb));
                    float chordY = Mathf.Lerp(pa.y, pb.y, along), dip = chordY - ps.y;
                    if (dip < -s.fairMinDip) { crests++; Line($"D-0311 CREST (not smoothed: a fairing can only fill a dip) between {a.Piece.name} and {b.Piece.name} at {F(ps)}, {-dip:F2} over the chord"); continue; }
                    if (dip < s.fairMinDip) continue;
                    Vector3 dir = pb - pa; float len = dir.magnitude;
                    Quaternion turn = Quaternion.LookRotation(dir / len, Vector3.up);   // its up tilted with the road, never upside down
                    const float thick = 0.5f;
                    var slab = new GameObject($"Fairing_{a.Piece.name}_{b.Piece.name}");
                    slab.transform.SetParent(fair, false);
                    slab.transform.SetPositionAndRotation((pa + pb) * 0.5f - turn * Vector3.up * (thick * 0.5f), turn);
                    slab.layer = a.Piece.gameObject.layer;
                    var bc = slab.AddComponent<BoxCollider>();
                    bc.size = new Vector3(Mathf.Min(a.Width, b.Width) * 0.8f, thick, len);
                    if (a.Piece.GetComponentInParent<StickyTrack>() != null || b.Piece.GetComponentInParent<StickyTrack>() != null || a.Piece.GetComponent<StickyTrack>() != null || b.Piece.GetComponent<StickyTrack>() != null)
                        slab.AddComponent<StickyTrack>();
                    fairings++;
                    Line($"D-0311 FAIRING between {a.Piece.name} and {b.Piece.name}: the seam at {F(ps)} sat {dip:F2} under the chord; a slab {len:F1} long fills it.");
                }
            }

            // 2. the tunnel's long straights: boosts, wall strips, window panels, hops
            var tunnel = legs.Where(l => l.Straight && (l.Piece.name.StartsWith("TunnelWest") || l.Piece.name.StartsWith("TunnelSouth"))).ToList();
            var arrow = AssetDatabase.LoadAssetAtPath<GameObject>(BoostArrowPath);
            if (arrow == null) Not.Add($"stairway boosts: no {BoostArrowPath}");
            var stripMats = (s.stripColours ?? new Color[0]).Select((c, k) => GlowMaterial("Strip_" + k, c * s.stripGlow)).ToArray();
            var windowMat = GlowMaterial("Window", new Color(1f, 0.78f, 0.45f) * 1.6f);
            var hopMat = stripMats.Length > 0 ? stripMats[0] : windowMat;
            var feats = Child(root, "Tunnel features");
            int boosts = 0, strips = 0, windows = 0, hops = 0;
            float sinceBoost = s.tunnelBoostEvery * 0.5f, sinceStrip = 0f;
            int stripIndex = 0;
            float totalTunnel = tunnel.Sum(l => Vector3.Distance(l.Entry, l.Exit));
            var hopAt = new List<float>();
            for (int h = 0; h < s.hops; h++) hopAt.Add(totalTunnel * (h + 1) / (s.hops + 1));
            float walked = 0f;
            foreach (Leg l in tunnel)
            {
                float length = Vector3.Distance(l.Entry, l.Exit);
                Vector3 right = Vector3.Cross(Vector3.up, l.Forward).normalized;
                for (float d = 0f; d < length; d += 1f)
                {
                    Vector3 at = Vector3.Lerp(l.Entry, l.Exit, d / length);
                    sinceBoost += 1f; sinceStrip += 1f; walked += 1f;
                    if (arrow != null && sinceBoost >= s.tunnelBoostEvery && d > 3f && d < length - 3f)
                    {
                        sinceBoost = 0f;
                        var b = (GameObject)PrefabUtility.InstantiatePrefab(arrow, feats);
                        b.name = "BoostArrow";
                        b.transform.SetPositionAndRotation(at + Vector3.up * 0.02f, Quaternion.LookRotation(l.Forward, Vector3.up));
                        boosts++;
                        Line($"D-0311 BOOST at {F(at)} on {l.Piece.name}");
                    }
                    if (sinceStrip >= s.stripEvery && stripMats.Length > 0)
                    {
                        sinceStrip = 0f;
                        bool window = s.windowEvery > 0 && stripIndex % s.windowEvery == s.windowEvery - 1;
                        foreach (float side in new[] { -1f, 1f })
                        {
                            Vector3 from = at + Vector3.up * 1.6f;
                            if (!WallHit(from, right * side, 14f, track, out Vector3 wall)) continue;
                            if (window)
                            {
                                var w = Panel("Window", feats, wall - right * side * 0.08f + Vector3.up * 1.2f, Quaternion.LookRotation(-right * side, Vector3.up), new Vector3(3f, 2.2f, 0.05f), windowMat);
                                windows++;
                            }
                            else
                            {
                                Panel("Strip", feats, wall - right * side * 0.1f - Vector3.up * 0.6f, Quaternion.LookRotation(l.Forward, Vector3.up), new Vector3(0.12f, 0.22f, s.stripEvery * 0.45f), stripMats[stripIndex % stripMats.Length]);
                                strips++;
                            }
                        }
                        stripIndex++;
                    }
                    if (hopAt.Count > 0 && walked >= hopAt[0] && d > s.hopLength && d < length - s.hopLength)
                    {
                        hopAt.RemoveAt(0);
                        Hop(feats, at, l.Forward, l.Width * 0.8f, s.hopRise, s.hopLength, l.Piece.gameObject.layer, hopMat);
                        hops++;
                        Line($"D-0311 HOP at {F(at)} on {l.Piece.name}: {s.hopRise} high over {s.hopLength}.");
                    }
                }
            }
            if (stripMats.Length > 0 && strips + windows == 0) Not.Add("stairway: no tunnel wall was found beside the road: no strips or windows");
            if (hopAt.Count > 0) Not.Add($"stairway: {hopAt.Count} hop(s) found no straight long enough");
            Line($"D-0311 stairway: {fairings} fairings over dips, {crests} crests left as they are, {boosts} boost arrows, {strips} wall strips, {windows} window panels, {hops} hops along {totalTunnel:F0} of tunnel straights. Kept inside the tunnel (y -28..-16 under the house, D-0282) and inside the track's own boxes (D-0284).");
        }

        /// <summary>A gentle hump in the road: two thin slabs, up and down, with a glowing top so it is seen coming.</summary>
        private static void Hop(Transform parent, Vector3 at, Vector3 forward, float width, float rise, float length, int layer, Material look)
        {
            var hop = Child(parent, "Hop");
            hop.position = at;
            Vector3 start = at - forward * (length * 0.5f), top = at + Vector3.up * rise, end = at + forward * (length * 0.5f);
            void Slope(string name, Vector3 a, Vector3 b)
            {
                Vector3 dir = b - a; float len = dir.magnitude;
                Quaternion turn = Quaternion.LookRotation(dir / len, Vector3.up);
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name; go.layer = layer;
                go.transform.SetParent(hop, false);
                go.transform.SetPositionAndRotation((a + b) * 0.5f - turn * Vector3.up * 0.15f, turn);
                go.transform.localScale = new Vector3(width, 0.3f, len + 0.2f);
                var r = go.GetComponent<Renderer>(); r.sharedMaterial = look; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Slope("Up", start, top);
            Slope("Down", top, end);
        }

        private static GameObject Panel(string name, Transform parent, Vector3 at, Quaternion turn, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, turn);
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        private static Material GlowMaterial(string name, Color hdr)
        {
            string path = ArtFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", hdr);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The road's surface under <paramref name="from"/>: the first hit going down that belongs to the track and
        /// is not a guard.</summary>
        private static bool Road(Vector3 from, Transform track, int guard, out Vector3 point)
        {
            point = from;
            float best = float.MaxValue; bool found = false;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!h.collider.transform.IsChildOf(track) || h.collider.gameObject.layer == guard) continue;
                if (h.distance < best) { best = h.distance; point = h.point; found = true; }
            }
            return found;
        }

        /// <summary>The tunnel's wall beside the road: the first solid thing sideways that is not the track itself.</summary>
        private static bool WallHit(Vector3 from, Vector3 dir, float reach, Transform track, out Vector3 point)
        {
            point = from;
            float best = float.MaxValue; bool found = false;
            foreach (var h in Physics.RaycastAll(from, dir, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(track) || h.collider.transform.IsChildOf(_root)) continue;
                if (_shell != null && !h.collider.transform.IsChildOf(_shell)) continue;   // the tunnel's own walls, not a monster on the road
                if (h.distance < best) { best = h.distance; point = h.point; found = true; }
            }
            return found;
        }

        // ================================================================================================ coins

        private static bool Coins(List<CollectibleTrails.Trail> mine)
        {
            var asset = AssetDatabase.LoadAssetAtPath<CollectibleTrails>(CollectibleTrails.AssetPath);
            if (asset == null) { Not.Add($"coins: no {CollectibleTrails.AssetPath} (Land Coins makes it): the run's coins are not placed"); return false; }
            var list = (asset.trails ?? new CollectibleTrails.Trail[0]).Where(t => t == null || !t.name.StartsWith(TrailPrefix)).ToList();
            int before = (asset.trails ?? new CollectibleTrails.Trail[0]).Length;
            list.AddRange(mine);
            asset.trails = list.ToArray();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            string report = CollectibleBuilder.Land(_scene);
            Line($"coins: CollectibleTrails had {before} trails, now {asset.trails.Length} ({mine.Count} of them this lander's: {string.Join(", ", mine.Select(t => t.name))}); every coin landed again by the coins' maker:");
            foreach (string l in (report ?? "").Split('\n')) if (l.Trim().Length > 0) Line("  " + l.Trim());
            return true;
        }

        // ================================================================================================ helpers

        private static void AddCorePlace(string core, string where)
        {
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>(ObjectiveSetPath);
            if (set == null) return;
            var list = (set.corePlaces ?? new CorePlace[0]).ToList();
            if (list.Any(c => c != null && c.core == core)) { Line($"OBJECTIVESET: core place '{core}' was already there: left as it is."); return; }
            list.Add(new CorePlace { core = core, where = where });
            set.corePlaces = list.ToArray();
            EditorUtility.SetDirty(set);
            Line($"OBJECTIVESET: added core place '{core}' = \"{where}\".");
        }

        /// <summary>The nearest clear standing spot to <paramref name="want"/>: dropped onto level ground from just over the
        /// spot, rings of tries out to <paramref name="search"/>; clear means nothing solid in a box Clear wide and Tall high
        /// over it, the start of the drop is not inside anything, and (Headroom over 0) nothing over it for that far.</summary>
        private static bool FindSpot(Vector3 want, float search, float clear, float tall, float headroom, out Vector3 spot, out string how)
        {
            spot = want; how = "nothing tried";
            float step = Mathf.Max(0.5f, clear);
            string last = "";
            for (float r = 0f; r <= search + 0.01f; r += step)
            {
                int around = r < 0.01f ? 1 : Mathf.Max(6, Mathf.CeilToInt(2f * Mathf.PI * r / step));
                for (int k = 0; k < around; k++)
                {
                    float a = k * Mathf.PI * 2f / around;
                    Vector3 p = want + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    Vector3 from = p + Vector3.up * Mathf.Max(2f, tall * 0.75f);
                    if (Physics.CheckSphere(from, 0.05f, ~0, QueryTriggerInteraction.Ignore)) { last = "the drop starts inside something"; continue; }
                    if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, tall * 0.75f + 30f, ~0, QueryTriggerInteraction.Ignore)) { last = "no ground under it"; continue; }
                    if (hit.normal.y < 0.85f) { last = "the ground is not level"; continue; }
                    Vector3 c = hit.point + Vector3.up * (tall * 0.5f + 0.08f);
                    if (Physics.CheckBox(c, new Vector3(clear * 0.5f, tall * 0.5f, clear * 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) { last = "something solid stands there"; continue; }
                    if (headroom > 0f && Physics.Raycast(hit.point + Vector3.up * 0.2f, Vector3.up, headroom, ~0, QueryTriggerInteraction.Ignore)) { last = $"less than {headroom} of room over it"; continue; }
                    spot = hit.point;
                    how = r < 0.01f ? $"on {hit.collider.name}" : $"{r:F1} from the spot, on {hit.collider.name} (the spot itself: {last})";
                    return true;
                }
            }
            how = last;
            return false;
        }

        /// <summary>The ground under <paramref name="from"/> (not <paramref name="ignore"/> or its children, not this lander's things).</summary>
        private static bool Ground(Vector3 from, float reach, Transform ignore, out Vector3 point)
        {
            point = from;
            float best = float.MaxValue; bool found = false;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (ignore != null && h.collider.transform.IsChildOf(ignore)) continue;
                if (_root != null && h.collider.transform.IsChildOf(_root)) continue;
                if (h.distance < best) { best = h.distance; point = h.point; found = true; }
            }
            return found;
        }

        private static float FloorUnder(Transform t) => Ground(t.position + Vector3.up * 0.5f, 10f, t, out Vector3 g) ? g.y : t.position.y;

        /// <summary>The bounds of everything drawn under <paramref name="t"/>.</summary>
        private static bool Drawn(Transform t, out Bounds b)
        {
            b = default; bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        private static GameObject PlaceModel(string path, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // a look only: nothing to bump into, nothing that runs
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Scales <paramref name="model"/> so its widest side is <paramref name="size"/>, its middle on
        /// <paramref name="frame"/> (or its bottom on it, when <paramref name="standOnFloor"/>).</summary>
        private static void FitInside(Transform model, Transform frame, float size, bool standOnFloor = false)
        {
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; model.localScale = Vector3.one;
            if (!Drawn(model, out Bounds b)) return;
            float widest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (widest < 1e-4f) return;
            model.localScale = Vector3.one * (size / widest);
            Drawn(model, out b);
            Vector3 target = standOnFloor ? frame.position + Vector3.up * (b.extents.y) : frame.position;
            model.position += target - b.center;
        }

        private static GameObject Quad(string name, Transform parent, Vector3 at, float size, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        private static void Tint(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            r.SetPropertyBlock(block);
        }

        private static T FindNamed<T>(string name) where T : Component
        {
            foreach (GameObject top in _scene.GetRootGameObjects())
                foreach (var c in top.GetComponentsInChildren<T>(true))
                    if (c.gameObject.name == name && (_root == null || !c.transform.IsChildOf(_root))) return c;
            return null;
        }

        /// <summary>A top-level object of the scene by name, or null.</summary>
        private static Transform Top(string name)
        {
            foreach (GameObject top in _scene.GetRootGameObjects()) if (top.name == name) return top.transform;
            return null;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            AssetDatabase.SaveAssets();
            Line($"made {path} with its defaults");
            return a;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (; t != null; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static string P(float x, float y, float z) => string.Format(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##},{2:0.##}", x, y, z);
        private static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.0}, {1:0.0}, {2:0.0})", v.x, v.y, v.z);
        private static void Line(string text) => Log.AppendLine($"{Tag} {text}");
    }
}
#endif
