#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Pictures of every side of the toy box (D-0612) without playing: into Logs/scene-check/menu. A copy of the open scene's
    /// player stands in it with a few of the weapons laid in; all that is made is taken away again and nothing is saved.
    /// </summary>
    internal static class MenuCheck
    {
        private const string Folder = "Logs/scene-check/menu/";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly (int arm, int x, int y)[] Laid = { (0, 0, 0), (1, 0, 1), (3, 0, 3), (5, 5, 0), (6, 5, 2) };
        private static ToyBoxView _view;

        [MenuItem("Shift Jam/Check/Pictures Of The Menu")]
        internal static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { Debug.LogWarning("MenuCheck: not while playing or compiling."); return; }
            GameObject own = GameObject.Find("Player"); ToyBoxSettings settings = ToyBoxSettings.Get();
            if (own == null || settings == null) { Debug.LogWarning("MenuCheck: no player in this scene."); return; }
            Directory.CreateDirectory(Folder);
            var before = new HashSet<GameObject>(Resources.FindObjectsOfTypeAll<GameObject>());
            try
            {
                GameObject player = UnityEngine.Object.Instantiate(own);   // a copy: the box is put on the player only in play
                player.name = "Menu check player"; player.hideFlags = HideFlags.HideAndDontSave;
                ToyBox box = player.TryGetComponent(out ToyBox there) ? there : player.AddComponent<ToyBox>();
                var things = (IList)typeof(ToyBox).GetField("_things", Any).GetValue(box);
                foreach ((int arm, int x, int y) in Laid) things.Add(new ToyBox.Thing { Weapon = settings.arms[arm].prefab, Arm = settings.arms[arm], X = x, Y = y });
                var host = new GameObject("Menu check", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
                host.AddComponent<Canvas>(); _view = host.AddComponent<ToyBoxView>();
                _view.Open(player, null, Shoot, false, ToyBoxView.Side.Paused, false, new ToyBoxView.Here { Lid = true, Gear = true, Stars = true, Recover = true });
                Shot("1-lid");
                Hand(new ToyBoxView.Hands { Y = 4 }); Hand(new ToyBoxView.Hands { Ok = true }); Shot("2-title-asked");
                Hand(new ToyBoxView.Hands { Back = true }); Hand(new ToyBoxView.Hands { Y = -3 }); Hand(new ToyBoxView.Hands { Ok = true });
                for (int i = 0; i < settings.options.Length; i++) { Shot("3-options-" + settings.options[i].title.ToLowerInvariant()); Right(); }
                Hand(new ToyBoxView.Hands { Back = true });
                Right(); Shot("4-gear"); Right(); Shot("5-weapons"); Right(); Shot("6-map"); Right(); Shot("7-stars-rooms");
                Hand(new ToyBoxView.Hands { Ok = true }); Shot("8-stars"); Hand(new ToyBoxView.Hands { Ok = true }); Shot("9-stars-more");
                Right(); _view.Now(new ToyBoxView.Here { Lid = true, Online = true }); Shot("10-party");
                Debug.Log("MenuCheck: pictures in " + Folder + " at " + _view.Picture.width + " x " + _view.Picture.height);
            }
            finally
            {
                _view = null;
                foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>())
                    if (g != null && !before.Contains(g) && !EditorUtility.IsPersistent(g) && g.transform.parent == null) UnityEngine.Object.DestroyImmediate(g);
                if (SceneManager.GetActiveScene().isDirty) Debug.LogWarning("MenuCheck: the scene says it was changed. Nothing in it should be: do not save it.");
            }
        }

        private static void Right() => Hand(new ToyBoxView.Hands { Right = true });
        private static void Hand(ToyBoxView.Hands hands) { ToyBoxView.Ask ask = _view.Act(hands, 0.2f); if (ask != ToyBoxView.Ask.Nothing) Debug.Log("MenuCheck: asked for " + ask); }

        private static void Shot(string name)
        {
            for (int i = 0; i < 4; i++) Hand(default);   // the turn done, the models in their places
            Canvas.ForceUpdateCanvases();
            Camera eye = null, sheet = null;
            foreach (Camera c in Resources.FindObjectsOfTypeAll<Camera>()) { if (c.name == "Toy box eye") eye = c; else if (c.name == "Toy box sheet camera") sheet = c; }
            if (sheet != null) sheet.Render();
            _view.Pixels.MakePixels();
            eye.Render();
            RenderTexture from = _view.Picture, was = RenderTexture.active; RenderTexture.active = from;
            var still = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
            still.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0); still.Apply();
            RenderTexture.active = was;
            File.WriteAllBytes(Folder + name + ".png", still.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(still);
        }

        private static bool Shoot(RenderTexture to)
        {
            Camera view = Camera.main; var ask = new UniversalRenderPipeline.SingleCameraRequest { destination = to };
            if (view == null || !RenderPipeline.SupportsRenderRequest(view, ask)) return false;
            RenderPipeline.SubmitRenderRequest(view, ask);
            return true;
        }
    }
}
#endif
