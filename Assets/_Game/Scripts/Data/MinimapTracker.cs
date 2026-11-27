using UnityEngine;

public class MinimapTracker : MonoBehaviour
{
    public Transform player;
    public RectTransform playerPin;
    public Vector2 minBounds;
    public Vector2 maxBounds;

    private void LateUpdate()
    {
        if (player == null || playerPin == null) return;

        // Anchor in the map rectangle itself: its pivot, HUD scale and resolution do not change the projection.
        Vector3 position = player.position;
        Vector2 anchor = new Vector2(
            Mathf.InverseLerp(minBounds.x, maxBounds.x, position.x),
            Mathf.InverseLerp(minBounds.y, maxBounds.y, position.z));
        if (playerPin.anchorMin != anchor) playerPin.anchorMin = anchor;
        if (playerPin.anchorMax != anchor) playerPin.anchorMax = anchor;
        if (playerPin.anchoredPosition != Vector2.zero) playerPin.anchoredPosition = Vector2.zero;
    }
}
