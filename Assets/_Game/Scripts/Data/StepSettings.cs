using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What the feet do (D-0596): a step on wood, carpet, tiles, metal, grass, earth or sand sounds like it and kicks up a little of it; so
    /// do a jump and a landing, and a landing squashes the toy a little, more from higher up. PlayerSteps does it; edit the numbers on
    /// Resources/Steps.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Player Steps", fileName = "Steps")]
    public sealed class StepSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Ground
        {
            public string name = "Wood";
            [Tooltip("Parts of the name of the material, the terrain's layer or the thing underfoot. The first ground that fits is taken; the last one stands for everything else.")] public string[] words = new string[0];
            public AudioClip[] steps = new AudioClip[0], lands = new AudioClip[0];
            [Range(0f, 1f)] public float volume = 0.3f;
            [Tooltip("The colour of its dust.")] public Color dust = new Color(0.66f, 0.62f, 0.56f);
            [Tooltip("How much of it is kicked up. 0: none.")] [Range(0f, 3f)] public float kicksUp = 1f;
        }

        [Tooltip("OFF SWITCH: unticked, the feet make no sound and no dust.")] public bool on = true;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("The grounds, in this order.")] public Ground[] grounds = new Ground[0];

        [Header("Sound")]
        [Tooltip("How loud a toy's step is against a life-size one, and the pitch of both: a toy is light and quick.")] [Range(0f, 1f)] public float toyVolume = 0.7f;
        public float toyPitch = 1.24f, lifePitch = 0.93f, spread = 0.07f;
        [Tooltip("How loud a slow step, a crouched step, a jump and the lightest landing are, against a run.")] [Range(0f, 1f)] public float slow = 0.5f;
        [Range(0f, 1f)] public float crouched = 0.22f, jump = 0.7f, landing = 0.75f;
        [Tooltip("Own units a second: slower than the first there are no steps, from the second on it is a run.")] public float from = 1.2f, run = 10f;
        [Tooltip("Where in the run's cycle each foot comes down (0 to 1), as measured on the clips by Shift Jam > Player > Steps.")] public float left = 0.02f, right = 0.52f;

        [Header("Dust")]
        [Tooltip("A puff: a little ball that takes the room's light (the packs' dust glows in the dark). It swells and shrinks away.")] public Material puff; public Mesh puffShape;
        [Tooltip("A run kicks up this much at every step, a jump and a hard landing this much at once. 0: none.")] public float runDust = 5f, jumpDust = 7f, landDust = 16f;
        [Tooltip("How big a puff is and how long it hangs, own units and seconds. Life-size feet kick up less for their size.")] public float dustSize = 0.15f, dustSeconds = 0.42f, lifeDust = 0.45f;

        [Header("Landing")]
        [Tooltip("Own units a second: a landing slower than the first is only heard, from the second on it is as hard as it gets.")] public float softLanding = 7f, hardLanding = 30f;
        [Tooltip("The body gets this much flatter at a hard landing; life size only this share of it.")] [Range(0f, 0.5f)] public float squash = 0.2f;
        [Range(0f, 1f)] public float lifeSquash = 0.3f;
        [Tooltip("The puffs of a landing are this much bigger than a step's: a soft one, a hard one.")] public float landSoft = 1.4f, landHard = 2.8f;

        public static StepSettings Load() { var s = Resources.Load<StepSettings>("Steps"); return s != null && s.on && s.grounds.Length > 0 ? s : null; }
    }
}
