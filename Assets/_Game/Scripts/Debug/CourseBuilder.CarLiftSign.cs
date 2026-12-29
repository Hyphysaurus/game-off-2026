#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0640: what tells that the platform on the road loop is a car lift: a board over its far end, read while driving on to it, and a
    /// bay painted on its floor with where it goes. Numbers and words: RoadLoopLayout. Part of the road loop's lander, and to be had by itself.</summary>
    public static partial class CourseBuilder
    {
        private const string LiftSigns = "Lift signs";

        [MenuItem("Shift Jam/House/Road Loop: Sign the Car Lift (D-0640)")]
        public static void SignCarLiftMenu()
        {
            var scene = EditorSceneManager.OpenScene(MiniGameLanding.ScenePath); var lift = Object.FindFirstObjectByType<CarLift>(); var s = AssetDatabase.LoadAssetAtPath<RoadLoopLayout>(RoadLoopLayout.Path);
            if (lift == null || s == null || !SignCarLift(lift, s)) { Debug.LogError("[RoadLoop] the car lift was not signed, nothing saved"); return; }
            EditorUtility.SetDirty(s); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[RoadLoop] the car lift is signed");
        }

        /// <summary>The pole's shape: a box shrinks flat with it. The cylinder's own capsule keeps its round ends, and stood up through the platform at the bottom, under the car.</summary>
        private static void Flattens(GameObject stick)
        {
            foreach (Collider c in stick.GetComponents<Collider>()) Object.DestroyImmediate(c); stick.AddComponent<BoxCollider>().size = new Vector3(0.8f, 2f, 0.8f);
        }

        /// <summary>False when there is no floor for the board's posts; then nothing is made.</summary>
        internal static bool SignCarLift(CarLift lift, RoadLoopLayout s)
        {
            Transform platform = lift.GetComponentInChildren<Rigidbody>().transform, deck = platform.Find("Deck");
            foreach (Transform old in lift.GetComponentsInChildren<Transform>(true).Where(t => t.name == LiftSigns).ToArray()) Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms(); DownMats.Load(); Vector3 at = deck.position, on = deck.forward, right = deck.right; Bounds shape = B(platform.gameObject);
            var red = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/Road_Red.mat"); var tape = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/Road_Tape.mat");

            Transform pole = lift.transform.Find("Pole"); if (pole == null) pole = lift.GetComponentsInParent<Transform>().Select(t => t.Find("Pole")).FirstOrDefault(t => t != null);
            if (pole != null) foreach (MeshRenderer stick in pole.GetComponentsInChildren<MeshRenderer>()) Flattens(stick.gameObject);

            // the board, on two posts behind the platform's far rail
            const float Post = 0.7f; float low = at.y + s.liftBoardOver, mid = low + s.liftBoard.y * 0.5f; Vector3 behind = at + on * (shape.extents.z + s.liftGap + 1.2f); var feet = new float[2];
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = behind + right * ((i * 2 - 1) * (s.liftBoard.x * 0.5f - 0.4f));
                if (!Physics.Raycast(new Vector3(p.x, at.y + 2f, p.z), Vector3.down, out RaycastHit floor, at.y + 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
                feet[i] = floor.point.y;
            }
            Transform signs = Child(lift.transform, LiftSigns); float top = mid + s.liftBoard.y * 0.56f + 0.3f;
            for (int i = 0; i < 2; i++) { Vector3 p = behind + right * ((i * 2 - 1) * (s.liftBoard.x * 0.5f - 0.4f)); Cube("Post", signs, new Vector3(p.x, (feet[i] + top) * 0.5f, p.z), new Vector3(Post, top - feet[i], Post), red); }
            Vector3 face = behind - on * (Post * 0.5f + 0.2f); Sign("Board", signs, new Vector3(face.x, mid, face.z), -on, s.liftWords, s.liftBoard.x, s.liftBoard.y);

            // the bay on its floor: it rides and turns with the platform
            Transform bay = new GameObject(LiftSigns).transform; bay.SetPositionAndRotation(at + Vector3.up * 0.05f, deck.rotation); const float Line = 0.35f, Thick = 0.04f;
            void Strip(float x, float z, float wide, float along) { GameObject g = Cube("Line", bay, bay.TransformPoint(new Vector3(x, 0f, z)), new Vector3(wide, Thick, along), tape); g.transform.rotation = bay.rotation; Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            Vector2 h = s.liftBay; Strip(-h.x, 0f, Line, h.y * 2f); Strip(h.x, 0f, Line, h.y * 2f); Strip(0f, h.y, h.x * 2f + Line, Line);
            var words = new GameObject("Words", typeof(RectTransform)); words.transform.SetParent(bay, false); words.transform.localPosition = new Vector3(0f, 0.06f, 0f); words.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var text = words.AddComponent<TextMeshPro>(); if (SignLook.Font != null) text.font = SignLook.Font; text.rectTransform.sizeDelta = new Vector2(h.x * 2f - 1f, h.y * 2f - 1.5f); text.text = "LIFT"; text.enableAutoSizing = true; text.fontSizeMin = 0.2f; text.fontSizeMax = 200f; text.alignment = TextAlignmentOptions.Center; text.color = tape.GetColor("_BaseColor");
            bay.SetParent(platform, true); return true;
        }
    }
}
#endif
