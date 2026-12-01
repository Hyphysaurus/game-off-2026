#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0335..D-0337: rivals on the Stairway Run (re-run safe: it replaces its own root, "Stairway Rivals (D-0335)", under
    /// Environment/Zones/Downstairs/StairwayRun (D-0265); nothing else in the scene is touched).
    /// - Bakes a RacePath along the track's own pieces (Track/OnRamp_0 .. OffRamp_65, by their numbers): straights read
    ///   from their mesh (the road runs along +Z at y 0), the Expressway's 45 degree corners along the same curve the
    ///   builder bent them round (TrackBender.Bend), then a short run-out on the hallway's floor past the finish.
    /// - The start line where the parked bottom car's nose is (Ride_StairwayBottom), the pole there and a spare place
    ///   behind it, three rival cars (StairwayRivalSettings > Pieces / Names) on grid slots just ahead, two abreast then
    ///   one, their seats switched off (they are not for taking); chequered strips (Battle Stadium finish_001) across the
    ///   road at the start line and at the finish (the foot of the last ramp, on the hallway's floor).
    /// - StairwayRivals wired to all of that, with a spare RaceRescue (used only when the Raceway's is not awake).
    /// - Resources/StairwayRivals made once (never overwritten; its empty sounds filled with the race_* takes), and the
    ///   run's one star 'stairway-sprint' renamed on ObjectiveSet ("Stairway sprint" -> Settings > Star Title; a name he
    ///   has changed himself is left alone; added if missing).
    /// Scene: works on Greybox when it is the open scene (refuses when it has unsaved changes), else opens it; saves it.
    /// Menu: Shift Jam > House > Land Stairway Rivals (D-0335). Batch: -executeMethod ShiftJam.StairwayRivalsLander.Land
    /// </summary>
    public static class StairwayRivalsLander
    {
        private const string Tag = "[StairwayRivals]";
        private const string GreyboxPath = "Assets/_Game/Scenes/Greybox.unity";
        private const string RunPath = "Environment/Zones/Downstairs/StairwayRun (D-0265)";
        private const string RootName = "Stairway Rivals (D-0335)";
        private const string SettingsAsset = "Assets/_Game/Resources/" + StairwayRivalSettings.ResourcePath + ".asset";
        private const string CarPieces = "Assets/_Game/Prefabs/Pieces/Vehicles/";
        private const string Strip = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Other/finish_001.prefab";
        private const string Mix = "Assets/_Imports/ShiftJamMix/";
        private const string StarId = "stairway-sprint";

        private const float CurveRadiusLocal = 35f / 2.5f;   // the Expressway's corner: XwRadius 35 at XwScale 2.5 (CourseBuilder.Expressway)
        private const int CurveCuts = 24;
        private const float Step = 2f;                // the baked path's spacing (as the Raceway's)
        private const float RunOut = 24f;             // road past the finish on the hallway's floor, so a rival never aims back at the start
        private const float LineAhead = 2.5f;         // the start line, ahead of the pole car's middle (its nose)
        private const float PoleBackGap = 6.5f;       // the spare place behind the pole
        // the rivals' slots: along the road from the pole, across it (two abreast, then one)
        private static readonly (float ahead, float across)[] Wide = { (6f, -1.7f), (6f, 1.7f), (12f, 0f) };
        private static readonly (float ahead, float across)[] Narrow = { (6f, 0f), (12f, 0f), (18f, 0f) };
        // suggested speeds, as the Raceway's builder works them out (CourseBuilder.RaceField)
        private const float Grip = 18f, Hump = 60f, Crest = 30f, Fastest = 60f;
        private const int Smooth = 2;

        [MenuItem("Shift Jam/House/Land Stairway Rivals (D-0335)")]
        public static void Land()
        {
            var log = new StringBuilder();
            bool ok = Run(log);
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Run(StringBuilder log)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning($"{Tag} not in Play mode: stop it first."); log.AppendLine($"{Tag} REFUSED (Play mode)"); return false; }

            // ---- the scene: Greybox as it is open, or opened ----
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path == GreyboxPath)
            {
                if (scene.isDirty) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: save or revert them, then run this again."); log.AppendLine($"{Tag} REFUSED (Greybox is dirty)"); return false; }
            }
            else
            {
                if (scene.isDirty) { Debug.LogWarning($"{Tag} the open scene ({scene.name}) has unsaved changes: save or revert them first (opening Greybox would lose them)."); log.AppendLine($"{Tag} REFUSED (another scene is dirty)"); return false; }
                scene = EditorSceneManager.OpenScene(GreyboxPath, OpenSceneMode.Single);
            }
            bool ok = true;

            // ---- the numbers ----
            var settings = AssetDatabase.LoadAssetAtPath<StairwayRivalSettings>(SettingsAsset);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<StairwayRivalSettings>();
                AssetDatabase.CreateAsset(settings, SettingsAsset);
                log.AppendLine($"{Tag} made {SettingsAsset} (tune it there; never overwritten)");
            }
            int filled = 0;
            AudioClip Fill(AudioClip have, string file) { if (have != null) return have; var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Mix + file); if (c != null) filled++; else log.AppendLine($"{Tag} NOT found: {Mix}{file} (the made chime plays)"); return c; }
            settings.countClip = Fill(settings.countClip, "race_gate (GameBurp Computer Beeps Short 06).wav");
            settings.goClip = Fill(settings.goClip, "race_start (GameBurp Beep Ascend 04).wav");
            settings.winClip = Fill(settings.winClip, "race_finish (CasePortman Level_Up_02).wav");
            settings.loseClip = Fill(settings.loseClip, "race_lap (GameBurp Multiple Tone 02).wav");
            settings.passClip = Fill(settings.passClip, "race_gate (GameBurp Computer Beeps Short 06).wav");
            if (filled > 0) { EditorUtility.SetDirty(settings); log.AppendLine($"{Tag} sounds: {filled} empty slot(s) given the race_* takes"); }

            // ---- the star: one for the run ----
            Retitle(settings.starTitle, log, ref ok);

            // ---- the track ----
            Transform run = Objectives.Resolve(scene, RunPath);
            Transform track = run != null ? run.Find("Track") : null;
            if (track == null) { log.AppendLine($"{Tag} NOT LANDED: no {RunPath}/Track"); return false; }
            Transform old = run.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var pieces = track.Cast<Transform>()
                .Where(t => t.gameObject.activeInHierarchy && Number(t.name) >= 0 && t.GetComponentsInChildren<MeshFilter>().Any(f => f.sharedMesh != null))
                .OrderBy(t => Number(t.name)).ToList();
            if (pieces.Count < 4) { log.AppendLine($"{Tag} NOT LANDED: the track has {pieces.Count} numbered pieces"); return false; }

            // the middle of the road, piece by piece
            var raw = new List<(Vector3 at, Vector3 up)>();
            float worstJoint = 0f; string worstAt = "";
            float roadHalf = 0f;
            Vector3 lastEnd = Vector3.zero, lastForward = Vector3.forward;
            for (int p = 0; p < pieces.Count; p++)
            {
                MeshFilter mf = pieces[p].GetComponentsInChildren<MeshFilter>().First(f => f.sharedMesh != null);
                Transform t = mf.transform; Mesh mesh = mf.sharedMesh;
                Vector3 up = t.TransformDirection(Vector3.up).normalized;
                Vector3 start;
                if (mesh.name.StartsWith("Track_Curve45"))
                {
                    float sign = mesh.name.Contains("Right") ? 1f : -1f;
                    start = t.TransformPoint(TrackBender.Bend(Vector3.zero, 0f, CurveRadiusLocal));
                    for (int k = 0; k < CurveCuts; k++)
                        raw.Add((t.TransformPoint(TrackBender.Bend(Vector3.zero, sign * 45f * k / CurveCuts, CurveRadiusLocal)), up));
                    lastEnd = t.TransformPoint(TrackBender.Bend(Vector3.zero, sign * 45f, CurveRadiusLocal));
                    Vector3 before = t.TransformPoint(TrackBender.Bend(Vector3.zero, sign * 44f, CurveRadiusLocal));
                    lastForward = (lastEnd - before).normalized;
                }
                else
                {
                    Bounds b = mesh.bounds;
                    start = t.TransformPoint(new Vector3(0f, 0f, b.min.z));
                    lastEnd = t.TransformPoint(new Vector3(0f, 0f, b.max.z));
                    int cuts = Mathf.Max(2, Mathf.CeilToInt((lastEnd - start).magnitude));
                    for (int k = 0; k < cuts; k++) raw.Add((Vector3.Lerp(start, lastEnd, (float)k / cuts), up));
                    lastForward = (lastEnd - start).normalized;
                    if (roadHalf <= 0f) roadHalf = TrackBender.Measure(mesh).RoadHalf * Mathf.Abs(t.lossyScale.x);
                }
                if (p > 0)
                {
                    Vector3 prevEnd = PieceEnd(pieces[p - 1]);
                    float joint = (start - prevEnd).magnitude;
                    if (joint > worstJoint) { worstJoint = joint; worstAt = pieces[p - 1].name + " -> " + pieces[p].name; }
                }
            }
            raw.Add((lastEnd, raw[raw.Count - 1].up));
            int finishRaw = raw.Count - 1;
            Vector3 flat = Vector3.ProjectOnPlane(lastForward, Vector3.up).normalized;
            if (flat.sqrMagnitude < 0.5f) flat = Vector3.right;
            for (float d = 1f; d <= RunOut + 0.01f; d += 1f) raw.Add((lastEnd + flat * d, Vector3.up));
            if (roadHalf <= 0f) { roadHalf = 4f; log.AppendLine($"{Tag} NOT measured: the road's width (no straight piece); 4 assumed"); ok = false; }
            log.AppendLine($"{Tag} track: {pieces.Count} pieces ({pieces[0].name} .. {pieces[pieces.Count - 1].name}), road half width {roadHalf:F2} (a car is about 2.1 wide); worst joint between pieces {worstJoint:F2} ({worstAt})");
            if (worstJoint > 0.75f) { log.AppendLine($"{Tag} NOT clean: a joint of {worstJoint:F2} between {worstAt}: the corner's radius may not be the Expressway's 35"); ok = false; }

            // even spacing (an open road: the path's closing stretch from the run-out back to the start is never driven)
            int n = raw.Count;
            var run_ = new float[n];
            for (int i = 1; i < n; i++) run_[i] = run_[i - 1] + (raw[i].at - raw[i - 1].at).magnitude;
            float total = run_[n - 1];
            int count = Mathf.Max(8, Mathf.RoundToInt(total / Step));
            float step = total / count;
            var points = new Vector3[count + 1]; var ups = new Vector3[count + 1]; var halves = new float[count + 1]; var speeds = new float[count + 1];
            for (int k = 0, j = 0; k <= count; k++)
            {
                float d = Mathf.Min(k * step, total);
                while (j < n - 2 && run_[j + 1] <= d) j++;
                float t = Mathf.Clamp01((d - run_[j]) / Mathf.Max(1e-5f, run_[j + 1] - run_[j]));
                points[k] = Vector3.Lerp(raw[j].at, raw[j + 1].at, t);
                ups[k] = Vector3.Slerp(raw[j].up, raw[j + 1].up, t).normalized;
                halves[k] = roadHalf;
            }
            Speeds(points, ups, step, speeds, out float slowest, out int slowAt);
            float finishAt = run_[finishRaw];

            // ---- the root ----
            var root = new GameObject(RootName).transform;
            root.SetParent(run, false);
            var pathGo = new GameObject("RacePath");
            pathGo.transform.SetParent(root, false);
            var path = pathGo.AddComponent<RacePath>();
            path.Bake(points, ups, halves, speeds, step, 0f);

            // the pole: the parked bottom car's place (its nose is the start line)
            Transform bottom = run.Find("Cars/Ride_StairwayBottom");
            float poleAt = bottom != null ? path.Nearest(bottom.position) : Mathf.Min(16f, finishAt * 0.1f);
            if (bottom == null) { log.AppendLine($"{Tag} NOT found: Cars/Ride_StairwayBottom: the pole is {poleAt:F1} along the road"); ok = false; }
            float line = poleAt + LineAhead;
            path.Bake(points, ups, halves, speeds, step, line);
            if (finishAt <= line + 50f) { log.AppendLine($"{Tag} NOT LANDED: the finish ({finishAt:F1}) is not well past the start line ({line:F1})"); Object.DestroyImmediate(root.gameObject); return false; }

            Physics.SyncTransforms();
            int off = 0;
            for (int i = 0; i <= count; i++)
            {
                if (i * step > finishAt) break;   // the run-out lies on the hallway's floor, not on track
                bool found = false;
                foreach (var h in Physics.RaycastAll(points[i] + ups[i] * 1.5f, -ups[i], 3f, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider.transform.IsChildOf(track) && Mathf.Abs(h.distance - 1.5f) <= 0.3f) { found = true; break; }
                if (!found) off++;
            }
            int floorless = 0;
            for (int i = 0; i <= count; i++)
            {
                if (i * step <= finishAt) continue;
                if (!Physics.Raycast(points[i] + Vector3.up * 1.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore)) floorless++;
            }
            int underHouse = 0;
            for (int i = 0; i <= count; i++) if (points[i].y > -28f && points[i].y < -16f) underHouse++;
            log.AppendLine($"{Tag} race path: {count + 1} points {step:F3} apart, {finishAt - line:F1} from the start line ({line:F1}) to the finish ({finishAt:F1}) + {RunOut} run-out; {off} points off the road (raycast; hops and seams may lift a few); {floorless} run-out points with no floor; {underHouse} points in the tunnel's band (y -28..-16, D-0282: the track's own); suggested speed {slowest:F1} at its slowest ({slowAt * step:F0} along)");
            if (off > count / 20) { log.AppendLine($"{Tag} NOT clean: {off} path points found no road under them"); ok = false; }
            if (floorless > 0) { log.AppendLine($"{Tag} NOT clean: {floorless} run-out points past the finish have no floor (shorten RunOut)"); ok = false; }

            // ---- the grid ----
            Transform Place(string name, float along, float across)
            {
                path.Sample(along, out Vector3 at, out Vector3 up, out Vector3 fwd);
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                var go = new GameObject(name).transform;
                go.SetParent(root, false);
                go.SetPositionAndRotation(at + right * across + up * 0.02f, Quaternion.LookRotation(fwd, up));
                return go;
            }
            Transform pole = Place("Pole", poleAt, 0f);
            Transform poleBack = Place("PoleBack", poleAt - PoleBackGap, 0f);
            if (poleAt - PoleBackGap < 6f) log.AppendLine($"{Tag} note: PoleBack is {poleAt - PoleBackGap:F1} along (on or near the start ramp)");
            var layout = roadHalf >= 3.4f ? Wide : Narrow;
            log.AppendLine($"{Tag} grid: pole {poleAt:F1} along at {pole.position}; start line {line:F1}; rivals {(layout == Wide ? "two abreast then one" : "in single file (the road is narrow)")}");

            var carsRoot = new GameObject("Cars").transform; carsRoot.SetParent(root, false);
            var cars = new List<ArcadeCar>(); var slots = new List<Transform>(); var names = new List<string>();
            int rivalCount = Mathf.Min(settings.pieces != null ? settings.pieces.Length : 0, layout.Length);
            for (int i = 0; i < rivalCount; i++)
            {
                string piece = settings.pieces[i];
                string label = settings.names != null && i < settings.names.Length && !string.IsNullOrEmpty(settings.names[i]) ? settings.names[i] : piece;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CarPieces + piece + ".prefab");
                if (asset == null) { log.AppendLine($"{Tag} NOT placed: rival {i + 1}: no {CarPieces}{piece}.prefab"); ok = false; continue; }
                Transform slot = Place("Slot" + (i + 1), poleAt + layout[i].ahead, layout[i].across);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, carsRoot);
                go.name = "Rival_" + label;
                go.transform.SetPositionAndRotation(slot.position, slot.rotation);
                var car = go.GetComponent<ArcadeCar>();
                if (car == null) { log.AppendLine($"{Tag} NOT a car: {piece} has no ArcadeCar"); Object.DestroyImmediate(go); Object.DestroyImmediate(slot.gameObject); ok = false; continue; }
                var seat = go.GetComponent<CarSeat>();
                if (seat != null) seat.enabled = false;   // a rival's car is not for taking
                cars.Add(car); slots.Add(slot); names.Add(label);
                string under = UnderName(slot, track);
                string clash = Clash(go, track);
                log.AppendLine($"{Tag} rival {label} ({piece}) on {slot.name}: {layout[i].ahead:F0} ahead of the pole, {layout[i].across:F1} across, on {under}{(seat != null ? ", seat off" : "")}{(clash != null ? "; NOT clear: touches " + clash : "")}");
                if (clash != null || under == "nothing") ok = false;
            }
            if (cars.Count == 0) { log.AppendLine($"{Tag} NOT LANDED: no rival car could be placed"); Object.DestroyImmediate(root.gameObject); return false; }

            // ---- the lines ----
            int strips = 0;
            if (LineStrip(root, "StartLine", path, line, roadHalf)) strips++;
            if (LineStrip(root, "FinishLine", path, finishAt, roadHalf)) strips++;
            if (strips < 2) { log.AppendLine($"{Tag} NOT made: {2 - strips} chequered strip(s) (no {Strip})"); ok = false; }

            // ---- the race ----
            var rescue = root.gameObject.AddComponent<RaceRescue>();
            rescue.enabled = false;
            var rivals = root.gameObject.AddComponent<StairwayRivals>();
            rivals.Setup(path, cars.ToArray(), slots.ToArray(), names.ToArray(), pole, poleBack, finishAt, rescue, StarId);
            int otherRescues = Object.FindObjectsByType<RaceRescue>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(r => r != rescue);
            log.AppendLine($"{Tag} StairwayRivals wired: {cars.Count} rivals ({string.Join(", ", names)}), finish {finishAt:F1} along; {otherRescues} other RaceRescue(s) in the scene (the spare is used only when none is awake)");

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")}{(saved ? " and saved" : ", NOT SAVED")}. NOT PLAYED.");
            return ok && saved;
        }

        /// <summary>The trailing number of a piece's name (OnRamp_0 -> 0), or -1.</summary>
        private static int Number(string name)
        {
            int u = name.LastIndexOf('_');
            return u >= 0 && int.TryParse(name.Substring(u + 1), out int k) ? k : -1;
        }

        /// <summary>Where a piece's road ends (its middle, on the surface).</summary>
        private static Vector3 PieceEnd(Transform piece)
        {
            MeshFilter mf = piece.GetComponentsInChildren<MeshFilter>().First(f => f.sharedMesh != null);
            Mesh mesh = mf.sharedMesh;
            if (mesh.name.StartsWith("Track_Curve45"))
                return mf.transform.TransformPoint(TrackBender.Bend(Vector3.zero, (mesh.name.Contains("Right") ? 1f : -1f) * 45f, CurveRadiusLocal));
            return mf.transform.TransformPoint(new Vector3(0f, 0f, mesh.bounds.max.z));
        }

        /// <summary>The road's suggested speed at each point, from how tight it bends and how it humps (the ends are not
        /// joined: an open road).</summary>
        private static void Speeds(Vector3[] points, Vector3[] ups, float step, float[] speeds, out float slowest, out int slowAt)
        {
            int count = points.Length;
            var side = new float[count]; var hump = new float[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 before = points[Mathf.Max(0, i - 1)], after = points[Mathf.Min(count - 1, i + 1)];
                if (i == 0 || i == count - 1) continue;
                Vector3 bend = ((after - points[i]).normalized - (points[i] - before).normalized) / step;
                Vector3 right = Vector3.Cross(ups[i], (after - before).normalized);
                side[i] = Vector3.Dot(bend, right); hump[i] = Vector3.Dot(bend, ups[i]);
            }
            slowest = float.MaxValue; slowAt = 0;
            for (int i = 0; i < count; i++)
            {
                float s = 0f, h = 0f; int m = 0;
                for (int k = -Smooth; k <= Smooth; k++) { int q = i + k; if (q < 0 || q >= count) continue; s += side[q]; h += hump[q]; m++; }
                s /= m; h /= m;
                float v = Fastest;
                if (Mathf.Abs(s) > 1e-4f) v = Mathf.Min(v, Mathf.Sqrt(Grip / Mathf.Abs(s)));
                if (Mathf.Abs(h) > 1e-4f) v = Mathf.Min(v, Mathf.Sqrt((h < 0f ? Crest : Hump) / Mathf.Abs(h)));
                speeds[i] = v;
                if (v < slowest) { slowest = v; slowAt = i; }
            }
        }

        /// <summary>The track piece under a place (by name), or "nothing".</summary>
        private static string UnderName(Transform place, Transform track)
        {
            foreach (var h in Physics.RaycastAll(place.position + place.up * 1.5f, -place.up, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.transform.IsChildOf(track))
                {
                    Transform t = h.collider.transform;
                    while (t.parent != null && t.parent != track) t = t.parent;
                    return t.name;
                }
            return "nothing";
        }

        /// <summary>Something solid (not the track, not the car itself) inside the car's box, by name; else null.</summary>
        private static string Clash(GameObject car, Transform track)
        {
            Physics.SyncTransforms();
            Bounds b = new Bounds(car.transform.position, Vector3.zero); bool any = false;
            foreach (var r in car.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return null;
            Vector3 half = b.extents - new Vector3(0.1f, 0f, 0.1f); half.y = Mathf.Max(0.1f, half.y - 0.25f);
            foreach (var c in Physics.OverlapBox(b.center + Vector3.up * 0.25f, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.transform.IsChildOf(car.transform) || c.transform.IsChildOf(track)) continue;
                return c.name;
            }
            return null;
        }

        /// <summary>The pack's chequered strip across the road at <paramref name="along"/>, a hair above it, its long side
        /// the road's width; no colliders, no shadow.</summary>
        private static bool LineStrip(Transform root, string name, RacePath path, float along, float roadHalf)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Strip);
            if (model == null) return false;
            var holder = new GameObject(name).transform;
            holder.SetParent(root, false);
            holder.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var strip = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
            PrefabUtility.UnpackPrefabInstance(strip, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in strip.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var renderers = strip.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Object.DestroyImmediate(holder.gameObject); return false; }
            Bounds b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds);
            bool alongX = b.size.x >= b.size.z;
            float k = 2f * roadHalf / Mathf.Max(0.01f, alongX ? b.size.x : b.size.z);
            strip.transform.localScale *= k;
            b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds);   // measured again at its new size
            strip.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);          // its middle on the holder, its underside at 0
            var turn = new GameObject("Turn").transform;
            turn.SetParent(holder, false);
            strip.transform.SetParent(turn, true);
            if (!alongX) turn.localRotation = Quaternion.Euler(0f, 90f, 0f);   // the long side across the road
            foreach (var r in strip.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            path.Sample(along, out Vector3 at, out Vector3 up, out Vector3 fwd);
            holder.SetPositionAndRotation(at + up * 0.03f, Quaternion.LookRotation(fwd, up));
            return true;
        }

        /// <summary>The run's one star: 'stairway-sprint' renamed (only from the old placeholder), or added if missing.</summary>
        private static void Retitle(string title, StringBuilder log, ref bool ok)
        {
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            if (set == null) { log.AppendLine($"{Tag} NOT: no Resources/ObjectiveSet (the star cannot be awarded)"); ok = false; return; }
            var so = new SerializedObject(set);
            SerializedProperty stars = so.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++)
            {
                SerializedProperty e = stars.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("id").stringValue != StarId) continue;
                SerializedProperty t = e.FindPropertyRelative("title");
                if (t.stringValue == title) { log.AppendLine($"{Tag} star '{StarId}' already \"{title}\""); return; }
                if (t.stringValue != "Stairway sprint" && !string.IsNullOrEmpty(t.stringValue)) { log.AppendLine($"{Tag} star '{StarId}' keeps his title \"{t.stringValue}\""); return; }
                log.AppendLine($"{Tag} star '{StarId}': \"{t.stringValue}\" -> \"{title}\" (one star for the run: first home with the rivals on, under the time with them off)");
                t.stringValue = title;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(set);
                return;
            }
            stars.arraySize++;
            SerializedProperty added = stars.GetArrayElementAtIndex(stars.arraySize - 1);
            added.FindPropertyRelative("id").stringValue = StarId;
            added.FindPropertyRelative("title").stringValue = title;
            added.FindPropertyRelative("room").stringValue = "Downstairs";
            added.FindPropertyRelative("doneWhen").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            log.AppendLine($"{Tag} star '{StarId}' was missing: added \"{title}\" (Downstairs; awarded in code). Stars now {stars.arraySize}.");
        }
    }
}
#endif
