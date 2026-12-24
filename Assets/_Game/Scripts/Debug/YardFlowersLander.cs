#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0563, second part: the flower bed planted again, in rows by kind and colour (GroundsFlowerBed), on the grounds as they stand. Its forty
    /// single stems had been invisible since the grounds were made; seen, they looked lost on so much soil. Re-run safe.</summary>
    public static class YardFlowersLander
    {
        [MenuItem("Shift Jam/House/Plant The Flower Bed (D-0563)")]
        public static void Land()
        {
            var l = new MiniGameLanding("YardFlowers"); if (!l.Open("Yard Flowers (made and gone)")) return;
            GaiaYardSettings kit = GroundsBuilder.Kit(); if (kit.bedFlowers.prefabs.Any(p => p != null && p.name.StartsWith("Flower_3"))) { kit.bedFlowers.prefabs = new GameObject[0]; kit.bedFlowers.height = new Vector2(13f, 25f); kit = GroundsBuilder.Kit(); }
            GroundsKit k = GroundsBuilder.Standing(l.Scene); if (!l.Check(k != null && kit.bedFlowers.prefabs.Length >= 12, "the grounds stand, flowers to plant")) { l.Finish(); return; }
            foreach (GroundsLayout.FlowerBed bed in k.layout.flowerBeds) if (bed.flowers == 40) bed.flowers = 138; EditorUtility.SetDirty(k.layout);
            for (int i = 0; i < k.layout.flowerBeds.Length; i++)
            {
                Transform old = k.root.Find("Flower Bed " + (i + 1)); int at = old != null ? old.GetSiblingIndex() : -1; if (old != null) Object.DestroyImmediate(old.gameObject);
                GroundsFlowerBed.Build(k, k.layout.flowerBeds[i], i, new Vector2(330f, -135f)); Transform made = k.root.Find("Flower Bed " + (i + 1)); if (at >= 0) made.SetSiblingIndex(at);
                Rect r = GroundsTerrain.Corners(k.layout.flowerBeds[i].min, k.layout.flowerBeds[i].max); List<Renderer> flowers = made.GetComponentsInChildren<Renderer>().Where(f => f.name.Contains("Flower")).ToList();
                l.Check(flowers.Count >= 100 && flowers.All(f => f.bounds.center.x > r.xMin && f.bounds.center.x < r.xMax && f.bounds.center.z > r.yMin && f.bounds.center.z < r.yMax), $"{flowers.Count} flowers, all in the bed");
                l.Check(flowers.All(f => f.sharedMaterials.All(m => m != null && (!m.HasProperty("_AlphaClip") || m.GetFloat("_AlphaClip") < 0.5f || m.GetColor("_BaseColor").a > 0.9f))), "every one of them can be seen");
            }
            GroundsSolid.Fit(k); foreach (string line in k.log.ToString().Split('\n')) if (line.Trim().Length > 0) l.Say(line.Trim());
            AssetDatabase.SaveAssets(); Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
