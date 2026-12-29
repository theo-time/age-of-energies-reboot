using UnityEngine;

public enum BuildingPlacementFailureReason
{
  None,
  MissingTile,
  OutOfMap,
  NotConstructible,
  AlreadyOccupied,
  TreeBlocking,
  MissingResources,
  AlreadyFounded,
  BlocksEntrance,
  ClosesWay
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
  public static BuildingPlacementResult Validate(Tile entrance, BuildingData data, ResourceContainer availableResources = null)
  {
    if (entrance == null)
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.MissingTile);

    GridEnvironment grid = GridEnvironment.Instance;
    var footprint = new Footprint(entrance.GridPosition, data.Size);
    foreach (Vector2Int position in footprint.Tiles)
    {
      if (!grid.TryGetTile(position, out Tile tile))
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.OutOfMap);
      if (!tile.IsConstructible())
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.NotConstructible);
      if (tile.IsOccupied())
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.AlreadyOccupied);
      if (tile.HasTree())
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.TreeBlocking);
      if (tile.IsKeptFree)
        return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.BlocksEntrance);
    }

    if (!grid.TryGetTile(footprint.Doorstep, out _))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.OutOfMap);
    if (grid.Ways.IsBlocked(footprint.Doorstep))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.BlocksEntrance);
    if (data.BlocksWay && !grid.Ways.CanBlock(footprint))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.ClosesWay);

    if (availableResources != null && !availableResources.HasResources(data.GetCostDictionary()))
      return BuildingPlacementResult.Failure(BuildingPlacementFailureReason.MissingResources);

    return BuildingPlacementResult.Success();
  }
}