using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>North-up HUD glyphs. The inner dart follows the player's body; the outer chevron follows that player's view.</summary>
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(1000)]
    public sealed class MinimapHeadings : MaskableGraphic
    {
        private const float FlatThreshold = 0.0001f;
        private const float ChangeThreshold = 0.000001f;
        private MinimapTracker tracker;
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
            Camera camera = player != null ? PlayerSlot.ViewFor(player) : null;
            bool hasBody = player != null, hasView = camera != null && camera.isActiveAndEnabled;
            Vector2 nextBody = hasBody ? Horizontal(player.forward, body) : body;
            // At the pole the forward vector has no compass bearing; keep the last meaningful heading.
            Vector2 nextView = hasView ? Horizontal(camera.transform.forward, view) : view;
            if (showBody == hasBody && showView == hasView && (nextBody-body).sqrMagnitude < ChangeThreshold && (nextView-view).sqrMagnitude < ChangeThreshold) return;
            body = nextBody; view = nextView; showBody = hasBody; showView = hasView;
            SetVerticesDirty();
        }

        private static Vector2 Horizontal(Vector3 direction, Vector2 fallback)
        {
            Vector2 flat = new Vector2(direction.x, direction.z);
            return flat.sqrMagnitude < FlatThreshold ? fallback : flat.normalized;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (showView)
            {
                Chevron(mesh, view, 8, 18, 12, 7, PixelKit.Ink);
                Chevron(mesh, view, 6, 16, 12, 10, PixelKit.Gold);
            }
            if (showBody)
            {
                Dart(mesh, body, 7, 10, -7, -3, PixelKit.Ink);
                Dart(mesh, body, 4.5f, 7, -4.5f, -1.5f, PixelKit.Cyan);
            }
        }

        private static void Dart(VertexHelper mesh, Vector2 dir, float w, float tip, float tail, float notch, Color32 tint)
        {
            Triangle(mesh,dir,new Vector2(0,tip),new Vector2(w,tail),new Vector2(0,notch),tint);
            Triangle(mesh,dir,new Vector2(0,tip),new Vector2(0,notch),new Vector2(-w,tail),tint);
        }

        private static void Chevron(VertexHelper mesh, Vector2 dir, float w, float tip, float notch, float tail, Color32 tint)
        {
            Dart(mesh,dir,w,tip,tail,notch,tint);
        }

        private static void Triangle(VertexHelper mesh, Vector2 dir, Vector2 a, Vector2 b, Vector2 c, Color32 tint)
        {
            int start = mesh.currentVertCount;
            Vector2 right = new Vector2(dir.y, -dir.x);
            mesh.AddVert(right*a.x + dir*a.y,tint,Vector2.zero);
            mesh.AddVert(right*b.x + dir*b.y,tint,Vector2.zero);
            mesh.AddVert(right*c.x + dir*c.y,tint,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);
        }
    }
}
