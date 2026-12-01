#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0372: Prefabs/Combat/PaintBlast (a copy of the paintball with its Blast on: radius 12, 16 splats, 4 paint
    /// at the middle, a 3x ball, a pop) and the grenade launcher's Paint Shot set to it, so in the Colour Corner the launcher
    /// fires paint explosions while every other gun fires plain paint. Re-run safe. Shift Jam > Arsenal > Land Paint Blast (D-0372).</summary>
    public static class PaintBlastLander
    {
        private const string Tag = "[PaintBlast]";

        [MenuItem("Shift Jam/Arsenal/Land Paint Blast (D-0372)")]
        public static void Land()
        {
            const string src = "Assets/_Game/Prefabs/Combat/PaintBall.prefab", dst = "Assets/_Game/Prefabs/Combat/PaintBlast.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null && !AssetDatabase.CopyAsset(src, dst)) { Debug.LogWarning($"{Tag} NOT: copy {src}"); return; }
            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            root.name = "PaintBlast";
            var ball = root.GetComponent<PaintBall>();
            if (ball == null) { PrefabUtility.UnloadPrefabContents(root); Debug.LogWarning($"{Tag} NOT: no PaintBall on the copy"); return; }
            var so = new SerializedObject(ball);
            so.FindProperty("blastRadius").floatValue = 12f;
            so.FindProperty("blastSplats").intValue = 16;
            so.FindProperty("blastPaint").floatValue = 4f;
            so.FindProperty("blastBallSize").floatValue = 3f;
            so.FindProperty("blastStop").floatValue = 0.05f;
            so.FindProperty("blastClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Imports/MonsterSfx/GetsUp/POP Brust 08.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, dst);
            PrefabUtility.UnloadPrefabContents(root);

            const string gl = "Assets/_Game/Prefabs/Weapons/GrenadeLauncher.prefab";
            GameObject gun = PrefabUtility.LoadPrefabContents(gl);
            var blaster = gun.GetComponent<BlasterWeapon>();
            if (blaster != null)
            {
                var gso = new SerializedObject(blaster);
                gso.FindProperty("paintShot").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(dst).GetComponent<Projectile>();
                gso.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(gun, gl);
            }
            PrefabUtility.UnloadPrefabContents(gun);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} LANDED: {dst} (blast 12, 16 splats), the grenade launcher's paint shot set: {blaster != null}");
        }
    }
}
#endif
