using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>North-up HUD glyphs: a filled dart for the body and a separate open chevron for the view.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer)), DefaultExecutionOrder(1000)]
    public sealed class MinimapHeadings : MaskableGraphic
    {
        private const float FlatThresholdSquared = 0.0001f;
        private const float DirectionChangeSquared = 0.000001f;

        // In the existing 38 x 38 HUD rect, the dart stays inside radius 10 and the chevron outside radius 13.
        private const float BodyTip = 10f;
        private const float BodyHalfWidth = 7f;
        private const float BodyTail = -6.5f;
        private const float BodyNotch = -3f;
        private const float ViewTip = 18.5f;
        private const float ViewHalfWidth = 9f;
        private const float ViewTail = 11f;
        private const float ViewNotch = 14f;
        private const float BodyColorTip = 7.2f;
        private const float BodyColorHalfWidth = 4.5f;
        private const float BodyColorTail = -3.7f;
        private const float BodyColorNotch = -1.3f;
        private const float ViewColorTip = 17.1f;
        private const float ViewColorHalfWidth = 6.4f;
        private const float ViewColorTail = 12.5f;
        private const float ViewColorNotch = 14.8f;

        private MinimapTracker tracker;
        private Transform trackedPlayer;
        private Vector2 lastBodyBearing = Vector2.up, lastViewBearing = Vector2.up;
        private Vector2 body = Vector2.up, view = Vector2.up;
        private bool showBody, showView;

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            tracker = GetComponentInParent<MinimapTracker>();
            UpdateHeadings();
        }

        private void LateUpdate() => UpdateHeadings();

        private void UpdateHeadings()
        {
            Transform player = tracker != null ? tracker.player : null;
            if (player != trackedPlayer)
            {
                trackedPlayer = player;
                lastBodyBearing = lastViewBearing = Vector2.up;
            }

            FirstPersonBody eyeBody = tracker != null ? tracker.FirstPersonBody : null;
            Transform facing = tracker != null ? tracker.TrackedBody : null;
            Camera camera = player != null ? PlayerSlot.ViewFor(player) : null;
            bool hasBody = facing != null;
            bool hasView = camera != null && camera.isActiveAndEnabled;
            if (hasBody) lastBodyBearing = Horizontal(facing.forward, lastBodyBearing);
            if (hasView)
            {
                Transform eyes = camera.transform;
                // FirstPersonLook writes this same Camera with zero roll. Its right axis encodes yaw even if
                // pitch + recoil reaches or crosses 90 degrees; a flattened forward would freeze or flip there.
                Vector3 heading = eyeBody != null ? Vector3.Cross(eyes.right, Vector3.up) : eyes.forward;
                // Shoulder, vehicle and Flat all use the actual rendered camera bearing; no compass at its pole.
                lastViewBearing = Horizontal(heading, lastViewBearing);
            }

            Vector2 projection = tracker != null ? tracker.MapUnitsPerWorldUnit : Vector2.one;
            Vector2 nextBody = Vector2.Scale(lastBodyBearing, projection).normalized;
            Vector2 nextView = Vector2.Scale(lastViewBearing, projection).normalized;
            if (showBody == hasBody && showView == hasView && (nextBody - body).sqrMagnitude < DirectionChangeSquared &&
                (nextView - view).sqrMagnitude < DirectionChangeSquared) return;

            body = nextBody;
            view = nextView;
            showBody = hasBody;
            showView = hasView;
            SetVerticesDirty();
        }

        private static Vector2 Horizontal(Vector3 direction, Vector2 fallback)
        {
            Vector2 flat = new Vector2(direction.x, direction.z);
            return flat.sqrMagnitude < FlatThresholdSquared ? fallback : flat.normalized;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (showView)
            {
                AddGlyph(mesh, view, ViewHalfWidth, ViewTip, ViewTail, ViewNotch, PixelKit.Ink);
                AddGlyph(mesh, view, ViewColorHalfWidth, ViewColorTip, ViewColorTail, ViewColorNotch, PixelKit.Gold);
            }
            if (showBody)
            {
                AddGlyph(mesh, body, BodyHalfWidth, BodyTip, BodyTail, BodyNotch, PixelKit.Ink);
                AddGlyph(mesh, body, BodyColorHalfWidth, BodyColorTip, BodyColorTail, BodyColorNotch, PixelKit.Cyan);
            }
        }

        // Two triangles meet along the center line. For the view glyph they form a chevron, not a second dart
        // at the player position, so both remain visible even when pointing in exactly the same direction.
        private static void AddGlyph(VertexHelper mesh, Vector2 direction, float halfWidth, float tip, float tail,
            float notch, Color32 tint)
        {
            Vector2 right = new Vector2(direction.y, -direction.x);
            int start = mesh.currentVertCount;
            mesh.AddVert(direction * tip, tint, Vector2.zero);
            mesh.AddVert(direction * tail + right * halfWidth, tint, Vector2.zero);
            mesh.AddVert(direction * notch, tint, Vector2.zero);
            mesh.AddVert(direction * tail - right * halfWidth, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
