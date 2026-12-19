#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spacing of the mini games (D-0541): makes the places' and the shared feel's settings once, and lists every pair that
    /// stands closer than the places' first distance. Run it before games are landed again, and after.</summary>
    public static class SpacingLander
    {
        [MenuItem("Shift Jam/Mini Games/Check Spacing (D-0541)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Spacing"); if (!l.Open("Spacing Check")) return;
            MiniGamePlaces places = MiniGamePlaces.Load(); if (places == null) { places = ScriptableObject.CreateInstance<MiniGamePlaces>(); AssetDatabase.CreateAsset(places, MiniGamePlaces.Path); l.Say("made " + MiniGamePlaces.Path); }
            var juice = l.Settings<MiniGameJuiceSettings>(MiniGameJuiceSettings.ResourceName); l.Cue(juice, "tick", "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/UI/UI_Hover_v1.wav");
            List<Component> all = GameStops.All(); var close = new List<(float far, string pair)>();
            for (int i = 0; i < all.Count; i++) for (int k = i + 1; k < all.Count; k++)
                {
                    Vector3 a = all[i].transform.position, b = all[k].transform.position; if (Mathf.Abs(a.y - b.y) > 30f) continue;
                    float far = new Vector2(a.x - b.x, a.z - b.z).magnitude; if (far < places.apart[0] - 0.5f) close.Add((far, $"{GameStops.Name(all[i])} / {GameStops.Name(all[k])}"));
                }
            l.Say($"{all.Count} games; {close.Count} pairs closer than {places.apart[0]:F0}, {close.Count(c => c.far < 25f)} closer than 25"); foreach (var c in close.OrderBy(c => c.far)) l.Say($"{c.far:F0} {c.pair}");
            UpstairsLayout u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); if (u != null && Object.FindAnyObjectByType<HouseDoor>() != null) UpstairsLander.Ways(l, u);
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
