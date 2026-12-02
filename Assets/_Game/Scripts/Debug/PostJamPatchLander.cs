#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0389, the first fixes after the jam closed (Game Off's FAQ: "Once voting begins, please avoid changing the game,
    /// except for critical bug fixes"). His play of the v25 build:
    /// - "turning into the center area of the house, drops me in to the kitchen area": the house shell's roofs (D-0279)
    ///   were drawn only. A player on the roof stood on the rooms' own ceilings and fell in wherever the room below had no
    ///   solid one. The Roofs part gets a mesh collider (HouseShellSettings > Roofs Solid; the builder does the same on its
    ///   next run), and the roof is probed on a grid before and after: how many spots had nothing solid under them.
    /// - "the raceway isnt fully smoothed out on the upstairs run": D-0311 filled the seams that dip and listed six crests it
    ///   could not (a fairing can only fill). Here each run of crests gets an invisible ribbon over it: the road's own line
    ///   averaged over Crest Window, lifted just clear of the crest, rising from the road and settling back onto it over
    ///   Crest Run In. The sharpest bend before and after is in the report (measured, not judged by eye).
    /// - "i dont like that the SHIFT letters are tied to that gate": the bedside book run no longer waits for the bedroom's
    ///   gate (BedsideBookRun > Wait For Bedroom Gate, off), and the nest's line no longer says it opens the run.
    /// Re-run safe (its ribbons are made again; the collider is added once). Shift Jam > Polish > Land Post-Jam Patch (D-0389).
    /// </summary>
    public static class PostJamPatchLander
    {
        private const string Tag = "[PostJam]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string CrestRoot = "Stairway crests (D-0389)";
        private const string MeshFolder = "Assets/_Game/Art/WorldPass";
        private static bool _failed;

        [MenuItem("Shift Jam/Polish/Land Post-Jam Patch (D-0389)")]
        public static void LandMenu() => Debug.Log(Land());

        /// <summary>Headless: -executeMethod ShiftJam.PostJamPatchLander.RunBatch</summary>
        public static void RunBatch()
        {
            string report = Land();
            Debug.Log(report);
            EditorApplication.Exit(_failed ? 1 : 0);
        }

        public static string Land()
        {
            _failed = false;
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes: nothing done.";
            Physics.SyncTransforms();
            Roofs(scene, log);
            Crests(scene, log);
            Words(log);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(_failed ? "LANDED WITH GAPS" : "LANDED")} and saved.");
            return log.ToString();
        }

        // ---------------------------------------------------------------------------------------------- the roofs

        private static void Roofs(Scene scene, StringBuilder log)
        {
            var s = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            Transform house = s != null ? Objectives.Resolve(scene, s.houseRoot) : null;
            Transform roofs = house != null ? house.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Roofs" && t.parent != null && t.parent.name.StartsWith("House Shell")) : null;
            var mf = roofs != null ? roofs.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) { log.AppendLine($"{Tag} NOT: no House Shell / Roofs mesh in Greybox."); _failed = true; return; }
            var mc = roofs.GetComponent<MeshCollider>();
            bool had = mc != null;
            if (mc == null) mc = roofs.gameObject.AddComponent<MeshCollider>();
            if (mc.sharedMesh == null) mc.sharedMesh = mf.sharedMesh;   // D-0390: the collider's mesh is HouseShellBuilder.SolidRoofs' to set (open under the trapdoor)
            mc.enabled = true;
            Physics.SyncTransforms();

            // every spot of roof on a grid: what solid thing lay under it before the roof itself was solid?
            Bounds b = mf.GetComponent<Renderer>().bounds;
            const float step = 8f, deep = 6f;
            int spots = 0, bare = 0; var samples = new List<string>();
            for (float x = b.min.x + step * 0.5f; x < b.max.x; x += step)
                for (float z = b.min.z + step * 0.5f; z < b.max.z; z += step)
                {
                    if (!mc.Raycast(new Ray(new Vector3(x, b.max.y + 5f, z), Vector3.down), out RaycastHit top, b.size.y + 10f)) continue;
                    spots++;
                    bool held = false;
                    foreach (RaycastHit h in Physics.RaycastAll(top.point + Vector3.up * 0.5f, Vector3.down, deep, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        if (h.collider != mc) { held = true; break; }
                    if (held) continue;
                    bare++;
                    if (samples.Count < 8) samples.Add($"({x:F0}, {top.point.y:F0}, {z:F0})");
                }
            if (s != null && !s.roofsSolid) { mc.enabled = false; log.AppendLine($"{Tag} roofs: Roofs Solid is OFF in HouseShellSettings: the collider is there but switched off."); }
            EditorUtility.SetDirty(roofs.gameObject);
            log.AppendLine($"{Tag} roofs: {(had ? "already solid" : "made solid (a mesh collider on House Shell / Roofs)")}; {spots} roof spots probed every {step}, {bare} had nothing solid within {deep} under them before (he fell through there){(samples.Count > 0 ? ": " + string.Join(" ", samples) + (bare > samples.Count ? " ..." : "") : "")}.");
        }

        // ---------------------------------------------------------------------------------------------- the crests

        private sealed class Leg { public Transform Piece; public Vector3 Entry, Exit, Forward; public float Width; public bool Straight; }

        private static void Crests(Scene scene, StringBuilder log)
        {
            WorldPassSettings s = AssetDatabase.FindAssets("t:WorldPassSettings").Select(g => AssetDatabase.LoadAssetAtPath<WorldPassSettings>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(a => a != null);
            if (s == null) { log.AppendLine($"{Tag} NOT: no WorldPassSettings asset."); _failed = true; return; }
            Transform run = Objectives.Resolve(scene, "Environment/Zones/Downstairs/StairwayRun (D-0265)");
            Transform track = run != null ? run.Find("Track") : null;
            if (track == null) { log.AppendLine($"{Tag} NOT: no StairwayRun (D-0265)/Track."); _failed = true; return; }
            Transform old = run.Find(CrestRoot);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (!s.smoothCrests) { log.AppendLine($"{Tag} crests: Smooth Crests is off: none laid."); return; }
            Physics.SyncTransforms();
            int guard = LayerMask.NameToLayer(Layers.CarGuardName);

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
                if (!Road(entryHigh + Vector3.up * 2f, track, guard, out Vector3 ea) || !Road(exitHigh + Vector3.up * 2f, track, guard, out Vector3 eb)) continue;
                legs.Add(new Leg { Piece = p, Entry = ea, Exit = eb, Forward = (eb - ea).normalized, Width = Mathf.Abs(lb.size.x * mt.lossyScale.x), Straight = straight });
            }

            // the seams that crest (D-0311's own test), then runs of neighbouring ones
            var crest = new bool[Mathf.Max(0, legs.Count - 1)];
            for (int i = 0; i + 1 < legs.Count; i++)
            {
                Leg a = legs[i], b = legs[i + 1];
                if (!a.Straight || !b.Straight || Vector3.Distance(a.Exit, b.Entry) > 1.5f) continue;
                float reachA = Mathf.Min(s.fairReach, Vector3.Distance(a.Entry, a.Exit) * 0.45f), reachB = Mathf.Min(s.fairReach, Vector3.Distance(b.Entry, b.Exit) * 0.45f);
                if (!Road(a.Exit - a.Forward * reachA + Vector3.up * 3f, track, guard, out Vector3 pa)) continue;
                if (!Road(b.Entry + b.Forward * reachB + Vector3.up * 3f, track, guard, out Vector3 pb)) continue;
                if (!Road((a.Exit + b.Entry) * 0.5f + Vector3.up * 3f, track, guard, out Vector3 ps)) continue;
                float along = Vector3.Distance(pa, ps) / Mathf.Max(0.01f, Vector3.Distance(pa, ps) + Vector3.Distance(ps, pb));
                crest[i] = Mathf.Lerp(pa.y, pb.y, along) - ps.y < -s.fairMinDip;
            }

            Transform root = new GameObject(CrestRoot).transform;
            root.SetParent(run, false);
            int laid = 0;
            for (int i = 0; i < crest.Length; i++)
            {
                if (!crest[i]) continue;
                int last = i;
                while (last + 1 < crest.Length && crest[last + 1]) last++;
                if (Ribbon(s, root, track, guard, legs, i, last, laid + 1, log)) laid++;
                i = last;
            }
            log.AppendLine($"{Tag} crests: {crest.Count(c => c)} cresting seams in {laid} run(s), each under one smooth ribbon (window {s.crestWindow}, run-in {s.crestRunIn}).");
        }

        /// <summary>One ribbon over the crests at seams <paramref name="first"/>..<paramref name="last"/> (seam i lies between
        /// legs i and i + 1).</summary>
        private static bool Ribbon(WorldPassSettings s, Transform root, Transform track, int guard, List<Leg> legs, int first, int last, int number, StringBuilder log)
        {
            Leg a = legs[first], b = legs[last + 1];
            // the line the crests lie on (level), measured from the first crest's seam
            Vector3 origin = a.Exit;
            Vector3 flat = Level(b.Exit - a.Entry);
            if (flat.magnitude < 1f) return false;
            Vector3 u = flat.normalized, side = Vector3.Cross(Vector3.up, u);
            float Along(Vector3 p) => Vector3.Dot(Level(p - origin), u);
            float Aside(Vector3 p) => Mathf.Abs(Vector3.Dot(Level(p - origin), side));
            // it must reach Run In + half a Window past the outer crests: over the neighbouring pieces too, while they are
            // straight, joined and on the same line (a ribbon is straight in plan). The stairs' top piece alone was too
            // short: the ribbon had settled back onto the road before the last crest.
            float needed = s.crestRunIn + s.crestWindow * 0.5f;
            int lo = first, hi = last + 1;
            while (-Along(legs[lo].Entry) < needed && lo > 0 && legs[lo - 1].Straight && Vector3.Distance(legs[lo - 1].Exit, legs[lo].Entry) < 1.5f && Aside(legs[lo - 1].Entry) < 0.75f) lo--;
            float seams = Along(b.Entry);
            while (Along(legs[hi].Exit) - seams < needed && hi + 1 < legs.Count && legs[hi + 1].Straight && Vector3.Distance(legs[hi].Exit, legs[hi + 1].Entry) < 1.5f && Aside(legs[hi + 1].Exit) < 0.75f) hi++;
            for (int k = lo; k <= hi; k++)
                if (Aside(legs[k].Entry) > 0.75f || Aside(legs[k].Exit) > 0.75f)
                { log.AppendLine($"{Tag} NOT ribbon {number}: {legs[k].Piece.name} is off the line from {a.Piece.name} to {b.Piece.name}."); _failed = true; return false; }
            float s0 = Mathf.Max(-needed, Along(legs[lo].Entry) + 0.3f), s1 = Mathf.Min(seams + needed, Along(legs[hi].Exit) - 0.3f);
            float length = s1 - s0;
            if (length < 2f) return false;
            Vector3 from = origin + u * s0;
            // the pieces' own ends, in order along the line: where to look for the road from (a little over it)
            var knots = new List<Vector2>();
            for (int k = lo; k <= hi; k++) { knots.Add(new Vector2(Along(legs[k].Entry), legs[k].Entry.y)); knots.Add(new Vector2(Along(legs[k].Exit), legs[k].Exit.y)); }
            knots.Sort((p, q) => p.x.CompareTo(q.x));
            float Near(float d)
            {
                if (d <= knots[0].x) return knots[0].y;
                for (int k = 0; k + 1 < knots.Count; k++)
                    if (d <= knots[k + 1].x) return Mathf.Lerp(knots[k].y, knots[k + 1].y, Mathf.InverseLerp(knots[k].x, knots[k + 1].x, d));
                return knots[knots.Count - 1].y;
            }
            int n = Mathf.Max(8, Mathf.CeilToInt(length / s.crestStep)) + 1;
            float ds = length / (n - 1);
            var y = new float[n];
            for (int k = 0; k < n; k++)
            {
                Vector3 p = from + u * (ds * k);
                if (!Road(new Vector3(p.x, Near(s0 + ds * k) + 4f, p.z), track, guard, out Vector3 hit)) { log.AppendLine($"{Tag} NOT ribbon {number}: no road under {p} ({a.Piece.name}..{b.Piece.name})."); _failed = true; return false; }
                y[k] = hit.y;
            }
            // the road's line averaged twice over half the window (a soft bell), lifted clear of the crest, eased in and out
            float[] ys = Average(Average(y, s.crestWindow * 0.5f / ds), s.crestWindow * 0.5f / ds);
            float lift = 0f;
            for (int k = 0; k < n; k++) lift = Mathf.Max(lift, y[k] - ys[k]);
            lift += s.crestMargin;
            var top = new float[n];
            for (int k = 0; k < n; k++)
            {
                float d = ds * k;
                float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / s.crestRunIn)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((length - d) / s.crestRunIn));
                top[k] = Mathf.Max(ys[k] + lift * ease, y[k] - 0.02f);   // never above the road without need; just under it where it has none
            }
            var ride = new float[n];
            for (int k = 0; k < n; k++) ride[k] = Mathf.Max(y[k], top[k]);

            float narrowest = float.MaxValue;
            for (int k = lo; k <= hi; k++) narrowest = Mathf.Min(narrowest, legs[k].Width);
            float half = narrowest * 0.4f;
            var verts = new Vector3[n * 2]; var tris = new int[(n - 1) * 6];
            for (int k = 0; k < n; k++)
            {
                Vector3 c = from + u * (ds * k); c.y = top[k];
                verts[k * 2] = c - side * half; verts[k * 2 + 1] = c + side * half;
            }
            for (int k = 0; k < n - 1; k++)
            {
                int v = k * 2, t = k * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = $"StairwayCrest_{number}" };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f) { System.Array.Reverse(tris); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); }   // faces up, whichever way the track runs
            string path = $"{MeshFolder}/StairwayCrest_{number}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) AssetDatabase.CreateAsset(mesh, path);
            else { saved.Clear(); EditorUtility.CopySerialized(mesh, saved); }
            AssetDatabase.SaveAssets();
            mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            var go = new GameObject($"Crest ribbon {number} ({a.Piece.name}..{b.Piece.name})");
            go.transform.SetParent(root, true);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = new Vector3(1f / root.lossyScale.x, 1f / root.lossyScale.y, 1f / root.lossyScale.z);
            go.layer = a.Piece.gameObject.layer;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            if (a.Piece.GetComponentInParent<StickyTrack>() != null || b.Piece.GetComponentInParent<StickyTrack>() != null) go.AddComponent<StickyTrack>();
            log.AppendLine($"{Tag} ribbon {number}: {legs[lo].Piece.name}..{legs[hi].Piece.name} (crests {a.Piece.name}..{b.Piece.name}), {length:F1} long, {half * 2f:F1} wide, at most {lift:F2} over the road; the sharpest bend {Sharpest(y, ds):F1} deg -> {Sharpest(ride, ds):F1} deg (per {ds:F2} of road).");
            log.AppendLine($"{Tag}   ribbon {number} bends before: {Bends(y, ds, from, u)}");
            log.AppendLine($"{Tag}   ribbon {number} bends after:  {Bends(ride, ds, from, u)}");
            return true;
        }

        private static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>A moving average over <paramref name="halfSamples"/> each way (the ends average what there is).</summary>
        private static float[] Average(float[] v, float halfSamples)
        {
            int h = Mathf.Max(1, Mathf.RoundToInt(halfSamples)), n = v.Length;
            var o = new float[n];
            for (int k = 0; k < n; k++)
            {
                // past the ends the road is carried on along its own slope, so the ends are not pulled flat
                float sum = 0f; int count = 0;
                for (int j = k - h; j <= k + h; j++)
                {
                    float val = j < 0 ? v[0] + (v[1] - v[0]) * j : j >= n ? v[n - 1] + (v[n - 1] - v[n - 2]) * (j - n + 1) : v[j];
                    sum += val; count++;
                }
                o[k] = sum / count;
            }
            return o;
        }

        /// <summary>The four sharpest bends: where (along the line) and how much; + is a dip (the road turns up), - a crest.</summary>
        private static string Bends(float[] v, float ds, Vector3 from, Vector3 u)
        {
            var all = new List<(float deg, int k)>();
            for (int k = 1; k + 1 < v.Length; k++)
                all.Add(((Mathf.Atan2(v[k + 1] - v[k], ds) - Mathf.Atan2(v[k] - v[k - 1], ds)) * Mathf.Rad2Deg, k));
            return string.Join("  ", all.OrderByDescending(e => Mathf.Abs(e.deg)).Take(4).Select(e => { Vector3 p = from + u * (ds * e.k); return $"{e.deg:+0.0;-0.0} deg at ({p.x:F1}, {v[e.k]:F1}, {p.z:F1})"; }));
        }

        /// <summary>The largest change of slope between neighbouring steps, degrees.</summary>
        private static float Sharpest(float[] v, float ds)
        {
            float worst = 0f;
            for (int k = 1; k + 1 < v.Length; k++)
            {
                float a0 = Mathf.Atan2(v[k] - v[k - 1], ds), a1 = Mathf.Atan2(v[k + 1] - v[k], ds);
                worst = Mathf.Max(worst, Mathf.Abs(a1 - a0) * Mathf.Rad2Deg);
            }
            return worst;
        }

        /// <summary>The road under a point: the nearest of the track's own colliders (not a car guard).</summary>
        private static bool Road(Vector3 from, Transform track, int guard, out Vector3 point)
        {
            point = from;
            float best = float.MaxValue; bool found = false;
            foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!h.collider.transform.IsChildOf(track) || h.collider.gameObject.layer == guard) continue;
                if (h.distance < best) { best = h.distance; point = h.point; found = true; }
            }
            return found;
        }

        // ---------------------------------------------------------------------------------------------- the words

        private static void Words(StringBuilder log)
        {
            foreach (MonsterNest nest in Object.FindObjectsByType<MonsterNest>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(nest);
                SerializedProperty line = so.FindProperty("sleepLine");
                if (line == null || !line.stringValue.Contains("book run")) continue;
                line.stringValue = "The light got them all!";
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"{Tag} the nest's sleep line no longer says the book run opens (the run is open from the start now).");
            }
            foreach (BedsideBookRun bookRun in Object.FindObjectsByType<BedsideBookRun>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(bookRun);
                SerializedProperty wait = so.FindProperty("waitForBedroomGate");
                if (wait == null) continue;
                wait.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine($"{Tag} the bedside book run: Wait For Bedroom Gate off (its rifts and letters are there from the start).");
            }
        }
    }
}
#endif
