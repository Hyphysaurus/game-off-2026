using UnityEngine;
using UnityEngine.UI;

// HouseMapHud makes the map visible at order 900; project after that, before the glyphs read the map scale.
[DefaultExecutionOrder(950)]
public class MinimapTracker : MonoBehaviour
{
    public Transform player;
    public RectTransform playerPin;
    public Vector2 minBounds;
    public Vector2 maxBounds;

    private Image mapImage;
    private Transform resolvedPlayer;
    private ShiftJam.FirstPersonMode firstPerson;

    internal ShiftJam.FirstPersonBody FirstPersonBody
    {
        get
        {
            if (resolvedPlayer != player)
            {
                resolvedPlayer = player;
                firstPerson = player != null ? player.GetComponent<ShiftJam.FirstPersonMode>() : null;
            }
            return firstPerson != null && player != null ? firstPerson.Body : null;
        }
    }

    // The riding rig shares the root's pose; the detached controller has its own feet and facing.
    internal Transform TrackedBody
    {
        get
        {
            var eyes = FirstPersonBody;
            return eyes != null && !eyes.Riding ? eyes.transform : player;
        }
    }

    private void OnEnable()
    {
        if (mapImage == null) TryGetComponent(out mapImage);
        UpdatePin();
    }

    private void LateUpdate() => UpdatePin();

    private void UpdatePin()
    {
        if (player == null || playerPin == null || !(transform is RectTransform mapRect)) return;

        Vector2 worldSize = maxBounds - minBounds;
        Rect layout = mapRect.rect;
        if (worldSize.x <= 0f || worldSize.y <= 0f || layout.width <= 0f || layout.height <= 0f) return;

        // Calibrated across the entire north-up scan: +X is right, +Z is up. Transparent artwork margins
        // still represent world space. Fit the full sprite into the Image exactly as uGUI does.
        Rect imageRect = GetScanRect(layout);
        Vector3 position = TrackedBody.position;
        Vector2 pinPosition = new Vector2(
            Mathf.Lerp(imageRect.xMin, imageRect.xMax, Mathf.InverseLerp(minBounds.x, maxBounds.x, position.x)),
            Mathf.Lerp(imageRect.yMin, imageRect.yMax, Mathf.InverseLerp(minBounds.y, maxBounds.y, position.z)));
        Vector2 anchor = new Vector2((pinPosition.x - layout.xMin) / layout.width,
            (pinPosition.y - layout.yMin) / layout.height);
        if (playerPin.anchorMin != anchor) playerPin.anchorMin = anchor;
        if (playerPin.anchorMax != anchor) playerPin.anchorMax = anchor;
        if (playerPin.anchoredPosition != Vector2.zero) playerPin.anchoredPosition = Vector2.zero;

        // Use the same X/Z projection for a direction as for a displacement on a non-square image.
        MapUnitsPerWorldUnit = new Vector2(imageRect.width / worldSize.x, imageRect.height / worldSize.y);
    }

    internal Vector2 MapUnitsPerWorldUnit { get; private set; } = Vector2.one;

    private Rect GetScanRect(Rect layout)
    {
        if (mapImage == null) return layout;
        Rect drawRect = mapImage.GetPixelAdjustedRect();
        Sprite sprite = mapImage.overrideSprite;
        if (!mapImage.preserveAspect || sprite == null || drawRect.width <= 0f || drawRect.height <= 0f ||
            (mapImage.type != Image.Type.Simple && mapImage.type != Image.Type.Filled)) return drawRect;

        Rect spriteRect = sprite.rect;
        if (spriteRect.width <= 0f || spriteRect.height <= 0f) return drawRect;
        // Fitting a uGUI Image aligns unused space to the RectTransform pivot, not necessarily its center.
        float aspect = spriteRect.width / spriteRect.height;
        float width = Mathf.Min(drawRect.width, drawRect.height * aspect);
        float height = Mathf.Min(drawRect.height, drawRect.width / aspect);
        Vector2 pivot = mapImage.rectTransform.pivot;
        return new Rect(drawRect.x + (drawRect.width - width) * pivot.x,
            drawRect.y + (drawRect.height - height) * pivot.y, width, height);
    }
}
