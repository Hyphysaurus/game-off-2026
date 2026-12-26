#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0591: Resources/GunFeel, one entry a blaster, from Polygon Arsenal's flashes and stars and Feel's weapon sounds. An entry that is
    /// there keeps its numbers; Shift Jam > Combat > Gun Feel (fresh) writes all of them again.</summary>
    public static class GunFeelLander
    {
        private const string Path = "Assets/_Game/Resources/GunFeel.asset", Fx = "Assets/Polygon Arsenal/Prefabs/Combat/", Feel = "Assets/_Tools/Feel/NiceVibrations/HapticSamples/Weapons/", Poly = "Assets/Polygon Arsenal/Sound/Wav/", Toys = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/";
        private static StringBuilder _log;

        [MenuItem("Shift Jam/Combat/Gun Feel (D-0591)")] public static void FromMenu() => Debug.Log(Land(false));
        [MenuItem("Shift Jam/Combat/Gun Feel, fresh (D-0591)")] public static void Fresh() => Debug.Log(Land(true));

        public static string Land(bool fresh)
        {
            _log = new StringBuilder("[GunFeel] "); var s = AssetDatabase.LoadAssetAtPath<GunFeelSettings>(Path); if (s == null) { s = ScriptableObject.CreateInstance<GunFeelSettings>(); AssetDatabase.CreateAsset(s, Path); }
            if (fresh) s.guns = new GunFeelSettings.Gun[0];
            ParticleSystem star = Effect("Explosions/Standard/PistolExplosionStandard"), big = Effect("Explosions/Standard/SniperExplosionStandard");
            Gun(s, "DartPistol", Effect("Muzzleflash/Standard/PistolMuzzleStandard"), 1.7f, "PistolFire1 PistolFire2", 0.26f, 1.38f, 0.25f, star, 0.8f);
            Gun(s, "DartRifle", Effect("Muzzleflash/Standard/RifleMuzzleStandard"), 1.7f, "HeavyMachineGunFire1", 0.17f, 1.42f, 0.18f, star, 0.7f);
            Gun(s, "DartSMG", Effect("Muzzleflash/Standard/PistolMuzzleStandard"), 1.35f, "PistolFire2 PistolFire1", 0.18f, 1.65f, 0.18f, star, 0.65f);
            GunFeelSettings.Gun shotgun = Gun(s, "DartShotgun", Effect("Muzzleflash/Standard/ShotgunMuzzleStandard"), 1.35f, "ShotgunFire1 ShotgunFire3", 0.4f, 1.22f, 0.55f, star, 0.6f), sniper = Gun(s, "DartSniper", Effect("Muzzleflash/Standard/SniperMuzzleStandard"), 1.8f, "SniperFire1", 0.4f, 1.18f, 0.6f, big, 0.9f);
            GunFeelSettings.Gun launcher = Gun(s, "GrenadeLauncher", Effect("Muzzleflash/Standard/RocketMuzzleStandard"), 1.5f, "", 0.45f, 1.05f, 0.6f, big, 1.1f);
            Gun(s, "MachineGun", Effect("Muzzleflash/Standard/RifleMuzzleStandard"), 2.1f, "HeavyMachineGunFire1", 0.2f, 1.12f, 0.24f, star, 0.75f);
            if (shotgun.after == null) { shotgun.after = Sound(Feel + "ShotgunLoad2.wav"); shotgun.afterDelay = 0.3f; shotgun.afterVolume = 0.36f; shotgun.afterPitch = 1.15f; shotgun.work = new Vector3(9f, 12f, 0.07f); shotgun.workSeconds = 0.3f; }
            if (sniper.after == null) { sniper.after = Sound(Feel + "ShotgunLoad3.wav"); sniper.afterDelay = 0.42f; sniper.afterVolume = 0.34f; sniper.afterPitch = 1.28f; sniper.work = new Vector3(5f, 16f, 0.04f); sniper.workSeconds = 0.34f; }
            if (launcher.shot.Length == 0) { launcher.shot = new[] { Sound(Toys + "Toy_Tank_Shot_v1.wav"), Sound(Toys + "Toy_Tank_Shot_v2.wav") }.Where(c => c != null).ToArray(); launcher.after = Sound(Feel + "PistolLoad2.wav"); launcher.afterDelay = 0.36f; launcher.afterVolume = 0.26f; launcher.afterPitch = 0.9f; launcher.work = new Vector3(7f, -8f, 0.05f); }
            if (fresh) { s.lightStrength = 2.2f; foreach (GunFeelSettings.Gun g in s.guns) if (g.prefab == "DartRifle" || g.prefab == "DartSMG" || g.prefab == "MachineGun") g.light = 0.6f; }
            if (s.wall == null) s.wall = Effect("Explosions/Magic/Arrow/ArrowExplosionYellow"); if (s.down == null) s.down = big;
            EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); return _log.Append(string.Join(", ", s.guns.Select(g => g.prefab + (g.flash != null ? " " + g.flash.name : " NO FLASH") + " " + g.shot.Length))).ToString();
        }

        private static GunFeelSettings.Gun Gun(GunFeelSettings s, string prefab, ParticleSystem flash, float size, string shots, float volume, float pitch, float rumble, ParticleSystem hit, float hitSize)
        {
            GunFeelSettings.Gun g = s.guns.FirstOrDefault(x => x.prefab == prefab); if (g != null) return g;
            g = new GunFeelSettings.Gun { prefab = prefab, flash = flash, flashSize = size, shot = shots.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Select(n => Sound(Feel + n + ".wav")).Where(c => c != null).ToArray(), shotVolume = volume, shotPitch = pitch, rumble = rumble, hit = hit, hitSize = hitSize };
            s.guns = s.guns.Append(g).ToArray(); return g;
        }

        private static ParticleSystem Effect(string name) { var p = AssetDatabase.LoadAssetAtPath<GameObject>(Fx + name + ".prefab"); if (p == null) { _log.Append("NO " + name + ". "); return null; } return p.GetComponent<ParticleSystem>(); }
        private static AudioClip Sound(string path) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (c == null) _log.Append("NO " + path + ". "); return c; }
    }
}
#endif
