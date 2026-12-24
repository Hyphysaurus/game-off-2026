using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// The dollhouse (D-0394, his "a lot like DK Bananzas map"): the house's own meshes drawn again as a toy model, far over
    /// the real house, for one camera that turns round it. Nothing is copied or built: every frame the map is open, each
    /// piece of furniture, wall and floor inside a MapRoom is drawn once more with the map's own material (MapToy: the
    /// piece's texture and colour, a fixed soft light, and everything above the room's Cut Height left off).
    /// - Only walls, windows and doors are cut (thin, wide, well over the Cut Height); furniture stands whole; what hangs
    ///   from the ceiling is left off. A MapPiece on an object overrules that for it.
    /// - A room the slot has not visited is a closed cardboard box; the first time the map sees it visited, the box
    ///   sinks and the room springs up.
    /// - The storeys (MapRoom > Floor Name) show one at a time.
    /// - The raised warp flags stand in it, larger than life. The player's own character stands where the player is:
    ///   a still copy of the body in play (of the two), in the pose it had when the map opened, a toy enlarged to be seen.
    /// - TOY AND KID: a toy's figure stands enlarged on a pin over its true spot (the true-size toy stands at the pin's
    ///   foot); a kid's stands life size. Close in, the room under the view also shows its small things (1.5 to the
    ///   room's Smallest Piece across): what a toy climbs.
    /// - FLAT ZONES stand in the model as a frame along their lane (pink once done, pale before). A player inside one is
    ///   drawn pressed flat on its lane.
    /// - What the map marks with icons (fans, jump pads, portals, switches, shift cores, ropes) is found by component.
    /// The pieces are found once a scene; where each one is, is read again every time the map opens (a gate that has sunk
    /// is sunk on the map). Lives under the map's screen (HouseDollhouseView), which gives it the view and draws it.
    /// </summary>
    public sealed class HouseDollhouse : MonoBehaviour
    {
        private const string TemplatePath = "Map/MapToy", ShownPrefix = "mapshown:";
        private const int MapLayer = 31;                 // nothing in the game is on it: the map's camera sees only what is drawn for it
        private const float Lift = 4000f;                // the model is drawn this far over the real house, out of every other camera's reach
        private const float BoxHeight = 46f, TapeWidth = 0.16f, RevealSeconds = 0.55f, RevealGap = 0.3f, FirstReveal = 0.45f;
        private const float FlagScale = 3.2f, PawnHeight = 26f;
        // The cut's rule (see Build): a wall is thinner than WallThin, wider than WallWide, and stands this far over the cut.
        private const float DetailSmallest = 1.5f, PinStem = 9f, PinDisc = 15f, FrameBar = 1.6f, FlatSquash = 0.06f;
        private const float WallThin = 16f, WallWide = 20f, WallOverCut = 20f, CeilingShare = 0.8f, Whole = 1000000f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor"),
            MapCut = Shader.PropertyToID("_MapCut"), MapTint = Shader.PropertyToID("_MapTint"), MapAlphaCut = Shader.PropertyToID("_MapAlphaCut"), MapCap = Shader.PropertyToID("_MapCap"),
            LegacyTex = Shader.PropertyToID("_MainTex"), LegacyColor = Shader.PropertyToID("_Color"), Cutoff = Shader.PropertyToID("_Cutoff");
        private static readonly Color Cardboard = new Color(0.74f, 0.56f, 0.36f), Tape = new Color(0.9f, 0.8f, 0.58f),
            PawnColour = new Color(0.45f, 0.95f, 1f),
            ZoneDone = new Color32(0xFF, 0x7E, 0xB9, 0xFF), ZoneUnknown = new Color32(0xB9, 0xAE, 0xD6, 0xFF), Backdrop = new Color(0.078f, 0.051f, 0.122f, 1f);

        internal struct Piece { public Renderer Source; public Mesh Mesh; public int Submesh; public Material Material; public Matrix4x4 Matrix; public bool On, Hidden; }

        internal sealed class RoomModel
        {
            public MapRoom Room; public int Floor; public bool Visited;
            public float Reveal, RevealAt;   // 0 = the closed box, 1 = the room; RevealAt = when the spring starts (unscaled time), < 0 = none set
            public bool Owed;                // visited since the map last showed it: its box opens the next time its storey is shown
            public RoomModel Around;         // the bigger room this one stands inside (a hall in a corner of the living room), or null
            public bool Covered;             // still inside that room's closed box: nothing of it shows
            public float Tint = 1f;
            internal readonly List<Piece> Pieces = new List<Piece>();
            internal readonly List<Piece> Small = new List<Piece>();   // drawn only while this room is the map's Detail room
            internal readonly Dictionary<Material, Material> Materials = new Dictionary<Material, Material>();        // cut at the room's height
            internal readonly Dictionary<Material, Material> WholeMaterials = new Dictionary<Material, Material>();   // drawn whole
            internal Material Ground;
        }

        /// <summary>A thing the map marks with an icon.</summary>
        internal sealed class Mark
        {
            public Component Source; public MapIconKind Kind; public RoomModel Room; public Vector3 At;
            public bool Toy, Kid;   // who can use it
            public bool On;         // still there and switched on at the last open
        }

        /// <summary>A flat zone on the map: its lane from A to B (on the lane's floor), up to Top.</summary>
        internal sealed class ZoneMark
        {
            public FlatZone Zone; public RoomModel Room; public Vector3 A, B, Normal; public float Top;
            public bool Done; public int Present, Found;   // read at each open
            public HashSet<Renderer> Cut;                  // what the zone's own camera cuts away (found the first time the map looks at it side-on)
            public Vector3 Middle => (A + B) * 0.5f;
            public float Length => Vector3.Distance(A, B);
        }

        private readonly List<Mark> _marks = new List<Mark>();
        private readonly List<ZoneMark> _zones = new List<ZoneMark>();
        private Material _zoneDone, _zoneUnknown;
        private bool _pawnFlat;
        private ZoneMark _focused;
        private readonly List<Renderer> _cutScratch = new List<Renderer>();
        private Vector3 _pawnFlatNormal;
        private readonly List<RoomModel> _rooms = new List<RoomModel>();
        private readonly List<string> _floors = new List<string>();
        private readonly List<Bounds> _floorBounds = new List<Bounds>();
        private readonly List<Material> _made = new List<Material>();
        private readonly Dictionary<WarpPoint, MeshRenderer[]> _flagParts = new Dictionary<WarpPoint, MeshRenderer[]>();
        private readonly Dictionary<Material, Material> _flagMaterials = new Dictionary<Material, Material>();
        private struct PawnPart { public Mesh Mesh; public Material[] Materials; public Matrix4x4 Matrix; }
        private readonly List<PawnPart> _pawnParts = new List<PawnPart>();
        private readonly List<Mesh> _pawnMeshes = new List<Mesh>();
        private Vector3 _pawnFeet, _pawnBakedAt;
        private float _pawnScale = 1f;
        private Material _template, _box, _tape, _pawn;
        private Mesh _cube, _sphere, _cylinder;
        private Camera _camera;
        private RenderTexture _texture;
        private int _builtScene = -1, _builtRooms = -1;
        private int _floor;

        internal IReadOnlyList<RoomModel> Rooms => _rooms;
        internal IReadOnlyList<Mark> Marks => _marks;
        internal IReadOnlyList<ZoneMark> Zones => _zones;
        /// <summary>The room whose small things are drawn too (the view sets it when it is close in). Null: none.</summary>
        internal RoomModel Detail { get; set; }
        internal int FloorCount => _floors.Count;
        internal int Floor => _floor;
        internal string FloorName(int floor) => floor >= 0 && floor < _floors.Count ? _floors[floor] : "";
        internal Bounds FloorBounds(int floor) => _floorBounds[Mathf.Clamp(floor, 0, _floorBounds.Count - 1)];
        internal RenderTexture Texture => _texture;
        internal Camera Camera => _camera;
        internal static Color BackdropColour => Backdrop;
        /// <summary>How tall the player's figure stands on the map (for the plate over its head).</summary>
        internal float PawnTall { get; private set; } = PawnHeight;

        /// <summary>Finds the pieces of every room (once a scene, or when the rooms changed) and makes the camera.</summary>
        internal bool Build(IReadOnlyList<MapRoom> rooms)
        {
            if (_template == null) _template = Resources.Load<Material>(TemplatePath);
            if (_template == null) { Debug.LogWarning("[Map] Resources/" + TemplatePath + " is missing: no dollhouse (Shift Jam > Traversal > Land Map Rooms makes it)."); return false; }
            MakeCamera();
            int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            int stamp = rooms.Count;
            foreach (MapRoom room in rooms) stamp = stamp * 31 + (room != null ? room.GetInstanceID() : 0);
            if (_rooms.Count > 0 && scene == _builtScene && stamp == _builtRooms) return true;
            Clear();
            _builtScene = scene; _builtRooms = stamp;
            MakeShared();

            // The storeys, the highest first.
            var floorHeight = new Dictionary<string, float>();
            foreach (MapRoom room in rooms)
            {
                if (room == null) continue;
                floorHeight[room.FloorName] = floorHeight.TryGetValue(room.FloorName, out float y) ? Mathf.Max(y, room.FloorY) : room.FloorY;
            }
            _floors.AddRange(floorHeight.Keys);
            _floors.Sort((a, b) => floorHeight[b].CompareTo(floorHeight[a]));
            for (int i = 0; i < _floors.Count; i++) _floorBounds.Add(default);
            var byRoom = new Dictionary<MapRoom, RoomModel>();
            foreach (MapRoom room in rooms)
            {
                if (room == null) continue;
                var model = new RoomModel { Room = room, Floor = _floors.IndexOf(room.FloorName), RevealAt = -1f };
                Bounds box = room.Box;
                Bounds floor = _floorBounds[model.Floor];
                if (floor.size == Vector3.zero) floor = box; else floor.Encapsulate(box);
                _floorBounds[model.Floor] = floor;
                if (room.GroundSlab) model.Ground = Flat(room.GroundColour);
                _rooms.Add(model);
                byRoom[room] = model;
            }

            foreach (RoomModel inner in _rooms)
                foreach (RoomModel outer in _rooms)
                    if (outer != inner && outer.Floor == inner.Floor && outer.Room.Volume > inner.Room.Volume && outer.Room.Contains(inner.Room.Box.center) &&
                        (inner.Around == null || outer.Room.Volume < inner.Around.Room.Volume)) inner.Around = outer;

            // Every drawn mesh of the scene goes to the smallest room that holds its middle, or to none.
            foreach (MeshRenderer source in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!source.enabled || source.gameObject.layer == 5) continue;   // 5 = UI
                Bounds b = source.bounds;
                MapRoom room = MapRoom.At(b.center, rooms, true);
                if (room == null) continue;
                Vector3 size = b.size, roomSize = room.Size;
                float longest = Mathf.Max(size.x, size.y, size.z);
                if (longest < Mathf.Min(DetailSmallest, room.SmallestPiece)) continue;
                bool small = longest < room.SmallestPiece;
                if (size.x > roomSize.x * 1.25f || size.z > roomSize.z * 1.25f) continue;   // the house's own shell and roofs
                if (size.y < 3f && Mathf.Max(size.x, size.z) > 40f && b.min.y > room.FloorY + 10f) continue;   // a ceiling, a soffit
                if (!source.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                Rigidbody body = source.GetComponentInParent<Rigidbody>();
                if (body != null && !body.isKinematic) continue;   // loose things move: the map would show where they were
                if (source.GetComponentInParent<WarpPoint>() != null || source.GetComponentInParent<Shifter>() != null) continue;
                // Whole, cut or left off. A wall, a window, a door: thin one way, wide the other, and well over the cut.
                // What starts over the cut and reaches the ceiling hangs from it (a lamp, a wall cabinet): with the
                // ceiling and the wall tops gone it would float.
                float floorY = room.FloorY, cutY = floorY + room.CutHeight;
                bool cut;
                MapPiece rule = source.GetComponentInParent<MapPiece>();
                if (rule != null)
                {
                    if (rule.Show == MapPiece.Showing.Hide) continue;
                    cut = rule.Show == MapPiece.Showing.Cut;
                }
                else
                {
                    bool toCeiling = b.max.y >= floorY + roomSize.y * CeilingShare;
                    if (b.min.y > cutY && toCeiling) continue;
                    // Thin and up to the ceiling is house, however narrow (a corner post, a door's trim).
                    cut = !small && Mathf.Min(size.x, size.z) < WallThin && (toCeiling || (Mathf.Max(size.x, size.z) >= WallWide && b.max.y > cutY + WallOverCut));
                }
                RoomModel model = byRoom[room];
                Dictionary<Material, Material> toys = cut ? model.Materials : model.WholeMaterials;
                Material[] materials = source.sharedMaterials;
                int count = Mathf.Min(materials.Length, filter.sharedMesh.subMeshCount);
                for (int i = 0; i < count; i++)
                {
                    Material from = materials[i];
                    if (from == null || from.renderQueue > 2450) continue;   // glass, glows, light shafts, words
                    if (!toys.TryGetValue(from, out Material toy))
                    {
                        toy = Toy(from);
                        if (cut) { toy.SetFloat(MapCut, Lift + cutY); toy.SetFloat(MapCap, 1f); }
                        toys[from] = toy;
                    }
                    (small ? model.Small : model.Pieces).Add(new Piece { Source = source, Mesh = filter.sharedMesh, Submesh = i, Material = toy });
                }
            }

            // What the map marks with an icon, each by its own component: a new fan or pad in the scene is on the map.
            AddMarks<Updraft>(MapIconKind.Fan);
            AddMarks<LaunchPad>(MapIconKind.JumpPad);
            AddMarks<Portal>(MapIconKind.Portal);
            AddMarks<Switch>(MapIconKind.Switch);
            AddMarks<ShiftSource>(MapIconKind.Shift);
            AddMarks<Rope>(MapIconKind.Rope);

            // The flat zones: a frame along each one's lane.
            foreach (FlatZone zone in FindObjectsByType<FlatZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!zone.isActiveAndEnabled) continue;
                FlatRail rail = zone.Rail;
                Vector3 centre = zone.BoxCentre, box = zone.BoxSize, along = rail.Along;
                float bottom = Mathf.Max(centre.y - box.y * 0.5f, rail.floor - 1f), top = Mathf.Max(centre.y + box.y * 0.5f, bottom + 8f);
                Vector3 a = rail.point + along * rail.start, b = rail.point + along * rail.end;
                a.y = b.y = bottom;
                Vector3 middle = (a + b) * 0.5f;
                RoomModel room = Holding(new Vector3(middle.x, top - 1f, middle.z)) ?? Holding(new Vector3(middle.x, bottom + 1f, middle.z)) ?? Holding(centre);
                if (room == null || Vector3.Distance(a, b) < 1f) continue;
                _zones.Add(new ZoneMark { Zone = zone, Room = room, A = a, B = b, Normal = rail.normal, Top = top, Done = true });
            }
            return true;
        }

        /// <summary>Reads again where every piece is, which rooms the slot has visited, and which flags are raised; switches the camera on.</summary>
        internal void Open(bool everythingVisited = false, Transform player = null, FlatZone inZone = null)
        {
            BakePawn(player);
            FocusOn(null);
            _pawnFlat = inZone != null;
            if (_pawnFlat) _pawnFlatNormal = inZone.Rail.normal;
            Detail = null;
            foreach (Mark mark in _marks) mark.On = mark.Source != null && mark.Source.gameObject.activeInHierarchy && (!(mark.Source is Behaviour behaviour) || behaviour.enabled);
            foreach (ZoneMark zone in _zones)
            {
                zone.Done = everythingVisited || !Application.isPlaying || (zone.Zone != null && zone.Zone.DoneFor(SaveGame.Slot));
                zone.Present = zone.Found = 0;
                if (Application.isPlaying && zone.Zone != null) FlatLetter.Mask(zone.Zone, out zone.Present, out zone.Found);
            }
            foreach (RoomModel model in _rooms)
            {
                for (int i = 0; i < model.Pieces.Count; i++)
                {
                    Piece piece = model.Pieces[i];
                    piece.On = piece.Source != null && piece.Source.enabled && piece.Source.gameObject.activeInHierarchy;
                    if (piece.On) piece.Matrix = piece.Source.localToWorldMatrix;
                    model.Pieces[i] = piece;
                }
                for (int i = 0; i < model.Small.Count; i++)
                {
                    Piece piece = model.Small[i];
                    piece.On = piece.Source != null && piece.Source.enabled && piece.Source.gameObject.activeInHierarchy;
                    if (piece.On) piece.Matrix = piece.Source.localToWorldMatrix;
                    model.Small[i] = piece;
                }
                bool was = model.Visited;
                model.Visited = everythingVisited || model.Room.Visited;
                bool shownBefore = everythingVisited || !Application.isPlaying || SaveGame.Seen(SaveGame.Slot, ShownPrefix + model.Room.Id);
                model.RevealAt = -1f;
                model.Owed = model.Visited && !shownBefore;   // newly visited: its box opens while he watches (ShowFloor)
                model.Reveal = model.Visited && shownBefore ? 1f : 0f;
                SetTint(model, 1f);
            }
            _flagParts.Clear();
            if (_camera != null) _camera.enabled = Application.isPlaying;
        }

        internal void Close()
        {
            if (_camera != null) _camera.enabled = false;
        }

        /// <summary>True in the frame a room's box starts to open (the screen plays a sound for each).</summary>
        internal bool RevealStartedThisFrame { get; private set; }

        /// <summary>Shows a storey. The rooms of it visited since the map last showed them open their boxes now, one after another
        /// (<paramref name="reveal"/> false: not yet, nobody looks at it squarely; the toy box's wall seen from the side, D-0576).</summary>
        internal void ShowFloor(int floor, bool reveal = true)
        {
            _floor = Mathf.Clamp(floor, 0, Mathf.Max(0, _floors.Count - 1));
            if (!reveal) return;
            float springAt = Time.unscaledTime + FirstReveal;
            foreach (RoomModel model in _rooms)
            {
                if (model.Floor != _floor || !model.Owed) continue;
                model.Owed = false;
                model.RevealAt = springAt; springAt += RevealGap;
                if (Application.isPlaying) SaveGame.MarkSeen(SaveGame.Slot, ShownPrefix + model.Room.Id);
            }
        }

        /// <summary>The storey a point of the house is on: its room's, else the nearest storey at or under its height.</summary>
        internal int FloorOf(Vector3 point)
        {
            RoomModel inside = Holding(point);
            if (inside != null) return inside.Floor;
            int best = 0; float bestGap = float.MaxValue;
            for (int i = 0; i < _floorBounds.Count; i++)
            {
                float gap = Mathf.Abs(point.y - _floorBounds[i].min.y) + (point.y < _floorBounds[i].min.y - 2f ? 1000f : 0f);
                if (gap < bestGap) { bestGap = gap; best = i; }
            }
            return best;
        }

        /// <summary>The room a point of the house is in, on any storey (the smallest when several hold it; walls count). Null: none.</summary>
        internal RoomModel Holding(Vector3 point)
        {
            RoomModel inside = null;
            foreach (RoomModel model in _rooms)
                if (model.Room != null && model.Room.Contains(point, model.Room.WallMargin) && (inside == null || model.Room.Volume < inside.Room.Volume)) inside = model;
            return inside;
        }

        /// <summary>
        /// The map looks at this flat zone side-on (null: at none): what the zone's own camera cuts away to show its lane
        /// (FlatZone.CutList: the tunnel's near wall, the furniture in front) is left off the model meanwhile.
        /// </summary>
        internal void FocusOn(ZoneMark zone)
        {
            if (zone == _focused) return;
            _focused = zone;
            HashSet<Renderer> cut = null;
            if (zone != null && zone.Zone != null)
            {
                if (zone.Cut == null) { zone.Zone.CutList(_cutScratch); zone.Cut = new HashSet<Renderer>(_cutScratch); _cutScratch.Clear(); }
                cut = zone.Cut;
            }
            foreach (RoomModel model in _rooms) { Hide(model.Pieces, cut); Hide(model.Small, cut); }
        }

        private static void Hide(List<Piece> pieces, HashSet<Renderer> cut)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                bool hidden = cut != null && piece.Source != null && cut.Contains(piece.Source);
                if (piece.Hidden == hidden) continue;
                piece.Hidden = hidden;
                pieces[i] = piece;
            }
        }

        private void AddMarks<T>(MapIconKind kind) where T : Component
        {
            foreach (T thing in FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Vector3 at = thing is Rope rope ? rope.Anchor + Vector3.down * Mathf.Min(rope.Length, 20f) : thing.transform.position;
                RoomModel room = Holding(at) ?? Holding(thing.transform.position);
                if (room == null) continue;
                bool toy = true, kid = true;
                if (thing is ISizeGated gate && !gate.AnySize) { toy = gate.RequiredSize == ShiftSize.Toy; kid = !toy; }
                _marks.Add(new Mark { Source = thing, Kind = kind, Room = room, At = at, Toy = toy, Kid = kid, On = true });
            }
        }

        internal RoomModel ModelAt(Vector3 point)
        {
            RoomModel best = null;
            foreach (RoomModel model in _rooms)
                if (model.Floor == _floor && model.Room != null && model.Room.Contains(point) && (best == null || model.Room.Volume < best.Room.Volume)) best = model;
            return best;
        }

        internal void SetTint(RoomModel model, float tint)
        {
            if (Mathf.Approximately(model.Tint, tint) && tint != 1f) return;
            model.Tint = tint;
            Color colour = new Color(tint, tint, tint, 1f);
            foreach (Material material in model.Materials.Values) material.SetColor(MapTint, colour);
            foreach (Material material in model.WholeMaterials.Values) material.SetColor(MapTint, colour);
        }

        /// <summary>Puts the camera <paramref name="distance"/> from <paramref name="focus"/> (a point of the real house), turned and tilted.</summary>
        internal void SetView(Vector3 focus, float yaw, float pitch, float distance)
        {
            if (_camera == null) return;
            Quaternion turn = Quaternion.Euler(pitch, yaw, 0f);
            _camera.transform.SetPositionAndRotation(focus + Vector3.up * Lift - turn * Vector3.forward * distance, turn);
        }

        /// <summary>Where a point of the real house is on the map's picture, 0..1 across and up. False behind the camera.</summary>
        internal bool Project(Vector3 housePoint, out Vector2 viewport)
        {
            Vector3 v = _camera.WorldToViewportPoint(housePoint + Vector3.up * Lift);
            viewport = v;
            return v.z > 0f;
        }

        /// <summary>Makes the picture the size of the screen it is shown on (again when that changes).</summary>
        internal void FitTexture(int width, int height)
        {
            width = Mathf.Clamp(width, 320, 2560); height = Mathf.Clamp(height, 200, 1440);
            if (_texture != null && _texture.width == width && _texture.height == height) return;
            if (_texture != null) { if (_camera != null) _camera.targetTexture = null; _texture.Release(); Kill(_texture); }
            _texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "House map", hideFlags = HideFlags.HideAndDontSave };
            if (_camera != null) _camera.targetTexture = _texture;
        }

        /// <summary>
        /// Draws the shown storey for this frame: the visited rooms' pieces, the boxes of the others, the raised flags and
        /// the pawn. <paramref name="chosen"/> = the flag that hops.
        /// </summary>
        internal void Draw(IReadOnlyList<WarpPoint> flags, WarpPoint chosen, bool pawn, Vector3 pawnAt, Vector3 pawnFacing)
        {
            float now = Time.unscaledTime;
            RevealStartedThisFrame = false;
            Matrix4x4 lift = Matrix4x4.Translate(Vector3.up * Lift);
            foreach (RoomModel model in _rooms)
            {
                if (model.Floor != _floor || model.Room == null) continue;
                if (model.RevealAt >= 0f && now >= model.RevealAt)
                {
                    if (model.Reveal <= 0f) RevealStartedThisFrame = true;
                    model.Reveal = Mathf.Clamp01((now - model.RevealAt) / RevealSeconds);
                    if (model.Reveal >= 1f) model.RevealAt = -1f;
                }
                MapRoom room = model.Room;
                Bounds box = room.Box;
                float floorY = room.FloorY;
                model.Covered = model.Around != null && model.Around.Reveal <= 0f;
                if (model.Covered) continue;
                if (model.Reveal < 1f)
                {
                    // The closed box, sinking as the room comes up.
                    float boxUp = 1f - Mathf.Clamp01(model.Reveal * 1.6f);
                    if (boxUp > 0.001f)
                    {
                        float tall = Mathf.Min(BoxHeight, room.Size.y) * boxUp;
                        Vector3 middle = new Vector3(box.center.x, floorY + tall * 0.5f, box.center.z);
                        Render(_box, _cube, 0, lift * Matrix4x4.TRS(middle, Quaternion.identity, new Vector3(room.Size.x, tall, room.Size.z)));
                        // The tape runs the long way of the box.
                        float wide = Mathf.Min(room.Size.x, room.Size.z) * TapeWidth;
                        Vector3 strip = room.Size.x > room.Size.z ? new Vector3(room.Size.x * 1.002f, 0.6f, wide) : new Vector3(wide, 0.6f, room.Size.z * 1.002f);
                        Render(_tape, _cube, 0, lift * Matrix4x4.TRS(new Vector3(box.center.x, floorY + tall + 0.3f, box.center.z), Quaternion.identity, strip));
                    }
                }
                if (model.Reveal <= 0f) continue;
                // The room: at full height, or on its way up (past its height and back: a spring).
                float t = model.Reveal - 1f;
                float up = model.Reveal >= 1f ? 1f : 1f + 2.70158f * t * t * t + 1.70158f * t * t;
                Matrix4x4 rise = up == 1f ? lift : lift * Matrix4x4.Translate(Vector3.up * floorY) * Matrix4x4.Scale(new Vector3(1f, Mathf.Max(0.02f, up), 1f)) * Matrix4x4.Translate(Vector3.down * floorY);
                if (model.Ground != null)
                    Render(model.Ground, _cube, 0, rise * Matrix4x4.TRS(new Vector3(box.center.x, floorY - 0.6f, box.center.z), Quaternion.identity, new Vector3(room.Size.x, 1f, room.Size.z)));
                for (int i = 0; i < model.Pieces.Count; i++)
                {
                    Piece piece = model.Pieces[i];
                    if (piece.On && !piece.Hidden) Render(piece.Material, piece.Mesh, piece.Submesh, rise * piece.Matrix);
                }
                if (model == Detail && model.Reveal >= 1f)
                    for (int i = 0; i < model.Small.Count; i++)
                    {
                        Piece piece = model.Small[i];
                        if (piece.On && !piece.Hidden) Render(piece.Material, piece.Mesh, piece.Submesh, lift * piece.Matrix);
                    }
            }

            // The flat zones of this storey, in the rooms that are open: a frame standing on the lane.
            foreach (ZoneMark zone in _zones)
            {
                if (zone.Room.Floor != _floor || zone.Room.Reveal < 1f || zone.Room.Covered) continue;
                Material paint = zone.Done ? _zoneDone : _zoneUnknown;
                Vector3 run = zone.B - zone.A;
                Quaternion alongLane = Quaternion.LookRotation(run.normalized, Vector3.up);
                float tall = zone.Top - zone.A.y, length = run.magnitude + FrameBar;
                Vector3 middle = zone.Middle;
                Render(paint, _cube, 0, lift * Matrix4x4.TRS(middle, alongLane, new Vector3(FrameBar, FrameBar, length)));
                Render(paint, _cube, 0, lift * Matrix4x4.TRS(middle + Vector3.up * tall, alongLane, new Vector3(FrameBar, FrameBar, length)));
                Render(paint, _cube, 0, lift * Matrix4x4.TRS(zone.A + Vector3.up * tall * 0.5f, alongLane, new Vector3(FrameBar, tall, FrameBar)));
                Render(paint, _cube, 0, lift * Matrix4x4.TRS(zone.B + Vector3.up * tall * 0.5f, alongLane, new Vector3(FrameBar, tall, FrameBar)));
            }

            // The raised flags of this storey, larger than life; the chosen one hops and turns.
            if (flags != null)
            {
                foreach (WarpPoint flag in flags)
                {
                    if (flag == null || FloorOf(flag.transform.position) != _floor) continue;
                    Vector3 at = flag.transform.position;
                    bool hop = flag == chosen;
                    float bounce = hop ? Mathf.Abs(Mathf.Sin(now * 5.5f)) * 7f : 0f;
                    Quaternion spin = hop ? Quaternion.Euler(0f, now * 140f, 0f) : Quaternion.identity;
                    Matrix4x4 big = lift * Matrix4x4.TRS(at + Vector3.up * bounce, spin, Vector3.one * (hop ? FlagScale * 1.25f : FlagScale)) * Matrix4x4.Translate(-at);
                    if (!_flagParts.TryGetValue(flag, out MeshRenderer[] parts)) { parts = flag.GetComponentsInChildren<MeshRenderer>(); _flagParts[flag] = parts; }
                    foreach (MeshRenderer part in parts)
                    {
                        if (part == null || !part.enabled || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                        Material[] materials = part.sharedMaterials;
                        for (int i = 0; i < Mathf.Min(materials.Length, filter.sharedMesh.subMeshCount); i++)
                        {
                            if (materials[i] == null) continue;
                            if (!_flagMaterials.TryGetValue(materials[i], out Material toy)) { toy = Toy(materials[i]); _flagMaterials[materials[i]] = toy; }
                            Render(toy, filter.sharedMesh, i, big * part.localToWorldMatrix);
                        }
                    }
                }
            }

            // The player: their own character, swaying a little on the spot.
            if (pawn && _pawnParts.Count > 0 && FloorOf(pawnAt) == _floor)
            {
                Vector3 feet = _pawnFeet + (pawnAt - _pawnBakedAt), stands = feet;
                Matrix4x4 toFeet = Matrix4x4.Translate(-_pawnFeet);
                // In a flat zone the figure is pressed flat on the lane, and stands still.
                Matrix4x4 press = Matrix4x4.identity;
                if (_pawnFlat)
                {
                    Matrix4x4 lane = Matrix4x4.Rotate(Quaternion.LookRotation(_pawnFlatNormal, Vector3.up));
                    press = lane * Matrix4x4.Scale(new Vector3(1f, 1f, FlatSquash)) * lane.inverse;
                }
                if (_pawnScale > 1.01f)
                {
                    // A toy: its true size at the spot, a pin up from it, and the enlarged figure on the pin's head.
                    DrawFigure(lift * Matrix4x4.Translate(feet) * press * toFeet);
                    Render(_pawn, _cylinder, 0, lift * Matrix4x4.TRS(feet + Vector3.up * PinStem * 0.5f, Quaternion.identity, new Vector3(0.7f, PinStem * 0.5f, 0.7f)));
                    Render(_pawn, _cylinder, 0, lift * Matrix4x4.TRS(feet + Vector3.up * PinStem, Quaternion.identity, new Vector3(PinDisc, 0.35f, PinDisc)));
                    stands = feet + Vector3.up * (PinStem + 0.35f);
                }
                Quaternion sway = _pawnFlat ? Quaternion.identity : Quaternion.Euler(0f, Mathf.Sin(now * 1.6f) * 22f, 0f);
                DrawFigure(lift * Matrix4x4.TRS(stands, sway, Vector3.one * _pawnScale) * press * toFeet);
            }
            // No body to copy (none found under the player): a peg and a head, a nose the way they face.
            else if (pawn && FloorOf(pawnAt) == _floor)
            {
                float bob = Mathf.Sin(now * 3f) * 1.2f + 1.5f;
                Vector3 feet = pawnAt + Vector3.up * bob;
                Quaternion facing = pawnFacing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(new Vector3(pawnFacing.x, 0f, pawnFacing.z).normalized) : Quaternion.identity;
                Render(_pawn, _cylinder, 0, lift * Matrix4x4.TRS(feet + Vector3.up * PawnHeight * 0.3f, facing, new Vector3(PawnHeight * 0.36f, PawnHeight * 0.3f, PawnHeight * 0.36f)));
                Render(_pawn, _sphere, 0, lift * Matrix4x4.TRS(feet + Vector3.up * PawnHeight * 0.78f, facing, Vector3.one * PawnHeight * 0.46f));
                Render(_pawn, _cube, 0, lift * Matrix4x4.TRS(feet + Vector3.up * PawnHeight * 0.78f + facing * Vector3.forward * PawnHeight * 0.3f, facing, new Vector3(PawnHeight * 0.12f, PawnHeight * 0.12f, PawnHeight * 0.3f)));
            }
        }

        private void DrawFigure(Matrix4x4 figure)
        {
            foreach (PawnPart part in _pawnParts)
                for (int i = 0; i < part.Materials.Length; i++)
                    if (part.Materials[i] != null) Render(part.Materials[i], part.Mesh, i, figure * part.Matrix);
        }

        private void Render(Material material, Mesh mesh, int submesh, Matrix4x4 matrix)
        {
            var with = new RenderParams(material) { layer = MapLayer, camera = _camera, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            Graphics.RenderMesh(with, mesh, submesh, matrix);
        }

        /// <summary>The map's own material for one of the house's: its texture, colour and cut-out, none of its lighting.</summary>
        private Material Toy(Material from)
        {
            var toy = new Material(_template) { hideFlags = HideFlags.HideAndDontSave, name = "Map " + from.name };
            _made.Add(toy);
            Texture texture = from.HasProperty(BaseMap) ? from.GetTexture(BaseMap) : from.HasProperty(LegacyTex) ? from.GetTexture(LegacyTex) : null;
            toy.SetTexture(BaseMap, texture);
            if (from.HasProperty(BaseMap)) { toy.SetTextureScale(BaseMap, from.GetTextureScale(BaseMap)); toy.SetTextureOffset(BaseMap, from.GetTextureOffset(BaseMap)); }
            toy.SetColor(BaseColor, from.HasProperty(BaseColor) ? from.GetColor(BaseColor) : from.HasProperty(LegacyColor) ? from.GetColor(LegacyColor) : Color.white);
            toy.SetFloat(MapAlphaCut, from.IsKeywordEnabled("_ALPHATEST_ON") && from.HasProperty(Cutoff) ? from.GetFloat(Cutoff) : 0f);
            toy.SetFloat(MapCut, Whole);
            toy.SetFloat(MapCap, 0f);
            return toy;
        }

        private Material Flat(Color colour)
        {
            var flat = new Material(_template) { hideFlags = HideFlags.HideAndDontSave, name = "Map flat" };
            _made.Add(flat);
            flat.SetColor(BaseColor, colour);
            flat.SetFloat(MapCut, Whole);
            flat.SetFloat(MapCap, 0f);
            return flat;
        }

        /// <summary>
        /// A still copy of the player's body as it stands now: every skinned part of the character in play (the other
        /// of the two is switched off, so it is not found), in its pose of this moment. A toy is enlarged to PawnHeight;
        /// a kid is its own size.
        /// </summary>
        private void BakePawn(Transform player)
        {
            _pawnParts.Clear();
            PawnTall = PawnHeight;
            if (player == null) return;
            Bounds body = default;
            int used = 0;
            foreach (SkinnedMeshRenderer skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (skin.sharedMesh == null) continue;
                if (used == _pawnMeshes.Count) _pawnMeshes.Add(new Mesh { name = "Map figure", hideFlags = HideFlags.HideAndDontSave });
                Mesh mesh = _pawnMeshes[used++];
                skin.BakeMesh(mesh, true);
                mesh.RecalculateBounds();
                Material[] from = skin.sharedMaterials;
                var toys = new Material[Mathf.Min(from.Length, mesh.subMeshCount)];
                for (int i = 0; i < toys.Length; i++)
                {
                    if (from[i] == null) continue;
                    if (!_flagMaterials.TryGetValue(from[i], out Material toy)) { toy = Toy(from[i]); _flagMaterials[from[i]] = toy; }
                    toys[i] = toy;
                }
                Matrix4x4 matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                _pawnParts.Add(new PawnPart { Mesh = mesh, Materials = toys, Matrix = matrix });
                // The part's box in the world, from its baked box's eight corners.
                Bounds local = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 at = matrix.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f)));
                    if (_pawnParts.Count == 1 && corner == 0) body = new Bounds(at, Vector3.zero); else body.Encapsulate(at);
                }
            }
            if (_pawnParts.Count == 0 || body.size.y <= 0.01f) { _pawnParts.Clear(); return; }
            _pawnBakedAt = player.position;
            _pawnFeet = new Vector3(player.position.x, body.min.y, player.position.z);
            _pawnScale = Mathf.Max(1f, PawnHeight / body.size.y);
            PawnTall = body.size.y * _pawnScale + (_pawnScale > 1.01f ? PinStem + 0.35f : 0f);
        }

        private void MakeShared()
        {
            _box = Flat(Cardboard); _tape = Flat(Tape); _pawn = Flat(PawnColour); _zoneDone = Flat(ZoneDone); _zoneUnknown = Flat(ZoneUnknown);
            if (_cube == null) { _cube = Primitive(PrimitiveType.Cube); _sphere = Primitive(PrimitiveType.Sphere); _cylinder = Primitive(PrimitiveType.Cylinder); }
        }

        private static Mesh Primitive(PrimitiveType type)
        {
            GameObject made = GameObject.CreatePrimitive(type);
            made.hideFlags = HideFlags.HideAndDontSave;
            Mesh mesh = made.GetComponent<MeshFilter>().sharedMesh;
            Kill(made);
            return mesh;
        }

        private static void Kill(Object thing) { if (Application.isPlaying) Destroy(thing); else DestroyImmediate(thing); }

        private void MakeCamera()
        {
            if (_camera != null) return;
            // Not a child of the screen: a canvas scales its children, and a camera must not be scaled. Taken down in OnDestroy.
            var holder = new GameObject("House map camera") { hideFlags = HideFlags.HideAndDontSave };
            _camera = holder.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.cullingMask = 1 << MapLayer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Backdrop;
            _camera.fieldOfView = 30f;
            _camera.nearClipPlane = 4f;
            _camera.farClipPlane = 5000f;
            _camera.allowHDR = false;
            _camera.useOcclusionCulling = false;
            // No sky, clouds, grade or shadows of the game in the map's picture.
            UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.volumeLayerMask = 0;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            if (_texture != null) _camera.targetTexture = _texture;
        }

        private void Clear()
        {
            foreach (Material material in _made) if (material != null) Kill(material);
            _made.Clear(); _marks.Clear(); _zones.Clear(); Detail = null; _focused = null; _rooms.Clear(); _floors.Clear(); _floorBounds.Clear(); _flagMaterials.Clear(); _flagParts.Clear(); _pawnParts.Clear();
        }

        private void OnDestroy()
        {
            Clear();
            if (_texture != null) { if (_camera != null) _camera.targetTexture = null; _texture.Release(); Kill(_texture); }
            if (_camera != null) Kill(_camera.gameObject);
            foreach (Mesh mesh in _pawnMeshes) if (mesh != null) Kill(mesh);
        }
    }
}
