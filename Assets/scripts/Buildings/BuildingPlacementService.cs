using System.Collections.Generic;

public enum BuildingPlacementFailureReason
{
  None,
  MissingTile,
  OutOfMap,
  NotConstructible,
  AlreadyOccupied,
  TreeBlocking,
  MissingResources,
  AlreadyFounded
}

public struct BuildingPlacementResult
{
  public bool IsValid;
  public BuildingPlacementFailureReason FailureReason;

  public static BuildingPlacementResult Success()
  {
    return new BuildingPlacementResult
    {
      IsValid = true,
      FailureReason = BuildingPlacementFailureReason.None
    };
  }

  public static BuildingPlacementResult Failure(BuildingPlacementFailureReason reason)
  {
    return new BuildingPlacementResult
    {
      IsValid = false,
      FailureReason = reason
    };
  }
}

public static class BuildingPlacementService
{
  // Placement rule set is centralized here so tile choice and placement use identical checks.
  public static BuildingPlacementResult Validate(Tile tile, BuildingData data, ResourceContainer availableResources = null)
  {
    if (tile == null)
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.MissingTile);

    if (!tile.IsConstructible())
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.NotConstructible);

    if (tile.IsOccupied())
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.AlreadyOccupied);

    if (tile.HasTree())
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.TreeBlocking);

    if (data != null && data.FootprintRadius > 0)
    {
      List<Tile> footprint = GridEnvironment.Instance.GetFootprint(tile, data.FootprintRadius);
      int side = 2 * data.FootprintRadius + 1;
      if (footprint.Count < side * side)
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.OutOfMap);
      if (footprint.Exists(covered => covered.IsOccupied()))
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.AlreadyOccupied);
    }

    if (availableResources != null && data != null && !availableResources.HasResources(data.GetCostDictionary()))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.MissingResources);

    return BuildingPlacementResult.Success();
  }

  public static bool IsBuildableTile(Tile tile)
  {
    return Validate(tile, null).IsValid;
  }
}