using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The policy data of one village. Only VillageOrders writes to it.
/// </summary>
public class VillagePolicy : IVillagePolicy
{
  private readonly HashSet<Vector2Int> closedTiles = new HashSet<Vector2Int>();

  public float TaxRate { get; set; }

  // Nobody unless decided otherwise
  private readonly Dictionary<ResourceType, DistributionRule> distribution = new Dictionary<ResourceType, DistributionRule>();

  public DistributionRule GetDistribution(ResourceType resourceType)
  {
    return distribution.TryGetValue(resourceType, out DistributionRule rule) ? rule : DistributionRule.Nobody;
  }

  public void SetDistribution(ResourceType resourceType, DistributionRule rule) => distribution[resourceType] = rule;

  public bool IsClosed(Vector2Int gridPosition) => closedTiles.Contains(gridPosition);
  public int ClosedTileCount => closedTiles.Count;
  public IEnumerable<Vector2Int> ClosedTiles => closedTiles;

  public event Action<Vector2Int, bool> ClosedAreaChanged;

  public void SetClosed(Vector2Int gridPosition, bool closed)
  {
    bool changed = closed ? closedTiles.Add(gridPosition) : closedTiles.Remove(gridPosition);
    if (changed)
      ClosedAreaChanged?.Invoke(gridPosition, closed);
  }
}
