#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static ShiftJam.HookPlacesLander;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>What the treehouse, the street and the other ziplines are built with (D-0581): a line with its handle, a mushroom that throws, a
    /// crow, boxes to stand on. The hook places' lander has the smaller pieces (HookPlacesLander: rods, rings, models, stars, coins).</summary>
    internal static class LineKit
    {
        internal const string How = "<b>Lean</b> with the stick, <b>Crouch</b> to brake, <b>Jump</b> to let go.";

        /// <summary>A zipline: the wire from a to b, a pulley with a bar on two cords, and where E takes hold of it.</summary>
        internal static HandLine Zip(MiniGameLanding l, Transform p, string name, Vector3 a, Vector3 b, bool toy, float strap, float speed, float brakes, float shortBy, Vector3 standAt, Vector3 standSize, string prompt, string wrong, float wire = 0f, Vector3[] over = null)
        {
            var pts = new List<Vector3> { a }; if (over != null) pts.AddRange(over); pts.Add(b);
            float s = toy ? 1f : 35f; Vector3 way = (pts[1] - a).normalized, flat = Vector3.ProjectOnPlane(way, Vector3.up).normalized;
            Transform t = Child(p, name, a); for (int i = 0; i + 1 < pts.Count; i++) Rod(t, "Wire", pts[i], pts[i + 1], wire > 0f ? wire : toy ? 0.13f : 0.7f, _iron).isStatic = false;
            Transform trolley = Child(t, "Trolley", a); trolley.rotation = Quaternion.LookRotation(way);
            GameObject wheel = Model(trolley, "TEM_Pulley_01A", a, new Vector3(0f, Quaternion.LookRotation(flat).eulerAngles.y + 90f, 0f), toy ? 1.7f : 26f, false); foreach (Collider c in wheel.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Bounds box = Seen(wheel); wheel.transform.position += a + Vector3.up * (box.size.y * 0.1f) - box.center;   // the wire runs over its wheel
            float drop = strap * s, half = 0.33f * s; Transform grip = Child(t, "Handle", a + Vector3.down * drop); grip.rotation = Quaternion.LookRotation(flat); Vector3 side = grip.right;
            Rod(grip, "Bar", grip.position - side * half, grip.position + side * half, 0.075f * s, _wood);
            foreach (int k in new[] { -1, 1 }) Rod(grip, "Cord", grip.position + side * (half * 0.86f * k), grip.position + Vector3.up * drop, 0.028f * s, _cord);
            var line = t.gameObject.AddComponent<HandLine>();
            l.Set(line, ("kind", HandLine.Kind.Zip), ("way", pts.Select(q => t.InverseTransformPoint(q)).ToArray()), ("toy", toy), ("lifeSize", !toy), ("prompt", prompt), ("wrongSize", wrong), ("howTitle", "Hold on tight!"), ("how", How),
                ("speed", speed), ("trolley", trolley), ("grip", grip), ("strap", strap), ("brakes", brakes), ("shortBy", shortBy), ("runs", Sound("Hook_Winch_Loop")), ("takes", Sound("Hook_Latch_Metal_02")), ("stops", Sound("Hook_Thud_02")));
            Touch(t, "Take hold", standAt, standSize);
            return line;
        }

        /// <summary>A trigger for E, out of the way of the pictures' rays.</summary>
        internal static BoxCollider Touch(Transform on, string name, Vector3 at, Vector3 size)
        {
            Transform t = Child(on, name, at); t.gameObject.layer = 2; var c = t.gameObject.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = size; return c;
        }

        /// <summary>Something to stand on or to walk into, not drawn. Without a turn it goes on the object itself.</summary>
        internal static BoxCollider Solid(Transform on, Vector3 middle, Vector3 size, Quaternion? turn = null, string name = "Solid")
        {
            if (turn == null) { var c = on.gameObject.AddComponent<BoxCollider>(); c.center = on.InverseTransformPoint(middle); c.size = size; return c; }
            var t = new GameObject(name).transform; t.SetParent(on, false); t.SetPositionAndRotation(middle, turn.Value); var b = t.gameObject.AddComponent<BoxCollider>(); b.size = size; return b;
        }

        private const string Fantasy = "Assets/ithappy/Fantasy_FREE/Prefabs/fabulous_mushroom_00";

        /// <summary>A springy mushroom, as in the mushroom grove: its cap is solid, whoever comes down on it is thrown up.</summary>
        internal static LaunchPad Mushroom(MiniGameLanding l, Transform on, Vector3 foot, float tall, float wide, float throws, int kind, float yaw = 0f)
        {
            Transform m = Child(on, "Mushroom", foot); m.rotation = Quaternion.Euler(0f, yaw, 0f); Transform look = Child(m, "Look", foot); look.rotation = m.rotation;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Fantasy + (kind % 3 + 1) + ".prefab"); if (pf == null) throw new Exception("no " + Fantasy);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, look); foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Vector3 b = Seen(go).size, s = go.transform.localScale; go.transform.localScale = new Vector3(s.x * wide / b.x, s.y * tall / b.y, s.z * wide / b.z); Bounds now = Seen(go); go.transform.position += foot - new Vector3(now.center.x, now.min.y, now.center.z);
            Solid(m, foot + Vector3.up * (tall * 0.5f), new Vector3(wide * 0.78f, tall, wide * 0.78f));
            BoxCollider top = Touch(m, "Bounce", foot + Vector3.up * (tall + 0.55f), new Vector3(wide * 0.84f, 1.1f, wide * 0.84f)); var pad = top.gameObject.AddComponent<LaunchPad>();
            l.Set(pad, ("height", throws), ("visual", look), ("softLanding", true), ("anySize", false), ("requiredSize", ShiftSize.Toy));
            return pad;
        }

        // ---------- the crow ----------

        private const string CrowPath = "Assets/_Game/Art/Dangers/Crow.controller";

        internal static RuntimeAnimatorController CrowMoves()
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(CrowPath); if (c != null) return c;
            string fbx = AssetDatabase.FindAssets("TFP_Crow_01 t:Model").Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/TFP_Crow_01.fbx"));
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(k => !k.name.StartsWith("__preview")).ToArray();
            if (clips.Length < 3)   // the clips lie beside the model: ask the pack's own controllers
                clips = AssetDatabase.FindAssets("TFP_Crow_01 t:AnimatorController").Select(AssetDatabase.GUIDToAssetPath).SelectMany(p => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(p).animationClips).Distinct().ToArray();
            AnimationClip Of(params string[] words) => clips.FirstOrDefault(k => words.All(w => k.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)) ?? throw new Exception("no crow clip " + string.Join(" ", words) + " in " + string.Join(", ", clips.Select(k => k.name)));
            System.IO.Directory.CreateDirectory("Assets/_Game/Art/Dangers"); c = AnimatorController.CreateAnimatorControllerAtPath(CrowPath); AnimatorStateMachine m = c.layers[0].stateMachine;
            AnimatorState idle = m.AddState("Idle"); idle.motion = Of("Idle", "01"); m.AddState("Peck").motion = Of("Eat"); m.AddState("Fly").motion = Of("Fly"); m.defaultState = idle; EditorUtility.SetDirty(c);
            return c;
        }

        internal static Crow CrowAt(MiniGameLanding l, Transform p, string name, Vector3 perch, float yaw, float sees = 46f)
        {
            Transform t = Child(p, name, perch); t.rotation = Quaternion.Euler(0f, yaw, 0f); Transform look = Child(t, "Look", perch); look.rotation = t.rotation;
            GameObject bird = Model(look, "TFP_Crow_01A", perch, new Vector3(0f, yaw, 0f), 21f, false); foreach (Collider c in bird.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Animator a = bird.GetComponentInChildren<Animator>(); if (a == null) a = bird.AddComponent<Animator>(); a.runtimeAnimatorController = CrowMoves(); a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Bounds b = Seen(bird); bird.transform.position += Vector3.up * (perch.y - b.min.y);
            t.gameObject.layer = 2; var ball = t.gameObject.AddComponent<SphereCollider>(); ball.isTrigger = true; ball.radius = b.size.y * 0.5f; ball.center = Vector3.up * (b.size.y * 0.5f);
            var crow = t.gameObject.AddComponent<Crow>();
            l.Set(crow, ("animator", a), ("look", look), ("sees", sees), ("damage", 8f), ("push", 9f), ("lift", 3f), ("again", 1.4f), ("words", "That crow wants my shiny buttons! When it caws: brake, or lean out of its way."));
            Object[] caws = Own("Crow_Caw"), wings = Own("Crow_Wings"); l.Set(crow, ("caws", caws), ("wings", wings), ("hit", wings));
            return crow;
        }

        /// <summary>The game's own made sounds, by the beginning of their names (Audio/Own).</summary>
        internal static Object[] Own(string stem) => AssetDatabase.IsValidFolder("Assets/_Game/Audio/Own") ? AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Audio/Own" }).Select(AssetDatabase.GUIDToAssetPath).Where(q => System.IO.Path.GetFileName(q).StartsWith(stem)).OrderBy(q => q).Select(q => (Object)AssetDatabase.LoadAssetAtPath<AudioClip>(q)).ToArray() : new Object[0];
    }

    /// <summary>Where the street beyond the gate lies (D-0583), for what leads there.</summary>
    internal static class Street
    {
        public const float Level = -146f;
        /// <summary>The middle of its round end, and where the two lines from the treehouse are tied to the tree that stands there.</summary>
        public static readonly Vector3 Middle = new Vector3(1800f, Level, 300f), LifeSizeEnd = new Vector3(1791f, Level + 92f, 302f), ToyEnd = new Vector3(1791f, Level + 44f, 298f);
    }
}
#endif
