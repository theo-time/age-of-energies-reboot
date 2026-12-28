using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tints the closed tiles on the map. Follows the policy, whoever changes it.
/// </summary>
public class ClosedAreaOverlay : MonoBehaviour
{
  [SerializeField] private Sprite diamondSprite;
  [SerializeField] private Color color = new Color(0.8f, 0.1f, 0.2f, 0.4f);
  [Tooltip("Moves the diamond of the sprite onto the center of the tile")]
  [SerializeField] private float yOffset = 0f;

  private readonly Dictionary<Vector2Int, GameObject> markers = new Dictionary<Vector2Int, GameObject>();
  private IVillagePolicy policy;

  void Start()
  {
    policy = Village.Instance.Policy;
    policy.ClosedAreaChanged += OnClosedAreaChanged;
    foreach (Vector2Int position in policy.ClosedTiles)
      OnClosedAreaChanged(position, true);
  }

  void OnDestroy()
  {
    if (policy != null)
      policy.ClosedAreaChanged -= OnClosedAreaChanged;
  }

  private void OnClosedAreaChanged(Vector2Int position, bool closed)
  {
    // Markers are kept and reused: players repaint the same places
    if (!markers.TryGetValue(position, out GameObject marker))
    {
      if (!closed)
        return;
      marker = CreateMarker(position);
      markers[position] = marker;
    }
    marker.SetActive(closed);
  }

  private GameObject CreateMarker(Vector2Int position)
  {
    Vector2 isoPosition = IsometricUtils.GridToIso(position);
    var marker = new GameObject($"Closed_{position.x}_{position.y}");
    marker.transform.SetParent(transform, false);
    marker.transform.position = new Vector3(isoPosition.x, isoPosition.y + yOffset, 0f);

    var markerRenderer = marker.AddComponent<SpriteRenderer>();
    markerRenderer.sprite = diamondSprite;
    markerRenderer.color = color;
    markerRenderer.sortingLayerName = "Ground";
    // Above the ground and the berries of every tile, below trees, houses and villagers (Agent layer).
    // The tile highlight is one step above.
    markerRenderer.sortingOrder = short.MaxValue - 1;
    return marker;
  }
}
