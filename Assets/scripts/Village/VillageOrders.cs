using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Everything a ruler can decide. This is the only way to change a village's policy: the player interface
/// calls it today, an AI ruler can call the same methods later, and a sandbox simply never does.
/// Orders are checked here, so no ruler can bypass the rules of the game.
/// </summary>
public class VillageOrders
{
  private readonly VillagePolicy policy;
  private readonly PublicWorks works;
  private readonly GameConfig config;

  public float MaxTaxRate => config.village.maxTaxRate;

  /// <summary>Villagers less loyal than this ignore the orders.</summary>
  public float DisobedienceThreshold => config.loyalty.disobeyBelow;

  public VillageOrders(VillagePolicy policy, PublicWorks works, GameConfig config)
  {
    this.policy = policy;
    this.works = works;
    this.config = config;
  }

  public void SetTaxRate(float rate)
  {
    policy.TaxRate = Mathf.Clamp(rate, 0f, MaxTaxRate);
  }

  /// <summary>Forest law: closes a tile, or opens it again.</summary>
  public void SetClosed(Vector2Int gridPosition, bool closed)
  {
    policy.SetClosed(gridPosition, closed);
  }

  /// <summary>What a ruler can have built.</summary>
  public IReadOnlyList<BuildingData> AvailableBuildings => config.buildings.publicBuildings;

  public BuildingPlacementResult CanPlaceBuilding(BuildingData building, Tile tile) => works.CanPlace(building, tile);

  /// <summary>Pays for a public building from the common store and opens its site. Villagers build it in their free time.</summary>
  public BuildingPlacementResult PlaceBuilding(BuildingData building, Tile tile) => works.Place(building, tile);
}
