
using UnityEngine;

public class SetConstructionSiteTask : Task
{
  private BuildingData buildingData;
  private bool attempted = false;
  private Tile targetTile => context.Get<Tile>("TargetTile");

  public SetConstructionSiteTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Charger les données du bâtiment depuis le contexte ou les ressources
    buildingData = context.Get<BuildingData>("buildingData") ?? Resources.Load<BuildingData>("Buildings/House");
  }

  protected override void Perform()
  {
    if (CheckIfComplete() || attempted) return;

    var action = new SetConstructionSiteAction(
      tile: context.Get<Tile>("TargetTile"),
      data: buildingData
    );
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
