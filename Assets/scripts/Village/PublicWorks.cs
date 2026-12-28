using System.Collections.Generic;

/// <summary>
/// The buildings a village makes in common: paid by the common store, built by whoever has time.
/// </summary>
public class PublicWorks
{
  private readonly CommonStore store;
  private readonly Production production;
  private readonly List<ConstructionSite> openSites = new List<ConstructionSite>();

  /// <summary>Sites waiting for builders, oldest first.</summary>
  public IReadOnlyList<ConstructionSite> OpenSites => openSites;

  private readonly List<Workplace> workplaces = new List<Workplace>();
  public IReadOnlyList<Workplace> Workplaces => workplaces;

  /// <summary>Raised when villagers have finished a public building.</summary>
  public event System.Action<BuildingData> Finished;

  public PublicWorks(CommonStore store, Production production)
  {
    this.store = store;
    this.production = production;
  }

  /// <summary>The heart of the village, or null as long as nobody has founded it.</summary>
  public Building Center { get; private set; }

  public BuildingPlacementResult CanFound(BuildingData data, Tile tile)
  {
    return Center != null
      ? BuildingPlacementResult.Failure(BuildingPlacementFailureReason.AlreadyFounded)
      : BuildingPlacementService.Validate(tile, data);
  }

  /// <summary>Founds the village: its centre is free and stands at once.</summary>
  public BuildingPlacementResult Found(BuildingData data, Tile tile)
  {
    BuildingPlacementResult placement = CanFound(data, tile);
    if (!placement.IsValid)
      return placement;

    foreach (Tile covered in GridEnvironment.Instance.GetFootprint(tile, data.FootprintRadius))
      covered.Cover(data.ClearsLand);
    Building center = UnityEngine.Object.Instantiate(data.prefab, tile.transform.position, UnityEngine.Quaternion.identity, tile.transform).GetComponent<Building>();
    center.Initialize(tile, data);
    tile.SetBuilding(center);
    Center = center;
    return placement;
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
    if (building is Workplace workplace)
    {
      workplace.Open(store, production);
      workplaces.Add(workplace);
    }
    Finished?.Invoke(site.TargetData);
  }

  /// <summary>The open site closest to a villager, or null if there is nothing to build.</summary>
  public ConstructionSite GetClosestSite(Agent agent) => GetClosest(openSites, agent);

  public bool IsAnyoneHiring()
  {
    foreach (Workplace workplace in workplaces)
    {
      if (workplace.IsHiring())
        return true;
    }
    return false;
  }

  /// <summary>The closest workplace with a free place and work to do now, or null.</summary>
  public Workplace GetClosestHiring(Agent agent) => GetClosest(workplaces.FindAll(workplace => workplace.IsHiring()), agent);

  private static T GetClosest<T>(List<T> buildings, Agent agent) where T : Building
  {
    T closest = null;
    float closestDistance = float.MaxValue;
    foreach (T building in buildings)
    {
      float distance = (building.Tile.GridPosition - agent.gridPosition).sqrMagnitude;
      if (distance < closestDistance)
      {
        closest = building;
        closestDistance = distance;
      }
    }
    return closest;
  }
}
