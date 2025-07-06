
using UnityEngine;

public class SetConstructionSiteTask : Task
{
  private Tile targetTile;
  private BuildingData buildingData;
  private bool attempted = false;

  public SetConstructionSiteTask(Agent agent, Tile tile, BuildingData data) : base(agent)
  {
    targetTile = tile;
    buildingData = data;
  }

  protected override void Perform()
  {
    if (CheckIfComplete() || attempted) return;

    var action = new SetConstructionSiteAction(targetTile, buildingData);
    if (action.CanExecute(agent))
    {
      action.Execute(agent);
    }

    attempted = true; // pour ne pas exécuter plusieurs fois
  }

  protected override bool CheckIfComplete()
  {
    // Log en cas de succès
    if (targetTile.HasBuilding() && targetTile.GetBuilding() is ConstructionSite)
    {
      Debug.Log($"[SUCCESS] Construction site set for building {buildingData.name}");
      return true;
    }
    return targetTile.HasBuilding() && targetTile.GetBuilding() is ConstructionSite;
  }
}
