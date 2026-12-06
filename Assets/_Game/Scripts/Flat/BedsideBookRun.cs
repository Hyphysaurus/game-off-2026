using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Quiet optional bedroom course. Its props remain, but its rifts wait until the monster lesson is over.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class BedsideBookRun : MonoBehaviour
    {
        [SerializeField] private FlatZone zone;
        [SerializeField] private GameObject[] entrances;
        [SerializeField] private BedroomGate bedroom;
        [SerializeField, Tooltip("D-0389, his \"i dont like that the SHIFT letters are tied to that gate\": off = the rifts are open from the start. On: they wait for the bedroom's monster gate, as before.")] private bool waitForBedroomGate;
        [SerializeField] private string starId = "bedside-books";
        private float _next;
        private bool _open;
        private readonly HashSet<ShoulderCamera> _courseCameras = new HashSet<ShoulderCamera>();
        private Camera _fogCamera;
        private bool _savedFog;

        public bool Unlocked => _open;
        private void Awake() => SetOpen(false);
        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
        }

        // The side camera sits far from the toy. Dense room fog must not obscure this indoor course.
        // Scope the override to this player's render and restore it before any other camera draws.
        private void BeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (zone == null || !camera.TryGetComponent<ShoulderCamera>(out var rig)) return;
            if (zone.Holds(rig.Target)) _courseCameras.Add(rig);
            else if (!rig.LeavingRail) _courseCameras.Remove(rig);
            if (!_courseCameras.Contains(rig)) return;
            _savedFog = RenderSettings.fog;
            _fogCamera = camera;
            RenderSettings.fog = false;
        }

        private void EndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (_fogCamera == camera) RestoreFog();
        }

        private void RestoreFog()
        {
            if (_fogCamera == null) return;
            RenderSettings.fog = _savedFog;
            _fogCamera = null;
        }
        private void Start()
        {
            if (bedroom == null)
                foreach (var gate in FindObjectsByType<BedroomGate>(FindObjectsSortMode.None))
                    if (gate.gameObject.scene == gameObject.scene) { bedroom = gate; break; }
            if (bedroom == null && waitForBedroomGate) Debug.LogWarning("Bedside Book Run waits for the bedroom monster gate and found none; rifts remain closed.", this);
        }
        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            bool ready = !waitForBedroomGate || (bedroom != null && bedroom.IsOpen);
            if (!ready) { if (_open) SetOpen(false); return; }
            if (Opening.Playing || GunSnatch.CameraBusy || StarGot.TakesScreen || ToastHud.Busy ||
                TitleMenu.IsOpen || PauseMenu.IsOpen || Time.timeScale <= 0f) return;
            if (!_open) SetOpen(true);
            foreach (var rig in ShoulderCamera.All)
                if (rig != null && rig.LeavingRail) return;
            // The letters already persist per slot. Celebrate only after returning to 3D, including a later Continue.
            if (zone != null && !zone.AnyInside && FlatZone.Current == null &&
                SaveGame.Seen(SaveGame.Slot, FlatLetter.RewardKeyOf(zone.Id))) Objectives.AwardStar(starId);
        }
        private void SetOpen(bool value)
        {
            _open = value;
            if (zone != null) zone.enabled = value;
            if (entrances != null) foreach (var item in entrances) if (item != null) item.SetActive(value);
        }
        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            RestoreFog();
            _courseCameras.Clear();
            SetOpen(false);
        }
    }
}
