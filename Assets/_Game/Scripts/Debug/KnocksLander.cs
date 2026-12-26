#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0597: Resources/Knocks, what loose things sound like, from the Playroom pack's toys and Feel's impacts. What is there keeps its
    /// numbers; Shift Jam > Room > Knocks, fresh writes all of it again.</summary>
    public static class KnocksLander
    {
        private const string At = "Assets/_Game/Resources/Knocks.asset", Toys = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/", Props = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Props/", Hits = "Assets/_Tools/Feel/NiceVibrations/HapticSamples/Impacts/";
        private static StringBuilder _log;

        [MenuItem("Shift Jam/Room/Knocks (D-0597)")] public static void FromMenu() => Debug.Log(Land(false));
        [MenuItem("Shift Jam/Room/Knocks, fresh (D-0597)")] public static void Fresh() => Debug.Log(Land(true));

        public static string Land(bool fresh)
        {
            _log = new StringBuilder("[Knocks] "); var s = AssetDatabase.LoadAssetAtPath<KnockSettings>(At); if (s == null) { s = ScriptableObject.CreateInstance<KnockSettings>(); AssetDatabase.CreateAsset(s, At); fresh = true; }
            if (fresh) { var clean = ScriptableObject.CreateInstance<KnockSettings>(); EditorUtility.CopySerialized(clean, s); s.name = "Knocks"; Object.DestroyImmediate(clean); }
            if (fresh || s.kinds.Length == 0) s.kinds = new[]
            {
                Kind("Soft", "Balloon Pillow Cushion Bear Plush Bunny Teddy Doll Blanket Cloth Sock Slipper", 0.22f, 0.86f, (Hits + "Body2", 0f, 0f), (Hits + "Body3", 0f, 0f), (Hits + "Body1", 0.06f, 0f)),
                Kind("Ball", "Ball Marble", 0.6f, 1f, (Toys + "Ball_Bounce_v1", 0.07f, 0.24f), (Toys + "Ball_Bounce_v1", 0.33f, 0.18f), (Toys + "Ball_Bounce_v2", 0.55f, 0.16f), (Toys + "Ball_Bounce_v3", 0.43f, 0.18f)),
                Kind("Rubber", "Tyre Tire Wheel Boot", 0.3f, 1.05f, (Hits + "Body1", 0.06f, 0f), (Hits + "Body2", 0f, 0f), (Hits + "Body3", 0f, 0f)),
                Kind("Metal", "Tin_ Can_ Dumbbell Pan_ Pot_ Kettle Spoon Fork Key_ Bucket Turntable", 0.3f, 1.1f, (Hits + "Concrete1", 0f, 0f), (Hits + "Glass1", 0.04f, 0.5f), (Toys + "Chess_Fall_v2", 0.04f, 0f)),
                Kind("Small", "Pencil Chalk Eraser Crayon Pen_ Clip Dice Chess Flag Constructor Brick Cone Card", 0.42f, 1.08f, (Props + "Pencil_Drop", 0f, 0.3f), (Toys + "Chess_Fall_v1", 0.04f, 0f), (Toys + "Chess_Drop_In_Box", 0.05f, 0.3f), (Toys + "Dice_Roll", 0.05f, 0.14f)),
                Kind("Everything else", "", 0.5f, 1f, (Hits + "Wood1", 0.02f, 0f), (Hits + "Wood2", 0.03f, 0f), (Hits + "Wood3", 0.04f, 0f), (Toys + "Wooden_Toy_Drop_v1", 0.08f, 0.16f), (Toys + "Wooden_Toy_Drop_v2", 0.2f, 0.16f), (Toys + "Block_Fall_v2", 0.13f, 0.18f), (Toys + "Block_Fall_v1", 0.16f, 0.24f)),
            };
            EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); return _log.Append(string.Join(", ", s.kinds.Select(k => $"{k.name} {k.bits.Length}"))).ToString();
        }

        private static KnockSettings.Kind Kind(string name, string words, float volume, float pitch, params (string path, float from, float seconds)[] of) => new KnockSettings.Kind { name = name, words = words.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries), volume = volume, pitch = pitch, bits = of.Select(o => new KnockSettings.Bit { clip = Clip(o.path + ".wav"), from = o.from, seconds = o.seconds }).Where(b => b.clip != null).ToArray() };
        private static AudioClip Clip(string path) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (c == null) _log.Append("NO " + path + ". "); return c; }
    }
}
#endif
