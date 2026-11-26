#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0248: Shift Jam > Monsters > Land Monster Feel (D-0248). Puts the cave monsters' fight juice on Feel (his "lets FIX
    /// this by prioritizing Feel"), into the OPEN Greybox; it never opens or saves a scene.
    /// 1. The pink edge's picture, Art/UI/MonsterFeelEdge.png: a soft frame drawn here (none of his packs or Feel's demos
    ///    has a screen-edge picture), a 9-sliced sprite so the band keeps its depth at any screen shape. Made once, kept.
    /// 2. The goo, one prefab VARIANT of Polygon Arsenal's SlimeExplosion per cave kind (Prefabs/FX/MonsterGoo<Kind>): its
    ///    colours turned to the kind's (the strawberry slime, the blue shell, the sky-blue slime). Made once, kept (tune the
    ///    colours there). The pack's prefab is only referenced, never copied.
    /// 3. The MonsterFeel prefab (Prefabs/FX/MonsterFeel): a MonsterJuice on its root and one MMF_Player per moment (Hit,
    ///    Hit Stop, Knock Down, Down Stop, Down Shake, Dizzy, Bump Lands, Windup, Spotted, Gets Up), each made of Feel's
    ///    own feedbacks (the list and numbers are in the report), and the dizzy stars (Polygon Arsenal's Stun3, hidden).
    ///    The ONE place he tunes them all. A run finds each player and feedback by its name and label: what is missing is
    ///    added with the numbers below; what is there is KEPT as he tuned it (only an empty sound gets its takes, an empty
    ///    goo or stars slot its effect).
    /// 4. The scene pieces Feel needs: a MMTimeManager (Feel's freeze frame needs it; only the time scale is touched), the
    ///    pink edge (an overlay canvas under the HUDs with a MMFlash on the edge picture, Flash ID 248), and FeelCameraShake
    ///    on the scene's ShoulderCamera (Feel's camera shake into the rig's own shake). Each made only when missing.
    /// 5. One MonsterFeel instance under each cave monster in Room/Bedroom/BedMonsters (made only when missing), wired to
    ///    that monster each run: its body (the white blink; never its eye glints nor its glow, whose colour changes with its
    ///    mood), its model's root bone (the squashes: the pack's clips never animate that bone's scale; the axis is the
    ///    bone's own up), a MMWiggle on that bone (the dizzy wobble, run after the Animator in LateUpdate; added when
    ///    missing, kept after), its kind's goo, and the stars' height over its head.
    /// Nothing else is changed. A report is logged; a report that starts "[Monster Feel D-0248] NOT " changed nothing.
    /// Land Bedroom Monsters replaces BedMonsters: run this again after it. Editor only; not in Play.
    /// </summary>
    public static class MonsterFeelLander
    {
        const string Tag = "[Monster Feel D-0248]";
        const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        const string CavePath = "Room/Bedroom/BedMonsters";
        const string SettingsPath = "Assets/_Game/Resources/" + MonsterSettings.ResourceName + ".asset";
        const string FxFolder = "Assets/_Game/Prefabs/FX";
        const string PrefabPath = FxFolder + "/MonsterFeel.prefab";
        const string GooPrefix = FxFolder + "/MonsterGoo";
        const string EdgeFolder = "Assets/_Game/Art/UI";
        const string EdgePath = EdgeFolder + "/MonsterFeelEdge.png";
        const string SfxFolder = "Assets/_Imports/MonsterSfx/";
        const string GooPack = "Assets/Polygon Arsenal/Prefabs/Combat/Explosions/Magic/Liquid/SlimeExplosion.prefab";
        const string StarsPack = "Assets/Polygon Arsenal/Prefabs/Combat/Melee & Sword/Stun/Stun3.prefab";
        const string PuffPack = "Assets/Polygon Arsenal/Prefabs/Interactive/BeamUp/Cloud/BeamupCloudPurple.prefab";
        const string RootName = "MonsterFeel";
        const string StarsName = "Stars";
        const string ScreenName = "MonsterFeel Screen (D-0248)";
        const string EdgeName = "Pink Edge";
        const string TimeName = "MMTimeManager (D-0248)";
        const int FlashId = 248;          // the pink edge's Flash ID: Feel's own flashes (ID 0) never light it
        const int ScreenOrder = 15;       // under the HUDs (they draw at 20), as D-0246's edge flash was
        const int EdgeTexels = 68;        // the edge picture: this many texels square...
        const int EdgeBand = 32;          // ...its soft band this deep on each side (the sprite's 9-slice border)
        const float EdgeDepth = 0.12f;    // the band's depth on the screen, as a share of its height
        const float ReferenceTall = 1080f;
        const float StarsOver = 0.62f;    // the stars' ring: its middle plus this share of its height over (0.5 = the top of its head)
        const float WobbleNoise = 15f;    // the wobble's noise size, degrees (the noise mostly stays within six tenths of it)

        // The players: their child names on the prefab, and the MonsterJuice field each one is set into.
        const string HitName = "Hit", HitStopName = "Hit Stop", KnockDownName = "Knock Down", DownStopName = "Down Stop",
            DownShakeName = "Down Shake", DizzyName = "Dizzy", BumpName = "Bump Lands", WindupName = "Windup",
            SpottedName = "Spotted", GetsUpName = "Gets Up";

        static readonly (string name, string field)[] Players =
        {
            (HitName, "hitFeel"), (HitStopName, "hitStopFeel"), (KnockDownName, "knockDownFeel"), (DownStopName, "downStopFeel"),
            (DownShakeName, "downShakeFeel"), (DizzyName, "dizzyFeel"), (BumpName, "bumpLandsFeel"), (WindupName, "windupFeel"),
            (SpottedName, "spottedFeel"), (GetsUpName, "getsUpFeel"),
        };

        // The feedbacks' labels (each one unique in its player): a run finds them by these.
        const string BlinkLabel = "White Blink", SquashLabel = "Squash", GooLabel = "Goo", MoreGooLabel = "More Goo",
            SoundLabel = "Sound", StopLabel = "Hit-Stop", ShakeLabel = "Camera Shake", StarsShowLabel = "Stars Show",
            StarsPlayLabel = "Stars Play", WobbleLabel = "Wobble", EdgeLabel = "Pink Edge", PuffLabel = "Puff";

        /// <summary>Each cave kind's goo colour (D-0246's, kept): a little lighter than the monster, so it reads as jelly.</summary>
        static readonly (string kind, Color colour)[] GooColours =
        {
            ("Slime", new Color(1f, 0.42f, 0.52f, 1f)),       // strawberry, never blood
            ("TurtleShell", new Color(0.36f, 0.56f, 1f, 1f)),
            ("BlueSlime", new Color(0.36f, 0.76f, 1f, 1f)),
        };
        static readonly Color GooOther = new Color(0.6f, 1f, 0.5f, 1f);
        static readonly Color Pink = new Color32(0xFF, 0x72, 0xCC, 0xFF);   // the pixel HUD's pink
        static readonly Color BlinkWhite = new Color(8f, 8f, 8f, 1f);       // HDR: the body lit eight times white

        static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Shift Jam/Monsters/Land Monster Feel (D-0248)")]
        public static void LandMenu()
        {
            string report = Land();
            if (report.StartsWith(Tag + " NOT ")) Debug.LogWarning(report); else Debug.Log(report);
        }

        /// <summary>Makes or refreshes everything above in the OPEN Greybox and marks it changed; it does not save it.
        /// Returns the report, one fact a line.</summary>
        public static string Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return $"{Tag} NOT landed: this does not run in Play. Stop the game first. Nothing was changed.";
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                return $"{Tag} NOT landed: the active scene is '{scene.path}', and the cave's monsters are in {ScenePath}. Open Greybox and run this again (it never opens a scene by itself). Nothing was changed.";
            GameObject cave = GameObject.Find(CavePath);
            if (cave == null)
                return $"{Tag} NOT landed: no {CavePath} in Greybox (Shift Jam > House > Land Bedroom Monsters places them). Nothing was changed.";
            var monsters = new List<DarkMonster>();
            foreach (DarkMonster m in cave.GetComponentsInChildren<DarkMonster>(true)) if (m.Role == DarkMonster.Mode.Roam) monsters.Add(m);
            if (monsters.Count == 0)
                return $"{Tag} NOT landed: no cave monster (a DarkMonster set to Roam) under {CavePath}. Nothing was changed.";
            var settings = AssetDatabase.LoadAssetAtPath<MonsterSettings>(SettingsPath);
            if (settings == null)
                return $"{Tag} NOT landed: no {SettingsPath} (Land Bedroom Monsters makes it). Nothing was changed.";
            GameObject gooPack = AssetDatabase.LoadAssetAtPath<GameObject>(GooPack);
            GameObject starsPack = AssetDatabase.LoadAssetAtPath<GameObject>(StarsPack);
            GameObject puffPack = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPack);
            if (gooPack == null || starsPack == null || puffPack == null
                || !gooPack.TryGetComponent(out ParticleSystem _) || !starsPack.TryGetComponent(out ParticleSystem _) || !puffPack.TryGetComponent(out ParticleSystem puff))
                return $"{Tag} NOT landed: his Polygon Arsenal effects are not all in this project ({GooPack}, {StarsPack}, {PuffPack}: each a prefab with a ParticleSystem on its root). Nothing was changed.";

            Log.Clear();
            Log.AppendLine($"{Tag} Land Monster Feel: the cave monsters' fight juice on Feel v5.9.1 (his \"lets FIX this by prioritizing Feel\"). {monsters.Count} cave monster(s) under {CavePath}. Greybox is MARKED CHANGED and NOT SAVED: Ctrl+S keeps it.");

            Sprite edge = EdgePicture();
            Dictionary<string, ParticleSystem> goo = GooVariants(monsters, gooPack);
            ParticleSystem firstGoo = goo.TryGetValue("Slime", out ParticleSystem slime) ? slime : null;
            if (firstGoo == null) foreach (ParticleSystem g in goo.Values) { firstGoo = g; break; }
            if (firstGoo == null) firstGoo = gooPack.GetComponent<ParticleSystem>();

            GameObject prefab = Prefab(settings, firstGoo, starsPack, puff);
            if (prefab == null)
            {
                AssetDatabase.SaveAssets();
                return Log.Insert(0, $"{Tag} NOT landed: the MonsterFeel prefab could not be saved at {PrefabPath} (see below). The scene was not changed.\n").ToString();
            }

            TimeManager();
            EdgeScreen(scene, edge);
            CameraShakes(scene);
            int wired = 0;
            foreach (DarkMonster m in monsters) if (Instance(m, prefab, goo)) wired++;

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            Log.AppendLine($"{wired} of {monsters.Count} cave monster(s) wired. Greybox MARKED CHANGED, not saved.");
            Log.AppendLine("OFF SWITCHES: Resources/MonsterSettings > Juice > Feel Juice On (all of it: the monsters sound as before D-0246); each feedback's own tick on the MonsterFeel prefab; Slide Distance 0 = no slide.");
            Log.AppendLine("TUNE: the MonsterFeel prefab (Prefabs/FX/MonsterFeel), in Feel's inspector, once for all the monsters. Each instance only carries its own targets, which this menu sets: do not tune them on the instances. The goo's colours: Prefabs/FX/MonsterGoo<Kind>. The wobble's size: the MMWiggle on each monster's model root bone (Rotation Wiggle Properties).");
            Log.AppendLine("AFTER Shift Jam > House > Land Bedroom Monsters (it re-places BedMonsters), run this again: the instances and the wobbles go with the old monsters.");
            return Log.ToString();
        }

        // ------------------------------------------------------------------------------------------------ the edge picture

        /// <summary>The soft frame for the pink edge: white, clear in the middle, rising to nearly solid at the very edge (a
        /// smooth ease, round inner corners), 9-sliced so its band keeps the same depth on any screen.</summary>
        static Sprite EdgePicture()
        {
            var have = AssetDatabase.LoadAssetAtPath<Sprite>(EdgePath);
            if (have != null)
            {
                Log.AppendLine($"EDGE PICTURE: {EdgePath} KEPT as it is.");
                return have;
            }
            EnsureFolder(EdgeFolder);
            var picture = new Texture2D(EdgeTexels, EdgeTexels, TextureFormat.RGBA32, false);
            var texels = new Color32[EdgeTexels * EdgeTexels];
            for (int y = 0; y < EdgeTexels; y++)
            {
                float cy = y + 0.5f;
                float dy = Mathf.Max(0f, Mathf.Max(EdgeBand - cy, cy - (EdgeTexels - EdgeBand)));
                for (int x = 0; x < EdgeTexels; x++)
                {
                    float cx = x + 0.5f;
                    float dx = Mathf.Max(0f, Mathf.Max(EdgeBand - cx, cx - (EdgeTexels - EdgeBand)));
                    float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / EdgeBand);   // 0 in the clear middle, 1 at the very edge
                    texels[y * EdgeTexels + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(t * t * 255f));
                }
            }
            picture.SetPixels32(texels);
            picture.Apply(false);
            byte[] png = picture.EncodeToPNG();
            Object.DestroyImmediate(picture);
            File.WriteAllBytes(Path.Combine(Application.dataPath, EdgePath.Substring("Assets/".Length)), png);
            AssetDatabase.ImportAsset(EdgePath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(EdgePath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = new Vector4(EdgeBand, EdgeBand, EdgeBand, EdgeBand);
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;   // a soft ramp: no banding
                importer.SaveAndReimport();
            }
            var made = AssetDatabase.LoadAssetAtPath<Sprite>(EdgePath);
            Log.AppendLine(made != null
                ? $"EDGE PICTURE: {EdgePath} MADE ({EdgeTexels}x{EdgeTexels}, white, a soft band {EdgeBand} texels deep, 9-sliced; ours, drawn here: none of his packs or Feel's demos has a screen-edge picture)."
                : $"EDGE PICTURE: {EdgePath} could NOT be made: the pink edge will show as a plain full-screen tint until it is (run this again).");
            return made;
        }

        // ------------------------------------------------------------------------------------------------ the goo

        /// <summary>One variant of the pack's SlimeExplosion per cave kind, its colours turned to the kind's. A variant that
        /// is there is kept.</summary>
        static Dictionary<string, ParticleSystem> GooVariants(List<DarkMonster> monsters, GameObject pack)
        {
            var goo = new Dictionary<string, ParticleSystem>();
            foreach (DarkMonster m in monsters)
            {
                string kind = m.Kind;
                if (goo.ContainsKey(kind)) continue;
                string path = GooPrefix + kind + ".prefab";
                var have = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (have != null && have.TryGetComponent(out ParticleSystem kept))
                {
                    goo[kind] = kept;
                    Log.AppendLine($"GOO {kind}: {path} KEPT as it is.");
                    continue;
                }
                EnsureFolder(FxFolder);
                Color colour = GooColour(kind);
                Scene preview = EditorSceneManager.NewPreviewScene();
                try
                {
                    var copy = (GameObject)PrefabUtility.InstantiatePrefab(pack, preview);
                    copy.name = "MonsterGoo" + kind;
                    int systems = 0;
                    foreach (ParticleSystem ps in copy.GetComponentsInChildren<ParticleSystem>(true)) { Tint(ps, colour); systems++; }
                    GameObject saved = PrefabUtility.SaveAsPrefabAsset(copy, path, out bool ok);
                    if (ok && saved != null && saved.TryGetComponent(out ParticleSystem made))
                    {
                        goo[kind] = made;
                        Log.AppendLine($"GOO {kind}: {path} MADE, a variant of {GooPack} (Polygon Arsenal: glowing jelly blobs, sparks and residue, unlit so it reads in the dark), its {systems} particle systems' colours turned to ({colour.r:0.##}, {colour.g:0.##}, {colour.b:0.##}).");
                    }
                    else Log.AppendLine($"GOO {kind}: {path} could NOT be saved: its monster throws the pack's own pink goo.");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(preview);
                }
            }
            return goo;
        }

        static Color GooColour(string kind)
        {
            foreach (var (k, colour) in GooColours) if (k == kind) return colour;
            return GooOther;
        }

        /// <summary>Every colour of the system turned to <paramref name="kind"/>, each as light as it was (a near-white stays
        /// near white, a deep colour becomes the kind's own), its alpha and brightness kept.</summary>
        static void Tint(ParticleSystem ps, Color kind)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = Tint(main.startColor, kind);
            ParticleSystem.ColorOverLifetimeModule overLife = ps.colorOverLifetime;
            if (overLife.enabled) overLife.color = Tint(overLife.color, kind);
            ParticleSystem.ColorBySpeedModule bySpeed = ps.colorBySpeed;
            if (bySpeed.enabled) bySpeed.color = Tint(bySpeed.color, kind);
            ParticleSystem.TrailModule trails = ps.trails;
            if (trails.enabled)
            {
                trails.colorOverLifetime = Tint(trails.colorOverLifetime, kind);
                trails.colorOverTrail = Tint(trails.colorOverTrail, kind);
            }
        }

        static ParticleSystem.MinMaxGradient Tint(ParticleSystem.MinMaxGradient g, Color kind)
        {
            switch (g.mode)
            {
                case ParticleSystemGradientMode.Color: return new ParticleSystem.MinMaxGradient(Tint(g.color, kind));
                case ParticleSystemGradientMode.TwoColors: return new ParticleSystem.MinMaxGradient(Tint(g.colorMin, kind), Tint(g.colorMax, kind));
                case ParticleSystemGradientMode.Gradient: return new ParticleSystem.MinMaxGradient(Tint(g.gradient, kind));
                case ParticleSystemGradientMode.TwoGradients: return new ParticleSystem.MinMaxGradient(Tint(g.gradientMin, kind), Tint(g.gradientMax, kind));
                case ParticleSystemGradientMode.RandomColor:
                    var random = new ParticleSystem.MinMaxGradient(Tint(g.gradient, kind));
                    random.mode = ParticleSystemGradientMode.RandomColor;
                    return random;
                default: return g;
            }
        }

        static Gradient Tint(Gradient g, Color kind)
        {
            if (g == null) return null;
            GradientColorKey[] keys = g.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Tint(keys[i].color, kind);
            var tinted = new Gradient { mode = g.mode };
            tinted.SetKeys(keys, g.alphaKeys);
            return tinted;
        }

        static Color Tint(Color c, Color kind)
        {
            float bright = Mathf.Max(1f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));   // an HDR colour keeps its glow
            float pale = Mathf.Clamp01(Mathf.Min(c.r, Mathf.Min(c.g, c.b)) / bright);   // how near white it is
            Color t = Color.Lerp(kind, Color.white, pale);
            return new Color(t.r * bright, t.g * bright, t.b * bright, c.a);
        }

        // ------------------------------------------------------------------------------------------------ the prefab

        /// <summary>Makes the prefab if it is missing, then adds whatever player, feedback or wiring it lacks (kept as he
        /// tuned it otherwise) and saves it. Null when it could not be saved.</summary>
        static GameObject Prefab(MonsterSettings s, ParticleSystem goo, GameObject starsPack, ParticleSystem puff)
        {
            bool fresh = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null;
            if (fresh)
            {
                EnsureFolder(FxFolder);
                Scene preview = EditorSceneManager.NewPreviewScene();
                try
                {
                    var seed = new GameObject(RootName);
                    SceneManager.MoveGameObjectToScene(seed, preview);
                    seed.AddComponent<MonsterJuice>();
                    PrefabUtility.SaveAsPrefabAsset(seed, PrefabPath, out bool ok);
                    if (!ok)
                    {
                        Log.AppendLine($"PREFAB: {PrefabPath} could NOT be saved.");
                        return null;
                    }
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(preview);
                }
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            bool saved;
            try
            {
                if (!root.TryGetComponent(out MonsterJuice juice)) juice = root.AddComponent<MonsterJuice>();
                Transform stars = Stars(root.transform, starsPack, out bool starsMade);
                var players = new Dictionary<string, MMF_Player>();
                var made = new List<string>();
                foreach (var (name, _) in Players) players[name] = Player(root.transform, name, made);

                BuildHit(players[HitName], s, goo);
                BuildStop(players[HitStopName], 0.04f);
                BuildKnockDown(players[KnockDownName], s, goo);
                BuildStop(players[DownStopName], 0.08f);
                BuildShake(players[DownShakeName], 0.2f, 0.35f);
                BuildDizzy(players[DizzyName], s, stars, stars != null ? stars.GetComponent<ParticleSystem>() : null);
                BuildBump(players[BumpName], s);
                Sound(players[WindupName], "Windup", 0.6f, 1f, s);
                Sound(players[SpottedName], "Spotted", 0.35f, 1f, s);
                BuildGetsUp(players[GetsUpName], s, puff);

                var so = new SerializedObject(juice);
                foreach (var (name, field) in Players)
                {
                    SerializedProperty p = so.FindProperty(field);
                    if (p != null) p.objectReferenceValue = players[name];
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out saved);
                Log.AppendLine(saved
                    ? $"PREFAB: {PrefabPath} {(fresh ? "MADE" : "REFRESHED")} ({(made.Count > 0 ? "added: " + string.Join(", ", made) : "nothing was missing; every feedback KEPT as tuned")}{(starsMade ? "; the stars added" : "")}). The players, top to bottom:"
                    : $"PREFAB: {PrefabPath} could NOT be saved.");
                if (saved) foreach (var (name, _) in Players) Log.AppendLine($"  {name}: {Describe(players[name])}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return saved ? AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) : null;
        }

        /// <summary>The dizzy stars: Polygon Arsenal's Stun3 (three stars on trails circling, looping), nested in the prefab,
        /// hidden until the Dizzy player shows them. Each instance gets its own height.</summary>
        static Transform Stars(Transform root, GameObject pack, out bool made)
        {
            Transform stars = root.Find(StarsName);
            made = stars == null;
            if (!made) return stars;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pack, root);
            go.name = StarsName;
            stars = go.transform;
            stars.localPosition = new Vector3(0f, 1.05f, 0f);   // over a slime's head; each instance gets its own height
            go.SetActive(false);
            return stars;
        }

        static MMF_Player Player(Transform root, string name, List<string> made)
        {
            Transform t = root.Find(name);
            if (t == null)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, root.gameObject.scene);   // into the prefab's own editing scene first
                go.transform.SetParent(root, false);
                t = go.transform;
            }
            if (!t.TryGetComponent(out MMF_Player player))
            {
                player = t.gameObject.AddComponent<MMF_Player>();
                player.StopFeedbacksOnDisable = true;
                // The players that change the model (its colour, its size) give it back when switched off; the others
                // have nothing to give back.
                player.RestoreInitialValuesOnDisable = name == HitName || name == KnockDownName || name == GetsUpName;
                made.Add("player " + name);
            }
            if (player.FeedbacksList == null) player.FeedbacksList = new List<MMF_Feedback>();
            return player;
        }

        /// <summary>The feedback of type <typeparamref name="T"/> labelled <paramref name="label"/> on the player; added
        /// (and <paramref name="fresh"/>) when it has none.</summary>
        static T Feedback<T>(MMF_Player player, string label, out bool fresh) where T : MMF_Feedback, new()
        {
            foreach (MMF_Feedback f in player.FeedbacksList)
                if (f is T typed && f.Label == label) { fresh = false; return typed; }
            var feedback = new T { Label = label, OriginalLabel = label, Timing = new MMFeedbackTiming() };
            player.AddFeedback(feedback);
            fresh = true;
            return feedback;
        }

        static void BuildHit(MMF_Player p, MonsterSettings s, ParticleSystem goo)
        {
            Blink(p);
            SpringSquash(p, 0.3f, 0.18f);
            Goo(p, GooLabel, goo, 3);
            Sound(p, "Hit", 0.45f, 1f, s);
        }

        static void BuildKnockDown(MMF_Player p, MonsterSettings s, ParticleSystem goo)
        {
            Blink(p);
            SpringSquash(p, 0.4f, 0.35f);
            Goo(p, GooLabel, goo, 2);
            Goo(p, MoreGooLabel, goo, 2);
            Sound(p, "Knockout", 0.6f, 0.92f, s);
        }

        static void BuildDizzy(MMF_Player p, MonsterSettings s, Transform stars, ParticleSystem starsSystem)
        {
            var show = Feedback<MMF_SetActive>(p, StarsShowLabel, out bool fresh);
            if (fresh)
            {
                show.SetStateOnInit = true; show.StateOnInit = MMF_SetActive.PossibleStates.Inactive;
                show.SetStateOnPlay = true; show.StateOnPlay = MMF_SetActive.PossibleStates.Active;
                show.SetStateOnStop = true; show.StateOnStop = MMF_SetActive.PossibleStates.Inactive;   // hidden at once: no star lingers
            }
            if (show.TargetGameObject == null && stars != null) show.TargetGameObject = stars.gameObject;
            var play = Feedback<MMF_Particles>(p, StarsPlayLabel, out fresh);
            if (fresh)
            {
                play.Mode = MMF_Particles.Modes.Play;
                play.ActivateOnPlay = false;   // Stars Show does that
                play.StopSystemOnInit = true; play.StopSystemOnReset = true; play.StopSystemOnStopFeedback = true;
            }
            if (play.BoundParticleSystem == null) play.BoundParticleSystem = starsSystem;
            var wobble = Feedback<MMF_Wiggle>(p, WobbleLabel, out fresh);
            if (fresh)
            {
                wobble.WigglePosition = false;
                wobble.WiggleRotation = true;
                wobble.WiggleRotationDuration = s.dizzySeconds;   // the spell's length (it is stopped when the spell ends anyway)
                wobble.WiggleScale = false;
            }
            Sound(p, "Dizzy", 0.35f, 1f, s);
        }

        static void BuildBump(MMF_Player p, MonsterSettings s)
        {
            Sound(p, "BumpLands", 0.4f, 1f, s);
            BuildShake(p, 0.25f, 0.22f);
            var edge = Feedback<MMF_Flash>(p, EdgeLabel, out bool fresh);
            if (fresh)
            {
                edge.FlashColor = Pink;
                edge.FlashDuration = 0.25f;
                edge.FlashAlpha = 0.5f;
                edge.FlashID = FlashId;
                edge.Timing.TimescaleMode = TimescaleModes.Unscaled;   // a hit-stop or a slow-down never holds it on the screen
            }
        }

        static void BuildGetsUp(MMF_Player p, MonsterSettings s, ParticleSystem puff)
        {
            var cloud = Feedback<MMF_ParticlesInstantiation>(p, PuffLabel, out bool fresh);
            if (fresh)
            {
                Spawner(cloud, 2);
                cloud.PositionMode = MMF_ParticlesInstantiation.PositionModes.FeedbackPosition;   // where it stands up
                cloud.Offset = new Vector3(0f, 0.6f, 0f);
            }
            if (cloud.ParticlesPrefab == null) cloud.ParticlesPrefab = puff;
            SpringSquash(p, 0.4f, 0.25f);
            Sound(p, "GetsUp", 0.35f, 1f, s);
        }

        static void BuildStop(MMF_Player p, float seconds)
        {
            var stop = Feedback<MMF_FreezeFrame>(p, StopLabel, out bool fresh);
            if (!fresh) return;
            stop.FreezeFrameDuration = seconds;
            stop.MinimumTimescaleThreshold = 0.1f;   // Feel's own guard: no stop while time is already (nearly) still
        }

        static void BuildShake(MMF_Player p, float seconds, float amount)
        {
            var shake = Feedback<MMF_CameraShake>(p, ShakeLabel, out bool fresh);
            if (!fresh) return;
            // Read by the camera's FeelCameraShake: Duration = seconds, Amplitude = how hard 0..1; Frequency is not used.
            shake.CameraShakeProperties = new MMCameraShakeProperties(seconds, amount, 40f);
            shake.RepeatUntilStopped = false;
        }

        static void Blink(MMF_Player p)
        {
            var blink = Feedback<MMF_Flicker>(p, BlinkLabel, out bool fresh);
            if (!fresh) return;
            blink.Mode = MMF_Flicker.Modes.PropertyName;
            blink.PropertyName = "_BaseColor";       // URP Lit's colour (the monsters' PolyartDefault)
            blink.UseMaterialPropertyBlocks = true;  // no material is copied
            blink.FlickerColor = BlinkWhite;
            blink.FlickerDuration = 0.08f;
            blink.FlickerPeriod = 0.08f;             // one blink of 0.08 s
        }

        static void SpringSquash(MMF_Player p, float seconds, float amount)
        {
            var squash = Feedback<MMF_SquashAndStretch>(p, SquashLabel, out bool fresh);
            if (!fresh) return;
            squash.Mode = MMF_SquashAndStretch.Modes.Absolute;
            squash.Axis = MMF_SquashAndStretch.PossibleAxis.YtoXZ;   // each instance gets its model's own up
            squash.AnimateScaleDuration = seconds;
            squash.RemapCurveZero = 1f;
            squash.RemapCurveOne = 1f - amount;      // the curve's 1 = squashed by Amount of its height
            squash.Offset = 0f;
            squash.AnimateCurve = Spring();
            squash.AllowAdditivePlays = false;       // a second hit mid-squash does not restart it (no creeping size)
            squash.DetermineScaleOnPlay = false;
        }

        /// <summary>Squashed flat and wide at once, then springing back to its own shape, ringing a little (the shape of
        /// D-0246's Squash: Godot's elastic ease-out). 1 = squashed by the feedback's amount, below 0 = stretched.</summary>
        static AnimationCurve Spring()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.15f, -0.354f, 0f, 0f), new Keyframe(0.3f, 0.125f, 0f, 0f),
                new Keyframe(0.45f, -0.044f, 0f, 0f), new Keyframe(0.6f, 0.016f, 0f, 0f), new Keyframe(1f, 0f, 0f, 0f));
        }

        static void Goo(MMF_Player p, string label, ParticleSystem goo, int pool)
        {
            var spawn = Feedback<MMF_ParticlesInstantiation>(p, label, out bool fresh);
            if (fresh)
            {
                Spawner(spawn, pool);
                spawn.PositionMode = MMF_ParticlesInstantiation.PositionModes.Script;   // from where the hit landed
                spawn.Offset = Vector3.zero;
            }
            if (spawn.ParticlesPrefab == null) spawn.ParticlesPrefab = goo;
        }

        static void Spawner(MMF_ParticlesInstantiation spawn, int pool)
        {
            spawn.Mode = MMF_ParticlesInstantiation.Modes.Pool;
            spawn.ObjectPoolSize = pool;
            spawn.MutualizePools = false;
            spawn.NestParticles = false;          // left where it was thrown: it never slides along with the monster
            spawn.ForceStopAction = true;
            spawn.StopAction = ParticleSystemStopAction.Disable;   // back into the pool when done (else the pool grows each play)
            spawn.ApplyRotation = false;
            spawn.ApplyScale = false;
            spawn.StopOnReset = false;
        }

        /// <summary>The moment's sound: its takes from Assets/_Imports/MonsterSfx/<paramref name="folder"/> (GameBurp,
        /// licensed, git-ignored), a random take each time, 8% higher or lower, heard from the monster like its old sounds.</summary>
        static void Sound(MMF_Player p, string folder, float volume, float pitch, MonsterSettings s)
        {
            var sound = Feedback<MMF_Sound>(p, SoundLabel, out bool fresh);
            if (fresh)
            {
                sound.PlayMethod = MMF_Sound.PlayMethods.Cached;   // one source under the player: no allocation per play, follows the monster
                sound.StopSoundOnFeedbackStop = true;
                sound.MinVolume = volume; sound.MaxVolume = volume;
                sound.MinPitch = pitch * 0.92f; sound.MaxPitch = pitch * 1.08f;
                sound.SpatialBlend = 1f;
                sound.DopplerLevel = 0f;
                sound.Spread = 0;
                sound.RolloffMode = AudioRolloffMode.Linear;
                sound.MinDistance = s.soundNear;
                sound.MaxDistance = Mathf.Max(s.soundNear + 1f, s.soundFar);
            }
            if (sound.Sfx == null && (sound.RandomSfx == null || sound.RandomSfx.Length == 0)) sound.RandomSfx = Takes(folder);
        }

        static AudioClip[] Takes(string folder)
        {
            string dir = SfxFolder + folder;
            var clips = new List<AudioClip>();
            if (AssetDatabase.IsValidFolder(dir))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                    if (clip != null) clips.Add(clip);
                }
            }
            clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return clips.ToArray();
        }

        /// <summary>One line on a player: each feedback with its main numbers (OFF when its tick is off).</summary>
        static string Describe(MMF_Player p)
        {
            var b = new StringBuilder();
            foreach (MMF_Feedback f in p.FeedbacksList)
            {
                if (f == null) continue;
                if (b.Length > 0) b.Append("; ");
                b.Append(f.Label);
                if (!f.Active) b.Append(" (OFF)");
                b.Append(" = ");
                switch (f)
                {
                    case MMF_Flicker x: b.Append($"MMF_Flicker {x.PropertyName} to ({x.FlickerColor.r:0.#},{x.FlickerColor.g:0.#},{x.FlickerColor.b:0.#}) for {x.FlickerDuration} s, period {x.FlickerPeriod} s, property blocks {(x.UseMaterialPropertyBlocks ? "on" : "OFF")}"); break;
                    case MMF_SquashAndStretch x: b.Append($"MMF_SquashAndStretch to {x.RemapCurveOne:0.##} of its height over {x.AnimateScaleDuration} s, springing back"); break;
                    case MMF_ParticlesInstantiation x: b.Append($"MMF_ParticlesInstantiation {(x.ParticlesPrefab != null ? x.ParticlesPrefab.name : "NONE")} {(x.PositionMode == MMF_ParticlesInstantiation.PositionModes.Script ? "from where the hit landed" : "where it stands")}, pool {x.ObjectPoolSize}"); break;
                    case MMF_Sound x: b.Append($"MMF_Sound {(x.RandomSfx != null ? x.RandomSfx.Length : 0)} take(s), volume {x.MinVolume:0.##}, pitch {x.MinPitch:0.##}-{x.MaxPitch:0.##}, 3D {x.MinDistance:0.#}-{x.MaxDistance:0.#}"); break;
                    case MMF_FreezeFrame x: b.Append($"MMF_FreezeFrame {x.FreezeFrameDuration} s"); break;
                    case MMF_CameraShake x: b.Append($"MMF_CameraShake {x.CameraShakeProperties.Duration} s, amplitude {x.CameraShakeProperties.Amplitude}"); break;
                    case MMF_SetActive x: b.Append($"MMF_SetActive {(x.TargetGameObject != null ? x.TargetGameObject.name : "NONE")} shown on play, hidden on stop"); break;
                    case MMF_Particles x: b.Append($"MMF_Particles plays {(x.BoundParticleSystem != null ? x.BoundParticleSystem.name : "NONE")}"); break;
                    case MMF_Wiggle x: b.Append($"MMF_Wiggle rotation {x.WiggleRotationDuration} s (on each monster's own MMWiggle)"); break;
                    case MMF_Flash x: b.Append($"MMF_Flash #{ColorUtility.ToHtmlStringRGB(x.FlashColor)} alpha {x.FlashAlpha} for {x.FlashDuration} s, Flash ID {x.FlashID}"); break;
                    default: b.Append(f.GetLabel()); break;
                }
            }
            return b.Length > 0 ? b.ToString() : "(empty)";
        }

        // ------------------------------------------------------------------------------------------------ the scene pieces

        /// <summary>Feel's time manager (its freeze frame needs one). Only the time scale is touched, and it gives time back at 1.</summary>
        static void TimeManager()
        {
            var have = Object.FindFirstObjectByType<MMTimeManager>(FindObjectsInactive.Include);
            if (have != null)
            {
                Log.AppendLine($"TIME: {PathOf(have.transform)} (MMTimeManager) KEPT as it is (normal time scale {have.NormalTimeScale}; fixed step {(have.UpdateFixedDeltaTime ? "SCALED too" : "kept")}).");
                return;
            }
            var go = new GameObject(TimeName);
            var time = go.AddComponent<MMTimeManager>();
            time.NormalTimeScale = 1f;
            time.UpdateTimescale = true;
            time.UpdateFixedDeltaTime = false;     // a stop only holds the time scale, as D-0246's hit-stop did
            time.UpdateMaximumDeltaTime = false;
            Log.AppendLine($"TIME: {TimeName} MADE (Feel's MMTimeManager: Hit Stop and Down Stop need it; it touches only Time.timeScale and gives time back at 1).");
        }

        /// <summary>The pink edge: an overlay canvas under the HUDs, the edge picture over the whole screen, a MMFlash on it.</summary>
        static void EdgeScreen(Scene scene, Sprite edge)
        {
            foreach (MMFlash f in Object.FindObjectsByType<MMFlash>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (f.FlashID != FlashId || f.gameObject.scene != scene) continue;
                Log.AppendLine($"PINK EDGE: {PathOf(f.transform)} (MMFlash, Flash ID {FlashId}) KEPT as it is.");
                return;
            }
            var screen = new GameObject(ScreenName, typeof(RectTransform));
            var canvas = screen.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ScreenOrder;
            var scaler = screen.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceTall);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;   // the band follows the screen's height
            var picture = new GameObject(EdgeName, typeof(RectTransform));
            picture.transform.SetParent(screen.transform, false);
            var rect = (RectTransform)picture.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = picture.AddComponent<Image>();
            image.sprite = edge;
            image.type = edge != null ? Image.Type.Sliced : Image.Type.Simple;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = EdgeBand / (EdgeDepth * ReferenceTall);   // the band EdgeDepth of the screen's height deep
            image.raycastTarget = false;
            image.color = Pink;
            var group = picture.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            var flash = picture.AddComponent<MMFlash>();
            flash.ChannelMode = MMChannelModes.Int;
            flash.Channel = 0;
            flash.FlashID = FlashId;
            flash.Interruptable = true;   // a second bump starts it again
            Log.AppendLine($"PINK EDGE: {ScreenName} MADE (an overlay canvas, sort order {ScreenOrder}, under the HUDs; its {EdgeName}: the edge picture 9-sliced over the screen, {EdgeDepth * 100f:0}% of its height deep, a CanvasGroup at 0 and Feel's MMFlash, Flash ID {FlashId}, catching no clicks; MMFlash switches the picture off between flashes).");
        }

        /// <summary>Feel's camera shake into every ShoulderCamera of the scene (Greybox has one, the Main Camera).</summary>
        static void CameraShakes(Scene scene)
        {
            int added = 0, kept = 0;
            foreach (ShoulderCamera rig in Object.FindObjectsByType<ShoulderCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rig.gameObject.scene != scene) continue;
                if (rig.TryGetComponent(out FeelCameraShake _)) { kept++; continue; }
                rig.gameObject.AddComponent<FeelCameraShake>();
                added++;
                Log.AppendLine($"CAMERA: FeelCameraShake ADDED on {PathOf(rig.transform)} (Feel's camera shake goes into ShoulderCamera.Shake: third person only, never through a wall, the stronger of two shakes, channel 0).");
            }
            if (kept > 0) Log.AppendLine($"CAMERA: FeelCameraShake KEPT on {kept} camera(s).");
            if (added + kept == 0) Log.AppendLine("CAMERA: NO ShoulderCamera in Greybox: Feel's camera shakes will move nothing.");
        }

        // ------------------------------------------------------------------------------------------------ the instances

        /// <summary>The MonsterFeel instance under <paramref name="m"/> (made when missing) wired to it. False when it could
        /// not be wired (a part is missing: the report says which).</summary>
        static bool Instance(DarkMonster m, GameObject prefab, Dictionary<string, ParticleSystem> goo)
        {
            string who = $"{m.name} ({m.Kind})";
            MonsterJuice juice = null;
            int extra = 0;
            foreach (Transform child in m.transform)
            {
                if (!child.TryGetComponent(out MonsterJuice j)) continue;
                if (juice == null) juice = j; else extra++;
            }
            bool made = juice == null;
            if (made)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, m.transform);
                go.name = RootName;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                juice = go.GetComponent<MonsterJuice>();
            }
            if (extra > 0) Log.AppendLine($"  {who}: {extra} MORE MonsterJuice under it: only the first ({juice.name}) is used; remove the others.");
            if (!PrefabUtility.IsPartOfPrefabInstance(juice)) Log.AppendLine($"  {who}: its {juice.name} is NOT linked to {PrefabPath} (unpacked?): it no longer follows the prefab's tuning.");

            // Its body: every renderer of it but its eye glints, its glow (whose colour is its mood's), effects and ours.
            var monster = new SerializedObject(m);
            var skip = new HashSet<Renderer>();
            SerializedProperty glints = monster.FindProperty("glints");
            if (glints != null) for (int i = 0; i < glints.arraySize; i++) if (glints.GetArrayElementAtIndex(i).objectReferenceValue is Renderer g) skip.Add(g);
            if (monster.FindProperty("halo")?.objectReferenceValue is Renderer halo) skip.Add(halo);
            var body = new List<Renderer>();
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || skip.Contains(r) || r is ParticleSystemRenderer || r.GetComponentInParent<MonsterJuice>(true) != null) continue;
                body.Add(r);
            }
            if (body.Count == 0) { Log.AppendLine($"  {who}: NOT wired: no body renderer found."); return false; }
            Transform bone = null;
            foreach (Renderer r in body) if (r is SkinnedMeshRenderer skinned && skinned.rootBone != null) { bone = skinned.rootBone; break; }
            if (bone == null) bone = body[0].transform;
            MMF_SquashAndStretch.PossibleAxis axis = Upright(bone, m.transform);
            int materials = int.MaxValue;
            foreach (Renderer r in body) materials = Mathf.Min(materials, r.sharedMaterials.Length);
            if (materials == int.MaxValue || materials < 1) materials = 1;

            MMWiggle wobble = Wobble(bone, m.transform, out bool wobbleMade, out Vector3 noise);
            goo.TryGetValue(m.Kind, out ParticleSystem kindGoo);

            string missing = "";
            missing += Wire(juice, HitName, so =>
            {
                string miss = Blinks(so, body, materials);
                miss += Set(so, SquashLabel, "SquashAndStretchTarget", bone) + SetAxis(so, axis);
                if (kindGoo != null) miss += Set(so, GooLabel, "ParticlesPrefab", kindGoo);
                return miss;
            });
            missing += Wire(juice, KnockDownName, so =>
            {
                string miss = Blinks(so, body, materials);
                miss += Set(so, SquashLabel, "SquashAndStretchTarget", bone) + SetAxis(so, axis);
                if (kindGoo != null) miss += Set(so, GooLabel, "ParticlesPrefab", kindGoo) + Set(so, MoreGooLabel, "ParticlesPrefab", kindGoo);
                return miss;
            });
            missing += Wire(juice, GetsUpName, so => Set(so, SquashLabel, "SquashAndStretchTarget", bone) + SetAxis(so, axis));
            missing += Wire(juice, DizzyName, so => Set(so, WobbleLabel, "TargetWiggle", wobble));

            float overFeet = 1.05f;
            Transform stars = juice.transform.Find(StarsName);
            if (stars != null && m.TryGetComponent(out CharacterController cc))
            {
                overFeet = cc.center.y + cc.height * StarsOver;
                Vector3 at = new Vector3(cc.center.x, overFeet, cc.center.z);
                if (stars.localPosition != at)
                {
                    stars.localPosition = at;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(stars);
                }
            }
            else if (stars == null) missing += " the Stars";

            Log.AppendLine($"  {who}: MonsterFeel {(made ? "ADDED" : "kept")} and wired: blink on {Names(body)} ({materials} material{(materials == 1 ? "" : "s")}, never its eye glints or glow); squashes on its root bone {bone.name} ({axis}); wobble {(wobbleMade ? "ADDED" : "kept")} on {bone.name} (MMWiggle, LateUpdate, rotation noise {noise.x:0}/{noise.y:0}/{noise.z:0} degrees on x/y/z: leans only, never a twist); goo {(kindGoo != null ? kindGoo.name : "the prefab's (no variant for this kind)")}; stars {overFeet:0.##} over its feet (its own units).{(missing.Length > 0 ? " MISSING on the prefab:" + missing + " (those were not wired)." : "")}");
            return missing.Length == 0;
        }

        /// <summary>Sets one player's per-monster targets through its serialized feedbacks (so they are instance overrides
        /// of the prefab, which keeps every other number). Returns what was not found.</summary>
        static string Wire(MonsterJuice juice, string playerName, System.Func<SerializedObject, string> set)
        {
            Transform t = juice.transform.Find(playerName);
            if (t == null || !t.TryGetComponent(out MMF_Player player)) return " player " + playerName;
            var so = new SerializedObject(player);
            string miss = set(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return miss.Length > 0 ? " (" + playerName + ":" + miss + ")" : "";
        }

        static string Blinks(SerializedObject so, List<Renderer> body, int materials)
        {
            string miss = Set(so, BlinkLabel, "BoundRenderer", body[0]);
            SerializedProperty extras = Field(so, BlinkLabel, "ExtraBoundRenderers");
            if (extras != null)
            {
                extras.arraySize = body.Count - 1;
                for (int i = 1; i < body.Count; i++) extras.GetArrayElementAtIndex(i - 1).objectReferenceValue = body[i];
            }
            SerializedProperty indexes = Field(so, BlinkLabel, "MaterialIndexes");
            if (indexes != null)
            {
                indexes.arraySize = materials;
                for (int i = 0; i < materials; i++) indexes.GetArrayElementAtIndex(i).intValue = i;
            }
            return miss;
        }

        static string Set(SerializedObject so, string label, string field, Object value)
        {
            SerializedProperty p = Field(so, label, field);
            if (p == null) return " " + label;
            p.objectReferenceValue = value;
            return "";
        }

        static string SetAxis(SerializedObject so, MMF_SquashAndStretch.PossibleAxis axis)
        {
            SerializedProperty p = Field(so, SquashLabel, "Axis");
            if (p == null) return " " + SquashLabel;
            p.intValue = (int)axis;
            return "";
        }

        /// <summary>The field <paramref name="field"/> of the feedback labelled <paramref name="label"/> in the player's
        /// list, or null.</summary>
        static SerializedProperty Field(SerializedObject so, string label, string field)
        {
            SerializedProperty list = so.FindProperty("FeedbacksList");
            if (list == null) return null;
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty feedback = list.GetArrayElementAtIndex(i);
                SerializedProperty name = feedback.FindPropertyRelative("Label");
                if (name != null && name.stringValue == label) return feedback.FindPropertyRelative(field);
            }
            return null;
        }

        /// <summary>Which of the bone's own axes stands most upright in the monster (the squash's axis: the rigs come in
        /// turned, so it is not always Y).</summary>
        static MMF_SquashAndStretch.PossibleAxis Upright(Transform bone, Transform monster)
        {
            Quaternion inMonster = Quaternion.Inverse(monster.rotation) * bone.rotation;
            float x = Mathf.Abs((inMonster * Vector3.right).y), y = Mathf.Abs((inMonster * Vector3.up).y), z = Mathf.Abs((inMonster * Vector3.forward).y);
            if (x >= y && x >= z) return MMF_SquashAndStretch.PossibleAxis.XtoYZ;
            return y >= z ? MMF_SquashAndStretch.PossibleAxis.YtoXZ : MMF_SquashAndStretch.PossibleAxis.ZtoXY;
        }

        /// <summary>The dizzy wobble's MMWiggle on the model's root bone: kept when there is one; else added, idle until the
        /// Dizzy player starts it, rotation noise in LateUpdate (after the Animator, which poses that bone every frame),
        /// leaning in over the first 15% of its time and out over the last. The bone's angles are Euler angles, and a rig
        /// turned on its side makes some of them a twist: each angle gets noise only where it leans the body
        /// (<paramref name="noise"/>, degrees).</summary>
        static MMWiggle Wobble(Transform bone, Transform monster, out bool made, out Vector3 noise)
        {
            made = !bone.TryGetComponent(out MMWiggle wobble);
            noise = made ? Leans(bone, monster) : (wobble.RotationWiggleProperties != null ? wobble.RotationWiggleProperties.AmplitudeMax : Vector3.zero);
            if (!made) return wobble;
            wobble = bone.gameObject.AddComponent<MMWiggle>();
            wobble.UpdateMode = MMWiggle.UpdateModes.LateUpdate;
            wobble.PositionActive = false;
            wobble.RotationActive = true;
            wobble.ScaleActive = false;
            wobble.PositionWiggleProperties = new WiggleProperties { WigglePermitted = false };
            wobble.ScaleWiggleProperties = new WiggleProperties { WigglePermitted = false };
            wobble.RotationWiggleProperties = new WiggleProperties
            {
                WigglePermitted = false,           // still until the Dizzy player's Wobble starts it
                WiggleType = WiggleTypes.Noise,
                UseUnscaledTime = false,
                TimeMultiplier = 1f,
                AmplitudeMin = noise,
                AmplitudeMax = noise,
                RelativeAmplitude = true,          // around the bone's own pose
                UniformValues = false,
                NoiseFrequencyMin = new Vector3(1.2f, 1.2f, 1.2f),
                NoiseFrequencyMax = new Vector3(1.6f, 1.6f, 1.6f),
                NoiseShiftMin = Vector3.zero,
                NoiseShiftMax = new Vector3(10f, 10f, 10f),   // each angle its own sway
                LimitedTimeFalloff = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)),
                LimitedTimeResetValue = true,
            };
            EditorUtility.SetDirty(wobble);
            return wobble;
        }

        /// <summary>Noise for each of the bone's Euler angles: full where a small change of that angle leans the body (turns
        /// it about a level axis in the monster), none where it would twist it about the upright.</summary>
        static Vector3 Leans(Transform bone, Transform monster)
        {
            Vector3 angles = bone.localEulerAngles;
            Quaternion pose = Quaternion.Euler(angles);
            Quaternion toMonster = Quaternion.Inverse(monster.rotation) * (bone.parent != null ? bone.parent.rotation : Quaternion.identity);
            var noise = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                Vector3 nudged = angles;
                nudged[i] += 1f;
                (Quaternion.Euler(nudged) * Quaternion.Inverse(pose)).ToAngleAxis(out float _, out Vector3 axis);
                axis = toMonster * axis;
                float level = Mathf.Sqrt(Mathf.Max(0f, 1f - axis.y * axis.y));   // 1: a level axis (a lean); 0: the upright (a twist)
                noise[i] = level > 0.7f ? WobbleNoise * level : 0f;
            }
            return noise;
        }

        // ------------------------------------------------------------------------------------------------ helpers

        static string Names(List<Renderer> renderers)
        {
            var b = new StringBuilder();
            foreach (Renderer r in renderers) { if (b.Length > 0) b.Append(", "); b.Append(r.name); }
            return b.ToString();
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int cut = folder.LastIndexOf('/');
            string parent = folder.Substring(0, cut);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(cut + 1));
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            for (Transform up = t.parent; up != null; up = up.parent) p = up.name + "/" + p;
            return p;
        }
    }
}
#endif
