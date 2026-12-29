using UnityEngine;

/// <summary>
/// Tints the closed tiles on the map. Follows the policy, whoever changes it.
/// </summary>
public class ClosedAreaOverlay : MonoBehaviour
{
  [SerializeField] private Sprite diamondSprite;
  [SerializeField] private Color color = new Color(0.8f, 0.1f, 0.2f, 0.4f);

  private MapLayer layer;
  private IVillagePolicy policy;

  void Start()
  {
    // Above the ground and the berries of every tile, below trees, houses and villagers
    layer = GridEnvironment.Instance.Map.AddFlatLayer("Closed land", MapView.ClosedLandOrder, color);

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

  private void OnClosedAreaChanged(Vector2Int position, bool closed) => layer.Set(position, closed ? diamondSprite : null);
}
