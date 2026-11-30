using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// Blends the scene's AtmosphereZones by where the camera on the screen stands (D-0278). It makes itself when a scene
    /// with zones starts. Each frame it finds the winning zone (the highest priority holding GameView.Current) and moves
    /// every zone's share toward 1 for the winner and 0 for the rest over the winner's Blend Seconds (on real time: the
    /// title holds the game's). Only when a share or a dimming changes does it write: the scene's fog, ambient light,
    /// reflections and sky (the profiles weighted by their shares), each zone's lights and volumes (their saved values
    /// times their zone's share), and how far the current view draws. The first frame takes the winner at once.
    /// Ambient dimming (D-0278): a DarkZone asks SetAmbientShare while it darkens; the ambient light and reflections are
    /// the places' blend times the smallest share asked, so the two never fight over the scene's ambient.
    /// </summary>
    public sealed class AtmosphereDirector : MonoBehaviour
    {
        private static AtmosphereDirector _live;
        private static readonly Dictionary<AtmosphereZone, float> Shares = new Dictionary<AtmosphereZone, float>();
        private static readonly Dictionary<Light, float> FullLight = new Dictionary<Light, float>();
        private static readonly Dictionary<Volume, float> FullWeight = new Dictionary<Volume, float>();
        private static readonly Dictionary<Light, float> LightShare = new Dictionary<Light, float>();
        private static readonly Dictionary<Volume, float> VolumeShare = new Dictionary<Volume, float>();
        private static readonly Dictionary<object, float> Dimmers = new Dictionary<object, float>();
        private static readonly List<AtmosphereZone> Gone = new List<AtmosphereZone>();

        private AtmosphereZone _winner;
        private bool _first = true, _dirty, _viewDirty;

        /// <summary>A director is running and the scene has zones: ambient dimming goes through SetAmbientShare.</summary>
        public static bool Active => _live != null && AtmosphereZone.Live.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _live = null;
            Shares.Clear(); FullLight.Clear(); FullWeight.Clear(); LightShare.Clear(); VolumeShare.Clear(); Dimmers.Clear(); Gone.Clear();
        }

        internal static void Ensure()
        {
            if (_live != null) return;
            _live = new GameObject("AtmosphereDirector").AddComponent<AtmosphereDirector>();
        }

        /// <summary><paramref name="owner"/> darkens the ambient light to <paramref name="share"/> (0 to 1) of the places' own.</summary>
        public static void SetAmbientShare(object owner, float share)
        {
            if (owner == null) return;
            share = Mathf.Clamp01(share);
            if (Dimmers.TryGetValue(owner, out float was) && Mathf.Approximately(was, share)) return;
            Dimmers[owner] = share;
            if (_live != null) _live._dirty = true;
        }

        /// <summary><paramref name="owner"/> no longer darkens the ambient light.</summary>
        public static void ClearAmbientShare(object owner)
        {
            if (owner != null && Dimmers.Remove(owner) && _live != null) _live._dirty = true;
        }

        private void OnEnable() => GameView.Changed += OnViewChanged;
        private void OnDisable() => GameView.Changed -= OnViewChanged;
        private void OnDestroy() { if (_live == this) _live = null; }
        private void OnViewChanged(ViewSource now) => _viewDirty = true;

        private void LateUpdate()
        {
            List<AtmosphereZone> zones = AtmosphereZone.Live;
            if (zones.Count == 0) return;
            Camera view = GameView.Current;
            AtmosphereZone winner = null;
            if (view != null)
            {
                Vector3 at = view.transform.position;
                for (int i = 0; i < zones.Count; i++)
                {
                    AtmosphereZone z = zones[i];
                    if (z == null || z.profile == null || !z.Contains(at)) continue;
                    if (winner == null || z.priority > winner.priority) winner = z;
                }
            }
            if (winner == null) winner = _winner;   // no view on the screen: the place stays as it was
            if (winner == null) return;
            _winner = winner;

            bool moved = PruneGone();
            float step = _first ? 1f : Time.unscaledDeltaTime / winner.blendSeconds;
            for (int i = 0; i < zones.Count; i++)
            {
                AtmosphereZone z = zones[i];
                if (z == null) continue;
                bool known = Shares.TryGetValue(z, out float share);
                float next = Mathf.MoveTowards(share, z == winner ? 1f : 0f, step);
                if (!known || next != share) { Shares[z] = next; moved = true; }
            }
            if (moved || _dirty || _first) Apply(view);
            else if (_viewDirty) ApplyView(view);
            _first = false; _dirty = false; _viewDirty = false;
        }

        /// <summary>Drops zones that have gone from the shares; true when any had.</summary>
        private static bool PruneGone()
        {
            if (Shares.Count == AtmosphereZone.Live.Count) return false;
            Gone.Clear();
            foreach (KeyValuePair<AtmosphereZone, float> pair in Shares)
                if (pair.Key == null || !AtmosphereZone.Live.Contains(pair.Key)) Gone.Add(pair.Key);
            foreach (AtmosphereZone z in Gone) Shares.Remove(z);
            return Gone.Count > 0;
        }

        private void Apply(Camera view)
        {
            float total = 0f;
            AtmosphereZone lead = null;
            float leadShare = -1f;
            foreach (KeyValuePair<AtmosphereZone, float> pair in Shares)
            {
                if (pair.Key == null || pair.Key.profile == null) continue;
                total += pair.Value;
                if (pair.Value > leadShare) { leadShare = pair.Value; lead = pair.Key; }
            }
            if (total <= 0f || lead == null) return;

            float density = 0f, start = 0f, end = 0f, fogShare = 0f, ambient = 0f, reflection = 0f, far = 0f;
            Color fogColor = Color.clear, sky = Color.clear, equator = Color.clear, ground = Color.clear;
            LightShare.Clear(); VolumeShare.Clear();
            foreach (KeyValuePair<AtmosphereZone, float> pair in Shares)
            {
                AtmosphereZone z = pair.Key;
                if (z == null || z.profile == null) continue;
                float w = pair.Value / total;
                AtmosphereProfile p = z.profile;
                if (p.fog) { fogShare += w; density += p.fogDensity * w; fogColor += p.fogColor * w; }
                start += p.fogStart * w; end += p.fogEnd * w;
                sky += p.skyColor * w; equator += p.equatorColor * w; ground += p.groundColor * w;
                ambient += p.ambientIntensity * w; reflection += p.reflectionIntensity * w; far += p.viewDistance * w;
                foreach (Light l in z.lights) if (l != null) LightShare[l] = Mathf.Max(LightShare.TryGetValue(l, out float s) ? s : 0f, pair.Value);
                foreach (Volume v in z.volumes) if (v != null) VolumeShare[v] = Mathf.Max(VolumeShare.TryGetValue(v, out float s) ? s : 0f, pair.Value);
            }

            float dim = 1f;
            foreach (KeyValuePair<object, float> d in Dimmers) dim = Mathf.Min(dim, d.Value);

            AtmosphereProfile lp = lead.profile;
            RenderSettings.fog = fogShare > 0f;
            if (fogShare > 0f)
            {
                RenderSettings.fogMode = lp.fog ? lp.fogMode : RenderSettings.fogMode;
                RenderSettings.fogColor = fogColor / fogShare;
                RenderSettings.fogDensity = density;   // the fogless places count as none: it thins as the view leaves the fog
                RenderSettings.fogStartDistance = start;
                RenderSettings.fogEndDistance = end;
            }
            RenderSettings.ambientMode = lp.ambientMode;
            RenderSettings.ambientSkyColor = sky * dim;
            RenderSettings.ambientEquatorColor = equator * dim;
            RenderSettings.ambientGroundColor = ground * dim;
            RenderSettings.ambientIntensity = ambient * dim;
            RenderSettings.reflectionIntensity = reflection * dim;
            if (lp.skybox != null && RenderSettings.skybox != lp.skybox)
            {
                RenderSettings.skybox = lp.skybox;
                if (lp.ambientMode == AmbientMode.Skybox) DynamicGI.UpdateEnvironment();
            }

            foreach (KeyValuePair<Light, float> pair in LightShare)
            {
                if (!FullLight.TryGetValue(pair.Key, out float full)) { full = pair.Key.intensity; FullLight[pair.Key] = full; }
                pair.Key.intensity = full * pair.Value;
            }
            foreach (KeyValuePair<Volume, float> pair in VolumeShare)
            {
                if (!FullWeight.TryGetValue(pair.Key, out float full)) { full = pair.Key.weight; FullWeight[pair.Key] = full; }
                pair.Key.weight = full * pair.Value;
            }
            _far = far;
            ApplyView(view);
        }

        private float _far = -1f;

        /// <summary>How far the view on the screen draws: the places' blend (a title or a view that has just come on takes it).</summary>
        private void ApplyView(Camera view)
        {
            if (view != null && _far > 0f && !Mathf.Approximately(view.farClipPlane, _far)) view.farClipPlane = _far;
        }
    }
}
