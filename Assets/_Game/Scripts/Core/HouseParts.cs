using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// The house is kept in several scene files and played as one. This stands in the house scene, loads each part
    /// beside it and merges it in, so that everything that asks "is this in my scene?" or finds a thing by its path
    /// goes on working. A part is loaded a frame after the house: nothing in the house may count on it in Awake or
    /// Start. A part must hold no serialized link to another scene (Shift Jam > House > Check The Scene lists them).
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class HouseParts : MonoBehaviour
    {
        /// <summary>Where the parts' scene files are; a scene in here is never played alone.</summary>
        public const string Folder = "/Scenes/House/";

        [SerializeField, Tooltip("The scene names of the parts. Each must be in the build's scene list.")] private string[] parts = new string[0];

        public IReadOnlyList<string> Parts => parts;

        public static string PathOf(string part) => "Assets/_Game" + Folder + part + ".unity";

        private void Awake()
        {
            SceneManager.sceneLoaded += Loaded;
            foreach (string part in parts)
                if (!SceneManager.GetSceneByName(part).IsValid()) SceneManager.LoadScene(part, LoadSceneMode.Additive);
        }

        // A part already open in the editor when Play was pressed, and loaded before this subscribed.
        private void Start()
        {
            foreach (string part in parts) Merge(SceneManager.GetSceneByName(part));
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= Loaded;

        private void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive && System.Array.IndexOf(parts, scene.name) >= 0) Merge(scene);
        }

        private void Merge(Scene part)
        {
            if (part.IsValid() && part.isLoaded && part != gameObject.scene) SceneManager.MergeScenes(part, gameObject.scene);
        }
    }
}
