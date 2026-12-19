#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Fills the empty effects of Resources/MiniGameJuice from the packs (D-0547) and, in a batch run, checks the moving parts and
    /// photographs the effects from the games' own cameras. Safe to run again: what he chose himself stays.</summary>
    public static class JuiceLander
    {
        private const string Packs = "Assets/_Game/Prefabs/FX/Melee/", Water = "Assets/Stylized Water 3/Prefabs/Particles/";

        [MenuItem("Shift Jam/Mini Games/Fill The Feel (D-0547)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Juice"); if (!l.Open("Juice Check")) return; var s = l.Settings<MiniGameJuiceSettings>(MiniGameJuiceSettings.ResourceName);
            GlideSettings glide = GlideSettings.Load(); if (s.puff == null && glide != null && glide.landPuff != null) s.puff = glide.landPuff.GetComponent<ParticleSystem>(); if (s.tap == null) s.tap = Load(Packs + "MeleeHolyPop.prefab");
            if (s.sparkle == null) s.sparkle = Load(Packs + "MeleeStarsGold.prefab"); if (s.splash == null) s.splash = Load(Water + "BigSplash.prefab"); if (s.jet == null) s.jet = Load(Water + "WaterSplash_Impact.prefab");
            if (s.step.clip == null) { float loud = s.step.volume; l.Cue(s, "step", "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/UI/UI_Hover_v1.wav"); s.step.volume = loud > 0f ? loud : 0.1f; }
            EditorUtility.SetDirty(s); l.Check(s.tap != null && s.puff != null && s.sparkle != null && s.splash != null && s.jet != null && s.step.clip != null, $"effects: {s.tap?.name}, {s.puff?.name}, {s.sparkle?.name}, {s.splash?.name}, {s.jet?.name}, step {s.step.clip?.name} at {s.step.volume}");
            if (Application.isBatchMode) { Parts(l); Pictures(l, s); }
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
        private static ParticleSystem Load(string path) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); return g != null ? g.GetComponent<ParticleSystem>() : null; }

        /// <summary>The spring gives a piece its size back, also when the game changes it half way; the cursor arrives where it was sent.</summary>
        private static void Parts(MiniGameLanding l)
        {
            Transform p = l.Child("piece", l.Root, Vector3.zero, Quaternion.identity); p.localScale = new Vector3(2f, 3f, 4f); const float dt = 1f / 60f; MethodInfo off = typeof(MiniGamePieceFeel).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (MiniGamePieceFeel.Kind kind in System.Enum.GetValues(typeof(MiniGamePieceFeel.Kind)))
            {
                p.localScale = new Vector3(2f, 3f, 4f); float most = 0f; MiniGamePieceFeel.Play(p, kind, 0.2f, 0.34f); var feel = p.GetComponent<MiniGamePieceFeel>(); int n = 0;
                for (; n < 5000 && feel.enabled; n++) { feel.Step(dt); most = Mathf.Max(most, (p.localScale - new Vector3(2f, 3f, 4f)).magnitude); if (n == 1) MiniGamePieceFeel.Play(p, kind, 0.2f, 0.34f); } off.Invoke(feel, null);
                l.Check(!feel.enabled && p.localScale == new Vector3(2f, 3f, 4f) && most > 0.01f, $"{kind}: moved by {most:F2}, its size is back after {n} steps of 1/60 s, hit twice");
            }
            { MiniGamePieceFeel.Play(p, MiniGamePieceFeel.Kind.Good, 0.2f, 0.34f); var feel = p.GetComponent<MiniGamePieceFeel>(); feel.Step(dt); p.localScale = Vector3.one; for (int n = 0; n < 5000 && feel.enabled; n++) feel.Step(dt); off.Invoke(feel, null); l.Check(p.localScale == Vector3.one, "a size the game sets half way stays: " + p.localScale); }
            Transform solid = l.Child("solid", l.Root, Vector3.zero, Quaternion.identity); solid.gameObject.AddComponent<BoxCollider>(); MiniGamePieceFeel.Play(solid, MiniGamePieceFeel.Kind.Good, 0.2f, 0.3f); l.Check(solid.GetComponent<MiniGamePieceFeel>() == null, "a solid piece keeps its shape");
            Transform c = l.Child("cursor", l.Root, Vector3.zero, Quaternion.identity); MiniGameCursorFeel.On(c, null); var glide = c.GetComponent<MiniGameCursorFeel>();
            glide.Step(dt); c.localPosition = new Vector3(3f, 0f, 0f); glide.Step(dt); float first = c.localPosition.x; Vector3 aim = glide.Target - l.Root.position; for (int n = 0; n < 60; n++) { if (n == 2) c.localPosition = new Vector3(3f, 0f, 1f); glide.Step(dt); }
            l.Check(first < 3f && Mathf.Abs(aim.x - 3f) < 0.01f && c.localPosition == new Vector3(3f, 0f, 1f), $"the cursor is at {first:F2} of 3 after a step, aims at {aim.x:F2}, and ends at {c.localPosition}");
        }

        /// <summary>One effect at one piece, seen by the game's own camera.</summary>
        private static void Pictures(MiniGameLanding l, MiniGameJuiceSettings s)
        {
            (string game, string piece, bool wet, MiniGamePieceFeel.Kind kind)[] shots = { ("SkimGame", "stone", true, MiniGamePieceFeel.Kind.Good), ("RaftGame", "raft", true, MiniGamePieceFeel.Kind.Bad), ("BellGame", "bell", false, MiniGamePieceFeel.Kind.Good), ("PegGame", "cursor", false, MiniGamePieceFeel.Kind.Touch), ("PipeGame", "cursor", false, MiniGamePieceFeel.Kind.Good), ("HexGame", "cursor", false, MiniGamePieceFeel.Kind.Touch), ("CraneGame", "crate", false, MiniGamePieceFeel.Kind.Good), ("BowlGame", "ball", false, MiniGamePieceFeel.Kind.Good), ("DressGame", "doll", false, MiniGamePieceFeel.Kind.Good), ("ShutGame", "pointer", false, MiniGamePieceFeel.Kind.Touch), ("PigGame", "die", false, MiniGamePieceFeel.Kind.Bad), ("BalloonGame", "balloon", false, MiniGamePieceFeel.Kind.Good) };
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var shot in shots)
            {
                MonoBehaviour game = all.FirstOrDefault(b => b != null && b.GetType().Name == shot.game); if (game == null) { l.Say("no " + shot.game); continue; }
                var so = new SerializedObject(game); var view = so.FindProperty("view")?.objectReferenceValue as Transform; var piece = so.FindProperty(shot.piece)?.objectReferenceValue as Transform; if (view == null || piece == null) { l.Say("no view or piece in " + shot.game); continue; }
                bool was = piece.gameObject.activeSelf; piece.gameObject.SetActive(true); MiniGameSpot spot = MiniGameSpot.Of(piece, shot.wet); MiniGameJuice.Burst(spot, shot.kind, s, view);
                ParticleSystem[] fx = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(p => p.name.EndsWith("(mini games)")).ToArray(); foreach (ParticleSystem p in fx) p.Simulate(0.18f, true, true);
                l.Say($"{shot.game}.{shot.piece}: half width {spot.Wide:F2}, {Vector3.Distance(view.position, spot.At):F0} from the camera, {fx.Sum(p => p.GetComponentsInChildren<ParticleSystem>().Sum(q => q.particleCount))} particles");
                l.Picture("feel-" + shot.game, view.position, view.position + view.forward * 10f, 45f); foreach (ParticleSystem p in fx) Object.DestroyImmediate(p.gameObject); piece.gameObject.SetActive(was);
            }
        }
    }
}
#endif
