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
  private readonly Gifts gifts;
  private readonly GameConfig config;

  public float MaxTaxRate => config.village.maxTaxRate;

  /// <summary>Villagers less loyal than this ignore the orders.</summary>
  public float DisobedienceThreshold => config.loyalty.disobeyBelow;

  public VillageOrders(VillagePolicy policy, PublicWorks works, Gifts gifts, GameConfig config)
  {
    this.policy = policy;
    this.works = works;
    this.gifts = gifts;
    this.config = config;
  }

  public void SetTaxRate(float rate)
  {
    policy.TaxRate = Mathf.Clamp(rate, 0f, MaxTaxRate);
  }

  /// <summary>Who lives from the common store from now on.</summary>
  public void SetDistribution(ResourceType resourceType, DistributionRule rule)
  {
    policy.SetDistribution(resourceType, rule);
  }

  public int GetGiftCost(ResourceType resourceType) => gifts.GetCost(resourceType);
  public int GetDaysBeforeGift(ResourceType resourceType) => gifts.GetDaysToWait(resourceType);
  public bool CanGive(ResourceType resourceType) => gifts.CanGive(resourceType);

  /// <summary>Gives a share of the common store to every villager, once in a while. They become more loyal.</summary>
  public bool Give(ResourceType resourceType) => gifts.Give(resourceType);

  /// <summary>Forest law: closes a tile, or opens it again.</summary>
  public void SetClosed(Vector2Int gridPosition, bool closed)
  {
    policy.SetClosed(gridPosition, closed);
  }

  /// <summary>What a ruler can have built.</summary>
  public IReadOnlyList<BuildingData> AvailableBuildings => config.buildings.publicBuildings;

  /// <summary>The centre of the village, to place once. Villagers settle around it; without one they settle anywhere.</summary>
  public BuildingData VillageCenter => config.buildings.villageCenter;
  public bool IsFounded => works.Center != null;

  public BuildingPlacementResult CanPlaceBuilding(BuildingData building, Tile tile)
  {
    return building == VillageCenter ? works.CanFound(building, tile) : works.CanPlace(building, tile);
  }

  /// <summary>Pays for a public building from the common store and opens its site. Villagers build it in their free time.</summary>
  public BuildingPlacementResult PlaceBuilding(BuildingData building, Tile tile)
  {
    return building == VillageCenter ? works.Found(building, tile) : works.Place(building, tile);
  }
}
