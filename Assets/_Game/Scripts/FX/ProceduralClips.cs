using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Sounds made from numbers: an engine hum, a wind, a tyre skid, a landing thump, the drift cues and the skittles' wood
    /// clack: filtered noise for the loops (their ends are blended so they repeat without a click), falling tones and short
    /// resonances for the hits. The numbers below shape the sounds themselves (they are the "recording"); how loud and at
    /// what pitch they play is the callers' settings.
    /// D-0412: they are no longer turned into clips at run time. GamePix's player replaces Unity's web audio with its own,
    /// which cannot take a clip made from samples ("JS_Sound_Load_PCM is not implemented") and stopped the game before its
    /// first frame. Shift Jam > Audio > Bake Generated Sounds (ProceduralClipsBake) writes each one from this code to a
    /// .wav in Resources/GeneratedAudio, and the game loads those on every platform. Change a number here, then bake again.
    /// The clips are shared assets: never Destroy one.
    /// </summary>
    public static class ProceduralClips
    {
        internal const int Rate = 22050;             // samples a second: plenty for noise and a thump, half the memory
        private const float Peak = 0.9f;            // every clip is scaled so its loudest sample is this

        // wind: a thin, steady rush of air. The first version kept the low band (140 to 900 Hz) and swelled slowly, which
        // with no engine under it sounded like surf (his ear, D-0055): the band sits higher now and barely swells.
        private const float WindSeconds = 2f, WindBlend = 0.2f;
        private const float WindHighCut = 2600f, WindLowCut = 500f;  // Hz kept between
        private const float WindGust = 0.04f;                         // how much the slow swell moves the level

        // skid: noise ringing at two pitches, with a fast flutter (rubber chattering on the floor)
        private const float SkidSeconds = 1f, SkidBlend = 0.1f;
        private const float SkidToneA = 1500f, SkidToneB = 2300f, SkidRingA = 5f, SkidRingB = 7f, SkidMixB = 0.6f;
        private const int SkidFlutterPerLoop = 23;
        private const float SkidFlutter = 0.25f;

        // thump: a tone falling from ThumpFrom to ThumpTo Hz, dying fast, plus a short dull knock
        private const float ThumpSeconds = 0.3f;
        private const float ThumpFrom = 120f, ThumpTo = 45f, ThumpFall = 25f, ThumpDecay = 14f;
        private const float KnockCut = 400f, KnockDecay = 45f, KnockMix = 0.5f;

        // engine: a low hum with an uneven edge. Every part is a whole number of Hz, so one second of it closes on itself.
        // (The pack's motor loops have nothing under 1 kHz: they whirr, and no pitch makes them hum. Measured, D-0056.)
        private const int EngineBase = 80;            // Hz at pitch 1: the car plays it from 0.7 (idling) to 1.6 and beyond
        private const float EngineGrit = 1.5f;        // how hard the sum is pressed into a soft clip: more = rougher
        private const float EngineRumble = 0.08f;     // low noise mixed under the tone
        private static readonly (float multiple, float level)[] EngineParts =
        {
            (0.5f, 0.35f),   // half the firing rate: the lope that makes it an engine and not a tone
            (1f, 1f), (1.5f, 0.22f), (2f, 0.6f), (3f, 0.4f), (4f, 0.26f), (5f, 0.15f), (6f, 0.1f), (8f, 0.05f),
        };
        /// <summary>The folder under Resources the baked clips live in.</summary>
        internal const string Folder = "GeneratedAudio";

        /// <summary>Every generated sound: its file name and the code that makes its samples (mono, Rate a second).</summary>
        internal static readonly (string name, System.Func<float[]> make)[] All =
        {
            ("Engine", EngineSamples), ("Wind", WindSamples), ("Skid", SkidSamples), ("Thump", ThumpSamples),
            ("DriftCharge", DriftChargeSamples), ("Chime", ChimeSamples), ("Tick", TickSamples), ("WoodClack", WoodClackSamples),
        };

        private static readonly System.Collections.Generic.Dictionary<string, AudioClip> Loaded =
            new System.Collections.Generic.Dictionary<string, AudioClip>();

        /// <summary>A one-second loop of a small engine humming, shared by every car.</summary>
        public static AudioClip Engine() => Baked("Engine");
        /// <summary>A two-second loop of rushing air.</summary>
        public static AudioClip Wind() => Baked("Wind");
        /// <summary>A one-second loop of tyres scrubbing sideways.</summary>
        public static AudioClip Skid() => Baked("Skid");
        /// <summary>A short low thud for a landing.</summary>
        public static AudioClip Thump() => Baked("Thump");
        /// <summary>A one-second loop of soft spark crackle: a drift charging.</summary>
        public static AudioClip DriftCharge() => Baked("DriftCharge");
        /// <summary>A short bell: a drift level banked.</summary>
        public static AudioClip Chime() => Baked("Chime");
        /// <summary>A tiny soft blip: a drift could start here.</summary>
        public static AudioClip Tick() => Baked("Tick");
        /// <summary>A dry wooden clack: skittles hit.</summary>
        public static AudioClip WoodClack() => Baked("WoodClack");

        /// <summary>The baked clip <paramref name="name"/>, loaded once and shared; null (and one error) if it was never baked.</summary>
        private static AudioClip Baked(string name)
        {
            if (Loaded.TryGetValue(name, out var clip)) return clip;
            clip = Resources.Load<AudioClip>(Folder + "/" + name);
            if (clip == null)
                Debug.LogError($"[ProceduralClips] Resources/{Folder}/{name} is missing: run Shift Jam > Audio > Bake Generated Sounds.");
            Loaded[name] = clip;
            return clip;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Loaded.Clear();

        private static float[] EngineSamples()
        {
            int n = Rate;   // one second
            var data = new float[n];
            float total = 0f; foreach (var part in EngineParts) total += part.level;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, sum = 0f;
                for (int k = 0; k < EngineParts.Length; k++)
                    sum += EngineParts[k].level * Mathf.Sin(2f * Mathf.PI * EngineBase * EngineParts[k].multiple * t + k * 0.9f);
                data[i] = (float)System.Math.Tanh(EngineGrit * sum / total);
            }
            // a little low rumble under it, looped without a click like the wind
            int blend = Mathf.RoundToInt(0.1f * Rate);
            var raw = new float[n + blend];
            var random = new System.Random(11);
            float cut = OnePole(260f), low = 0f;
            for (int i = 0; i < raw.Length; i++) { low += cut * ((float)random.NextDouble() * 2f - 1f - low); raw[i] = low; }
            var rumble = Loop(raw, n, blend);
            float most = 1e-6f; for (int i = 0; i < n; i++) most = Mathf.Max(most, Mathf.Abs(rumble[i]));
            for (int i = 0; i < n; i++) data[i] += EngineRumble * rumble[i] / most;
            return Normalized(data);
        }

        private static float[] WindSamples()
        {
            int n = Mathf.RoundToInt(WindSeconds * Rate), blend = Mathf.RoundToInt(WindBlend * Rate);
            var raw = new float[n + blend];
            var random = new System.Random(7);
            float high = OnePole(WindHighCut), low = OnePole(WindLowCut), a = 0f, b = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                a += high * (white - a);   // hiss off
                b += low * (a - b);        // what is left under the low cut...
                raw[i] = a - b;            // ...taken away
            }
            var data = Loop(raw, n, blend);
            for (int i = 0; i < n; i++)
            {
                float turn = 2f * Mathf.PI * i / n;   // whole cycles per loop, so the swell loops too
                data[i] *= 1f - WindGust + WindGust * (0.6f * Mathf.Sin(turn) + 0.4f * Mathf.Sin(3f * turn + 1.3f));
            }
            return Normalized(data);
        }

        private static float[] SkidSamples()
        {
            int n = Mathf.RoundToInt(SkidSeconds * Rate), blend = Mathf.RoundToInt(SkidBlend * Rate);
            var raw = new float[n + blend];
            var random = new System.Random(11);
            float fa = 2f * Mathf.Sin(Mathf.PI * SkidToneA / Rate), fb = 2f * Mathf.Sin(Mathf.PI * SkidToneB / Rate);
            float lowA = 0f, bandA = 0f, lowB = 0f, bandB = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                // two ringing band filters (state variable): each keeps a narrow band round its tone
                lowA += fa * bandA; bandA += fa * (white - lowA - bandA / SkidRingA);
                lowB += fb * bandB; bandB += fb * (white - lowB - bandB / SkidRingB);
                raw[i] = bandA + SkidMixB * bandB;
            }
            var data = Loop(raw, n, blend);
            for (int i = 0; i < n; i++)
                data[i] *= 1f - SkidFlutter + SkidFlutter * Mathf.Sin(2f * Mathf.PI * SkidFlutterPerLoop * i / n);
            return Normalized(data);
        }

        private static float[] ThumpSamples()
        {
            int n = Mathf.RoundToInt(ThumpSeconds * Rate), tail = Rate / 100;   // the last hundredth fades to nothing
            var data = new float[n];
            var random = new System.Random(3);
            float cut = OnePole(KnockCut), knock = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                phase += 2f * Mathf.PI * (ThumpTo + (ThumpFrom - ThumpTo) * Mathf.Exp(-ThumpFall * t)) / Rate;
                knock += cut * ((float)random.NextDouble() * 2f - 1f - knock);
                float v = Mathf.Sin(phase) * Mathf.Exp(-ThumpDecay * t) + KnockMix * knock * Mathf.Exp(-KnockDecay * t);
                if (i >= n - tail) v *= (float)(n - 1 - i) / tail;
                data[i] = v;
            }
            return Normalized(data);
        }

        // drift cues (D-0058): a soft spark crackle for a charging slide (D-0058b: it was a whirr, his "siren"), a
        // two-partial bell for a banked level, and a short soft blip for "you can drift here"
        private const float ChimeSeconds = 0.6f, ChimeTone = 1318.5f, ChimeDecay = 7f;   // E6, ringing out
        private const float TickSeconds = 0.07f, TickTone = 2200f, TickDecay = 60f;

        /// <summary>Soft spark crackle (D-0058b, replacing a whirr he heard as a siren): sparse tiny clicks of bright
        /// noise, each dying in a few milliseconds, at uneven gaps. No tone, so pitch changes do not wail.</summary>
        private static float[] DriftChargeSamples()
        {
            int n = Rate;
            var data = new float[n];
            var random = new System.Random(5);
            float high = OnePole(3000f), low = 0f;
            int at = 0;
            while (at < n - 200)
            {
                at += 120 + random.Next(700);                  // about 50 crackles a second, unevenly spaced
                float loud = 0.3f + 0.7f * (float)random.NextDouble();
                int length = 40 + random.Next(90);             // 2 to 6 ms
                for (int k = 0; k < length && at + k < n; k++)
                {
                    float white = (float)random.NextDouble() * 2f - 1f;
                    low += high * (white - low);
                    data[at + k] += (white - low) * loud * Mathf.Exp(-6f * k / length);   // the noise above ~3 kHz, dying
                }
            }
            return Normalized(data);
        }

        private static float[] ChimeSamples()
        {
            int n = Mathf.RoundToInt(ChimeSeconds * Rate), tail = Rate / 100;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float attack = Mathf.Clamp01(t * 400f);   // a few milliseconds in, so it does not click
                float v = Mathf.Sin(2f * Mathf.PI * ChimeTone * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * ChimeTone * 2.76f * t) * Mathf.Exp(-6f * t);
                v *= attack * Mathf.Exp(-ChimeDecay * t);
                if (i >= n - tail) v *= (float)(n - 1 - i) / tail;
                data[i] = v;
            }
            return Normalized(data);
        }

        private static float[] TickSamples()
        {
            int n = Mathf.RoundToInt(TickSeconds * Rate), tail = Rate / 200;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float v = Mathf.Sin(2f * Mathf.PI * TickTone * t * (1f - 2f * t)) * Mathf.Clamp01(t * 2000f) * Mathf.Exp(-TickDecay * t);
                if (i >= n - tail) v *= (float)(n - 1 - i) / tail;
                data[i] = v;
            }
            return Normalized(data);
        }

        /// <summary>Several short, unevenly spaced resonances and a dry attack: wood (the skittles' clack; moved here from
        /// HouseSkittlesImpactAudio, D-0412). Not normalised: its level is set by the gains below.</summary>
        private static float[] WoodClackSamples()
        {
            const int noiseSeed = 19;
            const float seconds = 0.09f, attackSeconds = 0.0008f, tailSeconds = 0.008f;
            const float bodyHz = 710f, edgeHz = 1310f, ringHz = 2390f;
            const float bodyDecay = 62f, edgeDecay = 94f, ringDecay = 135f, noiseDecay = 220f;
            const float bodyGain = 0.44f, edgeGain = 0.25f, ringGain = 0.15f, noiseGain = 0.16f;
            const float radiansPerTurn = 2f * Mathf.PI;
            var samples = new float[Mathf.RoundToInt(seconds * Rate)];
            var random = new System.Random(noiseSeed);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float remaining = (float)(samples.Length - 1 - i) / Rate;
                float attack = Mathf.Clamp01(t / attackSeconds);
                float tail = Mathf.Clamp01(remaining / tailSeconds);
                float phase = radiansPerTurn * t;
                float noise = (float)(random.NextDouble() * 2d - 1d);
                samples[i] = attack * tail * (
                    bodyGain * Mathf.Sin(phase * bodyHz) * Mathf.Exp(-bodyDecay * t) +
                    edgeGain * Mathf.Sin(phase * edgeHz) * Mathf.Exp(-edgeDecay * t) +
                    ringGain * Mathf.Sin(phase * ringHz) * Mathf.Exp(-ringDecay * t) +
                    noiseGain * noise * Mathf.Exp(-noiseDecay * t));
            }
            return samples;
        }

        /// <summary>The smoothing step of a simple low-pass filter that starts cutting at <paramref name="hz"/>.</summary>
        private static float OnePole(float hz) => 1f - Mathf.Exp(-2f * Mathf.PI * hz / Rate);

        /// <summary>Makes <paramref name="raw"/> (n + blend samples) into n samples that repeat without a click: the start
        /// is cross-faded with what came after the end, at equal loudness.</summary>
        private static float[] Loop(float[] raw, int n, int blend)
        {
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i >= blend) { data[i] = raw[i]; continue; }
                float k = (float)i / blend;
                data[i] = raw[i] * Mathf.Sqrt(k) + raw[n + i] * Mathf.Sqrt(1f - k);
            }
            return data;
        }

        /// <summary><paramref name="data"/> scaled so its loudest sample is Peak.</summary>
        private static float[] Normalized(float[] data)
        {
            float most = 1e-6f;
            for (int i = 0; i < data.Length; i++) most = Mathf.Max(most, Mathf.Abs(data[i]));
            float gain = Peak / most;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
            return data;
        }
    }
}
