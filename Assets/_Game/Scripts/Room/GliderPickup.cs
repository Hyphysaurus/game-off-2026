using UnityEngine;

namespace ShiftJam
{
    /// <summary>A folded paper plane on a small stack of paper (D-0611): it gives a plane, or a fresh one for a used one, as often as
    /// wanted. The desk, bed and sill use Interact; the sprint-gap approach gives it on contact.</summary>
    public sealed class GliderPickup : MonoBehaviour, IInteractable
    {
        private const string ApproachName = "Paper plane - sprint approach";
        private const float HallClearHeight = 14f;
        private const float PaperFloorClearance = 0.04f;
        private const float MinimumMeshLength = 0.001f;
        private const float PlayerLookupSeconds = 1f;

        [SerializeField, Tooltip("Shown next to Interact on optional pickups.")] private string prompt = "Take the paper plane";
        [SerializeField, Tooltip("The folded plane: hidden while the player has a fresh one. The sheets under it stay.")] private GameObject display;

        private Glider _player;
        private float _nextLook;
        private bool _collectOnContact;
        public bool CollectOnContact => _collectOnContact;

        private void Start()
        {
            GlideSettings s = GlideSettings.Load();
            if (display != null && s != null && s.flights > 0) PaperBits.Stack(transform, display.transform, s.sheetLook);
            PickupCue.Attach(this, display != null ? display.transform : transform);
        }

        /// <summary>Put the folded plane on the checkpoint floor, pointing at the gap. The separate full-height trigger
        /// covers the approach even if the player jumps over the model; it never changes the checkpoint or blocks a body.</summary>
        internal static void PlaceOnApproach(Checkpoint checkpoint, Vector3 gapPosition)
        {
            if (checkpoint == null || checkpoint.transform.Find(ApproachName) != null || !checkpoint.TryGetComponent(out BoxCollider checkpointBox)) return;
            var settings = GlideSettings.Load();
            if (settings == null || settings.planePrefab == null)
            {
                Debug.LogWarning("Cannot place the sprint approach paper plane: Glide has no plane prefab.", checkpoint);
                return;
            }

            var station = new GameObject(ApproachName);
            station.SetActive(false);
            station.transform.SetParent(checkpoint.transform, false);
            Vector3 floor = checkpointBox.center - Vector3.up * (checkpointBox.size.y * 0.5f);
            station.transform.localPosition = floor;
            var pickup = station.AddComponent<GliderPickup>();
            pickup._collectOnContact = true;
            var trigger = station.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(checkpointBox.size.x, HallClearHeight, checkpointBox.size.z);
            trigger.center = Vector3.up * (HallClearHeight * 0.5f);

            Transform plane = Instantiate(settings.planePrefab, station.transform, false).transform;
            foreach (Collider solid in plane.GetComponentsInChildren<Collider>(true)) solid.enabled = false;
            Vector3 forward = station.transform.InverseTransformPoint(gapPosition);
            forward.y = 0f;
            Quaternion towardGap = forward.sqrMagnitude > Mathf.Epsilon ? Quaternion.LookRotation(forward) : Quaternion.identity;
            plane.SetLocalPositionAndRotation(Vector3.zero, towardGap * Quaternion.Euler(settings.planeEuler));
            plane.localScale = Vector3.one;
            Bounds mesh = Glider.BoundsIn(plane, station.transform);
            float length = Mathf.Max(mesh.size.x, mesh.size.z);
            if (length > MinimumMeshLength)
            {
                float scale = settings.planeLength / length;
                plane.localScale = Vector3.one * scale;
                plane.localPosition = Vector3.up * PaperFloorClearance - new Vector3(mesh.center.x, mesh.min.y, mesh.center.z) * scale;
            }
            pickup.display = plane.gameObject;
            station.SetActive(true);
        }

        /// <summary>Only optional, uncollected planes offer a manual interaction.</summary>
        public string PromptFor(Interactor who)
        {
            if (_collectOnContact || who == null || !who.TryGetComponent(out Glider glider)) return null;
            return glider.WantsPaper ? prompt : null;
        }

        /// <summary>Take a manual pickup using the same ownership path as the checkpoint grant.</summary>
        public void Interact(Interactor who)
        {
            if (!_collectOnContact && who != null && who.TryGetComponent(out Glider glider)) Collect(glider);
        }

        private void OnTriggerEnter(Collider other) => TryCollectOnApproach(other);
        // Continue can put the player inside this volume before the title closes. Don't require them to leave and re-enter.
        private void OnTriggerStay(Collider other) => TryCollectOnApproach(other);

        private void TryCollectOnApproach(Collider other)
        {
            if (!_collectOnContact || TitleMenu.IsOpen || PauseMenu.IsOpen || GameFlow.ShowingCard || Opening.Playing) return;
            Shifter player = PlayerTouch.Find(other, out _);
            if (player != null && player.TryGetComponent(out Glider glider) && glider.WantsPaper && !glider.Gliding) Collect(glider);
        }

        private void Collect(Glider glider)
        {
            if (!glider.WantsPaper) return;
            glider.Give();
            _player = glider;
            Show();
        }

        private void Update()
        {
            if (_player == null && Time.unscaledTime >= _nextLook) { _nextLook = Time.unscaledTime + PlayerLookupSeconds; _player = FindFirstObjectByType<Glider>(); }
            Show();
        }

        private void Show()
        {
            bool show = _player == null || _player.WantsPaper;
            if (display != null && display.activeSelf != show) display.SetActive(show);
        }
    }
}
