#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0293, lands the breadcrumb coins into the open scene from Data/CollectibleTrails. Menu: Shift Jam > Collectibles >
    /// Land Coins; marked changed, not saved. Each zone's coins hang under one parent of their own,
    /// "Environment/Zones/&lt;zone&gt;/Coins (D-0293)", made again from nothing each run (every such parent is deleted
    /// first, in every zone), so landing twice gives the same coins. It touches nothing else in the scene.
    /// Each trail's coins go evenly between its waypoints (an object's path, or "x,y,z"); each one is dropped straight down
    /// from a little above its spot onto whatever solid is under it and lifted the trail's Lift above that. A spot with no
    /// ground close under it (a gap, a pit, off an edge) or whose coin would sit inside something is skipped and reported.
    /// It also makes the two assets when they are missing: Resources/CollectibleSettings (filling only an empty model or
    /// sound, never what he set) and Data/CollectibleTrails (with a starter set of trails, written only that first time).
    /// </summary>
    public static class CollectibleBuilder
    {
        private const string Tag = "[Coins]";
        public const string ParentName = "Coins (D-0293)";
        private const int IgnoreRaycastLayer = 2;

        [MenuItem("Shift Jam/Collectibles/Land Coins")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} NOT landed: stop Play first.";
            if (!scene.IsValid() || !scene.isLoaded) return $"{Tag} NOT landed: no open scene.";
            CollectibleSettings settings = Settings(b);
            CollectibleTrails trails = Trails(b);
            AssetDatabase.SaveAssets();
            Transform zones = Objectives.Resolve(scene, CollectibleTrails.ZonesRoot);
            if (zones == null) { b.AppendLine($"{Tag} NOT landed: no {CollectibleTrails.ZonesRoot} in {scene.name}."); return b.ToString(); }

            // Last run's coins, in every zone (a trail that moved zone or was deleted leaves nothing behind).
            int removed = 0;
            foreach (Transform zone in zones)
            {
                Transform old;
                while ((old = zone.Find(ParentName)) != null) { Object.DestroyImmediate(old.gameObject); removed++; }
            }
            Physics.SyncTransforms();

            var names = new HashSet<string>();
            var parents = new Dictionary<Transform, Transform>();
            var perZone = new SortedDictionary<string, int>();
            int placedAll = 0, skippedAll = 0, trailsLanded = 0;
            foreach (CollectibleTrails.Trail t in trails.trails)
            {
                if (t == null) continue;
                string name = Clean(t.name);
                if (name.Length == 0) { b.AppendLine($"{Tag} SKIPPED a trail with no name."); continue; }
                if (!names.Add(name)) { b.AppendLine($"{Tag} SKIPPED '{name}': another trail has that name (their coins would share save names)."); continue; }
                Transform zone = string.IsNullOrWhiteSpace(t.zone) ? null : zones.Find(t.zone.Trim());
                if (zone == null) { b.AppendLine($"{Tag} SKIPPED '{name}': no zone '{t.zone}' under {CollectibleTrails.ZonesRoot}."); continue; }
                if (t.waypoints == null || t.waypoints.Length == 0) { b.AppendLine($"{Tag} SKIPPED '{name}': no waypoints."); continue; }

                var points = new List<Vector3>();
                string missing = null;
                foreach (string w in t.waypoints)
                {
                    if (!Waypoint(scene, w, out Vector3 p)) { missing = w; break; }
                    points.Add(p);
                }
                if (missing != null) { b.AppendLine($"{Tag} SKIPPED '{name}': waypoint '{missing}' is neither \"x,y,z\" nor an object in {scene.name}."); continue; }

                if (!parents.TryGetValue(zone, out Transform parent))
                {
                    parent = new GameObject(ParentName).transform;
                    parent.SetParent(zone, false);
                    parents[zone] = parent;
                }

                float size = Mathf.Max(0.05f, t.size);
                List<Vector3> spots = Spots(points, Mathf.Max(1, t.perSegment), t.loop);
                var skips = new List<string>();
                int placed = 0;
                for (int i = 0; i < spots.Count; i++)
                {
                    if (!Drop(spots[i], size, t.lift, out Vector3 at, out string why))
                    {
                        skips.Add($"#{i} at ({spots[i].x:0.#}, {spots[i].y:0.#}, {spots[i].z:0.#}): {why}");
                        continue;
                    }
                    var go = new GameObject($"Coin {name} {i:00}") { layer = IgnoreRaycastLayer };
                    go.transform.SetParent(parent, false);
                    go.transform.position = at;
                    go.AddComponent<Collectible>().Setup(name, i, size);
                    placed++;
                }
                trailsLanded++;
                placedAll += placed; skippedAll += skips.Count;
                perZone.TryGetValue(zone.name, out int inZone);
                perZone[zone.name] = inZone + placed;
                b.AppendLine($"{Tag} {name} ({zone.name}, size {size:0.##}): {placed} / {spots.Count} coins" + (skips.Count > 0 ? $", {skips.Count} skipped:" : "."));
                foreach (string s in skips) b.AppendLine("      " + s);
            }

            var zoneLine = new StringBuilder();
            foreach (KeyValuePair<string, int> z in perZone) zoneLine.Append(zoneLine.Length > 0 ? ", " : "").Append(z.Key).Append(' ').Append(z.Value);
            b.AppendLine($"{Tag} LANDED {placedAll} coins from {trailsLanded} trails ({zoneLine}); {skippedAll} spots skipped; {removed} old '{ParentName}' parents removed. Model: {(settings.model != null ? settings.model.name : "none (plain discs)")}. Scene marked changed, NOT saved.");
            EditorSceneManager.MarkSceneDirty(scene);
            return b.ToString();
        }

        // ------------------------------------------------------------------ placing

        /// <summary>The coin spots: <paramref name="per"/> evenly from each waypoint to the next (the first on the waypoint),
        /// then the last waypoint (a loop of three or more runs back to the first instead).</summary>
        private static List<Vector3> Spots(List<Vector3> points, int per, bool loop)
        {
            var spots = new List<Vector3>();
            if (points.Count == 1) { spots.Add(points[0]); return spots; }
            bool ring = loop && points.Count >= 3;
            int segments = ring ? points.Count : points.Count - 1;
            for (int s = 0; s < segments; s++)
            {
                Vector3 a = points[s], c = points[(s + 1) % points.Count];
                for (int j = 0; j < per; j++) spots.Add(Vector3.Lerp(a, c, j / (float)per));
            }
            if (!ring) spots.Add(points[points.Count - 1]);
            return spots;
        }

        /// <summary>Drops a coin from a little over <paramref name="spot"/> onto the first solid under it (not a trigger, not a
        /// car guard, not a player) and lifts it <paramref name="lift"/>. False, with why, when there is no ground within a
        /// few coin sizes under the spot, or the coin would sit inside something.</summary>
        private static bool Drop(Vector3 spot, float size, float lift, out Vector3 at, out string why)
        {
            at = spot; why = null;
            if (lift <= 0f) lift = size * 0.75f;
            float above = Mathf.Max(size * 3f, lift + size);   // start this far over the spot (clear of the floor it is on)
            float below = Mathf.Max(size * 4f, 3f);            // the ground may be this far under the spot
            int mask = Layers.Seen(Physics.DefaultRaycastLayers);
            Vector3 from = spot + Vector3.up * above;
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, above + below, mask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            bool found = false;
            RaycastHit ground = default;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<Shifter>() != null) continue;   // a player standing in the scene
                ground = h; found = true; break;
            }
            if (!found) { why = $"no ground within {below:0.#} under it (a gap, a pit or off an edge)"; return false; }
            at = ground.point + Vector3.up * lift;
            float r = Mathf.Min(size * 0.35f, lift * 0.8f);
            foreach (Collider c in Physics.OverlapSphere(at, r, mask, QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<Shifter>() != null) continue;
                why = $"it would sit inside '{c.name}' (landed on '{ground.collider.name}')";
                return false;
            }
            return true;
        }

        /// <summary>A waypoint: "x,y,z" (dots for decimals), else an object's path in the scene (Objectives.Resolve).</summary>
        private static bool Waypoint(Scene scene, string w, out Vector3 p)
        {
            p = default;
            if (string.IsNullOrWhiteSpace(w)) return false;
            string[] parts = w.Split(',');
            if (parts.Length == 3
                && float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                && float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                && float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
            {
                p = new Vector3(x, y, z);
                return true;
            }
            Transform t = Objectives.Resolve(scene, w);
            if (t == null) return false;
            p = t.position;
            return true;
        }

        /// <summary>A trail's name made safe for the save's seen list (no '|' or ':'): letters, numbers, _ and - only.</summary>
        private static string Clean(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            var s = new StringBuilder();
            foreach (char ch in name.Trim()) s.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
            return s.ToString();
        }

        // ------------------------------------------------------------------ the assets

        /// <summary>Resources/CollectibleSettings, made when missing; an empty model or sound is filled, nothing else.</summary>
        private static CollectibleSettings Settings(StringBuilder b)
        {
            var s = AssetDatabase.LoadAssetAtPath<CollectibleSettings>(CollectibleSettings.AssetPath);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<CollectibleSettings>();
                AssetDatabase.CreateAsset(s, CollectibleSettings.AssetPath);
                b.AppendLine($"{Tag} made {CollectibleSettings.AssetPath}.");
            }
            bool changed = false;
            if (s.model == null)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(CollectibleSettings.ModelPath);
                if (model != null) { s.model = model; changed = true; b.AppendLine($"{Tag} model: {CollectibleSettings.ModelPath}."); }
                else b.AppendLine($"{Tag} NO MODEL: nothing at {CollectibleSettings.ModelPath}; the coins show as plain gold discs until Model is set.");
            }
            if (s.pickupSound.clip == null)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(CollectibleSettings.SoundPath);
                if (clip != null)
                {
                    CourseSounds.Cue cue = s.pickupSound;
                    cue.clip = clip;
                    if (cue.volume <= 0f) cue.volume = 0.6f;
                    s.pickupSound = cue;
                    changed = true;
                    b.AppendLine($"{Tag} pickup sound: {CollectibleSettings.SoundPath}.");
                }
                else b.AppendLine($"{Tag} no clip at {CollectibleSettings.SoundPath}: coins play the UI's {s.fallbackSound} sound.");
            }
            if (changed) EditorUtility.SetDirty(s);
            return s;
        }

        /// <summary>Data/CollectibleTrails; made with the starter trails when missing (and only then).</summary>
        private static CollectibleTrails Trails(StringBuilder b)
        {
            var t = AssetDatabase.LoadAssetAtPath<CollectibleTrails>(CollectibleTrails.AssetPath);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<CollectibleTrails>();
            t.trails = Starter();
            AssetDatabase.CreateAsset(t, CollectibleTrails.AssetPath);
            b.AppendLine($"{Tag} made {CollectibleTrails.AssetPath} with {t.trails.Length} starter trails.");
            return t;
        }

        private const string Bedroom = "Environment/Zones/R1_Bedroom/";
        private const string Hall = "Environment/Zones/R2_FlatzoneHallway/";
        private const string Playroom = "Environment/Zones/R3_Playroom/";
        private const string Garden = "Environment/Zones/R0_Outside/Garden Gameplay/";

        /// <summary>The first set (30 Nov), densest in the garden. The garden's spots follow the stone paths of
        /// Data/Garden/GroundsLayout (its x, z; y -140 is a little over the garden's ground at about -160). Several are
        /// guesses from the scene file, to tune by eye: see NOTES.md.</summary>
        private static CollectibleTrails.Trail[] Starter() => new[]
        {
            // The garden (kid size): the stone path from the landing past the pond to the back gate (the critical path),
            // the long loop path round the whole garden (it ends near the trampoline, the way home), the picnic tables
            // and the playground's edge.
            T("garden_main", "R0_Outside", 8, 8f, 12f, false,
                Garden + "CP_landing", Garden + "CP_pond", Garden + "CP_fence", Garden + "CP_gate"),
            T("garden_loop", "R0_Outside", 5, 8f, 12f, false,
                "905,-140,100", "910,-140,-200", "920,-140,-560", "700,-140,-660", "500,-140,-660", "300,-140,-660",
                "110,-140,-680", "-80,-140,-700", "-230,-140,-400", "-230,-140,-75", "-230,-140,250", "-112,-140,290",
                "150,-140,200", "330,-140,165"),
            T("garden_picnic", "R0_Outside", 4, 8f, 12f, false, "360,-130,-587", "599,-130,-587"),
            T("garden_playground", "R0_Outside", 6, 8f, 12f, false, "-45,-140,-455", "270,-140,-455"),

            // The bedroom: the toy's way from the books to the toy door; a kid lap past the shelf.
            T("bedroom_toy", "R1_Bedroom", 6, 1.0f, 1.5f, false, "35,0,-2", "28,0,-60", "-15,0,-112"),
            T("bedroom_kid", "R1_Bedroom", 5, 6f, 8f, false, "-30,0,30", "-95,0,0", "-60,0,-70"),

            // The Flat Zone hallway (toy): checkpoint to checkpoint after the first hop (its gaps are skipped by the drop).
            T("hallway_run", "R2_FlatzoneHallway", 4, 1.2f, 1.5f, false,
                Hall + "CP_afterHop", Hall + "CP_beforeSprint", Hall + "CP_afterSprint", Hall + "CP_darts",
                Hall + "CP_afterSoldier", Hall + "CP_charge", Hall + "CP_afterBridge", Hall + "CP_tall"),

            // The playroom: the toy's way in from the hallway toward the fort; the kid's walk to the table.
            T("playroom_toy", "R3_Playroom", 7, 1.2f, 1.5f, false, Playroom + "BackToHallway", "400,0,-120", "520,0,-100"),
            T("playroom_kid", "R3_Playroom", 6, 6f, 8f, false, "570,0,-15", Playroom + "CP_table"),

            // Downstairs: a little ring inside the blanket fort, round its reading rug (a side spot).
            T("fort_ring", "Downstairs", 3, 1.0f, 1.5f, true, "352,-160,-185", "365,-160,-172", "378,-160,-185", "365,-160,-198"),
        };

        private static CollectibleTrails.Trail T(string name, string zone, int per, float lift, float size, bool loop, params string[] waypoints) =>
            new CollectibleTrails.Trail { name = name, zone = zone, perSegment = per, lift = lift, size = size, loop = loop, waypoints = waypoints };
    }
}
#endif
