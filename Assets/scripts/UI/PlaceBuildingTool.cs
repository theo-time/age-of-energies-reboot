using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Places one public building where the player clicks, then goes back to the camera.
/// </summary>
public class PlaceBuildingTool : MapTool
{
  private readonly VillageOrders orders;
  private Tile hoveredTile;

  public BuildingData Building { get; }

  public PlaceBuildingTool(VillageOrders orders, BuildingData building)
  {
    this.orders = orders;
    Building = building;
  }

  public override string Hint
  {
    get
    {
      string help = Building == orders.VillageCenter
        ? "Choose the centre of your village: villagers will build their homes around it. Time starts when you click."
        : $"Click to place the {Building.buildingName.ToLower()}. Right click or Esc to cancel.";
      if (hoveredTile == null)
        return help;
      BuildingPlacementResult placement = orders.CanPlaceBuilding(Building, GetEntrance(hoveredTile));
      return placement.IsValid ? help : Explain(placement.FailureReason);
    }
  }

  public override IEnumerable<Tile> GetPreview(Tile tile)
  {
    hoveredTile = tile;
    foreach (Vector2Int position in Footprint.Around(tile.GridPosition, Building.Size).Tiles)
    {
      if (GridEnvironment.Instance.TryGetTile(position, out Tile covered))
        yield return covered;
    }
  }

  public override void Apply(Tile tile)
  {
    if (orders.PlaceBuilding(Building, GetEntrance(tile)).IsValid)
      MapToolController.Instance.Select(null);
  }

  // The mouse holds the middle of the building. Null if its entrance would be out of the map.
  private Tile GetEntrance(Tile middle)
  {
    GridEnvironment.Instance.TryGetTile(Footprint.Around(middle.GridPosition, Building.Size).Entrance, out Tile entrance);
    return entrance;
  }

  private static string Explain(BuildingPlacementFailureReason reason)
  {
    switch (reason)
    {
      case BuildingPlacementFailureReason.AlreadyOccupied: return "Something is already built here.";
      case BuildingPlacementFailureReason.BlocksEntrance: return "Keep entrances, on the lower left of buildings, and the village square free.";
      case BuildingPlacementFailureReason.ClosesWay: return "This would close off the way to some place.";
      case BuildingPlacementFailureReason.MissingTile:
      case BuildingPlacementFailureReason.OutOfMap: return "Too close to the edge of the map.";
      case BuildingPlacementFailureReason.MissingResources: return "Not enough wood in the store.";
      case BuildingPlacementFailureReason.AlreadyFounded: return "Your village already has a centre.";
      default: return "This building can't go here.";
    }
  }
}
