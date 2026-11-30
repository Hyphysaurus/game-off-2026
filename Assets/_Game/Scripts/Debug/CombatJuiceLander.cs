#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0303..D-0306: Shift Jam > Combat > Land Combat Juice. Run headless by -executeMethod ShiftJam.CombatJuiceLander.Land
    /// (or from the menu). Everything else of this work is code: the pop (ToyPop, ToyBreak), the melee feel (MeleeWeapon,
    /// MeleeFeelSettings) and the reveal order (GunSnatch, StarLamp, DarkMonster) need nothing placed in a scene.
    /// 1. Resources/ToyPop (ToyPopSettings): made with the code's defaults when missing; its Pop Sounds filled with
    ///    GameBurp's POP Brust takes (Assets/_Imports/MonsterSfx/GetsUp, the D-0246 sounds) only while the list is empty.
    ///    Anything already set on the asset is KEPT as he tuned it.
    /// 2. Reports what the new code reads and does not need landing: the new MeleeFeel and BedroomGateSettings fields take
    ///    their code defaults on the assets as they stand, and Greybox already has Feel's MMTimeManager (D-0248), which the
    ///    pop's hit-stop needs (read from the scene file; no scene is opened or saved).
    /// Idempotent: a second run changes nothing. A report is logged, every line starting "[CombatJuice]".
    /// </summary>
    public static class CombatJuiceLander
    {
        const string Tag = "[CombatJuice]";
        const string ToyPopPath = "Assets/_Game/Resources/" + ToyPopSettings.ResourceName + ".asset";
        const string MeleeFeelPath = "Assets/_Game/Resources/" + MeleeFeelSettings.ResourceName + ".asset";
        const string GatePath = "Assets/_Game/Resources/" + BedroomGateSettings.ResourceName + ".asset";
        const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        const string TimeManagerName = "MMTimeManager (D-0248)";
        static readonly string[] PopTakes =
        {
            "Assets/_Imports/MonsterSfx/GetsUp/POP Brust 01.wav",
            "Assets/_Imports/MonsterSfx/GetsUp/POP Brust 02.wav",
            "Assets/_Imports/MonsterSfx/GetsUp/POP Brust 08.wav",
        };

        [MenuItem("Shift Jam/Combat/Land Combat Juice (D-0303..D-0306)")]
        public static void Land()
        {
            var log = new StringBuilder();
            log.AppendLine($"{Tag} Land Combat Juice (D-0303 pop on knockout, D-0304 melee feel, D-0305 the reveal first). No scene opened or saved.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning($"{Tag} NOT landed: the editor is in Play. Stop Play and run it again. Nothing was changed.");
                return;
            }

            // 1. Resources/ToyPop
            var pop = AssetDatabase.LoadAssetAtPath<ToyPopSettings>(ToyPopPath);
            bool made = false;
            if (pop == null)
            {
                pop = ScriptableObject.CreateInstance<ToyPopSettings>();
                AssetDatabase.CreateAsset(pop, ToyPopPath);
                made = true;
            }
            log.AppendLine($"{Tag} {ToyPopPath}: {(made ? "MADE with the code's defaults" : "already there, kept as tuned")}.");
            if (pop.popSounds == null || pop.popSounds.Length == 0)
            {
                var takes = new List<AudioClip>();
                foreach (string path in PopTakes)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null) takes.Add(clip);
                    else log.AppendLine($"{Tag}   MISSING take: {path} (git-ignored GameBurp import; the pop stays silent without it).");
                }
                pop.popSounds = takes.ToArray();
                EditorUtility.SetDirty(pop);
                log.AppendLine($"{Tag}   Pop Sounds filled: {takes.Count} of {PopTakes.Length} POP Brust takes.");
            }
            else log.AppendLine($"{Tag}   Pop Sounds kept: {pop.popSounds.Length} clip(s) already set.");
            log.AppendLine($"{Tag}   on {pop.on}, monsters {pop.monsters}, soldiers {pop.soldiers}, Colour Corner soldiers {pop.colourCornerSoldiers}; monsters stay gone {pop.monstersStayGone}, soldiers stay gone {pop.soldiersStayGone}, remembered per save {pop.rememberPerSave}; squash {pop.squashSeconds:0.00} s, hit-stop {pop.hitStop:0.00} s, about {pop.pieces} pieces.");

            // 2. What the code reads as it stands.
            var feel = AssetDatabase.LoadAssetAtPath<MeleeFeelSettings>(MeleeFeelPath);
            log.AppendLine(feel != null
                ? $"{Tag} {MeleeFeelPath}: kept; D-0304 fields read their defaults (shape {feel.swingShapeOn}, combo {feel.comboPoses}, lunge {feel.lungeOn} at {feel.lungeSpeed:0.#}, move cancel {feel.moveCancelOn} from {feel.moveCancelFrom:0.00}, most stop {feel.mostStop:0.00} s)."
                : $"{Tag} {MeleeFeelPath}: MISSING (Land Melee Polish (D-0258) makes it); the code's defaults are used.");
            var gate = AssetDatabase.LoadAssetAtPath<BedroomGateSettings>(GatePath);
            log.AppendLine(gate != null
                ? $"{Tag} {GatePath}: kept; D-0305 Hold Monsters Back {gate.holdMonstersBack}, Others Out After {gate.othersOutAfter:0.#} s, the 12 s quiet play ({gate.startDelay:0.#} s) and the approach ({gate.approachRadius:0.#}) unchanged."
                : $"{Tag} {GatePath}: MISSING (Land Bedroom Gate (D-0241) makes it); the code's defaults are used.");
            bool timeManager = File.Exists(ScenePath) && File.ReadAllText(ScenePath).Contains(TimeManagerName);
            log.AppendLine(timeManager
                ? $"{Tag} {ScenePath}: has '{TimeManagerName}' (the pop's hit-stop plays through it)."
                : $"{Tag} {ScenePath}: NO '{TimeManagerName}' found: the pop's hit-stop does nothing until Shift Jam > Monsters > Land Monster Feel (D-0248) puts one back.");

            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} Done. HIS TEST: knock out a cave monster with darts (it squashes, pops into pieces, stays gone; the gate counts it), one with the bat or a punch while the gate is shut (it pops and grows back after Down Seconds), a tan soldier (pops, gone; the squad still routs), a Colour Corner soldier (pops, grows back).");
            Debug.Log(log.ToString());
        }
    }
}
#endif
