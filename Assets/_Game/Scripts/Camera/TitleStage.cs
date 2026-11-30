using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// The title screen's own view (D-0276): the title is shown by this camera, never by the game's. The menu model's
    /// overlay camera stacks on <see cref="View"/>, so the title stands whether or not the game's camera is there or on.
    /// It stands where the scene's TitleShot says, or, with none, where the game's view stood when the title rose (the
    /// game frozen behind the menu, as before), and draws as that view does (lens, layers, background, post). Made from
    /// Resources/Titles/TitleStage (a Camera, a ViewSource of the Title role, its own AudioListener, this; Shift Jam >
    /// Views > Make Title Stage). Raised with the title, lowered when the game starts, gone with the title.
    /// </summary>
    [RequireComponent(typeof(ViewSource))]
    [DisallowMultipleComponent]
    public sealed class TitleStage : MonoBehaviour
    {
        public const string PrefabPath = "Titles/TitleStage";

        private ViewSource _source;

        /// <summary>The title's camera (a base camera: the menu model stacks its overlay on it).</summary>
        public Camera View => Source.View;

        private ViewSource Source => _source != null ? _source : (_source = GetComponent<ViewSource>());

        /// <summary>A stage for the title, framed and showing; null when the prefab is not there (the title then shows
        /// on whatever view is current and its menu draws itself).</summary>
        public static TitleStage Raise()
        {
            var prefab = Resources.Load<TitleStage>(PrefabPath);
            if (prefab == null) { Debug.LogWarning("TitleStage: no Resources/" + PrefabPath + " (Shift Jam > Views > Make Title Stage)."); return null; }
            Camera stoodFor = GameView.Current;   // read before the stage comes on and becomes current
            TitleStage stage = Instantiate(prefab);
            stage.name = "TitleStage";
            stage.Frame(stoodFor);
            return stage;
        }

        /// <summary>Takes the title off the screen: the game's view shows again (the stage is kept until the title goes).</summary>
        public void Lower() => gameObject.SetActive(false);

        private void Frame(Camera stoodFor)
        {
            Camera view = View;
            TitleShot shot = TitleShot.Current;
            if (stoodFor != null)
            {
                // Draw as the game's view does: what it sees, how it clears, its post and anti-aliasing.
                view.cullingMask = stoodFor.cullingMask;
                view.clearFlags = stoodFor.clearFlags;
                view.backgroundColor = stoodFor.backgroundColor;
                view.nearClipPlane = stoodFor.nearClipPlane;
                view.farClipPlane = stoodFor.farClipPlane;
                view.fieldOfView = stoodFor.fieldOfView;
                UniversalAdditionalCameraData from = stoodFor.GetUniversalAdditionalCameraData(), to = view.GetUniversalAdditionalCameraData();
                if (from != null && to != null)
                {
                    to.renderPostProcessing = from.renderPostProcessing;
                    to.antialiasing = from.antialiasing;
                    to.antialiasingQuality = from.antialiasingQuality;
                    to.volumeLayerMask = from.volumeLayerMask;
                    to.renderShadows = from.renderShadows;
                }
            }
            Transform pose = shot != null ? shot.transform : stoodFor != null ? stoodFor.transform : null;
            if (pose != null) transform.SetPositionAndRotation(pose.position, pose.rotation);
            if (shot != null) view.fieldOfView = shot.FieldOfView;
        }
    }
}
