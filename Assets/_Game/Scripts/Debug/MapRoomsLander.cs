#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0394 (after the jam, branch post-jam): the dollhouse map. His "I want it to feel fun and interactive, a lot like DK
    /// Bananzas map" and "keep in mind that the house might grow eventually".
    /// - Land Map Rooms: a MapRoom box for each room of the house today (root "Map Rooms (D-0394)", re-run safe), and the
    ///   map's material in Resources (so a build carries its shader). A new room later needs no code: a MapRoom on an
    ///   empty object does it.
    /// - Picture The Map: draws the dollhouse as the game will, every storey from two sides, into Logs/map/ (no Play, and
    ///   nothing left in the scene). The log says how many pieces each room draws.
    /// </summary>
    public static class MapRoomsLander
    {
        private const string Tag = "[MapRooms]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string ShaderName = "ShiftJam/MapToy";
        private const string TemplateFolder = "Assets/_Game/Resources/Map", TemplatePath = TemplateFolder + "/MapToy.mat";
        private const string RootName = "Map Rooms (D-0394)";

        private sealed class Spec { public string Id, Title, Floor; public float West, South, East, North, FloorY, Tall = 130f, Cut = 55f; public bool Ground; }

        // The house today, from its floors and walls (west, south, east, north = x and z; FloorY = the floor's height).
        private static readonly Spec[] Rooms =
        {
            new Spec { Id = "bedroom", Title = "Bedroom", Floor = "Upstairs", West = -130f, South = -130f, East = 130f, North = 130f, FloorY = 0f },
            new Spec { Id = "hallway", Title = "Hallway", Floor = "Upstairs", West = -60f, South = -196f, East = 281f, North = -140f, FloorY = 0f, Cut = 13f },
            new Spec { Id = "playroom", Title = "Playroom", Floor = "Upstairs", West = 285f, South = -302.5f, East = 675f, North = 22.5f, FloorY = 0f },
            new Spec { Id = "upstairs-hall", Title = "Upstairs Hall", Floor = "Upstairs", West = 135f, South = 62f, East = 456f, North = 124f, FloorY = 0f, Tall = 120f },
            new Spec { Id = "games-room", Title = "Games Room", Floor = "Upstairs", West = 135f, South = -119f, East = 281f, North = 60f, FloorY = 0f, Tall = 120f },
            new Spec { Id = "study", Title = "Study", Floor = "Upstairs", West = -130f, South = -330f, East = 279f, North = -202f, FloorY = 0f, Tall = 110f },
            new Spec { Id = "living-room", Title = "Living Room", Floor = "Downstairs", West = 30f, South = -330f, East = 483.5f, North = 60f, FloorY = -160f },
            new Spec { Id = "front-hall", Title = "Front Hall", Floor = "Downstairs", West = 30f, South = -61.5f, East = 141.5f, North = 60f, FloorY = -160f },
            new Spec { Id = "kitchen", Title = "Kitchen", Floor = "Downstairs", West = 485f, South = -330f, East = 690f, North = 60f, FloorY = -160f },
            new Spec { Id = "garage", Title = "Garage", Floor = "Downstairs", West = -129f, South = -129f, East = 25f, North = 129f, FloorY = -160f },
            new Spec { Id = "tool-room", Title = "Tool Room", Floor = "Downstairs", West = -129f, South = -330f, East = 24f, North = -131f, FloorY = -160f },
            new Spec { Id = "attic", Title = "Attic", Floor = "Attic", West = -130f, South = -330f, East = 279f, North = -202f, FloorY = 116f, Tall = 104f, Cut = 40f },
            new Spec { Id = "basement", Title = "Basement", Floor = "Basement", West = 70f, South = -290f, East = 470f, North = 5.5f, FloorY = -272f, Tall = 102f, Cut = 50f },
            new Spec { Id = "backyard", Title = "Backyard", Floor = "Downstairs", West = 279f, South = 60f, East = 681f, North = 533.5f, FloorY = -160.3f, Cut = 130f, Ground = true },   // open air: its trees stand whole
        };

        [MenuItem("Shift Jam/Traversal/Land Map Rooms (D-0394)")]
        public static void LandMenu() => Debug.Log(Land());

        [MenuItem("Shift Jam/Traversal/Picture The Map (D-0394)")]
        public static void PictureMenu() => Debug.Log(Picture());

        [MenuItem("Shift Jam/Traversal/Check The Map Screen (D-0394)")]
        public static void ScreenCheckMenu() => Debug.Log(ScreenCheck());

        /// <summary>Headless: -executeMethod ShiftJam.MapRoomsLander.RunBatch</summary>
        public static void RunBatch()
        {
            string landed = Land();
            Debug.Log(landed);
            EditorApplication.Exit(landed.Contains("LANDED") ? 0 : 1);
        }

        public static string Land()
        {
            var log = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode) return $"{Tag} Greybox is not the open scene: nothing done.";
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes in the editor: nothing done (save or revert them first).";

            log.AppendLine(MakeTemplate());
            if (AssetDatabase.LoadAssetAtPath<Material>(TemplatePath) == null) return log + $"{Tag} NOTHING SAVED: no map material";

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            Transform root = new GameObject(RootName).transform;
            foreach (Spec spec in Rooms)
            {
                var go = new GameObject("MapRoom " + spec.Title);
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3((spec.West + spec.East) * 0.5f, spec.FloorY, (spec.South + spec.North) * 0.5f);
                var so = new SerializedObject(go.AddComponent<MapRoom>());
                so.FindProperty("id").stringValue = spec.Id;
                so.FindProperty("title").stringValue = spec.Title;
                so.FindProperty("floorName").stringValue = spec.Floor;
                so.FindProperty("size").vector3Value = new Vector3(spec.East - spec.West, spec.Tall, spec.North - spec.South);
                so.FindProperty("cutHeight").floatValue = spec.Cut;
                so.FindProperty("groundSlab").boolValue = spec.Ground;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"{Tag} '{spec.Title}' ({spec.Id}), {spec.Floor}: {spec.East - spec.West:F0} x {spec.North - spec.South:F0}, floor at {spec.FloorY:F1}, cut {spec.Cut:F0} over it{(spec.Ground ? ", a ground slab" : "")}");
            }
            log.AppendLine(MarkStairs());
            log.AppendLine(MarkHallway());
            log.AppendLine(NameFlatZones());
            log.AppendLine(MakeIconSet());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{Tag} LANDED: {Rooms.Length} map room(s) in {scene.name}, saved");
            return log.ToString();
        }

        // The living room's staircase: its steps are tall thin slabs, which the map's rule takes for walls and cuts.
        // A MapPiece (Whole) on each step, post and banister keeps the flight standing. Re-run safe.
        private const string StairsPath = "Environment/Zones/Downstairs/Dressing/Stairs";
        private static readonly string[] StairParts = { "Step", "Post", "Banister" };

        private static string MarkStairs()
        {
            GameObject stairs = GameObject.Find(StairsPath);
            if (stairs == null) return $"{Tag} no staircase at {StairsPath}: nothing marked";
            int marked = 0;
            foreach (Transform part in stairs.transform)
            {
                if (!StairParts.Any(word => part.name.StartsWith(word))) continue;
                if (!part.TryGetComponent(out MapPiece _)) part.gameObject.AddComponent<MapPiece>();   // Whole is its default
                marked++;
            }
            return $"{Tag} the staircase: {marked} step(s), post(s) and banister(s) drawn whole (MapPiece)";
        }

        // The hallway is a low toy tunnel: its long walls stand 27 over the floor, under the rule's wall height, so the
        // rule would draw them whole and they would hide the lane. Cut, they come down to the hallway's Cut Height.
        private const string HallwayPath = "Environment/Zones/R2_FlatzoneHallway";
        private static readonly string[] HallwayWalls = { "WallN", "WallS", "WallW" };

        private static string MarkHallway()
        {
            GameObject hall = GameObject.Find(HallwayPath);
            if (hall == null) return $"{Tag} no hallway at {HallwayPath}: nothing marked";
            int marked = 0;
            foreach (Transform part in hall.transform)
            {
                if (!HallwayWalls.Contains(part.name)) continue;
                if (!part.TryGetComponent(out MapPiece piece)) piece = part.gameObject.AddComponent<MapPiece>();
                var so = new SerializedObject(piece);
                so.FindProperty("show").enumValueIndex = (int)MapPiece.Showing.Cut;
                so.ApplyModifiedPropertiesWithoutUndo();
                marked++;
            }
            return $"{Tag} the hallway: {marked} tunnel wall(s) cut at the room's height (MapPiece)";
        }

        // The flat zones' names on the map (shown once the stretch is done). Only a zone with no name yet is named.
        private static readonly (string zone, string title)[] ZoneTitles =
        {
            ("FlatZone_BedsideBooks", "Bedside Book Run"), ("FlatZone_Hall", "Hallway Run"), ("FlatZone_CouchRun", "Couch Run"),
        };

        private static string NameFlatZones()
        {
            int named = 0;
            foreach (FlatZone zone in Object.FindObjectsByType<FlatZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(zone);
                SerializedProperty title = so.FindProperty("title");
                if (title == null || title.stringValue.Length > 0) continue;
                foreach ((string zoneName, string zoneTitle) in ZoneTitles)
                    if (zone.name == zoneName) { title.stringValue = zoneTitle; so.ApplyModifiedPropertiesWithoutUndo(); named++; }
            }
            return $"{Tag} flat zones named for the map: {named}";
        }

        private const string IconSetPath = TemplateFolder + "/MapIcons.asset";

        private static string MakeIconSet()
        {
            if (!AssetDatabase.IsValidFolder(TemplateFolder)) AssetDatabase.CreateFolder("Assets/_Game/Resources", "Map");
            var set = AssetDatabase.LoadAssetAtPath<MapIconSet>(IconSetPath);
            if (set == null) { set = ScriptableObject.CreateInstance<MapIconSet>(); AssetDatabase.CreateAsset(set, IconSetPath); }
            if (set.FillDefaults()) { EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); return $"{Tag} the map's icon set has every kind ({IconSetPath}): his sprites go there"; }
            return $"{Tag} the map's icon set is there ({IconSetPath})";
        }

        private static string MakeTemplate()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) return $"{Tag} NOT: the shader {ShaderName} is missing";
            if (ShaderUtil.ShaderHasError(shader)) return $"{Tag} NOT: the shader {ShaderName} has errors";
            var template = AssetDatabase.LoadAssetAtPath<Material>(TemplatePath);
            if (template != null && template.shader == shader) return $"{Tag} the map's material is there ({TemplatePath})";
            if (!AssetDatabase.IsValidFolder(TemplateFolder)) AssetDatabase.CreateFolder("Assets/_Game/Resources", "Map");
            if (template != null) { template.shader = shader; EditorUtility.SetDirty(template); }
            else AssetDatabase.CreateAsset(new Material(shader) { name = "MapToy" }, TemplatePath);
            AssetDatabase.SaveAssets();
            return $"{Tag} made the map's material ({TemplatePath})";
        }

        /// <summary>The dollhouse as the game draws it, with every room visited: each storey from two sides, into Logs/map/.</summary>
        public static string Picture()
        {
            var log = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            var rooms = Object.FindObjectsByType<MapRoom>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).ToList();
            if (rooms.Count == 0) return $"{Tag} no map rooms in the open scene";
            var holder = new GameObject("ZzDollhouse") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var model = holder.AddComponent<HouseDollhouse>();
                if (!model.Build(rooms)) return $"{Tag} NOT: the model would not build";
                const int W = 1280, H = 720;
                model.FitTexture(W, H);
                GameObject player = GameObject.Find("Player");
                model.Open(true, player != null ? player.transform : null);
                foreach (HouseDollhouse.RoomModel room in model.Rooms)
                    log.AppendLine($"{Tag} '{room.Room.Title}': {room.Pieces.Count} pieces, {room.Materials.Count} cut and {room.WholeMaterials.Count} whole materials, storey {model.FloorName(room.Floor)}");
                log.AppendLine($"{Tag} the player's figure stands {model.PawnTall:F1} tall; icons: {string.Join(", ", model.Marks.GroupBy(m => m.Kind).Select(g => g.Key + " " + g.Count()))}; small things: {model.Rooms.Sum(r => r.Small.Count)}");
                foreach (HouseDollhouse.ZoneMark zone in model.Zones)
                    log.AppendLine($"{Tag} flat zone '{zone.Zone.Title}' in {zone.Room.Room.Title}: {zone.Length:F0} long, floor {zone.A.y:F1}, top {zone.Top:F1}");
                var flags = Object.FindObjectsByType<WarpPoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).ToList();
                Directory.CreateDirectory("Logs/map");
                if (player != null)
                {
                    // The player's figure, close. Outside Play the player waits inside the bedroom's box: the figure is
                    // drawn a step to the side of it, to be seen.
                    Vector3 at = player.transform.position + new Vector3(-45f, 0f, 20f);
                    model.ShowFloor(model.FloorOf(at));
                    model.Detail = model.Holding(at);   // close in: the room's small things show
                    model.SetView(at + Vector3.up * 12f, 200f, 24f, 110f);
                    model.Draw(flags, null, true, at, Vector3.forward);
                    Shoot(model, W, H, "Logs/map/dollhouse-you.png");
                    log.AppendLine($"{Tag} pictured Logs/map/dollhouse-you.png");
                    model.Detail = null;
                }
                for (int i = 0; i < model.Zones.Count; i++)
                {
                    // Each flat zone, side-on, as the screen swings to it.
                    HouseDollhouse.ZoneMark zone = model.Zones[i];
                    model.ShowFloor(zone.Room.Floor);
                    model.FocusOn(zone);
                    model.SetView(new Vector3(zone.Middle.x, zone.A.y, zone.Middle.z), Mathf.Atan2(-zone.Normal.x, -zone.Normal.z) * Mathf.Rad2Deg, 24f, zone.Length * 1.7f);
                    model.Draw(flags, null, false, default, Vector3.forward);
                    Shoot(model, W, H, $"Logs/map/dollhouse-flat-{i}.png");
                    log.AppendLine($"{Tag} pictured Logs/map/dollhouse-flat-{i}.png ('{zone.Zone.Title}', {zone.Cut.Count} thing(s) cut away for it)");
                    model.FocusOn(null);
                }
                for (int floor = 0; floor < model.FloorCount; floor++)
                {
                    model.ShowFloor(floor);
                    Bounds box = model.FloorBounds(floor);
                    float span = Mathf.Max(box.size.x, box.size.z);
                    for (int side = 0; side < 2; side++)
                    {
                        model.SetView(new Vector3(box.center.x, box.min.y, box.center.z), side == 0 ? 28f : 208f, side == 0 ? 50f : 38f, span * (side == 0 ? 1.9f : 1.5f));
                        model.Draw(flags, flags.Count > 0 ? flags[0] : null, player != null, player != null ? player.transform.position : default, Vector3.forward);
                        string path = $"Logs/map/dollhouse-{model.FloorName(floor).ToLowerInvariant()}-{side}.png";
                        Shoot(model, W, H, path);
                        log.AppendLine($"{Tag} pictured {path}");
                    }
                }
            }
            finally { Object.DestroyImmediate(holder); }
            return log.ToString();
        }

        private static void Shoot(HouseDollhouse model, int width, int height, string path)
        {
            model.Camera.Render();
            RenderTexture.active = model.Texture;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }

        /// <summary>
        /// Makes the map's screen without Play and runs two frames of it with no controls held: a fault in its making shows
        /// here. Outside Play no room counts as visited, so the picture it leaves (Logs/map/dollhouse-boxes.png) is the
        /// closed boxes. Nothing stays in the scene.
        /// </summary>
        public static string ScreenCheck()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            var rooms = Object.FindObjectsByType<MapRoom>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).ToList();
            if (rooms.Count == 0) return $"{Tag} no map rooms in the open scene";
            GameObject host = EditorUtility.CreateGameObjectWithHideFlags("ZzMapScreen", HideFlags.HideAndDontSave, typeof(RectTransform), typeof(Canvas));
            try
            {
                host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var view = host.AddComponent<HouseDollhouseView>();
                GameObject player = GameObject.Find("Player");
                Vector3 at = player != null ? player.transform.position : rooms[0].transform.position;
                if (!view.Open(true, at, Vector3.forward, false, player != null ? player.transform : null, ShiftSize.Toy, null, rooms)) return $"{Tag} NOT: the screen would not open";
                view.Read(null, null, null);
                view.Read(null, null, null);
                int shown = host.GetComponentsInChildren<TMPro.TextMeshProUGUI>(false).Length;
                if (view.Model.Texture == null) view.Model.FitTexture(1280, 720);   // a hidden canvas has no size outside Play
                view.Model.Camera.Render();
                RenderTexture texture = view.Model.Texture;
                RenderTexture.active = texture;
                var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory("Logs/map");
                File.WriteAllBytes("Logs/map/dollhouse-boxes.png", picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                view.Close();
                return $"{Tag} the screen opened on storey {view.Model.Floor + 1} of {view.Model.FloorCount} ('{view.Model.FloorName(view.Model.Floor)}'), {shown} lines of words showing, picture {texture.width} x {texture.height} in Logs/map/dollhouse-boxes.png";
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
#endif
