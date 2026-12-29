using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where villagers build their homes: as close to the village centre as they can, without being walled in by neighbours,
/// and rather not on land that feeds or heats them.
/// </summary>
public static class HomeSiteChooser
{
  private static readonly HashSet<Tile> neighbours = new HashSet<Tile>();

  /// <returns>The entrance of the best free place around the centre, or null if there is none</returns>
  public static Tile Choose(Agent agent, Tile center, BuildingData house, GameConfig.SettlementConfig config)
  {
    Tile best = null;
    float bestScore = float.MaxValue;
    foreach (Tile tile in GridEnvironment.Instance.GetNeighboringTiles(center, config.radius))
    {
      if (tile.IsOccupied() || tile.IsKeptFree)
        continue;

      float distance = Vector2Int.Distance(tile.GridPosition, center.GridPosition);
      float score = GetScore(distance, CountNeighbours(tile, house), IsWild(tile, house), config) + Random.value * config.scatter;
      // The slowest check comes last
      if (score < bestScore && CanSettle(agent, tile, house))
      {
        bestScore = score;
        best = tile;
      }
    }
    return best;
  }

  /// <summary>Whether a villager can build a house with its entrance on this tile, and accepts to.</summary>
  public static bool CanSettle(Agent agent, Tile entrance, BuildingData house)
  {
    return BuildingPlacementService.Validate(entrance, house).IsValid
      && GridEnvironment.Instance.GetLand(entrance, house).TrueForAll(agent.MayUseTile);
  }

  private static bool IsWild(Tile entrance, BuildingData house)
  {
    foreach (Vector2Int position in new Footprint(entrance.GridPosition, house.Size).Tiles)
    {
      if (GridEnvironment.Instance.TryGetTile(position, out Tile covered)
          && (covered.GetResourceAmount(ResourceType.Wood) > 0 || covered.GetResourceAmount(ResourceType.Berries) > 0))
        return true;
    }
    return false;
  }

  // Buildings that would touch the house
  private static int CountNeighbours(Tile entrance, BuildingData house)
  {
    neighbours.Clear();
    foreach (Vector2Int position in new Footprint(entrance.GridPosition, house.Size).Surroundings)
    {
      if (GridEnvironment.Instance.TryGetTile(position, out Tile near) && near.IsOccupied())
        neighbours.Add(near.Entrance);
    }
    return neighbours.Count;
  }

  /// <summary>How inconvenient a tile is, counted in tiles of distance to the centre. Lowest is best.</summary>
  public static float GetScore(float distance, int neighbours, bool isWild, GameConfig.SettlementConfig config)
  {
    int tooMany = Mathf.Max(0, neighbours - config.comfortableNeighbours);
    return distance + tooMany * config.crowdingCost + (isWild ? config.wildLandCost : 0f);
  }
}
