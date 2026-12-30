#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0665: makes what the moves are shown with (own dust, stars) and fills Resources/MoveJuice. Sounds are out of the packs he has. The dust they all shared before
    /// was a pack's smoke that goes dark and hid him. Run it again to get these numbers back; a number changed by hand in the asset is lost then.</summary>
    public static class MoveJuiceLander
    {
        private const string Art = "Assets/_Game/Art/Moves/", Hook = "Assets/_Game/Audio/Hookshot/Hook_", Burp = "Assets/_Imports/GameBurp/", Toys = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/", Feet = "Assets/_Imports/ithappy/Playroom/Character_Voice_Pack/Footsteps_Movement/", Feel = "Assets/_Tools/Feel/";
        private static readonly List<string> Missing = new List<string>();

        [MenuItem("Shift Jam/Feel/Moves: Fill In The Juice (D-0665)")]
        public static void Land()
        {
            Missing.Clear(); Directory.CreateDirectory(Art); AssetDatabase.Refresh();
            Material cream = Look("MoveDust", new Color(0.86f, 0.83f, 0.78f, 0.42f)); Mesh ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), star = YardQuestLander.StarMesh(); var gold = Load<Material>("Assets/_Game/Art/Garden/Materials/Yard_Gold.mat");
            ParticleSystem dust = Puffs("MoveDust", ball, cream, 12, 0.26f, 3.4f, 0.1f, 0.21f, 0.42f), slam = Puffs("MoveDustSlam", ball, cream, 26, 0.7f, 10f, 0.13f, 0.3f, 0.5f), puff = Puffs("MovePuff", ball, cream, 3, 0.12f, 1.1f, 0.1f, 0.2f, 0.32f), stars = Stars("MoveStars", star, gold, 6);

            const string path = "Assets/_Game/Resources/MoveJuice.asset"; var s = AssetDatabase.LoadAssetAtPath<MoveJuiceSettings>(path); if (s == null) { s = ScriptableObject.CreateInstance<MoveJuiceSettings>(); AssetDatabase.CreateAsset(s, path); }
            s.ribbonMaterial = AirFxSettings.Load().ribbonMaterial; s.puff = puff; s.rolls = Load<AudioClip>(Toys + "Ball_Roll_v1.wav"); Color white = new Color(1f, 1f, 1f, 0.65f), warm = new Color(1f, 0.82f, 0.42f, 0.9f), soft = new Color(1f, 1f, 1f, 0.55f), hot = new Color(1f, 0.72f, 0.35f, 0.75f);
            AudioClip bounce = Load<AudioClip>(Feel + "FeelDemos/Bounce/Sounds/FeelBounceJump.wav"), thump = Load<AudioClip>(Burp + "IMPACT Thump Thud 04.wav"), boing = Load<AudioClip>(Toys + "Spring_Boing.wav");
            AudioClip[] H(params string[] n) => n.Select(x => Load<AudioClip>(Hook + x + ".wav")).ToArray(); AudioClip[] small = H("Swing_Whoosh_07", "Swing_Whoosh_08"), round = H("Swing_Whoosh_05", "Swing_Whoosh_06"), swipe = { Load<AudioClip>(Burp + "SWIPE Whoosh 01.wav") }, twice = { Load<AudioClip>(Burp + "SWIPE Whoosh Double 02.wav") };
            s.looks = new[]
            {
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Second, burst = dust, burstSize = 0.8f, feet = 0.18f, ribbon = soft, squash = 0.1f, view = 2f, sounds = small, loud = 0.4f, pitch = new Vector2(1f, 1.08f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Third, burst = dust, burstSize = 1.1f, more = stars, moreAt = 0.5f, ring = 1.3f, ringColour = white, hands = 0.55f, feet = 0.55f, ribbon = hot, squash = 0.2f, view = 6f, rumble = 0.25f, sounds = twice, loud = 0.4f, pitch = new Vector2(1.05f, 1.12f), under = bounce, underLoud = 0.32f, underPitch = 1.15f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Long, burst = dust, burstSize = 1.2f, ring = 1.1f, ringFacesWay = true, ringAt = 0.5f, ringColour = white, hands = 0.5f, feet = 0.5f, ribbon = soft, squash = 0.14f, view = 9f, rumble = 0.25f, sounds = H("Fire_Whoosh_02", "Fire_Whoosh_04"), loud = 0.42f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Back, burst = dust, burstSize = 0.9f, ring = 0.9f, ringColour = white, feet = 0.55f, ribbon = soft, squash = 0.18f, view = 4f, rumble = 0.2f, sounds = swipe, loud = 0.42f, pitch = new Vector2(1f, 1.08f), under = bounce, underLoud = 0.25f, underPitch = 0.95f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Side, burst = dust, burstSize = 1f, ring = 0.9f, ringColour = white, hands = 0.5f, feet = 0.5f, ribbon = soft, squash = 0.18f, view = 5f, rumble = 0.2f, sounds = swipe, loud = 0.42f, pitch = new Vector2(1.08f, 1.16f), under = bounce, underLoud = 0.25f, underPitch = 1.05f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Skid, burst = dust, burstSize = 1f, squash = 0.08f, rumble = 0.12f, sounds = new[] { Load<AudioClip>("Assets/_Game/Resources/GeneratedAudio/Skid.wav") }, loud = 0.35f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Spin, ring = 1.25f, ringAt = 0.5f, ringColour = white, hands = 0.42f, ribbon = soft, view = 3f, rumble = 0.15f, sounds = twice, loud = 0.42f, pitch = new Vector2(1.2f, 1.3f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Roll, burst = dust, burstSize = 0.8f, squash = 0.12f, sounds = round, loud = 0.4f, pitch = new Vector2(0.9f, 0.98f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.RollOn, burst = dust, burstSize = 1f, ring = 0.8f, ringFacesWay = true, ringAt = 0.35f, ringColour = warm, view = 4f, rumble = 0.2f, sounds = round, loud = 0.45f, pitch = new Vector2(1f, 1.03f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.RollLeap, burst = dust, burstSize = 1.1f, ring = 1f, ringColour = white, feet = 0.45f, ribbon = soft, view = 5f, rumble = 0.2f, sounds = small, loud = 0.42f, under = bounce, underLoud = 0.3f, underPitch = 1.05f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.PoundFlip, feet = 0.3f, ribbon = soft, sounds = small, loud = 0.42f, pitch = new Vector2(1.15f, 1.25f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.PoundFalls, hands = 0.6f, feet = 0.25f, ribbon = hot, view = -5f, sounds = H("Fire_Whoosh_03"), loud = 0.4f, pitch = new Vector2(0.78f, 0.84f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.PoundLands, burst = slam, burstSize = 1f, ring = 2.7f, ringColour = warm, squash = 0.2f, holds = 0.07f, view = 5f, shake = 0.3f, rumble = 0.9f, sounds = H("Thud_01", "Thud_02", "Thud_03", "Thud_04"), loud = 0.8f, under = thump, underLoud = 0.55f, underPitch = 0.72f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.PoundLeap, burst = dust, burstSize = 1.2f, more = stars, moreAt = 0.4f, ring = 1.4f, ringColour = warm, hands = 0.6f, feet = 0.6f, ribbon = hot, squash = 0.22f, view = 6f, rumble = 0.35f, sounds = H("Vault_Whoosh"), loud = 0.5f, under = boing, underLoud = 0.22f, underPitch = 1.1f },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.Dive, ring = 1f, ringFacesWay = true, ringAt = 0.5f, ringColour = white, hands = 0.5f, feet = 0.4f, ribbon = soft, view = 7f, rumble = 0.2f, sounds = H("Fire_Whoosh_01"), loud = 0.42f, pitch = new Vector2(1f, 1.08f) },
                new MoveJuiceSettings.Look { move = MoveJuice.Move.DiveLands, burst = dust, burstSize = 1.2f, squash = 0.16f, shake = 0.08f, rumble = 0.3f, sounds = Enumerable.Range(1, 3).Select(i => Load<AudioClip>(Feet + $"Landing_v{i}.wav")).ToArray(), loud = 0.5f }
            };
            EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); Debug.Log($"[MoveJuice] {s.looks.Length} moves; {(Missing.Count == 0 ? "everything found" : "FAILED, not found: " + string.Join(", ", Missing))}");
        }

        private static T Load<T>(string path) where T : Object { var o = AssetDatabase.LoadAssetAtPath<T>(path); if (o == null) Missing.Add(path); return o; }

        private static Material Look(string name, Color c)
        {
            string path = Art + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); Shader see = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (m == null) { m = new Material(see); AssetDatabase.CreateAsset(m, path); }
            m.shader = see; m.SetColor("_BaseColor", c); m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Round puffs that run out along the ground and shrink to nothing: never dark, never in front of him for long.</summary>
        private static ParticleSystem Puffs(string name, Mesh mesh, Material look, int many, float wide, float speed, float small, float large, float seconds)
        {
            ParticleSystem p = New(name, out GameObject go); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(seconds * 0.65f, seconds); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed); m.startSize = new ParticleSystem.MinMaxCurve(small, large); m.gravityModifier = -0.04f; m.startRotation3D = false;
            var e = p.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)many) }); var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = wide; sh.radiusThickness = 0.3f; sh.rotation = new Vector3(-90f, 0f, 0f); sh.randomDirectionAmount = 0.12f;
            var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = speed * 0.12f; l.dampen = 0.16f; var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f, 0f, 5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f, -1.6f, 0f))); Draw(p, mesh, look); return Keep(go, name);
        }

        private static ParticleSystem Stars(string name, Mesh mesh, Material look, int many)
        {
            ParticleSystem p = New(name, out GameObject go); float unit = 0.44f / Mathf.Max(0.01f, mesh.bounds.size.y); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 4.6f); m.startSize = new ParticleSystem.MinMaxCurve(unit * 0.7f, unit); m.gravityModifier = 0.7f; m.startRotation3D = true; m.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); m.startRotationZ = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var e = p.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)many) }); var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.35f; sh.radiusThickness = 0f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var turn = p.rotationOverLifetime; turn.enabled = true; turn.separateAxes = true; turn.x = 0f; turn.y = new ParticleSystem.MinMaxCurve(5f, 9f); turn.z = 0f; var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f, 0f, 6f), new Keyframe(0.2f, 1f), new Keyframe(0.7f, 0.9f), new Keyframe(1f, 0f))); Draw(p, mesh, look); return Keep(go, name);
        }

        private static ParticleSystem New(string name, out GameObject go) { go = new GameObject(name); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.duration = 1f; m.loop = false; m.playOnAwake = false; m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Hierarchy; return p; }
        private static void Draw(ParticleSystem p, Mesh mesh, Material look) { var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh; r.sharedMaterial = look; r.alignment = ParticleSystemRenderSpace.World; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
        private static ParticleSystem Keep(GameObject go, string name) { GameObject kept = PrefabUtility.SaveAsPrefabAsset(go, Art + name + ".prefab"); Object.DestroyImmediate(go); return kept.GetComponent<ParticleSystem>(); }
    }
}
#endif
