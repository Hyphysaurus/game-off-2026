#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the floor piano (D-0451). Re-run safe: replaces its own root.</summary>
    public static class PianoLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Note = "Assets/_Tools/Feel/FeelDemos/Snake/Sounds/FeelSnakePiano1.wav", Art = "Assets/_Game/Art/MiniGames/";
        private const int Whites = 8; private const float Wide = 6f, Long = 22f, Thick = 0.35f;

        [MenuItem("Shift Jam/Mini Games/Land Floor Piano (D-0451)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Piano");
            if (!l.Open("Floor Piano (D-0451)")) return;
            var s = l.Settings<PianoSettings>(PianoSettings.ResourceName);
            l.Cue(s, "note", Note); l.Cue(s, "done", Sfx + "UI/Win_v2.wav"); l.Cue(s, "lost", Sfx + "UI/Error_v1.wav");
            l.Star(s.star, "Floor piano", "Downstairs");
            float w = Whites * Wide * 0.5f;
            var wish = new Vector3(300f, 0f, -255f); wish.y = l.TopOf(new Vector3(wish.x, -130f, wish.z), 60f);
            l.Root.position = l.Free(wish, new Vector2(w + 2f, Long * 0.5f + 6f), 30f, 260f); Vector3 o = l.Root.position;
            Material white = l.Paint("PianoWhite", new Color(0.96f, 0.95f, 0.91f), 0.55f), black = l.Paint("PianoBlack", new Color(0.1f, 0.1f, 0.12f), 0.6f), frame = l.Paint("PianoFrame", new Color(0.8f, 0.2f, 0.22f), 0.4f), glow = l.Glow(Art + "AimLight.mat");
            var board = l.Child("Keys", l.Root, o + Vector3.forward * 4f, Quaternion.identity);
            Transform Part(string name, Transform on, Vector3 at, Vector3 size, Material m, bool solid) { Transform t = l.Block(name, on); t.localPosition = at; t.localScale = size; t.GetComponentInChildren<Renderer>().sharedMaterial = m; if (solid) t.gameObject.AddComponent<BoxCollider>(); return t; }
            Part("Back", board, new Vector3(0f, 0.6f, Long * 0.5f + 0.6f), new Vector3(w * 2f + 1.6f, 1.2f, 1.2f), frame, true);
            // the solid step under the keys does not move with them: feet stand still while a key goes down
            var step = l.Child("Step", board, board.position, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); step.center = Vector3.up * (Thick * 0.5f); step.size = new Vector3(w * 2f, Thick, Long);
            var keys = new Object[Whites + 5]; var lights = new Object[keys.Length]; float[] blackAt = { 1f, 2f, 4f, 5f, 6f };
            for (int i = 0; i < keys.Length; i++)
            {
                bool isWhite = i < Whites; Vector3 size = isWhite ? new Vector3(Wide * 0.95f, Thick, Long) : new Vector3(Wide * 0.55f, 0.3f, Long * 0.58f);
                Vector3 top = isWhite ? new Vector3((i + 0.5f) * Wide - w, Thick, 0f) : new Vector3(blackAt[i - Whites] * Wide - w, Thick + 0.28f, Long * 0.21f);
                Transform key = l.Child((isWhite ? "White " : "Black ") + (isWhite ? i + 1 : i - Whites + 1), board, board.TransformPoint(top), Quaternion.identity); keys[i] = key;
                Part("Key", key, Vector3.down * (size.y * 0.5f), size, isWhite ? white : black, false);
                Transform lit = Part("Light", key, Vector3.up * 0.04f + (isWhite ? Vector3.back * (Long * 0.28f) : Vector3.zero), new Vector3(size.x * 0.85f, 0.06f, isWhite ? Long * 0.38f : size.z * 0.9f), glow, false); lights[i] = lit.gameObject;
            }
            Transform pad = Part("Start here", l.Root, new Vector3(0f, 0.05f, -Long * 0.5f - 1.5f), new Vector3(8f, 0.06f, 5f), glow, false);
            // one box over the keys and the pad: it hears feet, up to a life-size hop, and answers E
            Transform ears = l.Child("Play", l.Root, pad.position, Quaternion.identity); ears.gameObject.layer = 2;
            var area = ears.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 40f, Long * 0.5f + 2f); area.size = new Vector3(w * 2f, 80f, Long + 9f);
            l.Set(ears.gameObject.AddComponent<PianoGame>(), ("keys", keys), ("whites", Whites), ("lights", lights), ("half", new Vector2(Wide * 0.5f, Long * 0.5f)), ("halfBlack", new Vector2(Wide * 0.275f, Long * 0.29f)));

            // can a toy do it: walk 7 a second (a little more than half a key to the near edge), 0.75 s a hop, 0.15 s to see the next light
            foreach (PianoSettings.Tune tune in s.tunes)
            {
                (int Key, int Beats)[] notes = PianoSettings.Read(tune.notes); float time = (Long * 0.5f + Wide * 2f) / 7f; int hops = 0;
                for (int i = 1; i < notes.Length; i++) { int far = Mathf.Abs(notes[i].Key - notes[i - 1].Key); if (far == 0) hops++; time += 0.15f + (far == 0 ? 0.75f : far * Wide / 7f); }
                l.Check(time * 1.2f < tune.seconds && notes.All(n => n.Key >= 0 && n.Key < Whites), $"{tune.name}: {notes.Length} notes, {hops} hops, about {time:F0} s walking, {tune.seconds:F0} s given");
            }
            l.Check(l.Root.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.name == "Step").All(c => c.bounds.size.y < 0.4f), "low enough to step onto");
            for (int i = 0; i < lights.Length; i++) ((GameObject)lights[i]).SetActive(i == 4);
            l.Picture("piano_view", o + new Vector3(-12f, 22f, -38f), o + Vector3.forward * 2f, 55f); foreach (Object x in lights) ((GameObject)x).SetActive(false);
            l.Picture("piano_toy", o + new Vector3(-4f, 4.5f, -24f), o + new Vector3(0f, 0.5f, 2f), 55f); l.Picture("piano_room", o + new Vector3(-50f, 45f, -70f), o, 60f);
            l.Finish();
        }
    }
}
#endif
