#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0556, D-0557: the size locks' asset, the helicopter's foam guns, and what can be shot to pieces (the parked helicopter
    /// and tanks). Everything goes onto the games as they stand. Re-run safe.</summary>
    public static class VehicleLander
    {
        private const string Combat = "Assets/_Game/Prefabs/Combat/", Guns = "Assets/_Game/Prefabs/Weapons/";

        [MenuItem("Shift Jam/Mini Games/Land Vehicles And Size Locks (D-0557)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Vehicles"); if (!l.Open("Vehicles (made and gone)")) return;
            SizeLocks locks = l.Settings<SizeLocks>(SizeLocks.ResourceName);
            foreach (string g in locks.toy.Concat(locks.lifeSize))
            {
                GameObject root = l.Scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith(g + " (D-")); if (!l.Check(root != null, g + " is in the scene")) continue;
                ShiftSize size = locks.toy.Contains(g) ? ShiftSize.Toy : ShiftSize.Kid; Component spot = GameStops.All().FirstOrDefault(c => c.transform.root == root.transform);
                l.Check(spot != null && GameStops.Stand(spot, size, size == ShiftSize.Toy ? 1f : 35f, root.transform, out _, out _), $"{g}: {(size == ShiftSize.Toy ? "the toy" : "life size")} can stand there");
            }

            // the missile: the launcher's round with a big foam dart for a body
            var dart = AssetDatabase.LoadAssetAtPath<GameObject>(Combat + "FoamDart.prefab"); const string path = Combat + "FoamMissile.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                GameObject m = PrefabUtility.LoadPrefabContents(Combat + "LauncherShell.prefab"); m.name = "FoamMissile";
                foreach (MeshRenderer r in m.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
                Transform shape = dart.GetComponentsInChildren<Transform>(true).First(t => t.name == "Shape"); GameObject look = Object.Instantiate(shape.gameObject, m.transform); look.name = "Missile"; look.transform.localPosition = Vector3.zero; look.transform.localRotation = shape.localRotation; look.transform.localScale = shape.localScale * 2.6f;
                PrefabUtility.SaveAsPrefabAsset(m, path); PrefabUtility.UnloadPrefabContents(m); l.Say("made " + path);
            }
            var s = l.Settings<FlightSettings>(FlightSettings.ResourceName); var fresh = ScriptableObject.CreateInstance<FlightSettings>();
            var one = dart.GetComponent<Projectile>(); var two = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Projectile>();
            if (l.Check(one != null && two != null, "a dart and a missile")) { s.dart = one; s.missile = two; s.keys = fresh.keys; EditorUtility.SetDirty(s); }
            Object.DestroyImmediate(fresh);
            if (s.shoot.clip == null) { s.shoot.clip = one.FireClip(); l.Say("the guns' sound: " + (s.shoot.clip != null ? s.shoot.clip.name : "none")); }
            if (s.launch.clip == null) { s.launch.clip = two.FireClip() ?? one.FireClip(); l.Say("the missile's sound: " + (s.launch.clip != null ? s.launch.clip.name : "none")); }

            // what can be shot
            Transform heli = Root(l, "Helicopter"), tanks = Root(l, "Tank Battle"); int n = 0;
            if (l.Check(heli != null && tanks != null, "the helicopter and the tanks"))
            {
                Transform body = heli.GetComponentsInChildren<Transform>().FirstOrDefault(t => t != heli && t.name == "Helicopter"); if (l.Check(body != null, "the helicopter's body")) { Wreck(l, body, 35f); n++; }
                foreach (Transform t in tanks.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Your tank" || t.name.StartsWith("Tank that ")).ToList()) { Wreck(l, t, 35f); n++; }
                l.Check(n >= 4, n + " vehicles can be shot to pieces");
                foreach (string g in new[] { "Helicopter", "Tank Battle" }) { Component c = GameStops.All().FirstOrDefault(x => x.transform.root.name.StartsWith(g + " (D-")); Physics.SyncTransforms(); l.Check(GameStops.Stand(c, ShiftSize.Toy, 1f, null, out _, out _), g + ": still room to stand beside them"); }
            }
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }

        private static Transform Root(MiniGameLanding l, string game) => l.Scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith(game + " (D-"))?.transform;

        private static void Wreck(MiniGameLanding l, Transform t, float health)
        {
            Transform old = t.Find("Shot shell"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Quaternion was = t.rotation; t.rotation = Quaternion.identity; Bounds b = MiniGameLanding.Box(t);
            var shell = new GameObject("Shot shell").transform; shell.SetParent(t, false); shell.position = b.center; shell.rotation = Quaternion.identity; Vector3 k = shell.lossyScale;
            var box = shell.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(b.size.x * 0.85f / k.x, b.size.y * 0.9f / k.y, b.size.z * 0.85f / k.z); t.rotation = was;
            Damageable d = t.GetComponent<Damageable>(); if (d == null) d = t.gameObject.AddComponent<Damageable>(); ToyWreck w = t.GetComponent<ToyWreck>(); if (w == null) w = t.gameObject.AddComponent<ToyWreck>();
            l.Set(d, ("maxHealth", health), ("takeKnockback", false), ("invulnerability", 0f)); l.Set(w, ("shell", box), ("tall", b.size.y));
        }
    }
}
#endif
