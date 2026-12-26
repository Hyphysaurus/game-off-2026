#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static ShiftJam.HookPlacesLander;
using static ShiftJam.LineKit;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>What is in the water round the island: swimming itself, the turtle, the lily pads, the shark.</summary>
    public static partial class IslandLander
    {
        /// <summary>A place on the lake by the world's x and z, that high over the water.</summary>
        private static Vector3 W(float x, float z, float over = 0f) => new Vector3(x, Middle.y + over, z);

        private static Object Of(Component from, string field) => new SerializedObject(from).FindProperty(field).objectReferenceValue;
        private static Object[] Many(Component from, string field) { SerializedProperty a = new SerializedObject(from).FindProperty(field); return Enumerable.Range(0, a.arraySize).Select(i => a.GetArrayElementAtIndex(i).objectReferenceValue).ToArray(); }
        private static LeapingFish Koi => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Dangers/LeapingKoi.prefab").GetComponent<LeapingFish>();

        // ---------- swimming ----------

        private static void Water(Transform p)
        {
            int n = 0; foreach (string name in new[] { "Pond", "Stream" }) { Transform w = _k.root.Find(name + "/Water"); if (w == null) { _l.Say("no " + name); continue; } if (!w.TryGetComponent(out SwimWater _)) w.gameObject.AddComponent<SwimWater>(); n++; Mesh m = w.GetComponent<MeshFilter>().sharedMesh; _l.Check(m.isReadable, name + "'s water can be read"); }
            var s = _l.Settings<SwimSettings>(SwimSettings.ResourceName); LeapingFish koi = Koi;
            _l.Set(s, ("splash", Of(koi, "splash")), ("into", Many(koi, "plop")), ("bubbles", Many(koi, "bubbling")), ("strokes", Many(koi, "bubbling")));
            // the strokes: two clips in the player's own controllers, played by name
            var clips = new Dictionary<string, AnimationClip>(); foreach (var (state, file) in new[] { ("Swim", "Swimming"), ("Tread", "Treading Water") }) clips[state] = Human(Swim + file + ".fbx", state);
            foreach (string who in new[] { "PlayerMale", "PlayerFemale" })
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Game/Animation/" + who + ".controller"); if (c == null) { _l.Fail("no controller " + who); continue; }
                AnimatorStateMachine m = c.layers[0].stateMachine; foreach (var (state, clip) in clips.Select(k => (k.Key, k.Value))) { AnimatorState st = m.states.Select(x => x.state).FirstOrDefault(x => x.name == state) ?? m.AddState(state); st.motion = clip; st.speed = state == "Swim" ? 1.15f : 1f; st.writeDefaultValues = true; } EditorUtility.SetDirty(c);
            }
            _l.Say($"{n} waters to swim in; the player's controllers have Swim and Tread");
        }

        /// <summary>A Mixamo clip made to loop on the spot, for any human body.</summary>
        private static AnimationClip Human(string path, string name)
        {
            var im = AssetImporter.GetAtPath(path) as ModelImporter; if (im == null) throw new Exception("no " + path);
            ModelImporterClipAnimation[] have = im.clipAnimations.Length > 0 ? im.clipAnimations : im.defaultClipAnimations; ModelImporterClipAnimation k = have[0];
            if (im.animationType != ModelImporterAnimationType.Human || k.name != name || !k.loopTime)
            {
                im.animationType = ModelImporterAnimationType.Human; im.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; im.materialImportMode = ModelImporterMaterialImportMode.None;
                k.name = name; k.loopTime = true; k.lockRootRotation = true; k.lockRootHeightY = true; k.keepOriginalOrientation = true; k.keepOriginalPositionY = true; k.lockRootPositionXZ = false; im.clipAnimations = new[] { k }; im.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        }

        /// <summary>The clips of a model, looping, by the end of their names.</summary>
        private static AnimationClip Loops(string path, string end, bool loop = true)
        {
            var im = (ModelImporter)AssetImporter.GetAtPath(path); ModelImporterClipAnimation[] have = im.clipAnimations.Length > 0 ? im.clipAnimations : im.defaultClipAnimations; ModelImporterClipAnimation k = have.FirstOrDefault(c => c.name.EndsWith(end)); if (k == null) throw new Exception($"no {end} in {path}: " + string.Join(", ", have.Select(c => c.name)));
            if (k.loopTime != loop) { k.loopTime = loop; im.clipAnimations = have; im.SaveAndReimport(); }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__") && c.name.EndsWith(end));
        }

        private static RuntimeAnimatorController Moves(string name, params (string state, AnimationClip clip, float speed)[] states)
        {
            string path = "Assets/_Game/Art/Dangers/" + name + ".controller"; var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? AnimatorController.CreateAnimatorControllerAtPath(path); AnimatorStateMachine m = c.layers[0].stateMachine;
            foreach (var (state, clip, speed) in states) { AnimatorState s = m.states.Select(x => x.state).FirstOrDefault(x => x.name == state) ?? m.AddState(state); s.motion = clip; s.speed = speed; } m.defaultState = m.states.First(x => x.state.name == states[0].state).state; EditorUtility.SetDirty(c); return c;
        }

        /// <summary>A model file set under something, as long as asked along its nose, its lowest point at <paramref name="foot"/> over its holder.</summary>
        private static GameObject Beast(Transform on, string path, float longIs, float foot, RuntimeAnimatorController moves, AnimationClip rest)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path); var g = (GameObject)PrefabUtility.InstantiatePrefab(asset, on); g.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); rest.SampleAnimation(g, 0f);
            Bounds b = Posed(g); g.transform.localScale *= longIs / b.size.z; b = Posed(g); g.transform.position += on.position + Vector3.up * foot - new Vector3(b.center.x, b.min.y, b.center.z);
            if (!g.TryGetComponent(out Animator a)) a = g.AddComponent<Animator>(); a.runtimeAnimatorController = moves; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms; foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return g;
        }

        /// <summary>A skinned model's box as it stands now (its renderer's own box is that of all its poses).</summary>
        private static Bounds Posed(GameObject g)
        {
            Bounds? all = null; foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) { Vector3[] v; Transform t = r.transform; if (r is SkinnedMeshRenderer s) { var m = new Mesh(); s.BakeMesh(m, true); v = m.vertices; Object.DestroyImmediate(m); } else v = r.GetComponent<MeshFilter>().sharedMesh.vertices; foreach (Vector3 q in v) { Vector3 w = t.TransformPoint(q); if (all == null) all = new Bounds(w, Vector3.zero); else { Bounds x = all.Value; x.Encapsulate(w); all = x; } } }
            return all ?? new Bounds(g.transform.position, Vector3.one);
        }

        // ---------- the turtle ----------

        private static readonly Vector3[] Round = { new Vector3(543f, 0f, 357f), new Vector3(550f, 0f, 384f), new Vector3(582f, 0f, 414f), new Vector3(622f, 0f, 421f), new Vector3(645f, 0f, 413f), new Vector3(637f, 0f, 432f), new Vector3(598f, 0f, 444f), new Vector3(548f, 0f, 426f), new Vector3(527f, 0f, 388f) };

        private static void Turtle(Transform p)
        {
            const string fbx = Lake + "Turtle/Turtle_Animations.fbx"; AnimationClip swim = Loops(fbx, "Swim"), idle = Loops(fbx, "Idle_A"); RuntimeAnimatorController moves = Moves("Turtle", ("Idle", idle, 0.35f), ("Swim", swim, 0.4f));
            Transform t = Child(p, "The turtle", W(Round[0].x, Round[0].z)); Transform look = Child(t, "Look", t.position); GameObject g = Beast(look, fbx, 8.4f, -2.7f, moves, swim); Bounds b = Posed(g); _l.Say($"turtle: {b.size:F1}, its top {b.max.y - Middle.y:F1} over the water");
            Transform shell = Child(t, "Shell", t.position); shell.gameObject.AddComponent<BoxCollider>().size = V(4.4f, 3.4f, 4.6f); shell.position = new Vector3(b.center.x, b.max.y - 0.12f - 1.7f, b.center.z);   // deep, so that nobody slides under it
            var rb = t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; LeapingFish koi = Koi;
            _l.Set(t.gameObject.AddComponent<TurtleFerry>(), ("way", Round.Select(q => W(q.x, q.z)).ToArray()), ("shell", shell.GetComponent<BoxCollider>()), ("look", look), ("animator", g.GetComponent<Animator>()), ("splash", Of(koi, "splash")), ("goes", Many(koi, "bubbling")), ("paddles", Many(koi, "bubbling")));
            var so = new SerializedObject(t.GetComponent<TurtleFerry>()); SerializedProperty halts = so.FindProperty("stops"); halts.arraySize = 2; halts.GetArrayElementAtIndex(0).intValue = 0; halts.GetArrayElementAtIndex(1).intValue = 4; so.ApplyModifiedPropertiesWithoutUndo();
            // where it waits on the lawn's side: a few boards out over the reeds
            Vector3 shore = W(566f, 350f, 0f), end = W(547.6f, 355.8f, 0f); Quaternion along = Quaternion.LookRotation(Vector3.ProjectOnPlane(end - shore, Vector3.up)); float deck = Mathf.Max(1.5f, _k.GroundAt(shore.x, shore.z) - Middle.y + 0.1f);
            for (int i = 0; i < 4; i++) { GameObject b2 = Model(p, "Wooden_Pier_1A", Vector3.LerpUnclamped(shore, end, 0.13f + 0.268f * i) + Vector3.up * Mathf.Lerp(deck, 1.2f, i / 3f), V(0f, along.eulerAngles.y, 0f), 1.5f); _k.Swap(b2); }
            foreach (float side in new[] { -2.4f, 2.4f }) { GameObject post = Model(p, "TAI_Lamp_01A", end + along * new Vector3(side, 1.2f, -1.5f), V(0f, along.eulerAngles.y, 0f), 1.2f); _k.Swap(post); }
            // a koi leaps across the way out and another across the way home
            foreach (var (x, z, yaw, every, phase) in new[] { (600f, 418.6f, 10f, 5.2f, 0.1f), (570f, 437.5f, -25f, 6f, 0.6f) }) { GameObject k = Trap(p, "LeapingKoi", W(x, z), yaw); _l.Set(k.GetComponent<LeapingFish>(), ("every", every), ("phase", phase), ("high", 6.2f)); }
            Coins(p, W(557f, 393f, 4.2f), W(570f, 405f, 4.6f), W(589f, 416.5f, 5.4f), W(611f, 420f, 4.6f), W(630f, 419f, 4.2f), W(617f, 440f, 4.2f), W(582f, 442f, 5.2f), W(538f, 412f, 4.2f));
        }

        // ---------- the lily pads ----------

        private static void Pads(Transform p)
        {
            LeapingFish koi = Koi; (float x, float z, float wide)[] pads = { (632f, 388.5f, 6f), (637.5f, 394.5f, 5f), (644.6f, 396.6f, 5.4f), (649.4f, 403f, 4.6f), (655f, 409f, 5.4f) }; int i = 0;
            foreach (var (x, z, wide) in pads)
            {
                Transform t = Child(p, "Lily pad " + ++i, W(x, z)); t.gameObject.layer = 2; Transform leaf = Child(t, "Leaf", t.position); GameObject g = Model(leaf, i % 2 == 0 ? "TFF_Water_LillY_Leaf_02A" : "TFF_Water_LillY_Leaf_02B", t.position, V(0f, i * 67f, 0f), 1f, false); _k.Swap(g); foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                Bounds b = Seen(g); g.transform.localScale *= wide / Mathf.Max(b.size.x, b.size.z); b = Seen(g); g.transform.position += new Vector3(x - b.center.x, Middle.y + 0.34f - b.max.y, z - b.center.z); if (i % 2 == 1) { GameObject f = Model(leaf, "TFF_Lotus_Flower_01A", W(x + wide * 0.36f, z + 0.6f, 0.2f), V(0f, 0f, 0f), 1.7f, false); _k.Swap(f); }
                Transform solid = Child(leaf, "Solid", W(x, z, 0.02f)); var box = solid.gameObject.AddComponent<BoxCollider>(); box.size = V(wide * 0.86f, 0.4f, wide * 0.86f); var rb = leaf.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
                var touch = t.gameObject.AddComponent<BoxCollider>(); touch.isTrigger = true; touch.center = Vector3.up * 0.6f; touch.size = V(wide * 0.84f, 2.6f, wide * 0.84f); _l.Set(t.gameObject.AddComponent<LilyPad>(), ("leaf", leaf), ("steps", Many(koi, "bubbling")), ("gone", Many(koi, "plop")));
                Coins(p, W(x, z, 1.5f));
            }
        }

        // ---------- the shark ----------

        private static void Shark(Transform p)
        {
            const string fbx = Lake + "Shark/Shark.fbx"; AnimationClip slow = Loops(fbx, "Swimming_Normal"); RuntimeAnimatorController moves = Moves("BathShark", ("Swim", slow, 1f));
            Vector3[] round = { W(668f, 472f), W(702f, 480f), W(752f, 474f), W(778f, 440f), W(784f, 400f), W(762f, 368f), W(722f, 372f), W(690f, 380f) };
            Transform t = Child(p, "The bath shark", round[1]); Transform look = Child(t, "Look", t.position); GameObject g = Beast(look, fbx, 8.6f, 0f, moves, slow); Bounds b = Posed(g); g.transform.position += Vector3.up * (Middle.y + 1.25f - b.max.y); _l.Say($"shark: {b.size:F1}");
            Material red = _k.Plain("Shark_Key", new Color(0.86f, 0.62f, 0.2f)); Transform key = Child(look, "Key", t.position + V(0f, 0.55f, -1.5f)); key.rotation = Quaternion.Euler(-90f, 0f, 0f); Rod(key, "Stem", key.position - Vector3.up * 0.9f, key.position + Vector3.up * 0.75f, 0.2f, red); foreach (float s in new[] { -0.52f, 0.52f }) HookPlacesLander.Ring(key, key.position + V(s, 1.1f, 0f), 0.5f, Vector3.forward, red);
            var rb = t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; LeapingFish koi = Koi;
            _l.Set(t.gameObject.AddComponent<BathShark>(), ("look", look), ("key", key), ("round", round), ("splash", Of(koi, "splash")), ("notices", new Object[] { Sound("Hook_Winch_Loop") }.Where(o => o != null).ToArray()), ("snap", Many(koi, "plop")), ("ticks", new Object[] { Sound("Hook_Latch_Metal_02") }), ("damage", 15f), ("push", 9f), ("lift", 8f), ("words", "Something with a fin is in this pond. And it has seen me."));
        }
    }
}
#endif
