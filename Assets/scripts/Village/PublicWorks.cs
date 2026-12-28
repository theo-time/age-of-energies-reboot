using System.Collections.Generic;

/// <summary>
/// The buildings a village makes in common: paid by the common store, built by whoever has time.
/// </summary>
public class PublicWorks
{
  private readonly CommonStore store;
  private readonly List<ConstructionSite> openSites = new List<ConstructionSite>();

  /// <summary>Sites waiting for builders, oldest first.</summary>
  public IReadOnlyList<ConstructionSite> OpenSites => openSites;

  public PublicWorks(CommonStore store)
  {
    this.store = store;
  }

  /// <summary>Whether the building could be placed here now, and if not, why.</summary>
  public BuildingPlacementResult CanPlace(BuildingData data, Tile tile)
  {
    BuildingPlacementResult placement = BuildingPlacementService.Validate(tile, data);
    if (placement.IsValid && !store.HasResources(data.GetCostDictionary()))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.MissingResources);
    return placement;
  }

  /// <summary>Pays for the building and opens its construction site.</summary>
  public BuildingPlacementResult Place(BuildingData data, Tile tile)
  {
    BuildingPlacementResult placement = CanPlace(data, tile);
    if (!placement.IsValid)
      return placement;

    store.TryPay(data.GetCostDictionary());
    ConstructionSite site = ConstructionSite.Create(data, tile, null);
    site.Completed += OnCompleted;
    openSites.Add(site);
    return placement;
  }

  private void OnCompleted(ConstructionSite site, Building building)
  {
    openSites.Remove(site);
    if (site.TargetData.FoodStorage > 0)
      store.AddCapacity(ResourceType.Berries, site.TargetData.FoodStorage);
  }

  /// <summary>The open site closest to a villager, or null if there is nothing to build.</summary>
  public ConstructionSite GetClosestSite(Agent agent)
  {
    ConstructionSite closest = null;
    float closestDistance = float.MaxValue;
    foreach (ConstructionSite site in openSites)
    {
      float distance = (site.Tile.GridPosition - agent.gridPosition).sqrMagnitude;
      if (distance < closestDistance)
      {
        closest = site;
        closestDistance = distance;
      }
    }
    return closest;
  }
}
