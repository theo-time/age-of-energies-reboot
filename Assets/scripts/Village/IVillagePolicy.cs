using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The rules a village currently lives under, as its villagers see them: read-only, and with no trace of
/// who decided them (the player, an AI, or nobody in a sandbox). Rulers change them through VillageOrders.
/// </summary>
public interface IVillagePolicy
{
  /// <summary>Share of everything gathered that goes to the common store, 0 to 1.</summary>
  float TaxRate { get; }

  /// <summary>Who receives this resource from the common store.</summary>
  DistributionRule GetDistribution(ResourceType resourceType);

  /// <summary>Closed tiles are off limits for gathering and for building homes. They still grow back.</summary>
  bool IsClosed(Vector2Int gridPosition);
  int ClosedTileCount { get; }
  IEnumerable<Vector2Int> ClosedTiles { get; }

  /// <summary>Raised with the tile and its new state (true = closed).</summary>
  event Action<Vector2Int, bool> ClosedAreaChanged;
}
