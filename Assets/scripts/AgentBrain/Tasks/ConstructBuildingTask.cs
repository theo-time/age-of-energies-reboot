// using System.Diagnostics;
using UnityEngine;

public class ConstructBuildingTask : Task
{
  public override TaskName name => TaskName.ConstructBuilding;

  private Tile targetTile;
  private bool isMoving = false;

  private float workAmountPerTick;

  private BuildingData targetBuildingData;

  private ConstructionSite constructionSite;

  public ConstructBuildingTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    this.workAmountPerTick = agent.GetBuildingSpeed();
  }

  protected override void Perform()
  {
    this.targetTile = context.Get<Tile>("TargetTile");
    this.targetBuildingData = context.Get<BuildingData>("buildingData");
    this.constructionSite = context.Get<Tile>("TargetTile").GetBuilding() as ConstructionSite;

    if (targetTile == null) return;

    // Vérifie si l'agent est déjà sur la bonne tile
    if (!agent.IsOnTile(targetTile))
    {
      if (!isMoving)
      {
        agent.moveTowardsTile(targetTile);
        isMoving = true;
      }
      return;
    }

    // Agent is on the target tile - stop moving and work
    if (isMoving)
    {
      agent.stopMoving();
      isMoving = false;
    }

    if (this.constructionSite == null)
      return;

    // Si déjà sur place, travailler
    constructionSite.WorkOn(workAmountPerTick);
  }

  protected override bool CheckIfComplete()
  {
    if (targetTile == null || targetBuildingData == null || !targetTile.HasBuilding())
      return false;

    Building currentBuilding = targetTile.GetBuilding();
    if (currentBuilding is ConstructionSite)
      return false;

    bool isComplete = currentBuilding.GetBuildingData() == targetBuildingData;
    
    // Store the completed building in context for use by subsequent tasks
    if (isComplete)
    {
      context.Set("CompletedBuilding", currentBuilding);
    }
    
    return isComplete;
  }
}
