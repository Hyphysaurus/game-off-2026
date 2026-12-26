#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// Feet on the ground (D-0614) looked at without playing: copies of the player's body and a neighbour's stand on flat floor, stairs, slopes,
    /// a book and an edge, far above the open scene, once with the animation alone and once with FootPlant. Pictures (left before, right after)
    /// and a table of the gap under heel and toe go to Logs/scene-check/feet. All of it is taken away again and nothing is saved.
    /// </summary>
    internal static class FeetCheck
    {
        private const string Folder = "Logs/scene-check/feet/"; private const float Tick = 1f / 60f;
        private const int StripFrom = 100, StripEvery = 3, StripLong = 6;   // a walk is also shown as a strip of stills
        private static readonly Vector3 Far = new Vector3(0f, 4000f, 0f);

        private sealed class Stand : MonoBehaviour, IFooted
        {
            public float Goes, Scale = 1f; public bool Up = true;
            public bool OnItsFeet => Up; public float Pace => Goes; public float Size => Scale; public Transform Root => transform;
        }

        private sealed class Case { public string Name; public Action<Transform, float> Ground; public float Yaw, Y, Z, Turn, Walk, Lift; public bool Carry; public float Size = 1f; public bool Neighbour; }

        private static readonly StringBuilder Table = new StringBuilder(); private static Material _wood;

        [MenuItem("Shift Jam/Check/Pictures Of The Feet")]
        internal static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { Debug.LogWarning("FeetCheck: not while playing or compiling."); return; }
            GameObject player = GameObject.Find("Player"); Animator body = player != null ? player.GetComponentInChildren<Animator>() : null; HouseCharacter house = Object.FindAnyObjectByType<HouseCharacter>();
            if (body == null || FeetSettings.Load() == null) { Debug.LogWarning("FeetCheck: no player, or no Resources/Feet (or it is off)."); return; }
            Directory.CreateDirectory(Folder); Table.Clear(); Table.AppendLine("gap under the sole in own units (0 = on the ground, + = floats, - = sunk): left heel, left toe, right heel, right toe");
            _wood = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave }; _wood.SetColor("_BaseColor", new Color(0.72f, 0.5f, 0.32f));
            var cases = new List<Case>
            {
                new Case { Name = "flat", Ground = Floor },
                new Case { Name = "stairs-up", Ground = Stairs, Y = 0.25f, Z = 0.12f },
                new Case { Name = "stairs-across", Ground = Stairs, Yaw = 90f, Y = 0.5f, Z = 0.25f },
                new Case { Name = "stairs-down", Ground = Stairs, Yaw = 180f, Y = 0.5f, Z = 0.25f },
                new Case { Name = "walking-up-stairs", Ground = Stairs, Y = 0.25f, Walk = 1.5f },
                new Case { Name = "real-walk-flat", Ground = LongFloor, Walk = 7.75f },
                new Case { Name = "real-walk-down-slope", Ground = LongSlope, Yaw = 180f, Walk = 7.75f },
                new Case { Name = "real-walk-stairs", Ground = LongStairs, Y = 0.25f, Walk = 7.75f },
                new Case { Name = "real-walk-slope", Ground = LongSlope, Walk = 7.75f },
                new Case { Name = "carrying-on-a-slope", Ground = Slope, Yaw = 90f, Carry = true },
                new Case { Name = "on-a-lift", Ground = Book, Lift = 2f },
                new Case { Name = "slope-up", Ground = Slope },
                new Case { Name = "slope-across", Ground = Slope, Yaw = 90f },
                new Case { Name = "slope-down", Ground = Slope, Yaw = 180f },
                new Case { Name = "book", Ground = Book },
                new Case { Name = "edge", Ground = Edge },
                new Case { Name = "turning", Ground = Floor, Turn = 120f },
                new Case { Name = "walking-up-a-slope", Ground = Slope, Walk = 2f },
                new Case { Name = "life-size-stairs", Ground = Stairs, Yaw = 90f, Y = 0.5f, Z = 0.25f, Size = 19f },
            };
            if (house != null) { cases.Add(new Case { Name = "neighbour-slope", Ground = Slope, Yaw = 90f, Neighbour = true }); cases.Add(new Case { Name = "neighbour-book", Ground = Book, Neighbour = true }); }
            try
            {
                foreach (Case c in cases)
                {
                    Texture2D before = Try(c, c.Neighbour ? house.GetComponentInChildren<Animator>() : body, false), after = Try(c, c.Neighbour ? house.GetComponentInChildren<Animator>() : body, true);
                    var both = new Texture2D(before.width * 2, before.height, TextureFormat.RGB24, false); both.SetPixels(0, 0, before.width, before.height, before.GetPixels()); both.SetPixels(before.width, 0, after.width, after.height, after.GetPixels());
                    File.WriteAllBytes(Folder + c.Name + ".png", both.EncodeToPNG()); Object.DestroyImmediate(before); Object.DestroyImmediate(after); Object.DestroyImmediate(both);
                }
                File.WriteAllText(Folder + "gaps.txt", Table.ToString()); Debug.Log("FeetCheck: " + Folder + "\n" + Table);
            }
            finally
            {
                FootPlant.CheckStep = 0f; Object.DestroyImmediate(_wood);
                if (SceneManager.GetActiveScene().isDirty) Debug.LogWarning("FeetCheck: the scene says it was changed. Nothing in it should be: do not save it.");
            }
        }

        private static Texture2D Try(Case c, Animator like, bool feet)
        {
            var stage = new GameObject("Feet check stage") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                stage.transform.position = Far; var ground = new GameObject("Ground").transform; ground.SetParent(stage.transform, false); c.Ground(ground, c.Size); Hide(stage);
                var who = new GameObject("Stands") { hideFlags = HideFlags.HideAndDontSave }; who.transform.SetParent(stage.transform, false);
                who.transform.localPosition = new Vector3(0f, c.Y, c.Z) * c.Size; who.transform.localRotation = Quaternion.Euler(0f, c.Yaw, 0f); who.transform.localScale = Vector3.one * c.Size;
                Animator a = Object.Instantiate(like, who.transform); a.gameObject.SetActive(true); Hide(a.gameObject); a.transform.localPosition = Vector3.zero; a.transform.localRotation = Quaternion.identity;
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.Rebind();
                var stand = who.AddComponent<Stand>(); stand.Goes = c.Walk; stand.Scale = c.Size * (c.Neighbour ? like.transform.lossyScale.y / like.transform.localScale.y : 1f);
                if (c.Neighbour) who.transform.localScale = Vector3.one * stand.Scale;
                Physics.SyncTransforms();
                foreach (AnimatorControllerParameter p in a.parameters)
                {
                    if (p.name == "Grounded") a.SetBool(p.nameHash, true); else if (p.name == "Pace") a.SetFloat(p.nameHash, 1f); else if (p.name == "MoveZ") a.SetFloat(p.nameHash, c.Walk);
                }
                FootPlant plant = feet ? FootPlant.On(a, stand) : null; if (plant != null) plant.runInEditMode = true;
                FootPlant.CheckStep = Tick; if (c.Carry) a.SetLayerWeight(a.GetLayerIndex("Carry"), 1f);
                Transform[] ankles = { a.GetBoneTransform(HumanBodyBones.LeftFoot), a.GetBoneTransform(HumanBodyBones.RightFoot) }; Transform[] toes = { a.GetBoneTransform(HumanBodyBones.LeftToes), a.GetBoneTransform(HumanBodyBones.RightToes) };
                float slid = 0f, jump = 0f, bob = 0f, deepest = 0f, sunk = 0f; int frames = 0; var was = new Vector3[2]; float hipsWas = 0f; Transform hips = a.GetBoneTransform(HumanBodyBones.Hips);
                for (int i = 0; i < 150; i++)
                {
                    if (c.Turn != 0f && i >= 60) who.transform.rotation = Quaternion.Euler(0f, c.Yaw + c.Turn * Mathf.Min(1f, (i - 60) * Tick), 0f);
                    if (c.Walk > 0f && i >= 60) { who.transform.position += who.transform.forward * (c.Walk * c.Size * Tick); if (Under(who.transform.position + Vector3.up * c.Size, who.transform, 3f * c.Size, out float y)) { Vector3 p = who.transform.position; p.y = y; who.transform.position = p; } }
                    if (c.Lift > 0f && i >= 60) { Vector3 up = Vector3.up * (c.Lift * Tick); ground.position += up; who.transform.position += up; Physics.SyncTransforms(); }
                    a.Update(Tick);
                    for (int f = 0; f < 2; f++)
                    {
                        Vector3 now = ankles[f].position; if (i > 60) { Vector3 d = now - was[f]; jump = Mathf.Max(jump, d.magnitude / stand.Scale); d.y = 0f; if (Gap(ankles[f], a, f == 0, stand.Scale, who.transform) < 0.03f) slid += d.magnitude / stand.Scale; }
                        if (i > 60) { float low = Mathf.Min(Gap(ankles[f], a, f == 0, stand.Scale, who.transform), ToeGap(toes[f], stand.Scale, who.transform)); deepest = Mathf.Min(deepest, low); sunk += Mathf.Max(0f, -low); frames++; }
                        was[f] = now;
                    }
                    if (i > 60) bob = Mathf.Max(bob, Mathf.Abs(hips.position.y - hipsWas) / stand.Scale); hipsWas = hips.position.y;
                    if (c.Walk > 0f && i >= StripFrom && (i - StripFrom) % StripEvery == 0 && (i - StripFrom) / StripEvery < StripLong)
                    {
                        Texture2D one = Shot(who.transform, stand.Scale); File.WriteAllBytes($"{Folder}strip-{c.Name}-{(feet ? "after" : "before")}-{(i - StripFrom) / StripEvery}.png", one.EncodeToPNG()); Object.DestroyImmediate(one);
                    }
                }
                Table.Append($"{c.Name,-20} {(feet ? "after " : "before")}");
                for (int f = 0; f < 2; f++) Table.Append($"  {Gap(ankles[f], a, f == 0, stand.Scale, who.transform):+0.000;-0.000}  {ToeGap(toes[f], stand.Scale, who.transform):+0.000;-0.000}");
                Table.AppendLine($"   hips {(hips.position.y - who.transform.position.y) / stand.Scale:0.000}  slid on the ground {slid:0.000}  most in a frame: foot {jump:0.000}, hips {bob:0.000}  deepest {deepest:0.000}  sunk on average {sunk / Mathf.Max(1, frames):0.000}" + (plant != null ? $"  weight {plant.Weight:0.00}" : ""));
                return Shot(who.transform, stand.Scale);
            }
            finally { Object.DestroyImmediate(stage); }
        }

        private static float Gap(Transform ankle, Animator a, bool left, float size, Transform self) => Under(ankle.position + Vector3.up * (0.5f * size), self, 2f * size, out float y) ? (ankle.position.y - y) / size - (left ? a.leftFeetBottomHeight : a.rightFeetBottomHeight) : 9f;
        private static float ToeGap(Transform toe, float size, Transform self) => toe != null && Under(toe.position + Vector3.up * (0.5f * size), self, 2f * size, out float y) ? (toe.position.y - y) / size : 9f;

        private static bool Under(Vector3 at, Transform self, float far, out float y)
        {
            y = 0f; float best = float.MaxValue;
            foreach (RaycastHit h in Physics.RaycastAll(at, Vector3.down, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!h.transform.IsChildOf(self) && h.distance < best) { best = h.distance; y = h.point.y; }
            return best < float.MaxValue;
        }

        // ---------- the grounds, own units ----------

        private static void Box(Transform on, Vector3 at, Vector3 size, Quaternion turn, float s)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(on, false); b.transform.localPosition = at * s; b.transform.localRotation = turn; b.transform.localScale = size * s; b.GetComponent<Renderer>().sharedMaterial = _wood;
        }

        private static void Floor(Transform on, float s) => Box(on, new Vector3(0f, -0.5f, 0f), new Vector3(8f, 1f, 8f), Quaternion.identity, s);
        /// <summary>Stairs of 0.25 by 0.5 going up ahead; the body stands on the first with the next close before it.</summary>
        private static void Stairs(Transform on, float s) { for (int i = -3; i < 6; i++) Box(on, new Vector3(0f, i * 0.25f - 0.5f + 0.25f, i * 0.5f), new Vector3(3f, 1f, 0.5f), Quaternion.identity, s); }
        private static void LongStairs(Transform on, float s) { for (int i = -3; i < 40; i++) Box(on, new Vector3(0f, i * 0.25f - 0.5f + 0.25f, i * 0.5f), new Vector3(1.2f, 1f, 0.5f), Quaternion.identity, s); }
        private static void LongFloor(Transform on, float s) => Box(on, new Vector3(0f, -0.5f, 0f), new Vector3(3f, 1f, 60f), Quaternion.identity, s);
        private static void LongSlope(Transform on, float s) { Quaternion t = Quaternion.Euler(-22f, 0f, 0f); Box(on, t * new Vector3(0f, -0.5f, 0f), new Vector3(3f, 1f, 50f), t, s); }
        private static void Slope(Transform on, float s) { Quaternion t = Quaternion.Euler(-22f, 0f, 0f); Box(on, t * new Vector3(0f, -0.5f, 0f), new Vector3(8f, 1f, 12f), t, s); }
        private static void Book(Transform on, float s) { Floor(on, s); Box(on, new Vector3(-0.32f, 0.08f, 0.05f), new Vector3(0.5f, 0.16f, 0.7f), Quaternion.identity, s); }
        private static void Edge(Transform on, float s) => Box(on, new Vector3(-1.46f, -0.5f, 0f), new Vector3(3f, 1f, 3f), Quaternion.identity, s);

        private static void Hide(GameObject of) { foreach (Transform t in of.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave; }

        private static Texture2D Shot(Transform who, float s)
        {
            var eye = new GameObject("Feet check eye") { hideFlags = HideFlags.HideAndDontSave }; eye.transform.SetParent(who.parent, false); var lamp = new GameObject("Feet check lamp") { hideFlags = HideFlags.HideAndDontSave }; lamp.transform.SetParent(who.parent, false);
            var light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.range = 12f * s; light.intensity = 9f * s * s; lamp.transform.position = who.position + new Vector3(1.6f, 2.6f, 2.2f) * s;
            Vector3 look = who.position + Vector3.up * (0.42f * s); eye.transform.position = look + new Vector3(1.75f, 0.55f, 1.25f) * s; eye.transform.LookAt(look);
            var camera = eye.AddComponent<Camera>(); camera.enabled = false; camera.fieldOfView = 42f; camera.nearClipPlane = 0.05f * s; camera.farClipPlane = 60f * s; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.16f, 0.2f, 0.28f); camera.scene = default;
            var to = new RenderTexture(620, 620, 24); var ask = new UniversalRenderPipeline.SingleCameraRequest { destination = to }; var still = new Texture2D(620, 620, TextureFormat.RGB24, false);
            foreach (SkinnedMeshRenderer r in who.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true;
            RenderPipeline.SubmitRenderRequest(camera, ask); RenderTexture was = RenderTexture.active; RenderTexture.active = to; still.ReadPixels(new Rect(0, 0, 620, 620), 0, 0); still.Apply(); RenderTexture.active = was;
            Object.DestroyImmediate(to); return still;
        }
    }
}
#endif
