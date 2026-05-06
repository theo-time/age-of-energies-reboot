public enum BuildingPlacementFailureReason
{
  None,
  MissingTile,
  NotConstructible,
  AlreadyOccupied,
  TreeBlocking,
  MissingResources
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

    if (tile.HasBuilding())
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.AlreadyOccupied);

    if (tile.HasTree())
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.TreeBlocking);

    if (availableResources != null && data != null && !availableResources.HasResources(data.GetCostDictionary()))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.MissingResources);

    return BuildingPlacementResult.Success();
  }

  public static bool IsBuildableTile(Tile tile)
  {
    return Validate(tile, null).IsValid;
  }
}