
using UnityEngine;

public class SetConstructionSiteTask : Task
{
  public override TaskName name => TaskName.SetConstructionSite;

  private BuildingData buildingData;
  private Tile targetTile => context.Get<Tile>("TargetTile");

  public SetConstructionSiteTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    // Charger les données du bâtiment depuis le contexte ou les ressources
    buildingData = context.Get<BuildingData>("buildingData") ?? Resources.Load<BuildingData>("Buildings/House");
  }

  protected override void Perform()
  {
    if (CheckIfComplete()) return;

    bool success = SetConstructionSiteAction.Execute(
      agent,
      context.Get<Tile>("TargetTile"),
      buildingData
    );

    if (!success)
    {
      agent.logger?.LogWarning("Failed to place construction site");
    }
  }

  protected override bool CheckIfComplete()
  {
    return targetTile.HasBuilding() && targetTile.GetBuilding() is ConstructionSite;
  }
}
