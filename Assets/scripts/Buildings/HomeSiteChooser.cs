using UnityEngine;

/// <summary>
/// Where villagers build their homes: as close to the village centre as they can, without being walled in by neighbours,
/// and rather not on land that feeds or heats them.
/// </summary>
public static class HomeSiteChooser
{
  /// <returns>The best free tile around the centre, or null if there is none</returns>
  public static Tile Choose(Agent agent, Tile center, GameConfig.SettlementConfig config)
  {
    Tile best = null;
    float bestScore = float.MaxValue;
    foreach (Tile tile in GridEnvironment.Instance.GetNeighboringTiles(center, config.radius))
    {
      if (!BuildingPlacementService.IsBuildableTile(tile) || !agent.MayUseTile(tile))
        continue;

      int neighbours = GridEnvironment.Instance.GetNeighboringTiles(tile, 1).FindAll(near => near.IsOccupied()).Count;
      bool isWild = tile.GetResourceAmount(ResourceType.Wood) > 0 || tile.GetResourceAmount(ResourceType.Berries) > 0;
      float distance = Vector2Int.Distance(tile.GridPosition, center.GridPosition);
      float score = GetScore(distance, neighbours, isWild, config) + Random.value * config.scatter;
      if (score < bestScore)
      {
        bestScore = score;
        best = tile;
      }
    }
    return best;
  }

  /// <summary>How inconvenient a tile is, counted in tiles of distance to the centre. Lowest is best.</summary>
  public static float GetScore(float distance, int neighbours, bool isWild, GameConfig.SettlementConfig config)
  {
    int tooMany = Mathf.Max(0, neighbours - config.comfortableNeighbours);
    return distance + tooMany * config.crowdingCost + (isWild ? config.wildLandCost : 0f);
  }
}
